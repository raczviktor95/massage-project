$script:LabRoot = Split-Path $PSScriptRoot
$script:LabConfig = Join-Path $script:LabRoot '.local/kubeconfig'
$script:LabCluster = 'massage-devops'
function Get-LabTool([string]$Name) {
    $suffix = if ($IsWindows) { '.exe' } else { '' }
    $file = if ($Name -eq 'kubectl') { "kubectl-v1.34.11$suffix" } else { "$Name$suffix" }
    Join-Path $script:LabRoot ".local/tools/$file"
}
function Get-VerifiedDownload($Url, $ChecksumUrl, $Target) {
    $checksumFile = "$Target.sha256"
    if (!(Test-Path $checksumFile)) { Invoke-WebRequest $ChecksumUrl -OutFile $checksumFile }
    $expected = ((Get-Content $checksumFile -Raw).Trim() -split '\s+')[0].ToLowerInvariant()
    if ($expected -notmatch '^[a-f0-9]{64}$') { throw 'Invalid vendor checksum' }
    if (!(Test-Path $Target)) { Invoke-WebRequest $Url -OutFile $Target }
    if ((Get-FileHash $Target -Algorithm SHA256).Hash.ToLowerInvariant() -ne $expected) { throw "Checksum mismatch: $Target" }
}
function Initialize-LabTools {
    $folder = Join-Path $script:LabRoot '.local/tools'
    [IO.Directory]::CreateDirectory($folder) | Out-Null
    $platform = if ($IsWindows) { 'windows' } else { 'linux' }
    $suffix = if ($IsWindows) { '.exe' } else { '' }
    $kindUrl = "https://github.com/kubernetes-sigs/kind/releases/download/v0.33.0/kind-$platform-amd64"
    Get-VerifiedDownload $kindUrl "$kindUrl.sha256sum" (Get-LabTool kind)
    $kubeUrl = "https://dl.k8s.io/release/v1.34.11/bin/$platform/amd64/kubectl$suffix"
    Get-VerifiedDownload $kubeUrl "$kubeUrl.sha256" (Get-LabTool kubectl)
    $archive = if ($IsWindows) { 'zip' } else { 'tar.gz' }
    $helmUrl = "https://get.helm.sh/helm-v4.3.0-$platform-amd64.$archive"
    $helmArchive = Join-Path $folder "helm.$archive"
    Get-VerifiedDownload $helmUrl "$helmUrl.sha256sum" $helmArchive
    if (!(Test-Path (Get-LabTool helm))) {
        if ($IsWindows) { Expand-Archive $helmArchive -DestinationPath $folder -Force }
        else { & tar -xzf $helmArchive -C $folder; if ($LASTEXITCODE) { throw 'Helm extraction failed' } }
        Copy-Item (Join-Path $folder "$platform-amd64/helm$suffix") (Get-LabTool helm)
    }
    if (!$IsWindows) { & chmod +x (Get-LabTool kind) (Get-LabTool kubectl) (Get-LabTool helm) }
}
function Assert-LabOwner {
    $ownerPath = Join-Path $script:LabRoot '.local/cluster.json'
    if (!(Test-Path $ownerPath)) { throw 'Run scripts/Initialize-Kubernetes.ps1 first' }
    $owner = Get-Content $ownerPath -Raw | ConvertFrom-Json
    $daemon = (& docker info --format '{{.ID}}').Trim()
    $node = (& docker inspect "$script:LabCluster-control-plane" --format '{{.Id}}').Trim()
    if ($LASTEXITCODE -or $owner.root -ne $script:LabRoot -or $owner.daemon -ne $daemon -or $owner.cluster -ne $script:LabCluster -or $owner.nodeId -ne $node) {
        throw 'Lab ownership mismatch'
    }
}
function Invoke-LabKubectl {
    & (Get-LabTool kubectl) --kubeconfig $script:LabConfig --context "kind-$script:LabCluster" @args
    if ($LASTEXITCODE) { throw "kubectl command failed (exit $LASTEXITCODE)" }
}
function Invoke-LabHelm {
    & (Get-LabTool helm) --kubeconfig $script:LabConfig --kube-context "kind-$script:LabCluster" @args
    if ($LASTEXITCODE) { throw "Helm failed: $args" }
}
