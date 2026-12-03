param(
    [string]$Pfx = "",
    [string]$Password = "",
    [string]$Thumbprint = "",
    [string]$Subject = "",
    [string]$Timestamp = "http://timestamp.digicert.com",
    [string]$Path = "",
    [string]$SignToolPath = "",
    [switch]$AllowUntrusted
)

# Sign release binaries and installers (SHA256 + RFC3161 timestamp), then verify.
# Three ways to pick the certificate:
#   1) -Pfx file.pfx -Password ***            (classic .pfx)
#   2) -Thumbprint <sha1>                     (cert already in Cert:\CurrentUser\My)
#   3) -Subject "CN=..."                      (cloud signer / CSP, e.g. SimplySign)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Definition

function Find-SignTool {
    $candidates = @()
    if ($SignToolPath -ne "" -and (Test-Path $SignToolPath)) { $candidates += $SignToolPath }
    $local = Join-Path $root 'tools\signtool\signtool.exe'
    if (Test-Path $local) { $candidates += $local }
    $kits = "C:\Program Files (x86)\Windows Kits\10\bin"
    if (Test-Path $kits) {
        $candidates += Get-ChildItem $kits -Directory |
            Sort-Object Name -Descending |
            ForEach-Object { Join-Path $_.FullName 'x64\signtool.exe' } |
            Where-Object { Test-Path $_ }
    }
    $cmd = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if ($cmd) { $candidates += $cmd.Source }
    foreach ($c in $candidates) { if (Test-Path $c) { return $c } }
    return $null
}

$signTool = Find-SignTool
if (-not $signTool) {
    throw "signtool.exe not found. Put it in tools\signtool\signtool.exe or pass -SignToolPath."
}
Write-Host ("signtool: " + $signTool)

if ($Pfx -ne "" -and -not (Test-Path $Pfx)) { throw "pfx not found: $Pfx" }
if ($Pfx -eq "" -and $Thumbprint -eq "" -and $Subject -eq "") {
    throw "pick a certificate: -Pfx file.pfx -Password *** | -Thumbprint <sha1> | -Subject ""CN=..."""
}

$targets = @()
if ($Path -ne "") {
    $targets += (Resolve-Path $Path).Path
} else {
    foreach ($p in @('build\MbnSmsNext.exe', 'dist\MbnSmsNext.exe')) {
        $full = Join-Path $root $p
        if (Test-Path $full) { $targets += $full }
    }
    $dist = Join-Path $root 'dist'
    if (Test-Path $dist) {
        $targets += (Get-ChildItem $dist -Filter '*Setup.exe' -File | ForEach-Object { $_.FullName })
    }
}
if ($targets.Count -eq 0) { throw "nothing to sign (run pack.ps1 first)" }

foreach ($file in $targets) {
    Write-Host ("signing: " + $file)
    $args = @('sign', '/fd', 'SHA256', '/td', 'SHA256', '/tr', $Timestamp, '/d', 'MbnSms Next')
    if ($Pfx -ne "") { $args += @('/f', $Pfx, '/p', $Password) }
    elseif ($Thumbprint -ne "") { $args += @('/sha1', $Thumbprint) }
    else { $args += @('/n', $Subject) }
    $args += $file
    & $signTool @args
    if ($LASTEXITCODE -ne 0) { throw ("sign failed: " + $file) }
    & $signTool verify /pa /v $file | Out-Null
    if ($LASTEXITCODE -ne 0) {
        if ($AllowUntrusted) { Write-Warning "  verify failed (expected for self-signed test certs)" }
        else { throw ("verify failed: " + $file) }
    } else { Write-Host "  verified" }
}
Write-Host "OK: signature applied and verified"