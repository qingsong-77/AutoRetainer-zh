namespace AutoRetainer.UI.NeoUI;
public class MiscTab : NeoUIEntry
{
    public override string Path => "Miscellaneous";

    public override NuiBuilder Builder { get; init; } = new NuiBuilder()
        .Section("统计")
        .Checkbox($"Record Venture Statistics", () => ref C.RecordStats)

        .Section("Automatic Grand Company Expert Delivery")
        .Checkbox("交纳完成时发送托盘通知（需要 NotificationMaster）", () => ref C.GCHandinNotify)

        .Section("Performance")

        .If(() => Utils.IsBusy)
        .Widget("", (x) => ImGui.BeginDisabled())
        .EndIf()

        .Checkbox($"Remove minimized FPS restrictions while plugin is operating", () => ref C.UnlockFPS)
        .Checkbox($"- Also remove general FPS restriction", () => ref C.UnlockFPSUnlimited)
        .Checkbox($"- Also pause ChillFrames plugin", () => ref C.UnlockFPSChillFrames)
        .Checkbox($"Raise FFXIV process priority while plugin is operating", () => ref C.ManipulatePriority, "May result other programs slowdown")

        .If(() => Utils.IsBusy)
        .Widget("", (x) => ImGui.EndDisabled())
        .EndIf();
}
