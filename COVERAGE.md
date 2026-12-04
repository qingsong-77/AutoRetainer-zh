# 汉化覆盖率

- 已抓取上游文件：**189** 个 `.cs`
- 有译文的文件：**117** 个（其中 89 个文件已实际写入中文）
- 词条总数（去重后）：**1186**
- 源码中被替换的字面量：**1468** 处中文字面量

## 按目录统计

| 目录 | 已汉化文件 | 中文字面量 | 剩余英文候选 |
|---|---|---|---|
| `AutoRetainer/AutoRetainer.cs` | 1 | 25 | 22 |
| `AutoRetainer/Helpers/Censor.cs` | 0 | 0 | 620 |
| `AutoRetainer/Helpers/Utils.cs` | 1 | 39 | 31 |
| `AutoRetainer/Helpers/VentureUtils.cs` | 1 | 4 | 24 |
| `AutoRetainer/Helpers/YesAlready.cs` | 1 | 2 | 6 |
| `AutoRetainer/Internal/ContextMenuManager.cs` | 1 | 17 | 0 |
| `AutoRetainer/Internal/FFXIVInstanceMonitor.cs` | 1 | 1 | 1 |
| `AutoRetainer/Internal/InventoryManagement` | 1 | 7 | 5 |
| `AutoRetainer/Internal/Memory.cs` | 1 | 1 | 4 |
| `AutoRetainer/Lang.cs` | 1 | 63 | 0 |
| `AutoRetainer/Modules/ApiTest.cs` | 1 | 2 | 0 |
| `AutoRetainer/Modules/BailoutManager.cs` | 1 | 9 | 4 |
| `AutoRetainer/Modules/EzIPCManagers` | 1 | 1 | 3 |
| `AutoRetainer/Modules/FCPointsUpdater.cs` | 0 | 0 | 1 |
| `AutoRetainer/Modules/FPSManager.cs` | 0 | 0 | 5 |
| `AutoRetainer/Modules/GcHandin` | 3 | 4 | 16 |
| `AutoRetainer/Modules/IPC.cs` | 0 | 0 | 37 |
| `AutoRetainer/Modules/MiniTA.cs` | 0 | 0 | 6 |
| `AutoRetainer/Modules/Multi` | 1 | 20 | 50 |
| `AutoRetainer/Modules/NewYesAlreadyManager.cs` | 0 | 0 | 5 |
| `AutoRetainer/Modules/NotificationHandler.cs` | 1 | 1 | 0 |
| `AutoRetainer/Modules/OfflineDataManager.cs` | 1 | 1 | 3 |
| `AutoRetainer/Modules/PriorityManager.cs` | 0 | 0 | 2 |
| `AutoRetainer/Modules/QuickSellItems.cs` | 1 | 4 | 3 |
| `AutoRetainer/Modules/Safety.cs` | 1 | 1 | 0 |
| `AutoRetainer/Modules/Statistics` | 0 | 0 | 5 |
| `AutoRetainer/Modules/TextAdvanceManager.cs` | 0 | 0 | 4 |
| `AutoRetainer/Modules/Voyage` | 10 | 20 | 129 |
| `AutoRetainer/Scheduler/ArtisanManager.cs` | 0 | 0 | 1 |
| `AutoRetainer/Scheduler/Handlers` | 1 | 1 | 40 |
| `AutoRetainer/Scheduler/SchedulerMain.cs` | 1 | 1 | 17 |
| `AutoRetainer/Scheduler/Tasks` | 6 | 13 | 50 |
| `AutoRetainer/Services/AddonWatcher.cs` | 0 | 0 | 1 |
| `AutoRetainer/Services/AetherBagsManager.cs` | 1 | 4 | 1 |
| `AutoRetainer/Services/AnomalyWindow.cs` | 1 | 4 | 2 |
| `AutoRetainer/Services/CabinetManager.cs` | 1 | 3 | 2 |
| `AutoRetainer/Services/InnCutsceneSkip.cs` | 1 | 2 | 0 |
| `AutoRetainer/Services/IpcConfigValuesProvider.cs` | 0 | 0 | 1 |
| `AutoRetainer/Services/MirageManager.cs` | 0 | 0 | 1 |
| `AutoRetainer/Services/PluginTerminator.cs` | 0 | 0 | 1 |
| `AutoRetainer/Services/TitleScreenButton.cs` | 0 | 0 | 1 |
| `AutoRetainer/Services/WorkstationMonitor.cs` | 1 | 2 | 0 |
| `AutoRetainer/UI/EnumZh.cs` | 1 | 175 | 0 |
| `AutoRetainer/UI/MainWindow` | 8 | 237 | 38 |
| `AutoRetainer/UI/NeoUI` | 25 | 637 | 190 |
| `AutoRetainer/UI/Overlays` | 3 | 33 | 36 |
| `AutoRetainer/UI/Statistics` | 3 | 27 | 12 |
| `AutoRetainer/UI/UIUtils.cs` | 1 | 19 | 0 |
| `AutoRetainer/UI/Windows` | 4 | 87 | 22 |
| `VentureOverrideTest.cs` | 1 | 1 | 3 |

> “剩余英文候选”是审计脚本扫出的、仍是英文的字面量，其中大量是 **不该翻译** 的东西
> （IPC 键、配置字段、路径、插件名、addon 名、调试日志、比较用字符串），需要人工甄别而非机械翻译。
