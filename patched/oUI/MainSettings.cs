namespace AutoRetainer.UI.NeoUI;
public class MainSettings : NeoUIEntry
{
    public override string Path => "常规";

    public override NuiBuilder Builder { get; init; } = new NuiBuilder()
        .Section("延迟")
        .Widget(100f, "时间不同步补偿", (x) => ImGuiEx.SliderInt(x, ref C.UnsyncCompensation.ValidateRange(-60, 0), -10, 0), "额外从探险结束时间中扣除的秒数，用于缓解游戏与电脑之间可能存在的时间不同步问题。")
        .Widget(100f, "额外交互延迟（帧）", (x) => ImGuiEx.SliderInt(x, ref C.ExtraFrameDelay.ValidateRange(-10, 100), 0, 50), "该值越小，插件执行操作的速度越快。若帧率较低或延迟较高，建议增大该值。若希望插件运行更快，可以减小该值。")
        .Widget("额外日志", (x) => ImGui.Checkbox(x, ref C.ExtraDebug), "此选项会为调试目的启用大量日志记录。启用期间会刷屏日志并造成性能问题。插件重载或游戏重启后此选项会自动关闭。")

            .Section("操作")
        .Widget("指派 + 重新指派", (x) =>
        {
            if(ImGui.RadioButton(x, C.EnableAssigningQuickExploration && !C._dontReassign))
            {
                C.EnableAssigningQuickExploration = true;
                C.DontReassign = false;
            }
        }, "若已启用的雇员当前没有进行中的探险，则自动为其指派快速探险，并重新指派当前探险。")
        .Widget("收取", (x) =>
        {
            if(ImGui.RadioButton(x, !C.EnableAssigningQuickExploration && C._dontReassign))
            {
                C.EnableAssigningQuickExploration = false;
                C.DontReassign = true;
            }
        }, "仅收取雇员的探险奖励，不会重新指派。\\n与传唤铃交互时按住 CTRL 可临时应用此模式。")
        .Widget("重新指派", (x) =>
        {
            if(ImGui.RadioButton("重新指派", !C.EnableAssigningQuickExploration && !C._dontReassign))
            {
                C.EnableAssigningQuickExploration = false;
                C.DontReassign = false;
            }
        }, "仅重新指派雇员正在进行的探险。")
        .Widget("雇员感应", (x) => ImGui.Checkbox(x, ref C.RetainerSense), "当玩家处于传唤铃的交互范围内时，AutoRetainer 会自动启用。你必须保持静止，否则启用会被取消。")
        .Widget(200f, "启用时间", (x) => ImGuiEx.SliderIntAsFloat(x, ref C.RetainerSenseThreshold, 1000, 100000));


}
