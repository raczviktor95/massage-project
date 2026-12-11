param(
    [Parameter(Mandatory)][ValidateSet('staging','production-like')][string]$Environment,
    [Parameter(Mandatory)][string]$ReleaseManifest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/LabTools.ps1')
Assert-LabOwner
$release = Get-Content $ReleaseManifest -Raw | ConvertFrom-Json
if (!$release.approved -or $release.version -notmatch '^[a-zA-Z0-9][a-zA-Z0-9_.-]{0,80}$') { throw 'Approved release manifest required' }
foreach ($service in 'backend','frontend','database') {
    $expected = $release.components.$service
    $identity = (& docker image inspect $expected.tag --format '{{.Id}}').Trim()
    if ($LASTEXITCODE -or $identity -ne $expected.id -or !$expected.securityGatePassed) { throw "Local image differs from approved $service image" }
    if ($expected.tag -ne "massage-${service}:$($release.version)") { throw 'Unexpected release image tag' }
    & (Get-LabTool kind) load docker-image $expected.tag --name $script:LabCluster
    if ($LASTEXITCODE) { throw 'Cannot load local image' }
}
& (Join-Path $root 'scripts/Initialize-LocalSecrets.ps1') -Directory (Join-Path $root ".secrets/$Environment")
$ns = Invoke-LabKubectl get namespace $Environment --ignore-not-found -o name
if (!$ns) { Invoke-LabKubectl create namespace $Environment }
$secret = Invoke-LabKubectl -n $Environment create secret generic jwt-signing-key --from-file="key=$root/.secrets/$Environment/jwt-signing-key" --dry-run=client -o yaml
$secret | & (Get-LabTool kubectl) --kubeconfig $script:LabConfig --context "kind-$script:LabCluster" -n $Environment apply -f -
if ($LASTEXITCODE) { throw 'Secret provisioning failed' }
Invoke-LabHelm lint (Join-Path $root 'deploy/chart') -f (Join-Path $root "deploy/chart/values-$Environment.yaml")
Invoke-LabHelm upgrade --install massage (Join-Path $root 'deploy/chart') -n $Environment -f (Join-Path $root "deploy/chart/values-$Environment.yaml") --set-string "imageVersion=$($release.version)" --server-side=false --wait --timeout 5m
Invoke-LabKubectl -n $Environment get 'pods,pvc,service'
