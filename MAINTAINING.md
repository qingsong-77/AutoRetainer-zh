# 维护手册

## 编译用的开发库（重要）

CI 编译时**优先使用仓库里的 `dalamud-dev/`**（就是卫月 `XIVLauncherCN\addon\Hooks\dev` 的内容）。
原因：国际服 `latest.zip` 是 API 16，卫月是 API 15，用它编出来的 dll 会报
`MissingMethodException: IPluginLog.set_MinimumLogLevel`，插件装得上但一启用就炸。

所以**每次卫月更新 Dalamud 之后**（`%APPDATA%\XIVLauncherCN\addon\Hooks\` 下出现新版本号目录），要重新同步一次：

```powershell
$src = "$env:APPDATA\XIVLauncherCN\addon\Hooks\dev"
$dst = "F:\DSH 空间\AutoRetainer-zh\dalamud-dev"
Remove-Item $dst -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $dst | Out-Null
Copy-Item "$src\*" $dst -Recurse -Force
cd "F:\DSH 空间\AutoRetainer-zh"
git add -A; git commit -m "同步卫月开发库"; git pull --rebase; git push
```

## 这个仓库是什么结构

```
raw/        上游源码的逐字节存档（只由"抓取"写，不要手改）
strings/    ★ 译文在这里（英文原文 → 简体中文），改译文只改这里
overrides/  整文件覆盖：Lang.cs（游戏文本匹配串）、AutoRetainer.json、UI/EnumZh.cs（枚举中文名）
tools/
  loc.py             主流程：merge → apply → audit → verify
  check.py           结构校验（括号配平 / 字面量数量守恒）
  line_patches.json  整句替换（含嵌套引号、词典型替换治不了的）
  combo_patches.json 把 ImGuiEx.EnumCombo 改成带中文名映射的调用
  gen_enum_names.py  strings/_manual/enums.json → overrides/.../EnumZh.cs
  update.ps1         上游更新后重新抓取 + 重放
patched/    ★ 产物（自动生成，**永远不要手改**，会被 apply 覆盖）
```

## 铁律

1. **不要手改 `patched/`** —— 它是 `raw/ + strings/ + overrides/ + 补丁` 算出来的，下次 `apply` 就没了。要改就改 `strings/`（或 `overrides/`、补丁文件），然后重放。
2. **不要手改 `raw/`** —— 它必须和上游逐字节一致，`loc.py verify` 靠它校验。
3. 改完一定要跑一遍 `tools\check.py`，异常必须是 0。

## 场景 1：某句译文不对 / 想换个说法

1. 找到那条词条：在 `strings/` 里搜英文原文（VS Code 的全局搜索，或 `Select-String`）。
2. 改它的 `"zh"` 字段。
3. 重放并校验：

```powershell
cd "F:\DSH 空间\AutoRetainer-zh"
python tools\loc.py merge
python tools\loc.py apply
python tools\check.py
```

4. 推送：

```powershell
git add -A
git commit -m "调整译文：xxx"
git push
```

推送会自动触发 GitHub Actions 编译，几分钟后去 Actions 页面 Artifacts 下载新的 zip，按上次方式覆盖 `devPlugins\AutoRetainer\`。

> 只改 `strings/` 下任何 JSON 都行，甚至新建一个 JSON 放几条也可以——`merge` 会把 `strings/**/*.json` 全部合起来，同一英文串出现两个译法时会打印冲突警告并保留先出现的。

## 场景 2：某个 UI 控件还是英文

说明那条字符串没被收录（多出现在：元组列表、字符串拼接、被 `==` 比较的语境、或运行时拼接）。处理方式：

1. 跑 `python tools\loc.py audit`，生成 `leftover.json`。
2. 在里面搜那句英文，看它的 `callee` 字段：
   - `callee` 是 `null` 且 `"cmp": false` → 大概率能正常替换，把译文加进任意 `strings/*.json` 即可；若 `apply` 仍跳过，就把它加进 `tools/force_allow.json` 的 `allow` 列表（格式 `["文件名.cs", "英文原文"]`）。
   - `"cmp": true` → 它是判断逻辑用的字符串，**不要翻**。
   - `callee` 是内部函数名（`Log`/`Get`/`Print` 等）→ 一般是调试或键名，也别翻。

## 场景 3：上游更新了（最常见）

上游一改，`raw/` 就过期了，必须重新抓取再重放。推荐直接跑脚本：

```powershell
cd "F:\DSH 空间\AutoRetainer-zh"
powershell -ExecutionPolicy Bypass -File tools\update.ps1
```

脚本会：clone/pull 上游 → 覆盖 `raw/` 里对应的 `.cs` → `merge` → `apply` → `check` → `audit`，最后告诉你有没有新增的英文串要补译。

跑完看 `leftover.json` 里**新出现**的英文（脚本会打印总数变化），把新的那几条告诉我，我补译文后你再 `git push`。

## 当前部署形态（已验证可用，2026-12-05）

| 环节 | 值 |
|---|---|
| 插件源（卫月里填这个） | `https://raw.githubusercontent.com/qingsong-77/AutoRetainer-zh/main/repo/pluginmaster.json` |
| 插件包下载 | `https://github.com/qingsong-77/AutoRetainer-zh/releases/download/zh/AutoRetainer.zip`（固定标签 `zh`，永远可下载） |
| 编译用开发库 | 仓库内 `dalamud-dev/`（来自 `%APPDATA%\XIVLauncherCN\addon\Hooks\dev`） |
| 安装方式 | 卫月 `/xlplugins` → 检查更新 → 安装（**不要**同时订阅官方 puni 源，同名冲突） |

踩过的三个坑，别重复踩：

1. **不能用国际服 `latest.zip` 编** —— 它是 API 16，卫月是 API 15，会报
   `MissingMethodException: IPluginLog.set_MinimumLogLevel`。必须用 `dalamud-dev/`。
2. **不能用 GitHub Pages 托管下载** —— Pages 没开就是 404（`DownloadPluginAsync` 报错）。用 Release 固定链接。
3. **zip 内 manifest 必须带 `AssemblyVersion`** —— 否则卫月报
   `Distributed plugin version does not match repo version, distributed: (空)`。

## 场景 4：上游改了 `Lang.cs`

`overrides/AutoRetainer/Lang.cs` 是**整文件覆盖**。上游如果改了 `Lang.cs`，直接再 apply 会把上游的新逻辑冲掉。正确做法：

1. 先 `tools\update.ps1` 更新 `raw/AutoRetainer/Lang.cs`；
2. 对比 `raw/` 与 `overrides/` 两个 Lang.cs，把上游新增/修改的部分合并进 `overrides/` 版本（保留我们加的那 29 条简体字面量）。

## 版本信息

- 基线：上游 `master`，插件版本号 **4.6.2.24**（`AutoRetainer.csproj` 的 `<Version>`）
- 上游最近一次推送：2026-11-20
- 目标客户端：国服（卫月/月读），`DalamudApiLevel` = 15

上游版本号变了、或者 `DalamudApiLevel` 变了，都要重新走场景 3；API 等级变低（比如国服落后）时要改 `overrides/AutoRetainer/AutoRetainer.json` 里的 `DalamudApiLevel`，否则插件加载不上。

## 安装与更新

- 安装位置：`%APPDATA%\XIVLauncher\devPlugins\AutoRetainer\`
- 更新方式：下载新的 Artifact → 覆盖该目录 → `/xldev` → Reload Dev Plugins（或重启游戏）
- **不要**在插件市场点 AutoRetainer 的"更新"，那会装回英文官方版
