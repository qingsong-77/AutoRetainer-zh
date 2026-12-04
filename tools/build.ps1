# 在 Windows 本机编译 AutoRetainer 汉化版。
#
#   .\build.ps1                      # 用默认目录 ..\AR-build
#   .\build.ps1 -Repo D:\AR-build    # 指定工作目录
#   .\build.ps1 -SkipClone           # 已有源码，只覆盖 + 编译
#   .\build.ps1 -DalamudPath "C:\...\addon\Hooks\dev"   # 手动指定 Dalamud 开发库目录
#
# 前置条件（缺一个就会给出对应提示，不会静默失败）：
#   1) .NET SDK 10.x          —— 只有 runtime 不够，必须有 SDK
#   2) Dalamud 开发库         —— 默认 %APPDATA%\XIVLauncher\addon\Hooks\dev\Dalamud.dll
#                                卫月等叉子可能放在别处，用 -DalamudPath 指定
#   3) 网络                   —— git clone 子模块 + NuGet restore

param(
    [string]$Repo = (Join-Path (Split-Path $PSScriptRoot -Parent) "..\AR-build"),
    [string]$DalamudPath = (Join-Path $env:APPDATA "XIVLauncher\addon\Hooks\dev"),
    [switch]$SkipClone,
    [switch]$SkipBuild
)

# 不用 ErrorActionPreference=Stop：PowerShell 5.1 会把原生命令写到 stderr 的普通提示
# （git 进度条、dotnet restore 日志）当成终止性错误。统一改用 $LASTEXITCODE 判定。
$zh = Split-Path $PSScriptRoot -Parent
$patched = Join-Path $zh "patched"
$dev = $DalamudPath

function Fail($msg, $hint) {
    Write-Host ""
    Write-Host "✗ $msg" -ForegroundColor Red
    if ($hint) { Write-Host "  → $hint" -ForegroundColor Yellow }
    exit 1
}

# ---------- 1. 检查 .NET SDK ----------
Write-Host "[1/5] 检查 .NET SDK ..." -ForegroundColor Cyan
$sdks = & dotnet --list-sdks 2>$null
if (-not $sdks) {
    $runtimes = & dotnet --list-runtimes 2>$null | Select-String "Microsoft.NETCore.App"
    Fail "没有安装 .NET SDK（只有 runtime：$($runtimes -join '; ')）" `
         "装一个 .NET 10 SDK：winget install Microsoft.DotNet.SDK.10   （或 https://dot.net/download）"
}
$major = ($sdks | ForEach-Object { ($_ -split ' ')[0].Split('.')[0] } | Sort-Object -Descending | Select-Object -First 1)
Write-Host "      SDK: $($sdks -join ' / ')"
if ([int]$major -lt 10) {
    Fail "SDK 主版本是 $major，本项目 TargetFramework 是 net10.0-windows7.0" "winget install Microsoft.DotNet.SDK.10"
}

# ---------- 2. 检查 Dalamud 开发库 ----------
Write-Host "[2/5] 检查 Dalamud 开发库 ..." -ForegroundColor Cyan
if (-not (Test-Path (Join-Path $dev "Dalamud.dll"))) {
    Write-Host ""
    Write-Host "✗ 找不到 $dev\Dalamud.dll" -ForegroundColor Red
    Write-Host "  → 装 XIVLauncher（https://goatcorp.github.io/）并启用 Dalamud，或手动下载开发库：" -ForegroundColor Yellow
    Write-Host "     Invoke-WebRequest https://goatcorp.github.io/dalamud-distrib/latest.zip -OutFile dl.zip" -ForegroundColor Yellow
    Write-Host "     Expand-Archive dl.zip `"$dev`"" -ForegroundColor Yellow
    exit 1
}
Write-Host "      OK: $dev"

# ---------- 3. 准备源码 ----------
Write-Host "[3/5] 准备上游源码 ..." -ForegroundColor Cyan
if (-not (Test-Path $Repo)) {
    if ($SkipClone) { Fail "目录不存在：$Repo" "去掉 -SkipClone 让它自动 clone" }
    & git clone --recursive https://github.com/PunishXIV/AutoRetainer.git $Repo 2>&1 | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) { Fail "git clone 失败" "检查网络 / 代理，或先手动 clone 到 $Repo 再加 -SkipClone" }
}
Push-Location $Repo
& git submodule update --init --recursive 2>&1 | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) { Fail "子模块拉取失败" "git submodule update --init --recursive 需要能访问 github.com" }
Pop-Location
Write-Host "      OK: $Repo"

# ---------- 4. 覆盖汉化文件 ----------
Write-Host "[4/5] 覆盖汉化文件 ..." -ForegroundColor Cyan
if (-not (Test-Path $patched)) { Fail "找不到 patched/，先运行 python tools\loc.py apply" }
$n = 0
Get-ChildItem -Recurse -File $patched | ForEach-Object {
    $rel = $_.FullName.Substring($patched.Length).TrimStart('\')
    $dst = Join-Path $Repo $rel
    New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
    Copy-Item -Force $_.FullName $dst
    $n++
}
Write-Host "      已覆盖 $n 个文件"

if ($SkipBuild) { Write-Host "(-SkipBuild) 结束"; exit 0 }

# ---------- 5. 编译 ----------
Write-Host "[5/5] 编译 ..." -ForegroundColor Cyan
$proj = Join-Path $Repo "AutoRetainer\AutoRetainer.csproj"
$lib = $dev.TrimEnd('\', '/') + '/'
Write-Host "      使用开发库: $lib"
& dotnet build $proj -c Release -p:DalamudLibPath="$lib" 2>&1 | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) {
    Fail "编译失败（报错见上）" "把上面的 error 行贴出来，按国服 API 差异修"
}
Write-Host ""
Write-Host "✓ 编译成功" -ForegroundColor Green
Get-ChildItem (Join-Path $Repo "AutoRetainer\bin\Release") -Filter "AutoRetainer.*" |
    Select-Object Name, Length | Format-Table -AutoSize
Write-Host "把 bin\Release 下的 AutoRetainer.dll + AutoRetainer.json（+ 依赖 dll）装进 Dalamud 插件目录即可。"
