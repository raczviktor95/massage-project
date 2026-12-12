param(
    [Parameter(Mandatory)][string]$StagingManifest,
    [Parameter(Mandatory)][string]$ProductionManifest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/GitOps.ps1')
Assert-LabOwner
$gitStatus = & git -C $root --git-dir=.git --work-tree=. status --porcelain -- deploy/chart
if ($LASTEXITCODE -or $gitStatus) { throw 'Commit and push chart changes before GitOps bootstrap; Argo CD reads GitHub, not working files.' }
# Bootstrap images and secrets; Argo CD does not own signing keys or pull images.
foreach ($environment in 'staging','production-like') {
    $manifest = if ($environment -eq 'staging') { $StagingManifest } else { $ProductionManifest }
    $release = Get-Content $manifest -Raw | ConvertFrom-Json
    $values = Get-Content (Join-Path $root "deploy/chart/values-$environment.yaml") -Raw
    if ($values -notmatch "(?m)^imageVersion:\s*$([regex]::Escape($release.version))\s*$") { throw "Values and approved manifest differ: $environment" }
    & (Join-Path $PSScriptRoot 'Prepare-Environment.ps1') -Environment $environment -ReleaseManifest $manifest
}
$lock = Get-Content (Join-Path $root 'deploy/gitops/install-lock.json') -Raw | ConvertFrom-Json
$vendor = Join-Path $root ".local/argocd-$($lock.version)-core.yaml"
if (!(Test-Path $vendor)) { Invoke-WebRequest $lock.url -OutFile $vendor }
if ((Get-FileHash $vendor -Algorithm SHA256).Hash.ToLowerInvariant() -ne $lock.sha256) { throw 'Argo CD manifest checksum mismatch' }
$ns = Invoke-LabKubectl get namespace argocd --ignore-not-found -o name
if (!$ns) { Invoke-LabKubectl create namespace argocd }
Invoke-LabKubectl -n argocd apply --server-side -f $vendor
Invoke-LabKubectl wait --for=condition=Established --timeout=90s crd/applications.argoproj.io crd/appprojects.argoproj.io
# Poll more often in this local teaching lab. No UI, external endpoint or admin login.
$config = '{"data":{"timeout.reconciliation":"30s","timeout.reconciliation.jitter":"5s"}}'
Invoke-LabKubectl -n argocd patch configmap argocd-cm --type merge -p $config
Invoke-LabKubectl -n argocd rollout status deployment/argocd-repo-server --timeout=5m
Invoke-LabKubectl -n argocd rollout status statefulset/argocd-application-controller --timeout=5m
Invoke-LabKubectl apply -f (Join-Path $root 'deploy/gitops/applications.yaml')
foreach ($name in 'massage-staging','massage-production-like') {
    Refresh-GitOpsApplication $name
    $app = Wait-GitOpsApplication $name
    Write-Output "PASS $name Synced Healthy at $($app.status.sync.revision)"
}
