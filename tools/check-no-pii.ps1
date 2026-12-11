# check-no-pii.ps1 — 阻止把真实号码 / 短信 / 截图带进仓库
# 用法: powershell -NoProfile -File tools\check-no-pii.ps1
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Definition)
$bundled = Join-Path $root "tools\git\cmd\git.exe"
$git = if (Test-Path $bundled) { $bundled } else { "git" }
Set-Location $root

$tracked = & $git ls-files

# 1) 仓库里不允许出现任何图片：截图极易包含真实号码与短信正文
$images = $tracked | Where-Object { $_ -match '\.(png|jpg|jpeg|gif|bmp|webp|tif|tiff)$' }
if ($images) {
    Write-Host "[PII] 仓库中不允许提交图片：" -ForegroundColor Red
    $images | ForEach-Object { Write-Host ("      " + $_) }
    Write-Host "[PII] 如需界面图，请用演示模式截图并放到仓库外。" -ForegroundColor Red
    exit 1
}

# 2) 文本里不允许出现号码形态的字面量
$patterns = @(
    @{ Name = "手机号";    Regex = '(?<!\d)(?:\+?86)?1[3-9]\d{9}(?!\d)' },
    @{ Name = "IMEI";      Regex = '(?<!\d)35\d{13}(?!\d)' },
    @{ Name = "ICCID";     Regex = '(?<!\d)8986\d{15,17}(?!\d)' }
)

$allowFile = Join-Path $root "tools\pii-allowlist.txt"
$allow = @{}
if (Test-Path $allowFile) {
    Get-Content $allowFile -Encoding UTF8 | Where-Object { $_ -and $_ -notmatch '^\s*#' } | ForEach-Object { $allow[$_.Trim()] = $true }
}

$bad = 0
foreach ($f in $tracked) {
    if ($f -match '^tools/(git|gh|release-assets|repo-bundle)/') { continue }
    if ($f -match '\.(zip|exe|dll|pdb|ico|wav|pdf)$') { continue }
    $path = Join-Path $root $f
    if (-not (Test-Path $path)) { continue }
    $text = Get-Content $path -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
    if ($null -eq $text) { continue }
    foreach ($p in $patterns) {
        foreach ($m in [regex]::Matches($text, $p.Regex)) {
            if ($allow.ContainsKey($m.Value)) { continue }
            Write-Host ("[PII] {0} 命中 {1}: {2}" -f $p.Name, $f, $m.Value) -ForegroundColor Red
            $bad++
        }
    }
}

if ($bad -gt 0) {
    Write-Host ("[PII] 发现 {0} 处疑似隐私数据，提交被拒绝。" -f $bad) -ForegroundColor Red
    exit 1
}

Write-Host "[PII] 检查通过：无图片、无疑似号码。" -ForegroundColor Green
exit 0
