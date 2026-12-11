param(
    [string]$OutDir = "dist",
    [switch]$SkipBuild,
    [switch]$WithLang
)

# Build a release folder: runtime files only. Source, docs, winmd and build scripts are never shipped.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$exe = Join-Path $root 'build\MbnSmsNext.exe'

if (-not $SkipBuild) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'build.ps1') -Configuration Release
    if ($LASTEXITCODE -ne 0) { throw "build failed" }
}

if (-not (Test-Path $exe)) { throw "missing $exe" }

$out = Join-Path $root $OutDir
New-Item -ItemType Directory -Path $out -Force | Out-Null
# Only refresh our own outputs; keep installers produced by build-installer.ps1.
foreach ($keep in @('MbnSmsNext.exe', 'LICENSE', 'THIRD-PARTY.md', 'README.md', 'README.zh-CN.md', 'README.ru-RU.md', 'CHANGELOG.md', 'SHA256SUMS.txt')) {
    $f = Join-Path $out $keep
    if (Test-Path $f) { Remove-Item $f -Force }
}
$langDir = Join-Path $out 'Lang'
if (Test-Path $langDir) { Remove-Item $langDir -Recurse -Force }

$version = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
$name = "MbnSmsNext-" + (($version.FileVersion -split '\.')[0..2] -join '.')

Copy-Item $exe (Join-Path $out 'MbnSmsNext.exe')
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $out 'LICENSE')
Copy-Item (Join-Path $root 'THIRD-PARTY.md') (Join-Path $out 'THIRD-PARTY.md')
Copy-Item (Join-Path $root 'README.md') (Join-Path $out 'README.md')
Copy-Item (Join-Path $root 'README.zh-CN.md') (Join-Path $out 'README.zh-CN.md')
Copy-Item (Join-Path $root 'README.ru-RU.md') (Join-Path $out 'README.ru-RU.md')
Copy-Item (Join-Path $root 'CHANGELOG.md') (Join-Path $out 'CHANGELOG.md')

if ($WithLang) {
    # Optional external language packs: Lang\<code>.json next to the exe overrides built-in strings.
    $langOut = Join-Path $out 'Lang'
    New-Item -ItemType Directory -Path $langOut | Out-Null
    Get-ChildItem (Join-Path $root 'lang') -Filter *.json | ForEach-Object { Copy-Item $_.FullName $langOut }
}

# SHA256 checksums so users can verify a release that is not code-signed.
$hashFile = Join-Path $out 'SHA256SUMS.txt'
Get-ChildItem $out -Recurse -File | Where-Object { $_.Name -ne 'SHA256SUMS.txt' } |
    ForEach-Object {
        $rel = $_.FullName.Substring($out.Length + 1).Replace('\', '/')
        $h = (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower()
        $h + '  ' + $rel
    } | Set-Content -Path $hashFile -Encoding ASCII
Write-Host ("checksums: " + $hashFile)

$zip = Join-Path $root ($name + '-portable.zip')
if (Test-Path $zip) { Remove-Item $zip -Force }
# Portable zip: runtime files only - the installer is a separate release asset.
$zipItems = @()
foreach ($n in @('MbnSmsNext.exe', 'LICENSE', 'THIRD-PARTY.md', 'README.md', 'README.zh-CN.md', 'README.ru-RU.md', 'CHANGELOG.md', 'SHA256SUMS.txt')) {
    $f = Join-Path $out $n
    if (Test-Path $f) { $zipItems += $f }
}
if (Test-Path (Join-Path $out 'Lang')) { $zipItems += (Join-Path $out 'Lang') }
Compress-Archive -Path $zipItems -DestinationPath $zip
Write-Host ("OK: " + $zip)
Write-Host "files in package:"
Get-ChildItem $out -Recurse -File | ForEach-Object { "  " + $_.FullName.Substring($out.Length + 1) + "  " + $_.Length }