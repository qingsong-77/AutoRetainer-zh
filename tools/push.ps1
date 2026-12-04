# 把本目录推到你的 GitHub 仓库，然后触发 Actions 编译。
#
#   .\push.ps1 -Remote https://github.com/<用户名>/AutoRetainer-zh.git
#
# 注意：本脚本刻意不用 $ErrorActionPreference='Stop'。
# PowerShell 5.1 会把原生命令写到 stderr 的普通提示（如 git 的进度条、
# "No such remote"）当成终止性错误，所以这里统一改用 $LASTEXITCODE 判定。

param(
    [Parameter(Mandatory = $true)]
    [string]$Remote
)

$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    if (-not (Test-Path ".git")) { throw "这里不是 git 仓库：$root" }

    # 用 git remote（只走 stdout）判断，而不是 git remote get-url（不存在时会走 stderr）
    $remotes = @(& git remote 2>&1 | ForEach-Object { "$_".Trim() })
    if ($remotes -contains "origin") {
        Write-Host "origin 已存在，更新为 $Remote"
        & git remote set-url origin $Remote 2>&1 | ForEach-Object { Write-Host $_ }
    }
    else {
        & git remote add origin $Remote 2>&1 | ForEach-Object { Write-Host $_ }
    }
    if ($LASTEXITCODE -ne 0) { throw "设置 origin 失败" }

    & git branch -M main 2>&1 | ForEach-Object { Write-Host $_ }

    Write-Host ""
    Write-Host "推送中（首次会弹 GitHub 登录窗口，选 'Sign in with your browser'）..." -ForegroundColor Cyan
    & git push -u origin main 2>&1 | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) {
        Write-Host ""
        Write-Host "✗ 推送失败" -ForegroundColor Red
        Write-Host "  · 若提示 rejected / non-fast-forward：说明建仓库时勾了 README，执行  git push -u origin main --force" -ForegroundColor Yellow
        Write-Host "  · 若提示 Repository not found：先确认仓库已在网页上建好，且地址里的用户名正确" -ForegroundColor Yellow
        exit 1
    }

    $slug = $Remote -replace '^https://github\.com/', '' -replace '\.git$', ''
    Write-Host ""
    Write-Host "✓ 推送完成" -ForegroundColor Green
    Write-Host "下一步：打开 https://github.com/$slug/actions"
    Write-Host "  → 左侧选 'Build AutoRetainer (zh-CN)' → 右侧 'Run workflow'"
    Write-Host "  → 跑完在该次 run 页面底部 Artifacts 下载 AutoRetainer-zhCN.zip"
}
finally {
    Pop-Location
}
