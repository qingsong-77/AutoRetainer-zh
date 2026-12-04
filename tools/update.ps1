# 上游更新后重新抓取 + 重放汉化。
#
#   .\update.ps1                       # 默认把上游放到 ..\AR-upstream
#   .\update.ps1 -Upstream D:\AR-src    # 指定已有的上游副本
#
# 做四件事：clone/pull 上游 → 同步 raw/ → merge+apply → check+audit
# 不会自动 push；跑完你自己 review 再 git push。

param(
    [string]$Upstream = (Join-Path (Split-Path $PSScriptRoot -Parent) "..\AR-upstream")
)

$root = Split-Path $PSScriptRoot -Parent
$raw = Join-Path $root "raw"

# ---- 找一个可用的 python ----
$py = $null
foreach ($cand in @("python", "py")) {
    $p = Get-Command $cand -ErrorAction SilentlyContinue
    if ($p) { $py = $p.Source; break }
}
if (-not $py) {
    $bundled = Join-Path $env:USERPROFILE ".dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe"
    if (Test-Path $bundled) { $py = $bundled; Write-Host "使用 DSH 自带 python: $bundled" }
}
if (-not $py) { Write-Host "✗ 找不到 python，先装一个（或把 python 加进 PATH）" -ForegroundColor Red; exit 1 }

function Run-Step($label, $args_) {
    Write-Host ""
    Write-Host "=== $label ===" -ForegroundColor Cyan
    & $py @args_ 2>&1 | ForEach-Object { Write-Host $_ }
}

# ---- 1. 上游 ----
Write-Host "=== 1/3 同步上游源码 ===" -ForegroundColor Cyan
if (-not (Test-Path $Upstream)) {
    & git clone --recursive https://github.com/PunishXIV/AutoRetainer.git $Upstream 2>&1 | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) { Write-Host "✗ clone 失败（网络？）" -ForegroundColor Red; exit 1 }
}
else {
    Push-Location $Upstream
    & git pull 2>&1 | ForEach-Object { Write-Host $_ }
    & git submodule update --init --recursive 2>&1 | ForEach-Object { Write-Host $_ }
    Pop-Location
}
Push-Location $Upstream
$ver = (Select-String -Path "AutoRetainer\AutoRetainer.csproj" -Pattern '<Version>([^<]+)</Version>').Matches.Groups[1].Value
$api = (Select-String -Path "AutoRetainer\AutoRetainer.json" -Pattern '"DalamudApiLevel":\s*(\d+)').Matches.Groups[1].Value
$head = (& git rev-parse --short HEAD)
Pop-Location
Write-Host "上游版本: $ver / API $api / commit $head"

# ---- 2. 把上游 .cs 同步进 raw/ ----
Write-Host ""
Write-Host "=== 2/3 同步 raw/ ===" -ForegroundColor Cyan
$copied = 0
$srcRoot = Join-Path $Upstream "AutoRetainer"
Get-ChildItem -Path $srcRoot -Recurse -File -Filter *.cs |
    Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' } |
    ForEach-Object {
        $rel = $_.FullName.Substring($Upstream.Length).TrimStart('\')
        $dst = Join-Path $raw $rel
        New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
        Copy-Item -Force $_.FullName $dst
        $copied++
    }
$vot = Join-Path $Upstream "VentureOverrideTest.cs"
if (Test-Path $vot) { Copy-Item -Force $vot (Join-Path $raw "VentureOverrideTest.cs"); $copied++ }
Write-Host "同步 $copied 个 .cs"

# ---- 3. 重放 ----
Run-Step "merge（合并词条）" @((Join-Path $root "tools\loc.py"), "merge")
Run-Step "apply（回填 + 覆盖 + 补丁）" @((Join-Path $root "tools\loc.py"), "apply")
Run-Step "check（结构校验）" @((Join-Path $root "tools\check.py"))

$before = 0
$lo = Join-Path $root "leftover.json"
if (Test-Path $lo) { $before = (Get-Content -Raw $lo | ConvertFrom-Json).PSObject.Properties.Count }

Run-Step "audit（找剩余英文）" @((Join-Path $root "tools\loc.py"), "audit")

# 提示版本变动
$meta = Join-Path $root "tools\baseline.json"
if (Test-Path $meta) {
    $old = Get-Content -Raw $meta | ConvertFrom-Json
    if ($old.version -ne $ver -or "$($old.api)" -ne "$api") {
        Write-Host ""
        Write-Host "⚠ 上游版本/API 有变动：$($old.version) → $ver ，API $($old.api) → $api" -ForegroundColor Yellow
        Write-Host "  · API 变了要同步改 overrides\AutoRetainer\AutoRetainer.json 的 DalamudApiLevel"
        Write-Host "  · 上游改了 Lang.cs 的话，还要手动合并 overrides\AutoRetainer\Lang.cs"
    }
}
@{ version = $ver; api = $api; commit = $head; updated = (Get-Date).ToString("s") } |
    ConvertTo-Json | Out-File (Join-Path $root "tools\baseline.json") -Encoding utf8

Write-Host ""
Write-Host "完成。接下来：" -ForegroundColor Green
Write-Host "  1) 打开 leftover.json，翻一下有没有新出现的英文串（这些是上游新增文案）"
Write-Host "  2) git diff 看一眼 patched/ 的变化是否合理"
Write-Host "  3) git add -A; git commit -m '同步上游 $ver'; git push"
