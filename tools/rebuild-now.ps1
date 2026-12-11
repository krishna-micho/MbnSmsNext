# rebuild-now.ps1 — 删库之后，把干净历史与全部发行版一次性推回 GitHub
# 前提：本地 MbnSmsNext 仓库历史已清洗（无截图、无号码），remote origin 已失效
param(
    [string]$Owner = "krishna-micho",
    [string]$Repo = "MbnSmsNext",
    [string]$Description = "Windows 10/11 短信收发工具（原生 WPF；WinRT/MBM 双通道、11 种界面语言、历史短信 PDU 导入、托盘常驻）"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Definition)
Set-Location $root
$git = Join-Path $root "tools\git\cmd\git.exe"
$gh = Join-Path $root "tools\gh\bin\gh.exe"
$env:PATH = (Join-Path $root "tools\git\cmd") + ";" + $env:PATH
$slug = "$Owner/$Repo"

Write-Host "0/5 隐私闸门 ..." -ForegroundColor Cyan
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "tools\check-no-pii.ps1")
if ($LASTEXITCODE -ne 0) { throw "隐私闸门未通过，终止重建" }

Write-Host "1/5 确认历史干净 ..." -ForegroundColor Cyan
$imgs = & $git rev-list --objects --all | Select-String -Pattern '\.(png|jpg|jpeg|gif|bmp|webp)$'
if ($imgs) { throw "历史中仍有图片对象，终止重建" }
$pii = & $git log --all -S "REAL_MSISDN_MARKER" --oneline
if ($pii) { throw "历史文本中仍有真实号码，终止重建" }

Write-Host "2/5 创建仓库 ..." -ForegroundColor Cyan
& $gh repo create $slug --public --description $Description 2>&1 | Write-Host

Write-Host "3/5 推送 main 与标签 ..." -ForegroundColor Cyan
$tok = (& $gh auth token).Trim()
$url = "https://x-access-token:$tok@github.com/$slug.git"
& $git remote remove origin 2>$null
& $git remote add origin $url
& $git push -u origin main
& $git push --tags origin

Write-Host "4/5 重建发行版 ..." -ForegroundColor Cyan
$tags = @("v2.0.6", "v2.0.7", "v2.0.8", "v2.0.9", "v2.0.10", "v2.1.0")
foreach ($t in $tags) {
    $notes = Join-Path $root "tools\release-notes\$t.md"
    $dir = Join-Path $root "tools\release-assets\$t"
    $title = ((Get-Content $notes -Encoding UTF8)[0]).TrimStart('#').Trim()
    & $gh release create $t --verify-tag --title $title --notes-file $notes --repo $slug | Write-Host
    Get-ChildItem $dir -File | ForEach-Object {
        & $gh release upload $t $_.FullName --clobber --repo $slug | Write-Host
    }
}

Write-Host "5/5 复核 ..." -ForegroundColor Cyan
$tree = (& $gh api "repos/$slug/git/trees/main?recursive=1") -join "`n" | ConvertFrom-Json
$types = $tree.tree | Where-Object { $_.path -match '\.(png|jpg|jpeg|gif|bmp|webp)$' }
Write-Host ("  仓库图片数: " + @($types).Count)
foreach ($t in $tags) {
    $rel = (& $gh api "repos/$slug/releases/tags/$t") -join "`n" | ConvertFrom-Json
    Write-Host ("  {0}: assets={1}" -f $t, $rel.assets.Count)
}
Write-Host ("完成: https://github.com/" + $slug) -ForegroundColor Green
