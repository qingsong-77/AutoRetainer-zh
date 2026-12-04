namespace AutoRetainer.UI.NeoUI.MultiModeEntries;
public class MultiModeCommon : NeoUIEntry
{
    public override string Path => "多开模式/通用设置";

    public override NuiBuilder Builder { get; init; } = new NuiBuilder()
        .Section("通用设置")
        .Checkbox($"登录界面等待", () => ref C.MultiWaitOnLoginScreen, "若没有角色可进行探险，将登出游戏直到有角色可用为止。启用此选项与多开模式期间，标题画面动画将被禁用。")
        .Checkbox($"手动登录时禁用多开模式", () => ref C.MultiDisableOnRelog, "通过 AutoRetainer 界面或命令重新登录时，禁用多开模式。")
        .Checkbox($"手动登录时不要重置首选角色", () => ref C.MultiNoPreferredReset, "通过 AutoRetainer 界面或命令重新登录时，不重置首选角色。")
        .Checkbox("允许进入共享房屋", () => ref C.SharedHET)
        .Checkbox("即使多开模式已禁用，登录时也尝试进入房屋", () => ref C.HETWhenDisabled)
        .Checkbox("已在传唤铃旁时不为雇员传送或进入房屋", () => ref C.NoTeleportHetWhenNextToBell)
        .Checkbox("未启用雇员与部署物的角色一律不进入房屋", () => ref C.NoHetWhenNothingEnabled)
        .Checkbox("启用多开模式时不尝试自动进入房屋", () => ref C.MultiHETOnEnable, "若未启用传送选项将会出现问题")

        .Section("游戏启动")
        .Checkbox($"游戏启动时启用多开模式", () => ref C.MultiAutoStart)
        .Checkbox($"插件启动时启用多开模式", () => ref C.MultiOnPluginLoad)
        .Indent()
        .SliderInt(150f, "延迟（秒）", () => ref C.MultiModeOnPluginLoadDelay, 0, 20)
        .Unindent()
        .Widget("游戏启动时自动登录", (x) =>
        {
            ImGui.SetNextItemWidth(150f);
            var names = C.OfflineData.Where(s => !s.Name.IsNullOrEmpty()).Select(s => $"{s.Name}@{s.World}");
            var dict = names.ToDictionary(s => s, s => Censor.Character(s));
            dict.Add("", "未启用");
            dict.Add("~", "上次登录的角色");
            ImGuiEx.Combo(x, ref C.AutoLogin, ["", "~", .. names], names: dict);
        })
        .SliderInt(150f, "延迟", () => ref C.AutoLoginDelay.ValidateRange(0, 60), 0, 20, "设置适当的延迟，以便登录前插件完全加载，并在需要时留出取消登录的时间")
        .Checkbox("插件重载之间保留多开模式状态", () => ref C.PreserveMultiModeState)

        .Section("背包警告")
        .InputInt(100f, $"雇员列表：剩余背包空格警告", () => ref C.UIWarningRetSlotNum.ValidateRange(2, 1000))
        .InputInt(100f, $"雇员列表：剩余探险次数警告", () => ref C.UIWarningRetVentureNum.ValidateRange(2, 1000))
        .InputInt(100f, $"部署物列表：剩余背包空格警告", () => ref C.UIWarningDepSlotNum.ValidateRange(2, 1000))
        .InputInt(100f, $"部署物列表：剩余燃料警告", () => ref C.UIWarningDepTanksNum.ValidateRange(20, 1000))
        .InputInt(100f, $"部署物列表：剩余修理工具警告", () => ref C.UIWarningDepRepairNum.ValidateRange(5, 1000))
        .InputInt(100f, $"两个列表：剩余金币警告", () => ref C.MinGilDisplay)

        .Section("传送")
        .Widget(() => ImGuiEx.Text("需要 Lifestream 插件"))
        .Widget(() => ImGuiEx.PluginAvailabilityIndicator([new("Lifestream", new Version("2.2.1.1"))]))
        .TextWrapped("若希望此选项对所有角色生效，你必须在 Lifestream 插件中为每个角色登记房屋，或启用简易传送。")
        .TextWrapped("你可以在角色配置菜单中为每个角色单独自定义这些设置。")
        .Widget(() =>
        {
            if(Data != null && Data.GetAreTeleportSettingsOverriden())
            {
                ImGuiEx.TextWrapped(ImGuiColors.DalamudRed, "当前角色的传送选项已被自定义。");
            }
        })
        .Checkbox("启用", () => ref C.GlobalTeleportOptions.Enabled)
        .Indent()
        .Checkbox("为雇员传送…", () => ref C.GlobalTeleportOptions.Retainers)
        .Indent()
        .Checkbox("…至个人房屋", () => ref C.GlobalTeleportOptions.RetainersPrivate)
        .Checkbox("...到共享房屋", () => ref C.GlobalTeleportOptions.RetainersShared)
        .Checkbox("…至部队房屋", () => ref C.GlobalTeleportOptions.RetainersFC)
        .Checkbox("…至公寓", () => ref C.GlobalTeleportOptions.RetainersApartment)
        .TextWrapped("若以上均未启用或全部失败，将传送至旅馆。")
        .Unindent()
        .Checkbox("为部署物传送至部队房屋", () => ref C.GlobalTeleportOptions.Deployables)
        .Checkbox("启用简易传送", () => ref C.AllowSimpleTeleport)
        .Unindent()
        .Widget(() => ImGuiEx.HelpMarker("""
            Allows teleporting to houses without registering them in Lifestream. Note: the Lifestream plugin is still required for teleportation to work.

            Warning: This option is less reliable than registering your houses in Lifestream. Use it only if necessary.
            """, EColor.RedBright, FontAwesomeIcon.ExclamationTriangle.ToIconString()))

        .Section("应急退出模块")
        .Checkbox("连接错误时自动关闭并重试登录", () => ref C.ResolveConnectionErrors, "断开连接后，AutoRetainer 将尝试重新登录。若会话已过期，则不会尝试登录。")
        .Widget(() => ImGuiEx.PluginAvailabilityIndicator([new("NoKillPlugin")]));
}
