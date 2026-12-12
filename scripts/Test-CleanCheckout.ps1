param([string]$EvidenceDirectory='evidence/day08')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$run='reproduction-' + [guid]::NewGuid().ToString('N')
$work=Join-Path $root ".local/$run"
$checkout=Join-Path $work 'checkout'
$evidence=Join-Path $root $EvidenceDirectory
[IO.Directory]::CreateDirectory($checkout) | Out-Null
[IO.Directory]::CreateDirectory($evidence) | Out-Null
function Source-Git {
    & git -C $root --git-dir=.git --work-tree=. @args
    if($LASTEXITCODE){throw 'Source tree export failed'}
}
# Separate temporary index: preserve the user's real index and unrelated local edits.
$originalIndex=$env:GIT_INDEX_FILE
$env:GIT_INDEX_FILE=Join-Path $work 'snapshot.index'
try {
    Source-Git read-tree HEAD
    $paths=@('.github/workflows/ci.yml','.gitignore','.gitleaks.toml','README.md','docker-compose.yml','frontend/nginx.conf','docs','scripts','tooling','deploy','evidence/day05','evidence/day06','evidence/day07')
    Source-Git add -- @paths
    $tree=(Source-Git write-tree).Trim()
    $base=(Source-Git rev-parse HEAD).Trim()
    Source-Git archive --format=tar "--output=$work/source.tar" $tree
}
finally {
    if($null -eq $originalIndex){Remove-Item Env:GIT_INDEX_FILE -ErrorAction SilentlyContinue}else{$env:GIT_INDEX_FILE=$originalIndex}
}
& tar -xf (Join-Path $work 'source.tar') -C $checkout
if($LASTEXITCODE){throw 'Cannot extract clean source tree'}
$unexpected=@('.secrets','.local','frontend/node_modules','frontend/dist','frontend/.angular','backend/bin','backend/obj') | Where-Object {Test-Path (Join-Path $checkout $_)}
if($unexpected.Count){throw "Clean checkout includes local state: $unexpected"}
& git -C $checkout init -q
if($LASTEXITCODE){throw 'Cannot initialize verification checkout'}
& git -C $checkout --git-dir=.git --work-tree=. add --all
if($LASTEXITCODE){throw 'Cannot index verification checkout'}
$proof=[ordered]@{startedUtc=[datetime]::UtcNow.ToString('o');baseCommit=$base;proposedSourceTree=$tree;initialLocalStateAbsent=$true;excludedUnrelatedEdits=@('backend/Services/AdminMasseurService.cs','frontend/src/app/features/auth/auth.scss','frontend/src/app/features/auth/login/login.component.html');dotnet=(& dotnet --version).Trim();powershell=$PSVersionTable.PSVersion.ToString();compose=(& docker compose version --short).Trim();scope='clean source export and fresh isolated Compose volume; existing host tools and Docker/NuGet caches may be reused'}
Push-Location $checkout
try {
    New-Item evidence/ci/reproduction/unit -ItemType Directory -Force | Out-Null
    & dotnet test tests/MassageProject.UnitTests -c Release --logger trx --results-directory evidence/ci/reproduction/unit |
        Tee-Object (Join-Path $evidence 'unit-tests.txt')
    if($LASTEXITCODE){throw 'Clean checkout unit tests failed'}
    & ./scripts/Test-AppointmentExpiry.ps1 -EvidenceDirectory evidence/ci/reproduction/expiry |
        Tee-Object (Join-Path $evidence 'expiry-tests.txt')
    & ./scripts/Test-ComposeRecovery.ps1 -EvidenceDirectory evidence/ci/reproduction/compose |
        Tee-Object (Join-Path $evidence 'compose-tests.txt')
    & ./scripts/Test-Dependencies.ps1 -EvidenceDirectory evidence/ci/reproduction/dependencies |
        Tee-Object (Join-Path $evidence 'dependency-tests.txt')
    foreach($path in 'evidence/ci/reproduction/expiry/appointment-expiry.json','evidence/ci/reproduction/compose/compose-recovery.json') {
        Copy-Item $path (Join-Path $evidence (Split-Path $path -Leaf))
    }
    foreach($name in 'npm-audit.json','nuget-audit.json') {Copy-Item "evidence/ci/reproduction/dependencies/$name" (Join-Path $evidence $name)}
    $composeProof=Get-Content evidence/ci/reproduction/compose/compose-recovery.json -Raw | ConvertFrom-Json
    $remaining=@(& docker ps -aq --filter "label=com.docker.compose.project=$($composeProof.project)")
    if($remaining.Count){throw 'Verification Compose containers were not cleaned up'}
    $proof.composeProject=$composeProof.project
    $proof.composeContainersRemoved=$true
    $proof.frontendReadiness=$composeProof.frontendReadiness
    $proof.passed=$true
}
finally {Pop-Location}
$proof.finishedUtc=[datetime]::UtcNow.ToString('o')
$proof | ConvertTo-Json -Depth 7 | Set-Content (Join-Path $evidence 'clean-reproduction.json')
[IO.File]::WriteAllText((Join-Path $root '.local/latest-reproduction.txt'),$checkout)
Write-Output 'PASS clean source, unit tests, real MongoDB expiry, HTTP booking/recovery and dependency gate'
