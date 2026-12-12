param([ValidateSet('staging','production-like')][string]$Environment='staging')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/Backup.ps1')
Assert-LabOwner
$app = Wait-GitOpsApplication "massage-$Environment"
if (!$app.spec.syncPolicy.automated.enabled) { throw 'Start with healthy automated GitOps management' }
$backend = (Invoke-LabKubectl -n $Environment get deployment backend -o json) -join "`n" | ConvertFrom-Json
if ($backend.spec.replicas -ne 1) { throw 'Expected one backend writer' }
$apiPods = (Invoke-LabKubectl -n $Environment get pods -l app=backend -o json) -join "`n" | ConvertFrom-Json
$apiPod = @($apiPods.items | Where-Object { $_.status.containerStatuses[0].ready -and !$_.metadata.deletionTimestamp })[0]
if (!$apiPod) { throw 'No ready source API' }
$database = (Invoke-LabKubectl -n $Environment get pod database-0 -o json) -join "`n" | ConvertFrom-Json
$sourceClaim = (Invoke-LabKubectl -n $Environment get pvc data-database-0 -o json) -join "`n" | ConvertFrom-Json
$id = [datetime]::UtcNow.ToString('yyyyMMddHHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0,12)
$relative = ".local/backups/$id"
$folder = Join-Path $root $relative
[IO.Directory]::CreateDirectory($folder) | Out-Null
if (!$IsWindows) { & chmod 700 $folder }
$remote = "/tmp/massage-$id.archive.gz"
$paused = $false
$clock = [Diagnostics.Stopwatch]::StartNew()
try {
    $paused = $true
    Invoke-LabKubectl -n argocd patch application "massage-$Environment" --type merge -p '{"spec":{"syncPolicy":{"automated":{"enabled":false}}}}' | Out-Host
    Start-Sleep 3
    Invoke-LabKubectl -n $Environment scale deployment backend --replicas=0 | Out-Host
    Invoke-LabKubectl -n $Environment wait --for=delete pod -l app=backend --timeout=90s | Out-Host
    $snapshot = @(Get-DatabaseSnapshot $Environment)
    if (!$snapshot.Count) { throw 'Application database is empty' }
    $checkpointUtc = [datetime]::UtcNow.ToString('o')
    Invoke-LabKubectl -n $Environment exec database-0 -c database '--' mongodump --db=massage_project "--archive=$remote" --gzip | Out-Host
    $afterDump = @(Get-DatabaseSnapshot $Environment)
    Assert-DatabaseSnapshot $snapshot $afterDump
    Push-Location $root
    try { Invoke-LabKubectl cp -c database "${Environment}/database-0:$remote" "$relative/database.archive.gz" | Out-Host }
    finally { Pop-Location }
    $archiveHash = (Get-FileHash (Join-Path $folder 'database.archive.gz') -Algorithm SHA256).Hash.ToLowerInvariant()
    if (!$IsWindows) { & chmod 600 (Join-Path $folder 'database.archive.gz') }
}
finally {
    try { Invoke-LabKubectl -n $Environment exec database-0 -c database '--' rm -f -- $remote | Out-Host }
    finally {
        if ($paused) {
            Invoke-LabKubectl -n $Environment scale deployment backend --replicas=1 | Out-Host
            $policy = @{spec=@{syncPolicy=@{automated=$app.spec.syncPolicy.automated}}} | ConvertTo-Json -Compress -Depth 8
            Invoke-LabKubectl -n argocd patch application "massage-$Environment" --type merge -p $policy | Out-Host
            Refresh-GitOpsApplication "massage-$Environment"
            $null = Wait-GitOpsApplication "massage-$Environment"
        }
    }
}
$clock.Stop()
@{format=1;verified=$true;database='massage_project';sourceEnvironment=$Environment;sourceClaimUID=$sourceClaim.metadata.uid;checkpointUtc=$checkpointUtc;completedUtc=[datetime]::UtcNow.ToString('o');writerPauseSeconds=[math]::Round($clock.Elapsed.TotalSeconds,2);archiveSha256=$archiveHash;databaseImage=$database.spec.containers[0].image;databaseImageID=$database.status.containerStatuses[0].imageID;apiImage=$backend.spec.template.spec.containers[0].image;apiImageID=$apiPod.status.containerStatuses[0].imageID;collections=$snapshot} | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $folder 'manifest.json')
Write-Host "PASS verified backup saved; source GitOps and backend restored. Writer pause: $([math]::Round($clock.Elapsed.TotalSeconds,1)) seconds."
Write-Output $folder
