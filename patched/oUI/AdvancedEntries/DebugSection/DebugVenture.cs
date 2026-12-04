using AutoRetainer.Scheduler.Handlers;
using AutoRetainer.Scheduler.Tasks;
using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace AutoRetainer.UI.NeoUI.AdvancedEntries.DebugSection;

internal unsafe class DebugVenture : DebugSectionBase
{
    internal int VentureID = 0;
    internal string VentureName = "";
    public override void Draw()
    {
        {
            var agent = AgentModule.Instance()->GetAgentByInternalId((AgentId)140);
            if(agent != null && agent->IsAgentActive())
            {
                ImGuiEx.TextCopy($"{(nint)agent:X16}");
                ImGuiEx.Text($"{*(ushort*)((uint)agent + 456)}");
            }
        }
        if(TryGetAddonByName<AddonRetainerTaskAsk>("RetainerTaskAsk", out var addon) && IsAddonReady(&addon->AtkUnitBase))
        {
            ImGuiEx.Text($"启用: {addon->AssignButton->IsEnabled}");
        }

        foreach(var x in C.OfflineData)
        {
            foreach(var r in x.RetainerData)
            {
                var adata = Utils.GetAdditionalData(x.CID, r.Name);
                ImGuiEx.Text($"{x.Name}@{x.World} - {r.Name} last venture index: {adata.VenturePlanIndex}, next venture: {adata.GetNextPlannedVenture()}/{VentureUtils.GetVentureName(adata.GetNextPlannedVenture())}");
            }
        }
        ImGui.InputInt("探险 ID", ref VentureID);
        ImGui.InputText("探险名称", ref VentureName, 100);
        //if (ImGui.Button("SearchVentureByName")) DuoLog.Information(RetainerHandlers.SearchVentureByName(VentureName).ToString());
        if(ImGui.Button("清空探险列表")) DuoLog.Information(RetainerHandlers.ClearTaskSupplylist().ToString());
        if(ImGui.Button("按名称选择指定探险")) DuoLog.Information(RetainerHandlers.SelectSpecificVentureByName(VentureName).ToString());
        if(ImGui.Button("任务-指派狩猎探险"))
        {
            TaskAssignHuntingVenture.Enqueue((uint)VentureID);
        }
        if(ImGui.Button("任务-指派野外探索"))
        {
            TaskAssignFieldExploration.Enqueue((uint)VentureID);
        }
        if(ImGui.Button("选择"))
        {
            RetainerHandlers.SelectSpecificVenture((uint)VentureID);
        }
        if(ImGui.CollapsingHeader("探险"))
        {
            var data = CSFramework.Instance()->UIModule->GetRaptureAtkModule()->AtkModule.GetStringArrayData(95);
            if(data != null)
            {
                for(var i = 0; i < data->AtkArrayData.Size; i++)
                {
                    var item = data->StringArray[i].Value;
                    if(item != null)
                    {
                        var str = MemoryHelper.ReadSeStringNullTerminated((nint)item);
                        ImGuiEx.Text($"{i}: {str.GetText()}");
                    }
                    else
                    {
                        ImGuiEx.Text($"{i}: null");
                    }
                }
            }
        }

        if(ImGui.CollapsingHeader("获取可用探险名称"))
        {
            foreach(var x in VentureUtils.GetAvailableVentureNames())
            {
                ImGuiEx.Text($"{x}");
            }
        }
    }
}
