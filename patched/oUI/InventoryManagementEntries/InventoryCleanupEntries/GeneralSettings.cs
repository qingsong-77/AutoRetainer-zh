using AutoRetainer.Internal.InventoryManagement;
using ECommons.GameHelpers;
using TerraFX.Interop.Windows;

namespace AutoRetainer.UI.NeoUI.InventoryManagementEntries.InventoryCleanupEntries;
public class GeneralSettings : InventoryManagementBase
{
    public override string Name { get; } = "背包清理/常规设置";

    private GeneralSettings()
    {
        Builder = InventoryCleanupCommon.CreateCleanupHeaderBuilder()
            .Section(Name)
            .Checkbox($"自动开启探险宝箱", () => ref InventoryCleanupCommon.SelectedPlan.IMEnableCofferAutoOpen, "仅多开模式生效。登出前将开启所有宝箱，除非背包空间不足。")
            .Indent()
            .InputInt(100f, "一次最多开启数量", () => ref InventoryCleanupCommon.SelectedPlan.MaxCoffersAtOnce)
            .Unindent()
            .Checkbox($"启用向雇员出售物品", () => ref InventoryCleanupCommon.SelectedPlan.IMEnableAutoVendor, "当 AutoRetainer 派遣雇员执行探险时，将按背包清理方案出售物品。")
            .Checkbox($"启用向房屋 NPC 出售物品", () => ref InventoryCleanupCommon.SelectedPlan.IMEnableNpcSell, "当 AutoRetainer 进入房屋时，将按背包清理方案出售物品。支持出售物品的房屋商人必须放置在房屋入口附近（不是工房入口）——进入房屋后应能立即与该 NPC 交互。")
            .Indent()
            .Checkbox($"雇员可用时忽略 NPC", () => ref InventoryCleanupCommon.SelectedPlan.IMSkipVendorIfRetainer)
            .Widget("立即出售", (x) =>
            {
                if(ImGuiEx.Button(x, Player.Interactable && InventoryCleanupCommon.SelectedPlan.IMEnableNpcSell && NpcSaleManager.GetValidNPC() != null && !IsOccupied() && !P.TaskManager.IsBusy))
                {
                    NpcSaleManager.EnqueueIfItemsPresent(true);
                }
            })
            .Unindent()
            .Checkbox($"自动分解物品", () => ref InventoryCleanupCommon.SelectedPlan.IMEnableItemDesynthesis)
            .Indent()
            .Widget("兵装库：", t =>
            {
                ImGuiEx.TextV(t);
                ImGui.SameLine();
                ImGuiEx.RadioButtonBool("分解", "跳过", ref InventoryCleanupCommon.SelectedPlan.IMEnableItemDesynthesisFromArmory, true);
            })
            .Unindent()
            .Checkbox($"启用右键菜单集成", () => ref InventoryCleanupCommon.SelectedPlan.IMEnableContextMenu)
            .Checkbox($"允许出售/丢弃兵装库中的物品", () => ref InventoryCleanupCommon.SelectedPlan.AllowSellFromArmory)
            .Checkbox("多开模式下将符合条件的物品存入收藏柜", () => ref InventoryCleanupCommon.SelectedPlan.EnableCabinetAutoDelivery, "不在收藏柜中的物品将被存入收藏柜。符合条件的物品同时免于被丢弃、分解、寄存给雇员或交纳给大国防联军（仅在运行多开模式期间）。此功能在多开模式专家交付之前触发。")
            .Indent()
            .Checkbox("Only deliver non-gear items", () => ref InventoryCleanupCommon.SelectedPlan.CabinetOnlyNonGear, help:"Items that actually have stats won't be deposited into armoire")
            .Unindent()
            .Checkbox("多开模式下将符合条件的物品存入幻化柜（需要 Glamour Log 插件）", () => ref InventoryCleanupCommon.SelectedPlan.EnableMirageAutoDelivery)
            .Checkbox($"演示模式", () => ref InventoryCleanupCommon.SelectedPlan.IMDry, "不出售/丢弃物品，仅在聊天栏输出本应出售的物品")
            ;
    }
}
