using ECommons.Configuration;
using ECommons.Reflection;
using AutoRetainerAPI.Configuration;

namespace AutoRetainer.UI.NeoUI.AdvancedEntries;
public class ExpertTab : NeoUIEntry
{
    public override string Path => "高级/专家设置";

    public override NuiBuilder Builder { get; init; } = new NuiBuilder()
        .Section("行为")
        .EnumComboFullWidth(null, "无可完成探险时访问传唤铃的行为：", () => ref C.OpenBellBehaviorNoVentures, names: EnumZh.Dict<OpenBellBehavior>())
        .EnumComboFullWidth(null, "有可完成探险时访问传唤铃的行为：", () => ref C.OpenBellBehaviorWithVentures, names: EnumZh.Dict<OpenBellBehavior>())
        .EnumComboFullWidth(null, "访问传唤铃后的任务完成行为：", () => ref C.TaskCompletedBehaviorAccess, names: EnumZh.Dict<TaskCompletedBehavior>())
        .EnumComboFullWidth(null, "手动启用后的任务完成行为：", () => ref C.TaskCompletedBehaviorManual, names: EnumZh.Dict<TaskCompletedBehavior>())
        .EnumComboFullWidth(null, "插件运行期间的任务完成行为：", () => ref C.TaskCompletedBehaviorAuto, names: EnumZh.Dict<TaskCompletedBehavior>())
        .TextWrapped(ImGuiColors.DalamudGrey, "前 3 项设置中的“关闭雇员列表并禁用插件”选项在多开模式运行期间强制生效。")
        .Checkbox("若有雇员将在 5 分钟内完成探险则停留在雇员菜单", () => ref C.Stay5, "此选项在多开模式运行期间强制生效。")
        .Checkbox($"关闭雇员列表时自动禁用插件", () => ref C.AutoDisable, "仅在你自行退出菜单时生效，否则将适用以上设置。")
        .Checkbox($"不显示插件状态图标", () => ref C.HideOverlayIcons)
        .Checkbox($"显示多开模式类型选择器", () => ref C.DisplayMMType)
        .Checkbox($"在工房中显示部署物复选框", () => ref C.ShowDeployables)
        .Checkbox("启用救急模块", () => ref C.EnableBailout)
        .InputInt(150f, "AutoRetainer 尝试解除卡死前的超时秒数", () => ref C.BailoutTimeout)

        .Section("设置")
        .Checkbox("允许操作无职业的雇员", () => ref C.AllowUnemployed)
        .Widget("跳过旅馆登录过场动画", text =>
        {
            ImGui.SetNextItemWidth(200);
            if(EnumZh.Combo(text, ref C.CutsceneSkipMode))
            {
                S.InnCutsceneSkip.RefreshAccordingToConfig();
            }
            ImGuiEx.HelpMarker("跳过过场动画可被服务器端检测到，会增加封号风险", EColor.RedBright, FontAwesomeIcon.ExclamationTriangle.ToIconString());
        })
        .Checkbox($"禁用排序与折叠/展开", () => ref C.NoCurrentCharaOnTop)
        .Checkbox($"在插件 UI 栏显示多开模式复选框", () => ref C.MultiModeUIBar)
        .SliderIntAsFloat(100f, "雇员菜单延迟秒数", () => ref C.RetainerMenuDelay.ValidateRange(0, 2000), 0, 2000)
        .Checkbox($"允许探险计时器显示负值", () => ref C.TimerAllowNegative)
        .Checkbox($"不检查探险规划器的错误", () => ref C.NoErrorCheckPlanner2)
        .Checkbox("启用手动重登角色后处理", () => ref C.AllowManualPostprocess, "允许在 AutoRetainer 锁定于后处理时手动调用命令。")
        .Widget("市场冷却覆盖层", (x) =>
        {
            if(ImGui.Checkbox(x, ref C.MarketCooldownOverlay))
            {
                if(C.MarketCooldownOverlay)
                {
                    P.Memory.OnReceiveMarketPricePacketHook?.Enable();
                }
                else
                {
                    P.Memory.OnReceiveMarketPricePacketHook?.Disable();
                }
            }
        })

        .Section("集成")
        .Checkbox($"Artisan 集成", () => ref C.ArtisanIntegration, "当有可领取的探险且附近有传唤铃时，自动启用 AutoRetainer 并暂停 Artisan 的运作。探险处理完毕后将启用 Artisan 并恢复其原本的工作。")

        .Section("服务器时间")
        .Checkbox("使用服务器时间而非本机时间", () => ref C.UseServerTime)

        .Section("实用工具")
        .Widget("清理幽灵雇员", (x) =>
        {
            if(ImGui.Button(x))
            {
                var i = 0;
                foreach(var d in C.OfflineData)
                {
                    i += d.RetainerData.RemoveAll(x => x.Name == "");
                }
                DuoLog.Information($"已清理 {i} 条记录");
            }
        })

        .Section("导入/导出")
        .Widget(() =>
        {
            if(ImGui.Button("导出（不含角色数据）"))
            {
                var clone = C.JSONClone();
                clone.OfflineData = null;
                clone.AdditionalData = null;
                clone.FCData = null;
                clone.SelectedRetainers = null;
                clone.Blacklist = null;
                clone.AutoLogin = "";
                Copy(EzConfig.DefaultSerializationFactory.Serialize(clone, false));
            }
            if(ImGui.Button("导入并与角色数据合并"))
            {
                try
                {
                    var c = EzConfig.DefaultSerializationFactory.Deserialize<Config>(Paste());
                    c.OfflineData = C.OfflineData;
                    c.AdditionalData = C.AdditionalData;
                    c.FCData = C.FCData;
                    c.SelectedRetainers = C.SelectedRetainers;
                    c.Blacklist = C.Blacklist;
                    c.AutoLogin = C.AutoLogin;
                    if(c.GetType().GetFieldPropertyUnions().Any(x => x.GetValue(c) == null)) throw new NullReferenceException();
                    EzConfig.SaveConfiguration(C, $"Backup_{DateTimeOffset.Now.ToUnixTimeMilliseconds()}.json");
                    P.SetConfig(c);
                }
                catch(Exception e)
                {
                    e.LogDuo();
                }
            }
        });
}
