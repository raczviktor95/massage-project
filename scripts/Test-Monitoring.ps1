$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/GitOps.ps1')
Assert-LabOwner
$folder = Join-Path $root 'evidence/day06'
[IO.Directory]::CreateDirectory($folder) | Out-Null
function Query-Prometheus($Expression) {
    $response = Invoke-RestMethod ('http://localhost:19090/api/v1/query?query=' + [uri]::EscapeDataString($Expression)) -TimeoutSec 10
    if ($response.status -ne 'success') { throw 'Prometheus query failed' }
    return @($response.data.result)
}
function Wait-Probe($Environment, [double]$Expected) {
    $deadline = [datetime]::UtcNow.AddSeconds(150)
    do {
        $result = @(Query-Prometheus "probe_success{job=`"api-readiness`",environment=`"$Environment`"}")
        if ($result.Count -eq 1 -and [double]$result[0].value[1] -eq $Expected) { return $result[0] }
        Start-Sleep 2
    } while ([datetime]::UtcNow -lt $deadline)
    throw "Readiness probe did not become $Expected for $Environment"
}
function Wait-Alert([bool]$Firing) {
    $deadline = [datetime]::UtcNow.AddSeconds(120)
    do {
        $alerts = (Invoke-RestMethod http://localhost:19090/api/v1/alerts -TimeoutSec 10).data.alerts
        $active = @($alerts | Where-Object { $_.labels.alertname -eq 'MassageApiUnavailable' -and $_.labels.environment -eq 'staging' })
        if ($Firing -and @($active | Where-Object state -eq firing).Count -eq 1) { return $active[0] }
        if (!$Firing -and $active.Count -eq 0) { return @{state='inactive'} }
        Start-Sleep 2
    } while ([datetime]::UtcNow -lt $deadline)
    throw "Availability alert did not reach firing=$Firing"
}
function Assert-Check($Condition, $Message) {
    if (!$Condition) { throw $Message }
    Write-Output "PASS $Message"
}
$initialApp = Wait-GitOpsApplication massage-staging
if ($initialApp.spec.source.targetRevision -ne 'main' -or !$initialApp.spec.syncPolicy.automated.enabled) { throw 'Start with healthy automated main tracking' }
$statefulset = (Invoke-LabKubectl -n staging get statefulset database -o json) -join "`n" | ConvertFrom-Json
if ($statefulset.spec.replicas -ne 1) { throw 'Expected one staging database replica' }
$beforeClaim = (Invoke-LabKubectl -n staging get pvc data-database-0 -o json) -join "`n" | ConvertFrom-Json
$normal = foreach ($environment in 'staging','production-like') { Wait-Probe $environment 1 }
$dashboard = Invoke-RestMethod http://localhost:13000/api/dashboards/uid/massage-readiness -TimeoutSec 10
Assert-Check ($dashboard.dashboard.panels.Count -eq 6) 'six provisioned Grafana panels are readable without admin credentials'
$masseurLogin = Invoke-RestMethod http://localhost:18080/api/auth/login -Method Post -ContentType application/json -Body '{"email":"masszor@example.com","password":"Masszor123!"}'
$guestLogin = Invoke-RestMethod http://localhost:18080/api/auth/login -Method Post -ContentType application/json -Body '{"email":"customer@example.com","password":"Customer123!"}'
$masseur = @{Authorization="Bearer $($masseurLogin.token)"}
$guest = @{Authorization="Bearer $($guestLogin.token)"}
$types = Invoke-RestMethod http://localhost:18080/api/massage-types/mine -Headers $masseur
$type = $types | Select-Object -First 1
$slot=$null
for ($day=61; $day -le 90; $day++) {
    $start=[datetime]::UtcNow.Date.AddDays($day).AddHours(10)
    $response=Invoke-WebRequest http://localhost:18080/api/availability -Method Post -ContentType application/json -Headers $masseur -SkipHttpErrorCheck -Body (@{startTime=$start.ToString('o');endTime=$start.AddHours(3).ToString('o');notes='monitoring-recovery'} | ConvertTo-Json)
    if ($response.StatusCode -eq 201) { $slot=$response.Content | ConvertFrom-Json;break }
    if ($response.StatusCode -ne 409) { throw 'Unexpected availability response' }
}
if (!$slot) { throw 'No free test slot' }
$booking=Invoke-RestMethod http://localhost:18080/api/appointments -Method Post -ContentType application/json -Headers $guest -Body (@{startTime=$start.ToString('o');masseurId=$slot.masseurId;massageTypeId=$type.id} | ConvertTo-Json)
$startedUtc=[datetime]::UtcNow.ToString('o')
$restore = $false
try {
    # Stop automated correction only for this fault injection; always restore it below.
    $restore = $true
    Invoke-LabKubectl -n argocd patch application massage-staging --type merge -p '{"spec":{"syncPolicy":{"automated":{"enabled":false}}}}' | Out-Host
    Start-Sleep 3
    Invoke-LabKubectl -n staging scale statefulset database --replicas=0 | Out-Host
    Invoke-LabKubectl -n staging wait --for=delete pod/database-0 --timeout=90s | Out-Host
    $failedProbe=Wait-Probe staging 0
    $alert=Wait-Alert $true
    Assert-Check ($alert.state -eq 'firing') 'real database outage causes the readiness alert to fire'
    $null=Wait-Probe production-like 1
    Assert-Check $true 'production-like remains available during the staging outage'
    $targets=@(Query-Prometheus 'up{job="api-readiness"}')
    Assert-Check (@($targets | Where-Object { [double]$_.value[1] -ne 1 }).Count -eq 0 -and $targets.Count -eq 2) 'failed readiness is measured while both scrape targets remain up'
    $accessLines = @(Invoke-LabKubectl -n staging logs deployment/frontend -c frontend --timestamps --tail=1200 |
        Where-Object { $_ -match '"GET /readyz HTTP/1\.[01]"' })
    if (!$accessLines.Count) { throw 'No readiness access log lines were collected' }
    $accessLines | Set-Content (Join-Path $folder 'readiness-access-log.txt')
}
finally {
    if ($restore) {
        Invoke-LabKubectl -n staging scale statefulset database --replicas=1 | Out-Host
        $policy=@{spec=@{syncPolicy=@{automated=$initialApp.spec.syncPolicy.automated}}} | ConvertTo-Json -Compress -Depth 8
        Invoke-LabKubectl -n argocd patch application massage-staging --type merge -p $policy | Out-Host
        Refresh-GitOpsApplication massage-staging
        $null=Wait-GitOpsApplication massage-staging
    }
}
$recoveredProbe=Wait-Probe staging 1
$recoveredAlert=Wait-Alert $false
Assert-Check ($recoveredAlert.state -eq 'inactive') 'alert becomes inactive after database recovery'
$current=Invoke-RestMethod "http://localhost:18080/api/appointments/$($booking.id)" -Headers $guest
foreach($field in 'id','customerId','masseurId','massageTypeId','startTime','endTime','status') { Assert-Check ($current.$field -eq $booking.$field) "booking field retained: $field" }
$afterClaim=(Invoke-LabKubectl -n staging get pvc data-database-0 -o json) -join "`n" | ConvertFrom-Json
Assert-Check ($afterClaim.metadata.uid -eq $beforeClaim.metadata.uid) 'database restart retains the PVC'
$slis=@{}
foreach($metric in 'massage:availability_ratio_30m','massage:fast_probe_ratio_30m') {
    $results=@(Query-Prometheus $metric)
    Assert-Check ($results.Count -eq 2) "two environment series exist for $metric"
    foreach($series in $results){$value=[double]$series.value[1];Assert-Check ([double]::IsFinite($value) -and $value -ge 0 -and $value -le 1) "finite SLI in [0,1] for $($series.metric.environment)"}
    $slis[$metric]=$results
}
@{startedUtc=$startedUtc;finishedUtc=[datetime]::UtcNow.ToString('o');passed=$true;measurement='synthetic readiness probes every 5s, not real user request metrics';normal=@($normal);outageProbe=$failedProbe;outageAlert=$alert;recoveredProbe=$recoveredProbe;recoveredAlert=$recoveredAlert;booking=$booking.id;pvcUID=$afterClaim.metadata.uid;slis=$slis;dashboardPanels=$dashboard.dashboard.panels.Count;gitOpsRestored=$true} | ConvertTo-Json -Depth 12 | Set-Content (Join-Path $folder 'monitoring-recovery.json')
Write-Output 'PASS dashboard, synthetic SLI, live firing/recovery and booking persistence'
