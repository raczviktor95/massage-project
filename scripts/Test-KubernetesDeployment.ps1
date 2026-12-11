param(
    [Parameter(Mandatory)][string]$BaselineManifest,
    [Parameter(Mandatory)][string]$CandidateManifest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/LabTools.ps1')
Assert-LabOwner
$baseline = Get-Content $BaselineManifest -Raw | ConvertFrom-Json
$candidate = Get-Content $CandidateManifest -Raw | ConvertFrom-Json
if (!$baseline.approved -or !$candidate.approved -or $baseline.version -eq $candidate.version) { throw 'Two distinct approved releases required' }
function Assert-Check($Condition, $Message) {
    if (!$Condition) { throw $Message }
    Write-Output "PASS $Message"
}
function Get-LabState($Namespace) {
    $pods = (Invoke-LabKubectl -n $Namespace get pods -l app=backend -o json) -join "`n" | ConvertFrom-Json
    $pod = @($pods.items | Where-Object { $_.status.containerStatuses[0].ready })[0]
    if (!$pod) { throw "No ready API in $Namespace" }
    $claim = (Invoke-LabKubectl -n $Namespace get pvc data-database-0 -o json) -join "`n" | ConvertFrom-Json
    $history = (Invoke-LabHelm history massage -n $Namespace -o json) -join "`n" | ConvertFrom-Json
    $revision = $history | Where-Object status -eq deployed | Select-Object -Last 1
    [ordered]@{
        image=$pod.spec.containers[0].image
        imageID=$pod.status.containerStatuses[0].imageID
        claimUID=$claim.metadata.uid
        volume=$claim.spec.volumeName
        revision=[int]$revision.revision
    }
}
function Api-Login($Base, $Email, $Password) {
    $login = Invoke-RestMethod "$Base/api/auth/login" -Method Post -ContentType application/json -Body (@{email=$Email;password=$Password} | ConvertTo-Json)
    @{Authorization="Bearer $($login.token)"}
}
function New-TestBooking($Base, $Run) {
    $masseur = Api-Login $Base 'masszor@example.com' 'Masszor123!'
    $guest = Api-Login $Base 'customer@example.com' 'Customer123!'
    $types = Invoke-RestMethod "$Base/api/massage-types/mine" -Headers $masseur
    $type = $types | Select-Object -First 1
    $slot = $null
    for ($day = 10; $day -le 30; $day++) {
        $start = [datetime]::UtcNow.Date.AddDays($day).AddHours(10)
        $response = Invoke-WebRequest "$Base/api/availability" -Method Post -ContentType application/json -Headers $masseur -SkipHttpErrorCheck -Body (@{startTime=$start.ToString('o');endTime=$start.AddHours(3).ToString('o');notes=$Run} | ConvertTo-Json)
        if ($response.StatusCode -eq 201) { $slot = $response.Content | ConvertFrom-Json; break }
        if ($response.StatusCode -ne 409) { throw 'Unexpected availability response' }
    }
    if (!$slot) { throw 'No free test interval found' }
    $booking = Invoke-RestMethod "$Base/api/appointments" -Method Post -ContentType application/json -Headers $guest -Body (@{startTime=$start.ToString('o');masseurId=$slot.masseurId;massageTypeId=$type.id} | ConvertTo-Json)
    @{booking=$booking;headers=$guest}
}
function Assert-Booking($Base, $Fixture) {
    $current = Invoke-RestMethod "$Base/api/appointments/$($Fixture.booking.id)" -Headers $Fixture.headers
    foreach ($field in 'id','customerId','masseurId','massageTypeId','startTime','endTime','status') {
        if ($current.$field -ne $Fixture.booking.$field) { throw "Booking changed after deployment: $field" }
    }
}
& (Join-Path $root 'scripts/Deploy-Environment.ps1') -Environment staging -ReleaseManifest $BaselineManifest
& (Join-Path $root 'scripts/Deploy-Environment.ps1') -Environment production-like -ReleaseManifest $BaselineManifest
$stageUrl = 'http://localhost:18080'
$prodUrl = 'http://localhost:18081'
$beforeStage = Get-LabState staging
$beforeProd = Get-LabState production-like
Assert-Check ($beforeStage.volume -ne $beforeProd.volume) 'environments use different persistent volumes'
$testRun = 'deployment-test-' + [guid]::NewGuid().ToString('N')
$stageFixture = New-TestBooking $stageUrl $testRun
$prodFixture = New-TestBooking $prodUrl $testRun
$crossToken = Invoke-WebRequest "$prodUrl/api/appointments" -Headers $stageFixture.headers -SkipHttpErrorCheck
Assert-Check ($crossToken.StatusCode -eq 401) 'staging token is rejected by production-like'
$crossData = Invoke-WebRequest "$prodUrl/api/appointments/$($stageFixture.booking.id)" -Headers $prodFixture.headers -SkipHttpErrorCheck
Assert-Check ($crossData.StatusCode -eq 404) 'staging booking is absent from production-like'
& (Join-Path $root 'scripts/Deploy-Environment.ps1') -Environment staging -ReleaseManifest $CandidateManifest
$release = Invoke-RestMethod "$stageUrl/release"
Assert-Check ($release.version -eq $candidate.version -and $release.environment -eq 'staging') 'staging serves the candidate compiled version'
$afterStage = Get-LabState staging
$unchangedProd = Get-LabState production-like
Assert-Check ($afterStage.imageID -ne $beforeStage.imageID) 'staging runs a different API image'
Assert-Check ($unchangedProd.imageID -eq $beforeProd.imageID) 'staging upgrade leaves production-like on its original image'
Assert-Booking $stageUrl $stageFixture
$failedAsExpected = $false
try {
    try {
        Invoke-LabHelm upgrade massage (Join-Path $root 'deploy/chart') -n production-like -f (Join-Path $root 'deploy/chart/values-production-like.yaml') --set-string "imageVersion=$($candidate.version)" --set-string databaseHost=missing-database --wait --timeout 60s
    }
    catch { $failedAsExpected = $true }
    Assert-Check $failedAsExpected 'invalid database configuration fails the promotion'
    $failedDeployment = (Invoke-LabKubectl -n production-like get deployment backend -o json) -join "`n" | ConvertFrom-Json
    Assert-Check (!$failedDeployment.status.availableReplicas) 'invalid release does not become ready'
}
finally {
    Invoke-LabHelm rollback massage $beforeProd.revision -n production-like --wait --timeout 5m
}
$afterProd = Get-LabState production-like
Assert-Check ($afterProd.imageID -eq $beforeProd.imageID) 'rollback restores the original API image'
Assert-Check ($afterProd.claimUID -eq $beforeProd.claimUID -and $afterProd.volume -eq $beforeProd.volume) 'rollback retains the production-like volume'
Assert-Check ($afterStage.claimUID -eq $beforeStage.claimUID) 'staging upgrade retains its volume'
Assert-Booking $prodUrl $prodFixture
Assert-Booking $stageUrl $stageFixture
$folder = Join-Path $root 'evidence/day04'
[IO.Directory]::CreateDirectory($folder) | Out-Null
@{
    testedUtc=[datetime]::UtcNow.ToString('o')
    baselineVersion=$baseline.version
    candidateVersion=$candidate.version
    beforeStaging=$beforeStage
    beforeProduction=$beforeProd
    afterStaging=$afterStage
    afterProduction=$afterProd
    stagingBooking=$stageFixture.booking.id
    productionBooking=$prodFixture.booking.id
    tokenIsolationStatus=[int]$crossToken.StatusCode
    dataIsolationStatus=[int]$crossData.StatusCode
    invalidPromotionRejected=$failedAsExpected
    passed=$true
} | ConvertTo-Json -Depth 7 | Set-Content (Join-Path $folder 'deployment-rollback.json') -Encoding utf8
Invoke-LabHelm history massage -n production-like -o json | Set-Content (Join-Path $folder 'production-history.json') -Encoding utf8
Write-Output 'PASS environment isolation, candidate deployment, failed promotion, rollback and booking persistence'
