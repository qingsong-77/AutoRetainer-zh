namespace AutoRetainer.Modules.GcHandin;

internal static class AutoGCHandinUI
{
    internal static void Draw()
    {
        ImGui.Checkbox("交纳完成时发送托盘通知（需要 NotificationMaster）", ref C.GCHandinNotify);
    }
}
