param(
    [Parameter(Mandatory)][ValidateSet('staging','production-like')][string]$Environment,
    [Parameter(Mandatory)][string]$ReleaseManifest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/LabTools.ps1')
Assert-LabOwner
$gitops = Invoke-LabKubectl get namespace argocd --ignore-not-found -o name
if ($gitops) {
    $application = Invoke-LabKubectl -n argocd get application "massage-$Environment" --ignore-not-found -o name
    if ($application) { throw 'This environment is managed by Argo CD. Change Git values instead of using Helm upgrade.' }
}
& (Join-Path $PSScriptRoot 'Prepare-Environment.ps1') -Environment $Environment -ReleaseManifest $ReleaseManifest
Invoke-LabHelm lint (Join-Path $root 'deploy/chart') -f (Join-Path $root "deploy/chart/values-$Environment.yaml")
Invoke-LabHelm upgrade --install massage (Join-Path $root 'deploy/chart') -n $Environment -f (Join-Path $root "deploy/chart/values-$Environment.yaml") --set-string "imageVersion=$($release.version)" --server-side=false --wait --timeout 5m
Invoke-LabKubectl -n $Environment get 'pods,pvc,service'
