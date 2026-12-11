$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/LabTools.ps1')
Initialize-LabTools
$clusters = & (Get-LabTool kind) get clusters
if ($LASTEXITCODE) { throw 'Cannot list local clusters' }
if ($clusters -contains $script:LabCluster) { Assert-LabOwner }
else {
    $daemon = (& docker info --format '{{.ID}}').Trim()
    if ($LASTEXITCODE) { throw 'Docker is unavailable' }
    & (Get-LabTool kind) create cluster --config (Join-Path $root 'deploy/kind.yaml') --image kindest/node:v1.34.11@sha256:44e222ee2132dab25ff87301682f89eb82c7880ea3a1bf543bfe9708fd08d67d --kubeconfig $script:LabConfig --wait 180s
    if ($LASTEXITCODE) { throw 'Cluster creation failed' }
    @{root=$root;daemon=$daemon;cluster=$script:LabCluster;nodeId=(& docker inspect "$script:LabCluster-control-plane" --format '{{.Id}}').Trim()} | ConvertTo-Json |
        Set-Content (Join-Path $root '.local/cluster.json') -Encoding utf8
}
Invoke-LabKubectl get nodes
