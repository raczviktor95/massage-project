param(
    [Parameter(Mandatory)][string]$BaselineManifest,
    [Parameter(Mandatory)][string]$CandidateManifest,
    [switch]$PublishValidationBranch
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/GitOps.ps1')
Assert-LabOwner
if (!$PublishValidationBranch) { throw 'This test publishes a dedicated GitHub validation branch. Pass -PublishValidationBranch to run it.' }
$baseline = Get-Content $BaselineManifest -Raw | ConvertFrom-Json
$candidate = Get-Content $CandidateManifest -Raw | ConvertFrom-Json
if (!$baseline.approved -or !$candidate.approved -or $baseline.version -eq $candidate.version) { throw 'Two distinct approved releases required' }
# Only load checked images/secrets. Argo CD is the workload deployer.
& (Join-Path $PSScriptRoot 'Prepare-Environment.ps1') -Environment staging -ReleaseManifest $BaselineManifest
& (Join-Path $PSScriptRoot 'Prepare-Environment.ps1') -Environment staging -ReleaseManifest $CandidateManifest
function Assert-Check($Condition, $Message) {
    if (!$Condition) { throw $Message }
    Write-Output "PASS $Message"
}
function Get-State($Namespace) {
    $deployment = (Invoke-LabKubectl -n $Namespace get deployment backend -o json) -join "`n" | ConvertFrom-Json
    $claim = (Invoke-LabKubectl -n $Namespace get pvc data-database-0 -o json) -join "`n" | ConvertFrom-Json
    $pods = (Invoke-LabKubectl -n $Namespace get pods -l app=backend -o json) -join "`n" | ConvertFrom-Json
    $pod = @($pods.items | Where-Object { $_.status.containerStatuses[0].ready -and !$_.metadata.deletionTimestamp })[0]
    if (!$pod) { throw "No ready API pod: $Namespace" }
    @{image=$deployment.spec.template.spec.containers[0].image;imageID=$pod.status.containerStatuses[0].imageID;claimUID=$claim.metadata.uid;volume=$claim.spec.volumeName}
}
function Invoke-SourceGit {
    & git -c credential.username=raczviktor95 -C $checkout --git-dir=.git --work-tree=. @args
    if ($LASTEXITCODE) { throw 'Validation Git command failed' }
}
function Commit-Version($Version, $Message) {
    $valuesPath = Join-Path $checkout 'deploy/chart/values-staging.yaml'
    $values = [regex]::Replace((Get-Content $valuesPath -Raw), '(?m)^imageVersion:.*$', "imageVersion: $Version")
    [IO.File]::WriteAllText($valuesPath, $values, [Text.UTF8Encoding]::new($false))
    Invoke-SourceGit add -- deploy/chart/values-staging.yaml | Out-Host
    Invoke-SourceGit commit -m $Message | Out-Host
    $sha = (Invoke-SourceGit rev-parse HEAD).Trim()
    Invoke-SourceGit push origin "HEAD:refs/heads/$branch" | Out-Host
    return $sha
}
function Assert-Booking {
    $actual = Invoke-RestMethod "http://localhost:18080/api/appointments/$($booking.id)" -Headers $guest
    foreach ($field in 'id','customerId','masseurId','massageTypeId','startTime','endTime','status') {
        Assert-Check ($actual.$field -eq $booking.$field) "booking field retained: $field"
    }
}
$beforeStaging = Get-State staging
$beforeProduction = Get-State production-like
$initialApp = (Invoke-LabKubectl -n argocd get application massage-staging -o json) -join "`n" | ConvertFrom-Json
if ($initialApp.spec.source.targetRevision -ne 'main') { throw 'Start with the main branch application definition' }
$branch = 'gitops-validation-' + [datetime]::UtcNow.ToString('yyyyMMddHHmmss')
$checkout = Join-Path $root ".local/$branch"
& git clone --no-hardlinks --branch main $root $checkout
if ($LASTEXITCODE) { throw 'Cannot create isolated validation clone' }
Invoke-SourceGit remote set-url origin https://github.com/raczviktor95/massage-project.git
Invoke-SourceGit switch -c $branch | Out-Host
$author = (& git -C $root --git-dir=.git --work-tree=. config user.name) -join ''
$email = (& git -C $root --git-dir=.git --work-tree=. config user.email) -join ''
Invoke-SourceGit config user.name $author
Invoke-SourceGit config user.email $email
$baseRevision = Commit-Version $baseline.version 'Test GitOps baseline in isolated staging branch'
$patch = @{spec=@{source=@{targetRevision=$branch}}} | ConvertTo-Json -Compress -Depth 5
$switched = $false
try {
    $switched = $true
    Invoke-LabKubectl -n argocd patch application massage-staging --type merge -p $patch | Out-Host
    Refresh-GitOpsApplication massage-staging
    $null = Wait-GitOpsApplication massage-staging $baseRevision
    Assert-Check ((Get-State staging).image -eq "massage-backend:$($baseline.version)") 'Git baseline automatically deployed'
    $masseurLogin = Invoke-RestMethod http://localhost:18080/api/auth/login -Method Post -ContentType application/json -Body '{"email":"masszor@example.com","password":"Masszor123!"}'
    $guestLogin = Invoke-RestMethod http://localhost:18080/api/auth/login -Method Post -ContentType application/json -Body '{"email":"customer@example.com","password":"Customer123!"}'
    $masseur = @{Authorization="Bearer $($masseurLogin.token)"}
    $guest = @{Authorization="Bearer $($guestLogin.token)"}
    $type = Invoke-RestMethod http://localhost:18080/api/massage-types/mine -Headers $masseur | Select-Object -First 1
    # Invoke-RestMethod returns the JSON array as one object when piped.
    $type = @($type)[0]
    $slot = $null
    for ($day = 31; $day -le 55; $day++) {
        $start = [datetime]::UtcNow.Date.AddDays($day).AddHours(10)
        $response = Invoke-WebRequest http://localhost:18080/api/availability -Method Post -ContentType application/json -Headers $masseur -SkipHttpErrorCheck -Body (@{startTime=$start.ToString('o');endTime=$start.AddHours(3).ToString('o');notes=$branch} | ConvertTo-Json)
        if ($response.StatusCode -eq 201) { $slot = $response.Content | ConvertFrom-Json; break }
        if ($response.StatusCode -ne 409) { throw 'Unexpected availability response' }
    }
    if (!$slot) { throw 'No free test slot' }
    $booking = Invoke-RestMethod http://localhost:18080/api/appointments -Method Post -ContentType application/json -Headers $guest -Body (@{startTime=$start.ToString('o');masseurId=$slot.masseurId;massageTypeId=$type.id} | ConvertTo-Json)
    $candidateRevision = Commit-Version $candidate.version 'Promote approved local release through GitOps'
    # No sync command or refresh annotation: periodic Git polling must discover this commit.
    $null = Wait-GitOpsApplication massage-staging $candidateRevision
    $release = Invoke-RestMethod http://localhost:18080/release
    Assert-Check ($release.version -eq $candidate.version) 'new Git commit automatically deploys the compiled release'
    Assert-Check ((Get-State production-like).image -eq $beforeProduction.image) 'staging promotion leaves production-like unchanged'
    Assert-Booking
    Invoke-LabKubectl -n staging scale deployment frontend --replicas=2 | Out-Host
    $deadline = [datetime]::UtcNow.AddSeconds(150)
    do {
        $frontend = (Invoke-LabKubectl -n staging get deployment frontend -o json) -join "`n" | ConvertFrom-Json
        if ($frontend.spec.replicas -eq 1) { break }
        Start-Sleep 2
    } while ([datetime]::UtcNow -lt $deadline)
    Assert-Check ($frontend.spec.replicas -eq 1) 'self-heal restores frontend replicas from 2 to the Git value 1'
    Invoke-SourceGit revert --no-edit $candidateRevision | Out-Host
    $rollbackRevision = (Invoke-SourceGit rev-parse HEAD).Trim()
    Invoke-SourceGit push origin "HEAD:refs/heads/$branch" | Out-Host
    $null = Wait-GitOpsApplication massage-staging $rollbackRevision
    Assert-Check ((Get-State staging).image -eq "massage-backend:$($baseline.version)") 'Git revert automatically restores the baseline release'
    Assert-Booking
}
finally {
    if ($switched) {
        Invoke-LabKubectl -n argocd patch application massage-staging --type merge -p '{"spec":{"source":{"targetRevision":"main"}}}' | Out-Host
        Refresh-GitOpsApplication massage-staging
        $null = Wait-GitOpsApplication massage-staging
    }
}
$afterStaging = Get-State staging
$afterProduction = Get-State production-like
Assert-Check ($beforeStaging.claimUID -eq $afterStaging.claimUID -and $beforeStaging.volume -eq $afterStaging.volume) 'staging PVC retained across promotions and revert'
Assert-Check ($beforeProduction.claimUID -eq $afterProduction.claimUID -and $beforeProduction.image -eq $afterProduction.image) 'production-like image and PVC unchanged'
Assert-Booking
$apps = foreach ($name in 'massage-staging','massage-production-like') {
    $app = Wait-GitOpsApplication $name
    @{name=$name;branch=$app.spec.source.targetRevision;revision=$app.status.sync.revision;sync=$app.status.sync.status;health=$app.status.health.status}
}
$folder = Join-Path $root 'evidence/day05'
[IO.Directory]::CreateDirectory($folder) | Out-Null
@{testedUtc=[datetime]::UtcNow.ToString('o');passed=$true;source='https://github.com/raczviktor95/massage-project.git';validationBranch=$branch;baselineRevision=$baseRevision;candidateRevision=$candidateRevision;rollbackRevision=$rollbackRevision;selfHeal=$true;automaticPromotion=$true;gitRevert=$true;booking=$booking.id;beforeStaging=$beforeStaging;afterStaging=$afterStaging;beforeProduction=$beforeProduction;afterProduction=$afterProduction;applications=@($apps)} | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $folder 'gitops-verification.json')
Write-Output 'PASS Git polling, release promotion, drift self-heal, Git revert and booking persistence'
