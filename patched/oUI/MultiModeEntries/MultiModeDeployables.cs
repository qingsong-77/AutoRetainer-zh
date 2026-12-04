using ECommons.Throttlers;

namespace AutoRetainer.UI.NeoUI.MultiModeEntries;
public class MultiModeDeployables : NeoUIEntry
{
    public override string Path => "多开模式/部署物";

    public override NuiBuilder Builder { get; init; } = new NuiBuilder()
        .Section("多开模式 - 部署物")
        .Checkbox("等待远航完成", () => ref C.MultiModeWorkshopConfiguration.MultiWaitForAll, """When enabled, AutoRetainer will wait for all deployables to return before logging into the character. If you're already logged in for another reason, it will still resend completed submarines—unless the global setting "Wait even when already logged in" is also turned on.""")
        .Indent()
        .Checkbox("即使已登录也等待", () => ref C.MultiModeWorkshopConfiguration.WaitForAllLoggedIn, """Changes the behavior of "Wait for Voyage Completion" (both global and per-character) so that AutoRetainer no longer resends individual submarines while already logged in. Instead, it will wait until all submarines have returned before taking action.""")
        .InputInt(120f, "最长等待（分钟）", () => ref C.MultiModeWorkshopConfiguration.MaxMinutesOfWaiting.ValidateRange(0, 9999), 10, 60, """If waiting for other deployables to return would exceed this number of minutes, AutoRetainer will ignore both the "Wait for Voyage Completion" and "Wait even when already logged in" settings.""")
        .Unindent()
        .DragInt(60f, "提前重登阈值（秒）", () => ref C.MultiModeWorkshopConfiguration.AdvanceTimer.ValidateRange(0, 300), 0.1f, 0, 300, "在该角色潜水艇可重新派出之前的多少秒，AutoRetainer 就应提前登录。")
        .DragInt(120f, "雇员探险处理截止（分钟）", () => ref C.DisableRetainerVesselReturn.ValidateRange(0, 60), "若设为大于 0 的值，AutoRetainer 会在任一角色计划重新派出潜水艇前的该分钟数停止处理所有雇员，计算时会考虑此前所有设置。")
        .Checkbox("部署后立即出售无条件出售列表中的物品（需要雇员）", () => ref C.VendorItemAfterVoyage)
        .Checkbox("进入工房时定期检查部队储物柜金币", () => ref C.FCChestGilCheck, "进入工房时定期检查部队储物柜，以保持金币计数准确。")
        .Indent()
        .Checkbox("同时扫描部队储物柜物品", () => ref C.FCChestItemCheck)
        .SliderInt(150f, "检查频率（小时）", () => ref C.FCChestGilCheckCd, 0, 24 * 5)
        .Widget("重置冷却", (x) =>
        {
            if(ImGuiEx.Button(x, C.FCChestGilCheckTimes.Count > 0)) C.FCChestGilCheckTimes.Clear();
        })
        .Unindent()
        .Checkbox("部署物全部处理后关闭游戏", () => ref C.ShutdownOnSubExhaustion)
        .Indent()
        .SliderFloat(150f, "若该小时数内有部署物返航则不关机", () => ref C.HoursForShutdown, 0f, 10f)
        .Widget(() =>
        {
            ImGuiEx.HelpMarker($"""
                Currently: {(Utils.CanShutdownForSubs() ? "Can shutdown" : "Can NOT shutdown")}
                Remaining for force shutdown: {EzThrottler.GetRemainingTime("ForceShutdownForSubs")}
                """);
        })
        .Unindent()
        .TextWrapped("进入工房后自动购买青磷水箱：")
        .Indent()
        .Widget(() =>
        {
            if(Data != null)
            {
                ImGui.Checkbox($"对 {Data.NameWithWorldCensored} 启用", ref Data.AutoFuelPurchase);
            }
            ImGuiEx.TextWrapped($"如需为其他角色启用或禁用燃料购买，请前往 功能 → 排除 → 订单 栏目。");
        })
        .InputInt(150f, "触发购买的剩余水箱数", () => ref C.AutoFuelPurchaseLow.ValidateRange(100, 99999))
        .InputInt(150f, "购买至背包内该数量", () => ref C.AutoFuelPurchaseMax)
        .Checkbox("仅在工房解锁时购买", () => ref C.AutoFuelPurchaseOnlyWsUnlocked)
        .Unindent()
        .Checkbox("部署物完成后退出游戏", () => ref C.ExitOnSubCompletion, "重要：启用后，你的多开模式将被设为仅处理部署物，不处理雇员。")
        .Indent()
        .InputInt(150f, "等待潜水艇返航最长时间（分钟）", () => ref C.ExitOnSubCompletionTime)
        .Unindent()
        ;
}
