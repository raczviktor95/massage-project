. (Join-Path $PSScriptRoot 'GitOps.ps1')
$script:SnapshotCode = Get-Content (Join-Path $PSScriptRoot 'database-snapshot.js') -Raw
function Get-DatabaseSnapshot([string]$Namespace, [string]$Pod='database-0') {
    $json = (Invoke-LabKubectl -n $Namespace exec $Pod -c database '--' mongosh --quiet --eval $script:SnapshotCode) -join "`n"
    return @($json | ConvertFrom-Json)
}
function Assert-DatabaseSnapshot($Expected, $Actual) {
    if (@($Expected).Count -ne @($Actual).Count) { throw 'Collection count differs from backup' }
    foreach ($collection in $Expected) {
        $matches = @($Actual | Where-Object name -eq $collection.name)
        if ($matches.Count -ne 1) { throw "Collection missing after restore: $($collection.name)" }
        foreach ($field in 'documents','dataSha256','indexesSha256','optionsSha256') {
            if ($collection.$field -ne $matches[0].$field) { throw "Backup comparison failed: $($collection.name) / $field" }
        }
    }
}
function Read-VerifiedBackup([string]$Directory) {
    $path = [IO.Path]::GetFullPath($Directory)
    $manifest = Get-Content (Join-Path $path 'manifest.json') -Raw | ConvertFrom-Json
    $archive = Join-Path $path 'database.archive.gz'
    if ($manifest.format -ne 1 -or !$manifest.verified -or $manifest.database -ne 'massage_project' -or $manifest.archiveSha256 -notmatch '^[a-f0-9]{64}$') { throw 'Invalid backup manifest' }
    if ((Get-FileHash $archive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $manifest.archiveSha256) { throw 'Backup archive checksum mismatch' }
    if ($manifest.databaseImage -notmatch '^massage-database:[a-zA-Z0-9][a-zA-Z0-9_.-]{0,80}$' -or $manifest.apiImage -notmatch '^massage-backend:[a-zA-Z0-9][a-zA-Z0-9_.-]{0,80}$') { throw 'Unexpected backup image reference' }
    return $manifest
}

function Remove-RecoveryNamespace([string]$Namespace, [string]$OwnerId) {
    if ($OwnerId -notmatch '^[a-f0-9]{12}$' -or $Namespace -ne "recovery-$OwnerId") { throw 'Unexpected recovery namespace' }
    $resource = (Invoke-LabKubectl get namespace $Namespace -o json) -join "`n" | ConvertFrom-Json
    if ($resource.metadata.labels.'massage-project/recovery' -ne $OwnerId) { throw 'Recovery namespace ownership differs' }
    Invoke-LabKubectl delete namespace $Namespace --wait=true --timeout=90s | Out-Host
}
