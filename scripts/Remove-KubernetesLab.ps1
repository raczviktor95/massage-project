param([Parameter(Mandatory)][string]$Confirm)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/LabTools.ps1')
Assert-LabOwner
if ($Confirm -ne $script:LabCluster) { throw 'Explicit cluster name confirmation required. This removes its local database volumes.' }
& (Get-LabTool kind) delete cluster --name $script:LabCluster --kubeconfig $script:LabConfig
if ($LASTEXITCODE) { throw 'Cluster deletion failed' }
Remove-Item -LiteralPath (Join-Path $root '.local/cluster.json')
Write-Output 'Owned lab cluster removed.'
