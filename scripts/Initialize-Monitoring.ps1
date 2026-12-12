$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/LabTools.ps1')
Assert-LabOwner
$folder = Join-Path $root 'deploy/monitoring'
$lock = Get-Content (Join-Path $folder 'images.lock.json') -Raw | ConvertFrom-Json -AsHashtable
foreach ($image in $lock.Values) { if ($image -notmatch '@sha256:[a-f0-9]{64}$') { throw 'Monitoring images must be pinned by digest' } }
$prometheus = $lock['prom/prometheus:v3.17.0']
& docker run --rm --entrypoint /bin/promtool -v "${folder}:/etc/prometheus:ro" $prometheus check config /etc/prometheus/prometheus.yml
if ($LASTEXITCODE) { throw 'Invalid monitoring configuration' }
& docker run --rm --entrypoint /bin/promtool -v "${folder}:/etc/prometheus:ro" $prometheus test rules /etc/prometheus/rules.test.yml
if ($LASTEXITCODE) { throw 'Monitoring rule fixtures failed' }
function Apply-Document($Document) {
    $Document | & (Get-LabTool kubectl) --kubeconfig $script:LabConfig --context "kind-$script:LabCluster" apply -f -
    if ($LASTEXITCODE) { throw 'Monitoring resource apply failed' }
}
$ns = Invoke-LabKubectl get namespace monitoring --ignore-not-found -o name
if (!$ns) { Invoke-LabKubectl create namespace monitoring }
Apply-Document (Invoke-LabKubectl -n monitoring create configmap prometheus-config --from-file="$folder/prometheus.yml" --from-file="$folder/rules.yml" --dry-run=client -o yaml)
Apply-Document (Invoke-LabKubectl -n monitoring create configmap blackbox-config --from-file="$folder/blackbox.yml" --dry-run=client -o yaml)
Apply-Document (Invoke-LabKubectl -n monitoring create configmap grafana-provisioning --from-file="$folder/datasources.yaml" --from-file="$folder/dashboards.yaml" --dry-run=client -o yaml)
Apply-Document (Invoke-LabKubectl -n monitoring create configmap massage-dashboard --from-file="$folder/dashboard.json" --dry-run=client -o yaml)
$secrets = Join-Path $root '.secrets/monitoring'
[IO.Directory]::CreateDirectory($secrets) | Out-Null
$passwordPath = Join-Path $secrets 'grafana-admin-password'
if (!(Test-Path $passwordPath)) { [IO.File]::WriteAllText($passwordPath, [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))) }
if (!$IsWindows) { & chmod 700 $secrets; & chmod 600 $passwordPath }
Apply-Document (Invoke-LabKubectl -n monitoring create secret generic grafana-admin --from-file="password=$passwordPath" --dry-run=client -o yaml)
$hashInput = (Get-ChildItem $folder -File | Sort-Object Name | ForEach-Object { (Get-FileHash $_.FullName -Algorithm SHA256).Hash }) -join ''
$checksum = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($hashInput))).ToLowerInvariant()
$manifest = (Get-Content (Join-Path $folder 'stack.yaml') -Raw).Replace('__CONFIG_SHA256__',$checksum).Replace('__PROMETHEUS_IMAGE__',$prometheus).Replace('__BLACKBOX_IMAGE__',$lock['prom/blackbox-exporter:v0.30.0']).Replace('__GRAFANA_IMAGE__',$lock['grafana/grafana:13.4.0'])
Apply-Document $manifest
foreach ($name in 'blackbox','prometheus','grafana') { Invoke-LabKubectl -n monitoring rollout status "deployment/$name" --timeout=5m }
Write-Output 'PASS monitoring ready. Open local access with scripts/Start-MonitoringAccess.ps1'
