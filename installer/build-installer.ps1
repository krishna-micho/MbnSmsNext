param(
    [switch]$SkipPack,
    [switch]$Sign,
    [string]$Pfx = "",
    [string]$Password = "",
    [string]$Thumbprint = "",
    [string]$Subject = ""
)

# Build the installer: pack.ps1 -> ISCC -> optional signing.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Definition)

function Find-ISCC {
    $local = Join-Path $root 'tools\InnoSetup\ISCC.exe'
    if (Test-Path $local) { return $local }
    foreach ($p in @("$env:ProgramFiles\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
                     "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe")) {
        if (Test-Path $p) { return $p }
    }
    $cmd = Get-Command iscc.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    return $null
}

if (-not $SkipPack) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'pack.ps1') -WithLang
    if ($LASTEXITCODE -ne 0) { throw "pack failed" }
}

$iscc = Find-ISCC
if (-not $iscc) { throw "ISCC.exe not found. Install Inno Setup 6 or drop it into tools\InnoSetup." }
Write-Host ("iscc: " + $iscc)
& $iscc (Join-Path $root 'installer\MbnSmsNext.iss')
if ($LASTEXITCODE -ne 0) { throw "installer compile failed" }

$setup = Get-ChildItem (Join-Path $root 'dist') -Filter '*Setup.exe' | Sort-Object LastWriteTime | Select-Object -Last 1
Write-Host ("OK: " + $setup.FullName + "  " + $setup.Length + " bytes")

if ($Sign) {
    $signArgs = @{ }
    if ($Pfx -ne "") { $signArgs['Pfx'] = $Pfx; $signArgs['Password'] = $Password }
    elseif ($Thumbprint -ne "") { $signArgs['Thumbprint'] = $Thumbprint }
    elseif ($Subject -ne "") { $signArgs['Subject'] = $Subject }
    else { throw "-Sign requires -Pfx/-Password, -Thumbprint or -Subject" }
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'sign.ps1') @signArgs
}