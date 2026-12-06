using AutoRetainerAPI.Configuration;
using Dalamud.Interface.Components;
using PunishLib.ImGuiMethods;

namespace AutoRetainer.UI.MainWindow.MultiModeTab;
public class CharaConfig
{
    public static void Draw(OfflineCharacterData data, bool isRetainer)
    {
        ImGui.PushID(data.CID.ToString());
        SharedUI.DrawMultiModeHeader(data);
        var b = new NuiBuilder()

        .Section("角色专属通用设置")
        .Widget(() =>
        {
            SharedUI.DrawServiceAccSelector(data);
            SharedUI.DrawPreferredCharacterUI(data);
        });
        if(isRetainer)
        {
            b = b.Section("雇员").Widget(() =>
            {
                ImGuiEx.Text($"自动大国防联军专家交付:");
                if(!AutoGCHandin.Operation)
                {
                    ImGuiEx.SetNextItemWidthScaled(200f);
                    ImGuiEx.EnumCombo("##gcHandin", ref data.GCDeliveryType);
                }
                else
                {
                    ImGuiEx.Text($"现在无法更改");
                }
            });
        }
        else
        {
            b = b.Section("部署物").Widget(() =>
            {
                ImGui.Checkbox($"等待远航完成", ref data.MultiWaitForAllDeployables);
                ImGuiComponents.HelpMarker("""This setting works like the global option but applies to individual characters. When enabled, AutoRetainer will wait for all deployables to return before logging into the character. If you're already logged in for another reason, it will still resend completed submarines—unless the global setting "Wait even when already logged in" is also turned on.""");
            });
        }
        b = b.Section("传送设置覆盖", data.GetAreTeleportSettingsOverriden() ? ImGui.GetStyle().Colors[(int)ImGuiCol.FrameBg] with { X = 1f } : null, true)
        .Widget(() =>
        {
            ImGuiEx.Text($"你可以为每个角色单独覆盖传送设置。");
            bool? demo = null;
            ImGuiEx.Checkbox("带有此标记的选项将使用全局配置中的值", ref demo);
            ImGuiEx.Checkbox("启用", ref data.TeleportOptionsOverride.Enabled);
            ImGui.Indent();
            ImGuiEx.Checkbox("为雇员传送…", ref data.TeleportOptionsOverride.Retainers);
            ImGui.Indent();
            ImGuiEx.Checkbox("…至个人房屋", ref data.TeleportOptionsOverride.RetainersPrivate);
            ImGuiEx.Checkbox("…至共享房屋", ref data.TeleportOptionsOverride.RetainersShared);
            ImGuiEx.Checkbox("…至部队房屋", ref data.TeleportOptionsOverride.RetainersFC);
            ImGuiEx.Checkbox("…至公寓", ref data.TeleportOptionsOverride.RetainersApartment);
            ImGui.Text("若以上均未启用或全部失败，将传送至旅馆。");
            ImGui.Unindent();
            ImGuiEx.Checkbox("为部署物传送至部队房屋", ref data.TeleportOptionsOverride.Deployables);
            ImGui.Unindent(); 
        }).Draw();
        SharedUI.DrawExcludeReset(data);
        if(C.Verbose)
        {
            if(ImGui.CollapsingHeader("调试"))
            {
                if(ImGuiEx.Button("Transfer currently logged in character to this character info", enabled:data.CID != Player.CID && Player.CID != 0))
                {
                    C.OfflineData.RemoveAll(x => x.CID == Player.CID);
                    data.CID = Player.CID;
                }
            }
        }
        ImGui.PopID();
    }
}
