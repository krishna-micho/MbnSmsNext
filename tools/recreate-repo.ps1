# recreate-repo.ps1 — 在删库后把干净历史与全部发行版资产推回 GitHub
# 前置：你已在网页上删除仓库（Settings → Danger Zone → Delete this repository），并让 gh 具备 create/push 权限。
param(
  [string]$Owner = "krishna-micho",
  [string]$Repo  = "MbnSmsNext",
  [string]$Description = "Windows 10/11 短信收发工具（原生 WPF，支持 MBM/WinRT 通道、多语言、历史短信导入）"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$root = Split-Path -Parent $root
Set-Location $root
$git = Join-Path $root "tools\git\cmd\git.exe"
$gh  = Join-Path $root "tools\gh\bin\gh.exe"
$env:PATH = (Join-Path $root "tools\git\cmd") + ";" + $env:PATH

Write-Host "1/4 从 bundle 还原历史 ..."
if (-not (Test-Path ".git")) {
  & $git clone (Join-Path $root "tools\repo-bundle\MbnSmsNext-clean.bundle") .
}
& $git remote remove origin 2>$null
& $git remote add origin "https://github.com/$Owner/$Repo.git"

Write-Host "2/4 创建仓库 ..."
& $gh repo create "$Owner/$Repo" --public --description $Description --confirm 2>&1 | Write-Host

Write-Host "3/4 推送 main 与标签 ..."
& $git push -u origin main
& $git push --tags origin

Write-Host "4/4 重建发行版 ..."
$tags = @("v2.0.6","v2.0.7","v2.0.8","v2.0.9","v2.0.10","v2.1.0")
foreach ($t in $tags) {
  $notes = Join-Path $root "tools\release-notes\$t.md"
  $dir   = Join-Path $root "tools\release-assets\$t"
  $title = (Get-Content $notes -Encoding UTF8 | Select-Object -First 1)
  & $gh release view $t --repo "$Owner/$Repo" 2>$null | Out-Null
  & $gh release create $t --verify-tag --title $t --notes-file $notes --repo "$Owner/$Repo" | Write-Host
  Get-ChildItem $dir -File | ForEach-Object {
    & $gh release upload $t $_.FullName --clobber --repo "$Owner/$Repo"
  }
}
Write-Host "完成：https://github.com/$Owner/$Repo"