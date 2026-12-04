# AutoRetainer 国服简体中文汉化（源码级）

把上游 [PunishXIV/AutoRetainer](https://github.com/PunishXIV/AutoRetainer) 的**玩家可见英文文案**替换成简体中文，产出可直接编译的 C# 源码。基线版本：`master` @ `4.6.2.24`（manifest `DalamudApiLevel` = 15）。

汉化方式是**确定性文本替换**：脚本只替换"整串相等"的字符串字面量内容，绝不改动代码结构、标识符、注释，因此不会改变任何逻辑。

## 目录结构

```
AutoRetainer-zh/
├─ raw/            上游源码的逐字节存档（用于校验与重放）
├─ strings/        每个文件对应的 "英文 → 简体中文" 词条 JSON
├─ patched/        raw + 词条 + 补丁 + 手工覆盖 = 汉化后的完整源码（真正要用的产物）
├─ overrides/      手工改动源文件：Lang.cs（简中游戏字面量）、AutoRetainer.json、UI/EnumZh.cs（枚举中文名）
├─ dictionary.json 合并后的总词典（英文原文 → 译文）
├─ leftover.json   审计结果：仍是英文的候选串（见"覆盖率"）
├─ tools/
│  ├─ loc.py       主工具：merge / apply / audit / verify / status
│  ├─ manifest.json 上游每个文件的字节数与 git blob sha
│  ├─ force_allow.json 人工确认可替换的例外字面量
│  ├─ line_patches.json / combo_patches.json 调用点级补丁（整句、EnumCombo 改写）
│  ├─ gen_enum_names.py  由 strings/_manual/enums.json 生成 UI/EnumZh.cs
│  ├─ gen_combo_patches.py 扫描 ImGuiEx.EnumCombo 调用点生成改写补丁
│  ├─ check.py    结构校验（括号配平 / 字面量数量）
│  └─ build.ps1    本机一键编译（检查 SDK/Dalamud/网络 → clone → 覆盖 → build）
└─ README.md
```

> 日常维护（改译文、跟上游更新、安装/更新插件）见 [MAINTAINING.md](MAINTAINING.md)。

## 怎么用

### 1. 准备上游源码

```powershell
git clone --recursive https://github.com/PunishXIV/AutoRetainer.git AR-build
cd AR-build
git submodule update --init --recursive   # 需要 ECommons / OtterGui / NightmareUI / PunishLib 等
```

### 2. 覆盖汉化文件

```powershell
# patched/ 已包含全部翻译、调用点补丁与手工覆盖文件（Lang.cs / EnumZh.cs / manifest）
Copy-Item -Recurse -Force "AutoRetainer-zh\patched\*" "AR-build\"
```

或者直接跑 `tools\build.ps1`，它按顺序检查 SDK / Dalamud 开发库 / 网络，自动 clone、覆盖、编译，缺什么会直接告诉你缺什么（不会静默失败）。

### 3. 编译

需要 **.NET 10 SDK**（`TargetFramework` 是 `net10.0-windows7.0`）与 Dalamud 开发库：

- 国际服：`%APPDATA%\XIVLauncher\addon\Hooks\dev\`
- 国服（卫月/月读 API 15）：同样是从 `latest.zip` 展开到 `%APPDATA%\XIVLauncher\addon\Hooks\dev\`

```powershell
# 一键（推荐）
powershell -ExecutionPolicy Bypass -File tools\build.ps1 -Repo D:\AR-build

# 或手动
dotnet build AutoRetainer\AutoRetainer.csproj -c Release
# 产物：AutoRetainer\bin\Release\AutoRetainer.dll（DalamudPackager 会一并打出 zip）
```

**没有本地 .NET 环境怎么办**：把本目录推到自己的 GitHub 仓库，手动运行 [.github/workflows/build.yml](.github/workflows/build.yml)，Actions 会拉上游 + 子模块、下载 Dalamud 开发库、覆盖汉化、编译，产物在 run 页面的 Artifacts 里。

> ⚠️ 开发这套汉化的机器上**只有 .NET 10 runtime，没有 SDK，也没有安装 XIVLauncher/Dalamud，且 shell 无外网**（`dotnet --list-sdks` 为空、`%APPDATA%\XIVLauncher` 不存在、NuGet 缓存为空、所有 HTTPS 探测返回 000）。因此**这份汉化没有在本机真正编译过**；已做的是结构性校验 + 逐个核对所调用 API 的签名。首次编译若报错，把 error 行贴回来即可按国服 API 差异修。

## 覆盖率 / 现状

- 抓取上游 `189` 个 `.cs`（逐字节校验与上游一致），`patched/` 共 **190** 个源文件（多出的 `UI/EnumZh.cs` 是新增文件）
- `117` 个文件有译文，去重后 **1186 条词条**
- 写入源码的中文字面量 **1245 处**，覆盖 **88 个文件**
- 枚举下拉框/枚举文本：**18 个枚举 / 174 个成员**已中文化（`EnumZh.cs`），共改写 **30 处**调用点（含专家设置页原先无法传名称的 `EnumComboFullWidth`）
- 明细见 [COVERAGE.md](COVERAGE.md)

`leftover.json` 里仍有约 1400 条英文候选，但绝大多数**不该翻译**：ImGui ID、IPC 键、配置字段、路径、插件名、addon/sheet 名、日志键、纯插值表达式片段。UI 目录下的 150 条经逐条甄别几乎全是这类内容。

仍未覆盖（有意留白或需人工）：

1. **潜水艇部件类名**（`Hull/Stern/Bow/Bridge`）：国服官方译名未核实，`EnumZh` 里 `Skip` 掉，仍显示英文。
2. **键盘按键枚举**（`LimitedKeys`）：键名保持英文更易识别。
3. **调试面板**（`UI/NeoUI/AdvancedEntries/DebugSection/*`）：大量纯内部 dump，一般不必翻。
4. **国服实测**：`Lang.cs` 已补 29 条简体游戏文本匹配串；若某处弹窗仍不识别，按同样格式继续加。

## 已知取舍（重要）

- **没有编译验证**：本机无 .NET SDK 与国服 Dalamud 开发库。已做的是结构性校验——每个文件替换前后字符串字面量数量一致、大括号配平为 0、替换只发生在字符串内部。
- **少量内部文案也被译成中文**：部分任务名、异常消息会出现在调试面板（`当前执行：xxx`）或日志里，属"可翻可不翻"，这里统一翻了。
- **CSV 导出表头改成中文**（`名字 / 配件组合 (1) / 等级 (1) / 航线 (1)`）：上游只有导出、没有导入，不影响插件；但外部脚本若解析这份 CSV 需相应调整。
- **`overrides/Lang.cs` 是整文件覆盖**：上游更新 `Lang.cs` 后必须重新合并简体字面量，否则会丢上游新逻辑。
- **国服兼容性未知**：上游 manifest 是 `DalamudApiLevel 15`。国服 Dalamud（卫月/月读）若 API 等级更低，需要以国服可用的上游提交为基线重跑本流程（词典与 `strings/` 可直接复用）。

## 词条维护

```powershell
python tools\loc.py status    # 抓取/翻译进度
python tools\loc.py merge     # strings/**/*.json -> dictionary.json（并报同词多译）
python tools\loc.py apply     # 词典 + 调用点补丁 + overrides -> patched/
python tools\loc.py audit     # 扫 patched/ 里剩余的英文 -> leftover.json
python tools\loc.py verify    # 核对 raw/ 与上游字节数
python tools\check.py         # 结构校验：括号配平 + 字面量数量与原文一致
python tools\gen_enum_names.py  # strings/_manual/enums.json -> overrides/.../EnumZh.cs
```

改译文只需编辑 `strings/` 下对应 JSON，然后 `merge` + `apply` 重放，**不要直接改 `patched/`**（会被覆盖）。

## 上游更新后

1. 更新 `tools/manifest.json`（新版本的 path/size/sha）；
2. 删除 `raw/` 中对应文件，重跑抓取（或直接 `git diff` 上游，只补改动文件）；
3. `apply` 之后看 `leftover.json` 补齐新增文案。

## 授权与署名

- 上游 AutoRetainer 为 BSD-3-Clause，本汉化沿用其许可，**禁止商业用途**（上游 README 明确禁止转售插件或用其产物牟利）。
- 术语与部分译法参考了社区已有的繁中汉化（`miaki3457/AutoRetainerLocalizer`、`mcc1/AutoRetainer-zhTW`、`ffxiv-tc-port/AutoRetainer`），这些项目多为无显式授权，**复制其译文前请自行确认授权**；本仓库的简中译文为独立生成。
