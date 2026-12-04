using AutoRetainer.Internal;
using AutoRetainer.Modules.Voyage;
using AutoRetainerAPI.Configuration;
using Dalamud.Game;
using ECommons.GameHelpers;
using ECommons.Reflection;

namespace AutoRetainer.UI.MainWindow;
public static unsafe class TroubleshootingUI
{
    private static readonly Config EmptyConfig = new();

    public static bool IsPluginInstalled(string name)
    {
        return Svc.PluginInterface.InstalledPlugins.Any(x => x.IsLoaded && (x.InternalName.EqualsIgnoreCase(name) || x.Name.EqualsIgnoreCase(name)));
    }

    public static void Draw()
    {
        ImGuiEx.TextWrapped("本标签页会检查你的配置中可能存在的常见问题，你可以在联系支持之前先行自行解决。");

        if(!Player.Available)
        {
            ImGuiEx.TextWrapped($"未登录时无法进行故障排查。");
            return;
        }

        if(C.CutsceneSkipMode != AutoRetainerAPI.Configuration.CutsceneSkipMode.Never)
        {
            Info($"旅馆过场动画跳过模块已设置为 {C.CutsceneSkipMode}，AutoRetainer 将跳过旅馆过场动画。");
        }

        if(Data == null)
        {
            Error($"当前角色没有可用数据。请访问传唤铃、部署物面板或登出以生成数据。");
        }

        if(C.IgnoreGCRankCheck)
        {
            Error("已启用忽略大国防联军军衔检查。请关闭它以保证插件正常运行。（/ays set IgnoreGCRankCheck false）");
        }

        if(!Svc.ClientState.ClientLanguage.EqualsAny(ClientLanguage.Japanese, ClientLanguage.German, ClientLanguage.French, ClientLanguage.English))
        {
            Error($"检测到本地发行版客户端。AutoRetainer 未针对本地发行版的 FFXIV 客户端进行测试，部分或全部功能可能无法使用。此外请注意，ottercorp 的国服 Dalamud 分支会在未经你同意、且无法选择退出的情况下，收集有关你的电脑、角色、所用插件以及 Dalamud 配置的遥测数据。");
        }

        if(C.DontLogout)
        {
            Error("已启用 DontLogout 调试选项");
        }

        if(C.FullAutoGCDelivery) 
        {
            int maxRetainersWhenGcDelivery = 0;
            var warnSub = false;
            foreach(var x in C.OfflineData)
            {
                if(x.Enabled && x.GCDeliveryType != GCDeliveryType.Disabled)
                {
                    maxRetainersWhenGcDelivery = Math.Max(maxRetainersWhenGcDelivery, x.GetEnabledRetainers(false).Length);
                }
                if(x.WorkshopEnabled && x.GetEnabledVesselsData(VoyageType.Submersible).Count > 0)
                {
                    warnSub = true;
                }
            }
            if(warnSub && C.FullAutoGCDeliveryInventory < 50)
            {
                Warning($"潜水艇模块已启用，而多开模式的专家委托寄存空闲背包格触发值被设为 {C.FullAutoGCDeliveryInventory}。建议至少设为 50，以避免背包溢出问题。");
            }
            if(C.FullAutoGCDeliveryInventory < maxRetainersWhenGcDelivery * 5)
            {
                Warning($"你部分已启用多开模式的角色启用了 {maxRetainersWhenGcDelivery} 名雇员，而多开模式的专家委托寄存空闲背包格触发值被设为 {C.FullAutoGCDeliveryInventory}。强烈建议将其至少设为 {C.FullAutoGCDeliveryInventory * maxRetainersWhenGcDelivery}（每名雇员 5 格）。");
            }
        }

        foreach(var x in C.OfflineData)
        {
            if(x.WorkshopEnabled)
            {
                var a = x.OfflineSubmarineData.Select(x => x.Name);
                if(a.Count() > a.Distinct().Count())
                {
                    Error($"角色 {Censor.Character(x.Name, x.World)} 存在重名的潜水艇。潜水艇名称必须唯一。");
                }
            }
        }

        if((C.GlobalTeleportOptions.Enabled || C.OfflineData.Any(x => x.TeleportOptionsOverride.Enabled == true)) && !Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName == "Lifestream" && x.IsLoaded))
        {
            Error("\\\"已启用传送功能，但未安装或未加载 Lifestream 插件。在此配置下 AutoRetainer 无法运行。请禁用传送功能或安装 Lifestream 插件。");
        }

        foreach(var x in C.SubmarineUnlockPlans)
        {
            if(x.EnforcePlan)
            {
                Info($"潜水艇解锁方案 {x.Name.NullWhenEmpty() ?? x.GUID} 已设为强制执行，只要存在可解锁内容，就会覆盖所有潜水艇设置。");
            }
        }

        foreach(var x in C.SubmarineUnlockPlans)
        {
            if(x.EnforceDSSSinglePoint)
            {
                Info($"潜水艇解锁方案 {x.Name.NullWhenEmpty() ?? x.GUID} 已设为在深海站点单点部署，并将忽略手动设置的解锁行为。");
            }
        }

        try
        {
            if(DalamudReflector.IsOnStaging())
            {
                Error($"检测到非正式版 Dalamud 分支。这可能导致问题。如有可能，请输入 /xlbranch 打开分支切换器，切换到 \\\"release\\\" 后重启游戏。");
            }
        }
        catch(Exception e)
        {
        }

        if(Player.Available)
        {
            if(Player.CurrentWorld != Player.HomeWorld)
            {
                Error("你正在访问其他服务器。你必须返回所属服务器，AutoRetainer 才能继续为该角色工作。");
            }
            if(C.Blacklist.Any(x => x.CID == Player.CID))
            {
                Error("当前角色已被完全排除在 AutoRetainer 之外，任何处理都不会涉及该角色。请前往 设置 - 排除 进行修改。");
            }
            if(Data?.ExcludeRetainer == true)
            {
                Error("当前角色已被排除在雇员列表之外。请前往 设置 - 排除 进行修改。");
            }
            if(Data?.ExcludeWorkshop == true)
            {
                Error("当前角色已被排除在部署物列表之外。请前往 设置 - 排除 进行修改。");
            }
        }

        {
            var list = C.OfflineData.Where(x => x.GetAreTeleportSettingsOverriden());
            if(list.Any())
            {
                Info("你部分角色的传送选项已被自定义。悬停可查看列表。", list.Select(x => $"{x.Name}@{x.World}").Print("\n"));
            }
        }

        if(C.NoTeleportHetWhenNextToBell)
        {
            Warning("当角色位于传唤铃旁时，传送或进入房屋/公寓将被禁用。请注意房屋拆除倒计时。");
        }



        if(C.AllowSimpleTeleport)
        {
            Warning("已启用简单传送选项。它不如在 Lifestream 中登记房屋可靠。如果你遇到传送问题，建议关闭此选项并在 Lifestream 中登记你的房产。");
        }

        if(!C.EnableEntrustManager && C.AdditionalData.Any(x => x.Value.EntrustPlan != Guid.Empty))
        {
            Warning($"寄存管理器已全局禁用，但部分雇员仍分配有寄存方案。寄存方案将只能手动处理。");
        }

        if(C.ExtraDebug)
        {
            Info("已启用额外日志选项。它会大量刷屏日志。仅在收集调试信息时使用。");
        }

        if(C.UnsyncCompensation > -5)
        {
            Warning("时间不同步补偿设置过高（>-5）。这可能导致问题。");
        }

        if(UIUtils.GetFPSFromMSPT(C.TargetMSPTIdle) < 10)
        {
            Warning("空闲时的目标帧率设置过低（<10）。这可能导致问题。");
        }

        if(UIUtils.GetFPSFromMSPT(C.TargetMSPTRunning) < 20)
        {
            Warning("运行时的目标帧率设置过低（<20）。这可能导致问题。");
        }

        if(Data?.GetIMSettings().AllowSellFromArmory == true)
        {
            Info("已启用允许从兵装库出售物品。请务必将你的零式装备和绝境武器加入保护列表。");
        }

        {
            var list = C.OfflineData.Where(x => !x.ExcludeRetainer && !x.Enabled && x.RetainerData.Count > 0);
            if(list.Any())
            {
                Warning($"你部分角色拥有雇员，但尚未启用雇员多开模式。悬停可查看列表。", list.Print("\n"));
            }
        }
        {
            var list = C.OfflineData.Where(x => !x.ExcludeRetainer && x.Enabled && x.RetainerData.Count > 0 && C.SelectedRetainers.TryGetValue(x.CID, out var rd) && !x.RetainerData.All(r => rd.Contains(r.Name)));
            if(list.Any())
            {
                Warning($"你部分角色并未启用全部雇员进行处理。悬停可查看列表。", list.Print("\n"));
            }
        }
        {
            var list = C.OfflineData.Where(x => !x.ExcludeWorkshop && !x.WorkshopEnabled && (x.OfflineSubmarineData.Count + x.OfflineAirshipData.Count) > 0);
            if(list.Any())
            {
                Warning($"你部分角色已登记部署物，但尚未启用部署物多开模式。悬停可查看列表。", list.Print("\n"));
            }
        }

        {
            var list = C.OfflineData.Where(x => !x.ExcludeWorkshop && x.WorkshopEnabled && x.GetEnabledVesselsData(Internal.VoyageType.Airship).Count + x.GetEnabledVesselsData(Internal.VoyageType.Submersible).Count < Math.Min(x.OfflineAirshipData.Count + x.OfflineSubmarineData.Count, 4));
            if(list.Any())
            {
                Warning($"你部分角色并未启用全部部署物进行处理。悬停可查看列表。", list.Print("\n"));
            }
        }

        if(C.MultiModeType != AutoRetainerAPI.Configuration.MultiModeType.Everything)
        {
            Warning($"你的多开模式类型被设为 {C.MultiModeType}。这会限制 AutoRetainer 可执行的功能。");
        }

        if(C.OfflineData.Any(x => x.MultiWaitForAllDeployables))
        {
            Info("部分角色已启用 \\\"等待所有待归部署物\\\" 选项。这意味着对这些角色，AutoRetainer 会等待所有部署物返回后再进行处理。悬停可查看启用该选项的完整角色列表。", C.OfflineData.Where(x => x.MultiWaitForAllDeployables).Select(x => $"{x.Name}@{x.World}").Print("\n"));
        }

        if(C.MultiModeWorkshopConfiguration.MultiWaitForAll)
        {
            Info("全局选项 \\\"等待探险完成\\\" 已启用。这意味着对所有角色，AutoRetainer 都会等待所有部署物返回后再进行处理，即使是已关闭单角色选项的角色也是如此。");
        }

        if(C.MultiModeWorkshopConfiguration.WaitForAllLoggedIn)
        {
            Info("部署物选项 \\\"即使已登录也等待\\\" 已启用。这意味着即使你已登录，AutoRetainer 也会等待某角色的所有部署物完成后才进行处理。");
        }

        if(C.DisableRetainerVesselReturn > 0)
        {
            if(C.DisableRetainerVesselReturn > 10)
            {
                Warning("选项 \\\"雇员探险处理截止时间\\\" 被设为异常高的值。当部署物即将可用时，重新派遣雇员可能出现明显延迟。");
            }
            else
            {
                Info("选项 \\\"雇员探险处理截止时间\\\" 已启用。当部署物即将可用时，重新派遣雇员可能出现延迟。");
            }
        }

        if(C.MultiModeRetainerConfiguration.MultiWaitForAll)
        {
            Info("选项 \\\"等待探险完成\\\" 已启用。这意味着 AutoRetainer 会等待某角色上所有雇员的探险全部完成后，才登录进行处理。");
        }

        if(C.MultiModeRetainerConfiguration.WaitForAllLoggedIn)
        {
            Info("雇员选项 \\\"即使已登录也等待\\\" 已启用。这意味着即使你已登录，AutoRetainer 也会等待某角色上所有雇员的探险全部完成后才进行处理。");
        }

        {
            var manualList = new List<string>();
            var deletedList = new List<string>();
            foreach(var x in C.OfflineData)
            {
                foreach(var ret in x.RetainerData)
                {
                    var planId = Utils.GetAdditionalData(x.CID, ret.Name).EntrustPlan;
                    var plan = C.EntrustPlans.FirstOrDefault(s => s.Guid == planId);
                    if(plan != null && plan.ManualPlan) manualList.Add($"{Censor.Character(x.Name)} - {Censor.Retainer(ret.Name)}");
                    if(plan == null && planId != Guid.Empty) deletedList.Add($"{Censor.Character(x.Name)} - {Censor.Retainer(ret.Name)}");
                }
            }
            if(manualList.Count > 0)
            {
                Info("你的部分雇员设置了手动寄存方案。这些方案在重新派遣雇员进行探险后不会自动处理，只能在悬浮窗中点击按钮手动处理。悬停可查看列表。", manualList.Print("\n"));
            }
            if(deletedList.Count > 0)
            {
                Warning("你的部分雇员的寄存方案此前已被删除。寄存方案已被删除的雇员不会寄存任何物品。悬停可查看列表。", deletedList.Print("\n"));
            }
        }

        if(C.No2ndInstanceNotify)
        {
            Info("你已启用 \\\"不再提示从同一目录启动第二个游戏实例\\\" 选项，这将在以相同 Dalamud 目录运行的第二个游戏实例上自动跳过 AutoRetainer 的加载。");
        }

        if(Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName == "SimpleTweaksPlugin" && x.IsLoaded))
        {
            Info("检测到 Simple Tweaks 插件。任何与雇员或潜水艇相关的调整项都可能对 AutoRetainer 的功能产生负面影响。请确保这些调整项的配置不会干扰 AutoRetainer 的功能。");
        }

        if(Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName == "PandorasBox" && x.IsLoaded))
        {
            Info("检测到 Pandora's Box 插件。在启用 AutoRetainer 时自动使用技能可能会对 AutoRetainer 的功能产生负面影响。请确保 Pandora's Box 已配置为在 AutoRetainer 启用时不自动使用技能。");
        }

        if(Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName == "Automaton" && x.IsLoaded))
        {
            Info("检测到 Automaton 插件。在启用 AutoRetainer 时自动使用技能及自动输入数字可能会对 AutoRetainer 的功能产生负面影响。请确保 Automaton 已配置为在 AutoRetainer 启用时不自动使用技能。");
        }

        if(Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName == "RotationSolver" && x.IsLoaded))
        {
            Info("检测到 RotationSolver 插件。在启用 AutoRetainer 时自动使用技能可能会对 AutoRetainer 的功能产生负面影响。请确保 RotationSolver 已配置为在 AutoRetainer 启用时不自动使用技能。");
        }

        if(Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName.StartsWith("BossMod") && x.IsLoaded))
        {
            Info("检测到 BossMod 插件。在启用 AutoRetainer 时自动使用技能可能会对 AutoRetainer 的功能产生负面影响。请确保 BossMod 已配置为在 AutoRetainer 启用时不自动使用技能。");
        }

        ImGui.Separator();
        ImGuiEx.TextWrapped("专家设置会改变开发者原本设定的行为。请确认你的问题与错误配置的专家设置无关。");
        CheckExpertSetting("无可用探险时点击传唤铃的行为", nameof(C.OpenBellBehaviorNoVentures));
        CheckExpertSetting("有可用探险时点击传唤铃的行为", nameof(C.OpenBellBehaviorWithVentures));
        CheckExpertSetting("访问传唤铃后的任务完成行为", nameof(C.TaskCompletedBehaviorAccess));
        CheckExpertSetting("手动启用后的任务完成行为", nameof(C.TaskCompletedBehaviorManual));
        CheckExpertSetting("若有雇员将在 5 分钟内完成探险则停留在雇员菜单", nameof(C.Stay5));
        CheckExpertSetting("关闭雇员列表时自动禁用插件", nameof(C.AutoDisable));
        CheckExpertSetting("不显示插件状态图标", nameof(C.HideOverlayIcons));
        CheckExpertSetting("显示多开模式类型选择器", nameof(C.DisplayMMType));
        CheckExpertSetting("在工房中显示部署物复选框", nameof(C.ShowDeployables));
        CheckExpertSetting("启用救急模块", nameof(C.EnableBailout));
        CheckExpertSetting("AutoRetainer 尝试解除卡死前的超时秒数", nameof(C.BailoutTimeout));
        CheckExpertSetting("禁用排序与折叠/展开", nameof(C.NoCurrentCharaOnTop));
        CheckExpertSetting("在插件 UI 栏显示多开模式复选框", nameof(C.MultiModeUIBar));
        CheckExpertSetting("雇员菜单延迟秒数", nameof(C.RetainerMenuDelay));
        CheckExpertSetting("不检查探险规划器的错误", nameof(C.NoErrorCheckPlanner2));
        CheckExpertSetting("启用多开模式时尝试进入附近房屋", nameof(C.MultiHETOnEnable));
        CheckExpertSetting("Artisan 集成", nameof(C.ArtisanIntegration));
        CheckExpertSetting("使用服务器时间而非本机时间", nameof(C.UseServerTime));
    }

    private static void Error(string message, string tooltip = null)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        ImGuiEx.Text(EColor.RedBright, "\uf057");
        ImGui.PopFont();
        if(tooltip != null) ImGuiEx.Tooltip(tooltip);
        ImGui.SameLine();
        ImGuiEx.TextWrapped(EColor.RedBright, message);
        if(tooltip != null) ImGuiEx.Tooltip(tooltip);
    }

    private static void Warning(string message, string tooltip = null)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        ImGuiEx.Text(EColor.OrangeBright, "\uf071");
        ImGui.PopFont();
        if(tooltip != null) ImGuiEx.Tooltip(tooltip);
        ImGui.SameLine();
        ImGuiEx.TextWrapped(EColor.OrangeBright, message);
        if(tooltip != null) ImGuiEx.Tooltip(tooltip);
    }

    private static void Info(string message, string tooltip = null)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        ImGuiEx.Text(EColor.YellowBright, "\uf05a");
        ImGui.PopFont();
        if(tooltip != null) ImGuiEx.Tooltip(tooltip);
        ImGui.SameLine();
        ImGuiEx.TextWrapped(EColor.YellowBright, message);
        if(tooltip != null) ImGuiEx.Tooltip(tooltip);
    }

    private static void CheckExpertSetting(string setting, string nameOfSetting)
    {
        var original = EmptyConfig.GetFoP(nameOfSetting);
        var current = C.GetFoP(nameOfSetting);
        if(!original.Equals(current))
        {
            Info($"专家设置 \\\"{setting}\\\" 与默认值不同", $"默认值为 \\\"{original}\\\"，当前值为 \\\"{current}\\\"。");
        }
    }
}
