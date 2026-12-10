param(
    [switch]$SkipPack,
    [switch]$Sign,
    [string]$Arch = "both",
    [string]$Pfx = "",
    [string]$Password = "",
    [string]$Thumbprint = "",
    [string]$Subject = ""
)

# Build the installer(s): optional pack.ps1 -> ISCC (x64 and/or x86) -> optional signing.
# The program itself is AnyCPU, so both installers ship the same exe; they differ only in the
# architecture check and in where files land (Program Files vs Program Files (x86)).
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

switch ($Arch.ToLower()) {
    'x64'  { $targets = @('x64') }
    'x86'  { $targets = @('x86') }
    'both' { $targets = @('x64', 'x86') }
    default { throw "-Arch must be x64, x86 or both (got '$Arch')" }
}

if (-not $SkipPack) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'pack.ps1') -WithLang
    if ($LASTEXITCODE -ne 0) { throw "pack failed" }
}

$iscc = Find-ISCC
if (-not $iscc) { throw "ISCC.exe not found. Install Inno Setup 6 or drop it into tools\InnoSetup." }
Write-Host ("iscc: " + $iscc)

$script = Join-Path $root 'installer\MbnSmsNext.iss'
$produced = @()
foreach ($t in $targets) {
    Write-Host ("--- compiling " + $t + " installer ---")
    & $iscc "/DARCH=$t" $script
    if ($LASTEXITCODE -ne 0) { throw ("installer compile failed (" + $t + ")") }
    $suffix = if ($t -eq 'x86') { '-x86-Setup.exe' } else { '-Setup.exe' }
    $hit = Get-ChildItem (Join-Path $root 'dist') -Filter ('*' + $suffix) |
           Where-Object { $_.Name -notlike '*-x86-Setup.exe' -or $suffix -eq '-x86-Setup.exe' } |
           Sort-Object LastWriteTime | Select-Object -Last 1
    if ($hit) {
        $produced += $hit
        Write-Host ("OK: " + $hit.FullName + "  " + $hit.Length + " bytes")
    }
}

if ($produced.Count -eq 0) { throw "no Setup.exe produced" }

if ($Sign) {
    $signArgs = @{ }
    if ($Pfx -ne "") { $signArgs['Pfx'] = $Pfx; $signArgs['Password'] = $Password }
    elseif ($Thumbprint -ne "") { $signArgs['Thumbprint'] = $Thumbprint }
    elseif ($Subject -ne "") { $signArgs['Subject'] = $Subject }
    else { throw "-Sign requires -Pfx/-Password, -Thumbprint or -Subject" }
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'sign.ps1') @signArgs
}
