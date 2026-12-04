using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoRetainer.UI.NeoUI.InventoryManagementEntries.GCDeliveryEntries;
public sealed unsafe class GeneralSettings : InventoryManagementBase
{
    public override string Name { get; } = "Grand Company Delivery/General Settings";

    public override NuiBuilder Builder => new NuiBuilder()
        .Section("常规设置")
        .Checkbox("启用专家交付延续", () => ref C.AutoGCContinuation)
        .TextWrapped($"""
            When Expert Delivery Continuation is enabled:
            - The plugin will automatically spend available Grand Company Seals to purchase items from the configured Exchange List.
            - If the Exchange List is empty, only Ventures will be purchased.
            - Make sure that "Delivery Mode" is not set to "Disabled" in "Character Configuration" section

            After seals have been spent:
            - Expert Delivery will resume automatically.
            - The process will repeat until there are no eligible items left to deliver or no seals remaining.
            """)

        .Section("多开模式专家交付")
        .TextWrapped($"""
        When enabled:
        - Characters with teleportation enabled will automatically deliver items for expert delivery and buy items according to exchange plan, if their rank is sufficient, during multi mode.
        """)
        .Checkbox("启用多开模式专家交付", () => ref C.FullAutoGCDelivery)
        .Checkbox("仅在工房未锁定时", () => ref C.FullAutoGCDeliveryOnlyWsUnlocked)
        .InputInt(150f, "触发交付的剩余背包格数，小于或等于", () => ref C.FullAutoGCDeliveryInventory, "仅计算主背包，不含兵装库")

        .Checkbox("探险耗尽时触发", () => ref C.FullAutoGCDeliveryDeliverOnVentureExhaust, "这可能导致你每次登录都要前往大国防联军兑换点。请确保已设置购买方案以购买足够的探险。")
        .Indent()
        .InputInt(150f, "触发交付的剩余探险数，小于或等于", () => ref C.FullAutoGCDeliveryDeliverOnVentureLessThan)
        .Unindent()

        .Checkbox("青磷水箱与部队军票耗尽时触发", () => ref C.FullAutoGCDeliveryDeliverOnCeruleumExhaust, "这可能导致你每次登录都要前往大国防联军兑换点。")
        .Indent()
        .InputInt(150f, "触发交付的剩余青磷水箱数，小于或等于", () => ref C.FullAutoGCDeliveryDeliverOnCeruleumLessThan)
        .InputInt(150f, "触发交付的剩余部队点数，小于或等于", () => ref C.FullAutoGCDeliveryDeliverOnFcPointsLessThan)
        .Unindent()

        .Checkbox("如有可能，使用军票优先配额", () => ref C.FullAutoGCDeliveryUseBuffItem)
        .Widget(() =>
        {
            if(C.FullAutoGCDeliveryUseBuffItem)
            {
                ImGui.Indent();
                if(Data != null)
                {
                    ImGuiEx.Checkbox($"排除 {Data.NameWithWorldCensored}##item", ref Data.NoItemBuffUse);
                }
                var cnt = C.OfflineData.Count(x => x.NoItemBuffUse);
                ImGuiEx.Text($"{(cnt > 0 ? $"{cnt} character(s) are excluded from buff item usage. " : "")} Navigate to \"Functions, Exclusions, Order\" section to exclude a character.");
                ImGui.Unindent();
            }
        })
        .Checkbox("如有可能，使用部队军票增益", () => ref C.FullAutoGCDeliveryUseBuffFCAction)
        .Widget(() =>
        {
            if(C.FullAutoGCDeliveryUseBuffFCAction)
            {
                ImGui.Indent();
                {
                    if(Data != null)
                    {
                        ImGuiEx.Checkbox($"排除 {Data.NameWithWorldCensored}", ref Data.NoFcBuffUse);
                    }
                    var cnt = C.OfflineData.Count(x => x.NoFcBuffUse);
                    ImGuiEx.Text($"{(cnt > 0 ? $"{cnt} character(s) are excluded from buff item usage. " : "")} Navigate to \"Functions, Exclusions, Order\" section to exclude a character.");
                }
                ImGui.Checkbox("需要时购买增益", ref C.FullAutoGCDeliveryBuyBuffFCAction);
                ImGui.Indent();
                {
                    if(Data != null)
                    {
                        ImGuiEx.Checkbox($"从增益购买中排除 {Data.NameWithWorldCensored}", ref Data.DisallowedFromBuffPurchase);
                    }
                    var cnt = C.OfflineData.Count(x => x.DisallowedFromBuffPurchase);
                    ImGuiEx.Text($"{(cnt > 0 ? $"{cnt} character(s) are excluded from buff item purchase. " : "")} Navigate to \"Functions, Exclusions, Order\" section to exclude a character.");
                }
                ImGui.Unindent();
                ImGui.Unindent();
            }
        })
        .Checkbox("Teleport back to house/inn after delivery", () => ref C.TeleportAfterGCExchange)
        .Indent()
        .Checkbox("仅在多开模式启用时", () => ref C.TeleportAfterGCExchangeMulti)
        .Unindent()
        ;
}
