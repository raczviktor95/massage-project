. (Join-Path $PSScriptRoot 'LabTools.ps1')
function Wait-GitOpsApplication([string]$Name, [string]$Revision = '', [int]$TimeoutSeconds = 300) {
    $deadline = [datetime]::UtcNow.AddSeconds($TimeoutSeconds)
    do {
        $app = (Invoke-LabKubectl -n argocd get application $Name -o json) -join "`n" | ConvertFrom-Json
        $revisionMatches = (!$Revision -or $app.status.sync.revision -eq $Revision) -and $app.status.sync.comparedTo.source.targetRevision -eq $app.spec.source.targetRevision
        if ($app.status.sync.status -eq 'Synced' -and $app.status.health.status -eq 'Healthy' -and $revisionMatches -and $app.status.operationState.phase -eq 'Succeeded') {
            return $app
        }
        Start-Sleep 3
    } while ([datetime]::UtcNow -lt $deadline)
    $conditions = $app.status.conditions | ForEach-Object { $_.message }
    throw "GitOps timeout: $Name sync=$($app.status.sync.status) health=$($app.status.health.status) revision=$($app.status.sync.revision) $conditions"
}
function Refresh-GitOpsApplication([string]$Name) {
    Invoke-LabKubectl -n argocd annotate application $Name argocd.argoproj.io/refresh=hard --overwrite | Out-Host
}
