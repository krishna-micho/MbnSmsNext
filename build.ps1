<#
    MbnSms Next build script
    Compiles the sources with the .NET Framework 4.x C# compiler into a single,
    dependency-free executable (WPF UI is loaded from loose XAML that is embedded
    as a managed resource, so no XAML compiler / MSBuild is required).
#>
[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [switch] $Clean,
    [switch] $Run,
    [switch] $SkipIcon,
    [switch] $DebugUi
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
Set-Location $root

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) { throw 'csc.exe not found' }

$outDir = Join-Path $root 'build'
$exe = Join-Path $outDir 'MbnSmsNext.exe'
$manifest = Join-Path $root 'app.manifest'
$ico = Join-Path $root 'Resources\app.ico'

if ($Clean -and (Test-Path $outDir)) { Remove-Item $outDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Resources') | Out-Null

# ---------------------------------------------------------------- application icon
if (-not $SkipIcon -and -not (Test-Path $ico)) {
    Write-Host 'Generating application icon ...'
    $iconExe = Join-Path $outDir 'MakeIcon.exe'
    & $csc /nologo /target:exe /platform:anycpu "/out:$iconExe" /r:System.Drawing.dll (Join-Path $root 'tools\MakeIcon.cs') | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'icon generator build failed' }
    & $iconExe $ico
    if ($LASTEXITCODE -ne 0) { throw 'icon generation failed' }
}

# ---------------------------------------------------------------- compiler rsp file
function Find-Gac([string] $name) {
    $p = [System.IO.Path]::Combine($env:WINDIR, 'Microsoft.NET\assembly')
    $hit = Get-ChildItem -Path $p -Filter $name -Recurse -ErrorAction SilentlyContinue |
           Where-Object { $_.FullName -like '*v4.0*' } | Select-Object -First 1
    if (-not $hit) { throw "assembly not found: $name" }
    return $hit.FullName
}

$refs = @(
    (Find-Gac 'WindowsBase.dll'),
    (Find-Gac 'PresentationCore.dll'),
    (Find-Gac 'PresentationFramework.dll'),
    (Find-Gac 'System.Xaml.dll')
)

$resources = @(
    @{ Path = 'src\ui\Styles.xaml';   Name = 'ui/Styles.xaml' },
    @{ Path = 'src\ui\Shell.xaml';    Name = 'ui/Shell.xaml' },
    @{ Path = 'src\ui\Messages.xaml'; Name = 'ui/Messages.xaml' },
    @{ Path = 'src\ui\Contacts.xaml'; Name = 'ui/Contacts.xaml' },
    @{ Path = 'src\ui\Templates.xaml'; Name = 'ui/Templates.xaml' },
    @{ Path = 'src\ui\Device.xaml';   Name = 'ui/Device.xaml' },
    @{ Path = 'src\ui\Settings.xaml'; Name = 'ui/Settings.xaml' },
    @{ Path = 'lang\zh-CN.json'; Name = 'lang.zh-CN.json' },
    @{ Path = 'lang\en-US.json'; Name = 'lang.en-US.json' },
    @{ Path = 'lang\ru-RU.json'; Name = 'lang.ru-RU.json' },
    @{ Path = 'lang\fr-FR.json'; Name = 'lang.fr-FR.json' },
    @{ Path = 'lang\de-DE.json'; Name = 'lang.de-DE.json' },
    @{ Path = 'lang\es-ES.json'; Name = 'lang.es-ES.json' },
    @{ Path = 'lang\it-IT.json'; Name = 'lang.it-IT.json' },
    @{ Path = 'lang\ja-JP.json'; Name = 'lang.ja-JP.json' },
    @{ Path = 'lang\ko-KR.json'; Name = 'lang.ko-KR.json' },
    @{ Path = 'lang\ar-SA.json'; Name = 'lang.ar-SA.json' },
    @{ Path = 'lang\zh-TW.json'; Name = 'lang.zh-TW.json' }
)
if (Test-Path $ico) { $resources += @{ Path = 'Resources\app.ico'; Name = 'Resources/app.ico' } }

$rsp = New-Object System.Collections.Generic.List[string]
$rsp.Add('/nologo')
$rsp.Add('/target:winexe')
$rsp.Add('/platform:anycpu')
$rsp.Add('/langversion:5')
$rsp.Add('/codepage:65001')
$rsp.Add('/unsafe-')
$rsp.Add('/debug-')
if ($Configuration -eq 'Debug') { $rsp.Add('/optimize-') } else { $rsp.Add('/optimize+') }
$rsp.Add('/warn:4')
$rsp.Add('/nowarn:1591,0618')
$rsp.Add('/define:TRACE')
if ($Configuration -eq 'Release') { $rsp.Add('/define:RELEASE') }
if ($DebugUi) { $rsp.Add('/define:DEBUG') }
$rsp.Add('/out:"' + $exe + '"')
if (Test-Path $ico) { $rsp.Add('/win32icon:"' + $ico + '"') }
if (Test-Path $manifest) { $rsp.Add('/win32manifest:"' + $manifest + '"') }
$rsp.Add('/recurse:src\*.cs')
foreach ($r in $refs) { if ($r) { $rsp.Add('/r:"' + $r + '"') } }

# WinRT SMS metadata (Windows.Devices.Sms) + the facades the projections need
$facades = @(
    'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll',
    'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\netstandard\v4.0_2.0.0.0__cc7b13ffcd2ddd51\netstandard.dll',
    'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.WindowsRuntime\v4.0_4.0.0.0__b77a5c561934e089\System.Runtime.WindowsRuntime.dll',
    'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.InteropServices.WindowsRuntime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.InteropServices.WindowsRuntime.dll'
)
$winmd = Join-Path $root 'lib\winmd'
if (Test-Path $winmd) {
    $wrtOk = $true
    foreach ($f in @('Windows.WinMD','Windows.Devices.Sms.LegacySmsApiContract.winmd','Windows.Foundation.FoundationContract.winmd','Windows.Foundation.UniversalApiContract.winmd')) {
        if (-not (Test-Path (Join-Path $winmd $f))) { $wrtOk = $false }
    }
    if ($wrtOk) {
        foreach ($f in @('Windows.WinMD','Windows.Devices.Sms.LegacySmsApiContract.winmd','Windows.Foundation.FoundationContract.winmd','Windows.Foundation.UniversalApiContract.winmd')) {
            $rsp.Add('/r:"' + (Join-Path $winmd $f) + '"')
        }
        foreach ($f in $facades) { if (Test-Path $f) { $rsp.Add('/r:"' + $f + '"') } }
        $rsp.Add('/define:WINRT_SMS')
    } else {
        Write-Host 'WinRT SMS metadata missing - building without real SMS transport' -ForegroundColor Yellow
    }
}
foreach ($r in $resources) {
    if (Test-Path (Join-Path $root $r.Path)) {
        $rsp.Add('/resource:"' + (Join-Path $root $r.Path) + '",' + $r.Name)
    }
}
$rsp.Add('/r:System.dll')
$rsp.Add('/r:System.Core.dll')
$rsp.Add('/r:System.Xml.dll')
$rsp.Add('/r:System.Drawing.dll')

$rspPath = Join-Path $outDir 'build.rsp'
[System.IO.File]::WriteAllLines($rspPath, $rsp, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "Compiling $exe ..."
& $csc "@$rspPath"
$code = $LASTEXITCODE
if ($code -ne 0) {
    Write-Host "Build failed, exit code $code" -ForegroundColor Red
    exit $code
}

$size = [math]::Round((Get-Item $exe).Length / 1KB, 1)
Write-Host "OK: $exe ($size KB)" -ForegroundColor Green
if ($Run) { Start-Process -FilePath $exe | Out-Null }
exit 0
