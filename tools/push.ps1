# 把本目录推到你的 GitHub 仓库，然后触发 Actions 编译。
#
#   .\push.ps1 -Remote https://github.com/<你的用户名>/AutoRetainer-zh.git
#
# 推完打开仓库的 Actions 页面，手动 Run workflow，产物在 Artifacts 里。

param(
    [Parameter(Mandatory = $true)]
    [string]$Remote
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    if (-not (Test-Path ".git")) { throw "这里不是 git 仓库：$root" }

    $existing = git remote get-url origin 2>$null
    if ($LASTEXITCODE -eq 0 -and $existing) {
        Write-Host "origin 已存在（$existing），改为 $Remote"
        git remote set-url origin $Remote
    }
    else {
        git remote add origin $Remote
    }

    git branch -M main
    Write-Host "推送中（会弹窗要求登录 GitHub）..." -ForegroundColor Cyan
    git push -u origin main
    if ($LASTEXITCODE -ne 0) { throw "推送失败（检查仓库地址/权限/网络）" }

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
