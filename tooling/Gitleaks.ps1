function Initialize-Gitleaks {
    $root=Split-Path $PSScriptRoot
    $lock=Get-Content (Join-Path $PSScriptRoot 'gitleaks-lock.json') -Raw | ConvertFrom-Json
    $platform=if($IsWindows){'windows'}else{'linux'}
    $entry=$lock.$platform
    $folder=Join-Path $root '.local/tools/gitleaks'
    [IO.Directory]::CreateDirectory($folder) | Out-Null
    $archive=Join-Path $folder $(if($IsWindows){'vendor.zip'}else{'vendor.tar.gz'})
    if(!(Test-Path $archive)){Invoke-WebRequest $entry.url -OutFile $archive}
    if((Get-FileHash $archive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $entry.sha256){throw 'Gitleaks vendor checksum mismatch'}
    if($IsWindows){Expand-Archive $archive -DestinationPath $folder -Force}
    else{& tar -xzf $archive -C $folder;if($LASTEXITCODE){throw 'Gitleaks extraction failed'}}
    $executable=Join-Path $folder $(if($IsWindows){'gitleaks.exe'}else{'gitleaks'})
    if(!$IsWindows){& chmod +x $executable}
    return $executable
}
