param([string]$Directory = (Join-Path (Split-Path $PSScriptRoot) '.secrets'))
$ErrorActionPreference = 'Stop'
[IO.Directory]::CreateDirectory($Directory) | Out-Null
$path = Join-Path $Directory 'jwt-signing-key'
if (!(Test-Path -LiteralPath $path)) {
    $bytes = [Security.Cryptography.RandomNumberGenerator]::GetBytes(48)
    [IO.File]::WriteAllText($path, [Convert]::ToBase64String($bytes))
    if (!$IsWindows) {
        & chmod 700 $Directory
        if ($LASTEXITCODE) { throw 'Cannot restrict secret directory permissions' }
        & chmod 644 $path
        if ($LASTEXITCODE) { throw 'Cannot restrict signing key permissions' }
    }
}
Write-Output 'Local signing key is ready.'
