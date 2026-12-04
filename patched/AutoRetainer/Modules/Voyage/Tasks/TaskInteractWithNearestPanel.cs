using ECommons.GameHelpers;

namespace AutoRetainer.Modules.Voyage.Tasks;

internal static class TaskInteractWithNearestPanel
{
    internal static void Enqueue(bool interact = true)
    {
        VoyageUtils.Log($"Task enqueued: {nameof(TaskInteractWithNearestPanel)} interact={interact}");
        if(!VoyageUtils.Workshops.Contains(Svc.ClientState.TerritoryType))
        {
            TaskNeoHET.TryEnterWorkshop(() =>
            {
                Data.WorkshopEnabled = false;
                S.AnomalyWindow.Add($"由于未能找到工房，该角色已被排除在部署物处理之外");
                P.TaskManager.Abort();
            });
        }
        P.TaskManager.Enqueue(() =>
        {
            if(VoyageUtils.TryGetNearestVoyagePanel(out var obj) && Vector3.Distance(Player.Object.Position, obj.Position) > 4.25f)
            {
                P.TaskManager.BeginStack();
                P.TaskManager.Enqueue(VoyageScheduler.Lockon);
                P.TaskManager.Enqueue(VoyageScheduler.Approach);
                P.TaskManager.Enqueue(VoyageScheduler.AutomoveOffPanel);
                P.TaskManager.InsertStack();
            }
        }, "ApproachPanelIfNeeded");
        P.TaskManager.Enqueue(Utils.ValidateEnoughCeruleumTanks);
        if(interact) P.TaskManager.Enqueue(VoyageScheduler.InteractWithVoyagePanel);
    }
}
