$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/Backup.ps1')
Assert-LabOwner
$folder=Join-Path $root 'evidence/day07'
[IO.Directory]::CreateDirectory($folder) | Out-Null
function Assert-Check($Condition,$Message) { if(!$Condition){throw $Message}; Write-Output "PASS $Message" }
function Apply-Document($Document) {
    $Document | & (Get-LabTool kubectl) --kubeconfig $script:LabConfig --context "kind-$script:LabCluster" apply -f - | Out-Host
    if($LASTEXITCODE){throw 'Recovery API resource apply failed'}
}
$masseurLogin=Invoke-RestMethod http://localhost:18080/api/auth/login -Method Post -ContentType application/json -Body '{"email":"masszor@example.com","password":"Masszor123!"}'
$guestLogin=Invoke-RestMethod http://localhost:18080/api/auth/login -Method Post -ContentType application/json -Body '{"email":"customer@example.com","password":"Customer123!"}'
$masseur=@{Authorization="Bearer $($masseurLogin.token)"}
$guest=@{Authorization="Bearer $($guestLogin.token)"}
$types=Invoke-RestMethod http://localhost:18080/api/massage-types/mine -Headers $masseur
$type=$types | Select-Object -First 1
$slot=$null
for($day=61;$day -le 89;$day++) {
    $start=[datetime]::UtcNow.Date.AddDays($day).AddHours(14)
    $response=Invoke-WebRequest http://localhost:18080/api/availability -Method Post -ContentType application/json -Headers $masseur -SkipHttpErrorCheck -Body (@{startTime=$start.ToString('o');endTime=$start.AddHours(3).ToString('o');notes='backup-restore-test'} | ConvertTo-Json)
    if($response.StatusCode -eq 201){$slot=$response.Content | ConvertFrom-Json;break}
    if($response.StatusCode -ne 409){throw 'Unexpected availability response'}
}
if(!$slot){throw 'No free test slot'}
$booking=Invoke-RestMethod http://localhost:18080/api/appointments -Method Post -ContentType application/json -Headers $guest -Body (@{startTime=$start.ToString('o');masseurId=$slot.masseurId;massageTypeId=$type.id} | ConvertTo-Json)
$backupPath=& (Join-Path $PSScriptRoot 'Backup-Database.ps1') -Environment staging
$manifest=Read-VerifiedBackup $backupPath
Assert-Check $manifest.verified 'source database backup verified while application writers were paused'
$bad=Join-Path $root ('.local/backups/corrupt-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($bad) | Out-Null
try {
    Copy-Item (Join-Path $backupPath 'manifest.json') (Join-Path $bad 'manifest.json')
    $bytes=[IO.File]::ReadAllBytes((Join-Path $backupPath 'database.archive.gz'))
    $bytes[0]=$bytes[0] -bxor 1
    [IO.File]::WriteAllBytes((Join-Path $bad 'database.archive.gz'),$bytes)
    $rejected=$false
    try { & (Join-Path $PSScriptRoot 'Restore-Backup.ps1') -BackupDirectory $bad | Out-Null }
    catch { if($_.Exception.Message -notlike '*checksum mismatch*'){throw};$rejected=$true }
    Assert-Check $rejected 'corrupted backup rejected before creating restore resources'
}
finally {
    Remove-Item -LiteralPath (Join-Path $bad 'manifest.json') -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath (Join-Path $bad 'database.archive.gz') -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $bad
}
$recovery=$null
$forward=$null
$timer=[Diagnostics.Stopwatch]::StartNew()
try {
    $recovery=& (Join-Path $PSScriptRoot 'Restore-Backup.ps1') -BackupDirectory $backupPath
    $namespace=$recovery.namespace
    Assert-Check $recovery.verified 'all restored collections, BSON documents, indexes and options match the backup'
    $database=(Invoke-LabKubectl -n $namespace get pod database -o json) -join "`n" | ConvertFrom-Json
    $secret=Invoke-LabKubectl -n $namespace create secret generic jwt-signing-key --from-file="key=$root/.secrets/staging/jwt-signing-key" --dry-run=client -o yaml
    Apply-Document $secret
    $api=@{
        apiVersion='v1';kind='Pod';metadata=@{name='recovery-api';namespace=$namespace}
        spec=@{restartPolicy='Never';automountServiceAccountToken=$false;securityContext=@{runAsNonRoot=$true;runAsUser=1654};containers=@(@{name='backend';image=$manifest.apiImage;imagePullPolicy='Never';securityContext=@{allowPrivilegeEscalation=$false;capabilities=@{drop=@('ALL')}};env=@(@{name='MongoDb__ConnectionString';value="mongodb://$($database.status.podIP):27017"},@{name='MongoDb__DatabaseName';value='massage_project'},@{name='Jwt__SecretKeyFile';value='/run/secrets/jwt/key'},@{name='APP_DEPLOYMENT_ENV';value='recovery-test'});resources=@{requests=@{cpu='100m';memory='128Mi'};limits=@{cpu='1';memory='512Mi'}};ports=@(@{containerPort=5000});readinessProbe=@{httpGet=@{path='/readyz';port=5000};timeoutSeconds=3;periodSeconds=3};volumeMounts=@(@{name='jwt';mountPath='/run/secrets/jwt';readOnly=$true})});volumes=@(@{name='jwt';secret=@{secretName='jwt-signing-key'}})}
    } | ConvertTo-Json -Depth 20
    Apply-Document $api
    Invoke-LabKubectl -n $namespace wait --for=condition=Ready pod/recovery-api --timeout=150s | Out-Host
    $apiPod=(Invoke-LabKubectl -n $namespace get pod recovery-api -o json) -join "`n" | ConvertFrom-Json
    Assert-Check ($apiPod.status.containerStatuses[0].imageID -eq $manifest.apiImageID) 'recovery API runs the original source image'
    $options=@{FilePath=(Get-LabTool kubectl);ArgumentList="--kubeconfig `"$script:LabConfig`" --context kind-$script:LabCluster -n $namespace port-forward pod/recovery-api 15000:5000 --address 127.0.0.1";PassThru=$true;RedirectStandardOutput=(Join-Path $root '.local/recovery-forward.out.txt');RedirectStandardError=(Join-Path $root '.local/recovery-forward.err.txt')}
    if($IsWindows){$options.WindowStyle='Hidden'}
    $forward=Start-Process @options
    Start-Sleep 2
    if($forward.HasExited){throw 'Recovery port forward exited; check local port 15000'}
    $release=Invoke-RestMethod http://localhost:15000/release -TimeoutSec 10
    Assert-Check ($release.environment -eq 'recovery-test') 'isolated restored API is reachable'
    $restoredBooking=Invoke-RestMethod "http://localhost:15000/api/appointments/$($booking.id)" -Headers $guest -TimeoutSec 10
    foreach($field in 'id','customerId','masseurId','massageTypeId','startTime','endTime','status') { Assert-Check ($restoredBooking.$field -eq $booking.$field) "restored booking field retained: $field" }
    $timer.Stop()
    $restoreSeconds=[math]::Round($timer.Elapsed.TotalSeconds,2)
    Assert-Check ($restoreSeconds -le 300) 'isolated recovery meets the 5 minute lab target'
    $sourceBooking=Invoke-RestMethod "http://localhost:18080/api/appointments/$($booking.id)" -Headers $guest -TimeoutSec 10
    Assert-Check ($sourceBooking.id -eq $booking.id) 'source booking is still available'
    $null=Wait-GitOpsApplication massage-staging
    $null=Wait-GitOpsApplication massage-production-like
    $proof=@{testedUtc=[datetime]::UtcNow.ToString('o');passed=$true;archiveSha256=$manifest.archiveSha256;checkpointUtc=$manifest.checkpointUtc;sourceClaimUID=$manifest.sourceClaimUID;recoveryClaimUID=$recovery.claimUID;recoveryVolume=$recovery.volume;writerPauseSeconds=$manifest.writerPauseSeconds;isolatedRestoreAndApiSeconds=$restoreSeconds;corruptedArchiveRejected=$rejected;collections=$recovery.collections;booking=$booking.id;restoredApiEnvironment=$release.environment;sourceRetained=$true;comparisonTiming='all collections compared before API startup; existing demo seed updates timestamps on startup'}
}
finally {
    if($forward -and !$forward.HasExited){$forward | Stop-Process}
    if($recovery){Remove-RecoveryNamespace $recovery.namespace $recovery.ownerId}
}
$proof.temporaryRecoveryNamespaceRemoved=$true
$proof | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $folder 'backup-restore.json')
$manifest | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $folder 'backup-manifest-summary.json')
Write-Output "PASS isolated backup/restore and real API booking check in $restoreSeconds seconds; source preserved and temporary namespace removed"
