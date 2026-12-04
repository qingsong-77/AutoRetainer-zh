using AutoRetainerAPI;
using AutoRetainerAPI.Configuration;

namespace AutoRetainer.UI.MainWindow.MultiModeTab;
public static unsafe class RetainerConfig
{
    public static void Draw(OfflineRetainerData ret, OfflineCharacterData data, AdditionalRetainerData adata)
    {
        ImGui.CollapsingHeader($"{Censor.Retainer(ret.Name)} - {Censor.Character(data.Name)} 配置  ##conf", ImGuiTreeNodeFlags.DefaultOpen | ImGuiTreeNodeFlags.Bullet | ImGuiTreeNodeFlags.OpenOnArrow);
        ImGuiEx.Text($"探险后的额外任务：");
        //ImGui.Checkbox($"Entrust Duplicates", ref adata.EntrustDuplicates);
        var selectedPlan = C.EntrustPlans.FirstOrDefault(x => x.Guid == adata.EntrustPlan);
        ImGuiEx.TextV($"寄存物品：");
        if(!C.EnableEntrustManager) ImGuiEx.HelpMarker("已在设置中全局禁用", EColor.RedBright, FontAwesomeIcon.ExclamationTriangle.ToIconString());
        ImGui.SameLine();
        ImGui.SetNextItemWidth(150f);
        if(ImGui.BeginCombo($"##select", selectedPlan?.Name ?? "未启用", ImGuiComboFlags.HeightLarge))
        {
            if(ImGui.Selectable("未启用")) adata.EntrustPlan = Guid.Empty;
            for(var i = 0; i < C.EntrustPlans.Count; i++)
            {
                var plan = C.EntrustPlans[i];
                ImGui.PushID(plan.Guid.ToString());
                if(ImGui.Selectable(plan.Name, plan == selectedPlan))
                {
                    adata.EntrustPlan = plan.Guid;
                }
                ImGui.PopID();
            }
            ImGui.EndCombo();
        }
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Copy, "复制寄存方案到..."))
        {
            ImGui.OpenPopup($"CopyEntrustPlanTo");
        }
        if(ImGui.BeginPopup("CopyEntrustPlanTo"))
        {
            if(ImGui.Selectable("到本角色的其他雇员"))
            {
                var cnt = 0;
                foreach(var x in data.RetainerData)
                {
                    cnt++;
                    Utils.GetAdditionalData(data.CID, x.Name).EntrustPlan = adata.EntrustPlan;
                }
                Notify.Info($"已更改 {cnt} 个雇员");
            }
            if(ImGui.Selectable("到本角色无寄存方案的其他雇员"))
            {
                foreach(var x in data.RetainerData)
                {
                    var cnt = 0;
                    if(!C.EntrustPlans.Any(s => s.Guid == adata.EntrustPlan))
                    {
                        Utils.GetAdditionalData(data.CID, x.Name).EntrustPlan = adata.EntrustPlan;
                        cnt++;
                    }
                    Notify.Info($"已更改 {cnt} 个雇员");
                }
            }
            if(ImGui.Selectable("到所有角色的其他雇员"))
            {
                var cnt = 0;
                foreach(var offlineData in C.OfflineData)
                {
                    foreach(var x in offlineData.RetainerData)
                    {
                        Utils.GetAdditionalData(offlineData.CID, x.Name).EntrustPlan = adata.EntrustPlan;
                        cnt++;
                    }
                }
                Notify.Info($"已更改 {cnt} 个雇员");
            }
            if(ImGui.Selectable("到所有角色无寄存方案的其他雇员"))
            {
                var cnt = 0;
                foreach(var offlineData in C.OfflineData)
                {
                    foreach(var x in offlineData.RetainerData)
                    {
                        var a = Utils.GetAdditionalData(data.CID, x.Name);
                        if(!C.EntrustPlans.Any(s => s.Guid == a.EntrustPlan))
                        {
                            a.EntrustPlan = adata.EntrustPlan;
                            cnt++;
                        }
                    }
                }
                Notify.Info($"已更改 {cnt} 个雇员");
            }
            ImGui.EndPopup();
        }

        ImGui.Separator();
        ImGui.Checkbox($"取出/存入金币", ref adata.WithdrawGil);
        if(adata.WithdrawGil)
        {
            if(ImGui.RadioButton("取出", !adata.Deposit)) adata.Deposit = false;
            if(ImGui.RadioButton("存入", adata.Deposit)) adata.Deposit = true;
            ImGuiEx.SetNextItemWidthScaled(200f);
            ImGui.InputInt($"金额，%", ref adata.WithdrawGilPercent.ValidateRange(1, 100), 1, 10);
        }
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Copy, "复制金币设置到..."))
        {
            ImGui.OpenPopup($"CopyGilSettingsTo");
        }
        if(ImGui.BeginPopup("CopyGilSettingsTo"))
        {
            if(ImGui.Selectable("到本角色的其他雇员"))
            {
                var cnt = 0;
                foreach(var x in data.RetainerData)
                {
                    cnt++;
                    Utils.GetAdditionalData(data.CID, x.Name).WithdrawGil = adata.WithdrawGil;
                    Utils.GetAdditionalData(data.CID, x.Name).WithdrawGilPercent = adata.WithdrawGilPercent;
                    Utils.GetAdditionalData(data.CID, x.Name).Deposit = adata.Deposit;
                }
                Notify.Info($"已更改 {cnt} 个雇员");
            }
            if(ImGui.Selectable("到所有角色的其他雇员"))
            {
                var cnt = 0;
                foreach(var offlineData in C.OfflineData)
                {
                    foreach(var x in offlineData.RetainerData)
                    {
                        Utils.GetAdditionalData(offlineData.CID, x.Name).WithdrawGil = adata.WithdrawGil;
                        Utils.GetAdditionalData(offlineData.CID, x.Name).WithdrawGilPercent = adata.WithdrawGilPercent;
                        Utils.GetAdditionalData(offlineData.CID, x.Name).Deposit = adata.Deposit;
                        cnt++;
                    }
                }
                Notify.Info($"已更改 {cnt} 个雇员");
            }
            ImGui.EndPopup();
        }

        ImGui.Separator();
        Svc.PluginInterface.GetIpcProvider<ulong, string, object>(ApiConsts.OnRetainerSettingsDraw).SendMessage(data.CID, ret.Name);
        if(C.Verbose)
        {
            if(ImGui.Button("伪造就绪状态"))
            {
                ret.VentureEndsAt = 1;
            }
            if(ImGui.Button("伪造未就绪状态"))
            {
                ret.VentureEndsAt = P.Time + 60 * 60;
            }
        }
    }
}
