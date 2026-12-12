param([Parameter(Mandatory)][string]$BackupDirectory)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/Backup.ps1')
Assert-LabOwner
$manifest = Read-VerifiedBackup $BackupDirectory
$id = [guid]::NewGuid().ToString('N').Substring(0,12)
$namespace = "recovery-$id"
$existing = Invoke-LabKubectl get namespace $namespace --ignore-not-found -o name
if ($existing) { throw 'Recovery namespace already exists' }
Invoke-LabKubectl create namespace $namespace | Out-Host
Invoke-LabKubectl label namespace $namespace "massage-project/recovery=$id" | Out-Host
$success = $false
try {
$resources = @(
    @{apiVersion='v1';kind='PersistentVolumeClaim';metadata=@{name='recovery-data';namespace=$namespace};spec=@{accessModes=@('ReadWriteOnce');resources=@{requests=@{storage='2Gi'}}}},
    @{apiVersion='v1';kind='Service';metadata=@{name='database';namespace=$namespace};spec=@{selector=@{app='database'};ports=@(@{port=27017;targetPort=27017})}}
)
foreach ($resource in $resources) {
    $resource | ConvertTo-Json -Depth 10 | & (Get-LabTool kubectl) --kubeconfig $script:LabConfig --context "kind-$script:LabCluster" apply -f - | Out-Host
    if ($LASTEXITCODE) { throw 'Recovery storage or service apply failed' }
}
$pod = @{
    apiVersion='v1';kind='Pod';metadata=@{name='database';namespace=$namespace;labels=@{app='database'}}
    spec=@{restartPolicy='Never';automountServiceAccountToken=$false;securityContext=@{runAsUser=999;runAsNonRoot=$true;fsGroup=999};containers=@(@{name='database';image=$manifest.databaseImage;imagePullPolicy='Never';command=@('mongod','--bind_ip_all','--wiredTigerCacheSizeGB','0.25');securityContext=@{allowPrivilegeEscalation=$false;capabilities=@{drop=@('ALL')}};resources=@{requests=@{cpu='100m';memory='256Mi'};limits=@{cpu='1';memory='768Mi'}};ports=@(@{containerPort=27017});readinessProbe=@{exec=@{command=@('mongosh','--quiet','--eval','quit(db.adminCommand({ping:1}).ok === 1 ? 0 : 1)')};periodSeconds=3;timeoutSeconds=4};volumeMounts=@(@{name='data';mountPath='/data/db'})});volumes=@(@{name='data';persistentVolumeClaim=@{claimName='recovery-data'}})}
} | ConvertTo-Json -Depth 15
$pod | & (Get-LabTool kubectl) --kubeconfig $script:LabConfig --context "kind-$script:LabCluster" apply -f - | Out-Host
if ($LASTEXITCODE) { throw "Recovery pod failed; inspect namespace $namespace" }
Invoke-LabKubectl -n $namespace wait --for=condition=Ready pod/database --timeout=120s | Out-Host
$databasePod = (Invoke-LabKubectl -n $namespace get pod database -o json) -join "`n" | ConvertFrom-Json
if ($databasePod.status.containerStatuses[0].imageID -ne $manifest.databaseImageID) { throw 'Recovery database image differs from source image' }
$before = @(Get-DatabaseSnapshot $namespace database)
if ($before.Count) { throw 'Restore target database is not empty' }
$archive = [IO.Path]::GetFullPath((Join-Path $BackupDirectory 'database.archive.gz'))
$relative = [IO.Path]::GetRelativePath($root,$archive).Replace('\','/')
Push-Location $root
try { Invoke-LabKubectl cp -c database $relative "${namespace}/database:/tmp/database.archive.gz" | Out-Host }
finally { Pop-Location }
Invoke-LabKubectl -n $namespace exec database -c database '--' mongorestore --archive=/tmp/database.archive.gz --gzip --nsInclude=massage_project.* --stopOnError | Out-Host
$restored = @(Get-DatabaseSnapshot $namespace database)
Assert-DatabaseSnapshot @($manifest.collections) $restored
Write-Host 'PASS all collection document counts, BSON hashes, index definitions and collection options match the backup.'
$claim = (Invoke-LabKubectl -n $namespace get pvc recovery-data -o json) -join "`n" | ConvertFrom-Json
if ($claim.metadata.uid -eq $manifest.sourceClaimUID) { throw 'Recovery must use a different persistent volume claim' }
$success = $true
[pscustomobject]@{namespace=$namespace;ownerId=$id;collections=$restored;claimUID=$claim.metadata.uid;volume=$claim.spec.volumeName;archiveSha256=$manifest.archiveSha256;verified=$true}

} finally { if (!$success) { Remove-RecoveryNamespace $namespace $id } }
