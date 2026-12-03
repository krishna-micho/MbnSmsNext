param(
    [string]$Repo = "MbnSmsNext",
    [string]$Owner = "krishna-micho",
    [switch]$Private,
    [string]$Description = "MbnSms Next - Windows 10/11 SMS toolbox (WPF + Windows.Devices.Sms), MIT licensed"
)

# 建 GitHub 仓库并把当前目录推上去。
# 本机没有系统级 git，所以不依赖 `gh repo create --source`（它要求 PATH 里有 git），
# 而是：gh 建空仓库 + 我们的便携 git 用令牌推送。
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Definition)
$gh = Join-Path $root 'tools\gh\bin\gh.exe'
$git = Join-Path $root 'tools\git\cmd\git.exe'
if (-not (Test-Path $gh)) { throw "gh.exe not found: $gh" }
if (-not (Test-Path $git)) { throw "git.exe not found: $git" }

& $gh auth status *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "not logged in. run once:"
    Write-Host ('  & "' + $gh + '" auth login --hostname github.com --git-protocol https --web')
    exit 2
}

$full = $Owner + '/' + $Repo
Push-Location $root
[Environment]::CurrentDirectory = $root
try {
    Write-Host "checking remote repository $full ..."
    & $gh repo view $full *> $null
    if ($LASTEXITCODE -eq 0) {
        Write-Host "repository already exists, skipping create."
    } else {
        $visibility = if ($Private) { '--private' } else { '--public' }
        Write-Host "creating repository $full ..."
        & $gh repo create $full $visibility --description $Description
        if ($LASTEXITCODE -ne 0) { throw "gh repo create failed" }
    }

    $url = "https://github.com/$full.git"
    & $git remote remove origin 2>$null
    & $git remote add origin $url

    $token = (& $gh auth token).Trim()
    if (-not $token) { throw "cannot read gh token" }
    Write-Host "pushing main -> $url ..."
    $authUrl = "https://x-access-token:$token@github.com/$full.git"
    & $git -c credential.helper= push $authUrl 'refs/heads/main:refs/heads/main' --force-with-lease
    if ($LASTEXITCODE -ne 0) { throw "git push failed" }

    Write-Host ""
    Write-Host "done:"
    & $gh repo view $full --json name,url,visibility,defaultBranchRef,licenseInfo,pushedAt
} finally {
    Pop-Location
}
