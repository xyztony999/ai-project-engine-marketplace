// 状态与操作（第二期，11-design-p2.md §4.5；OpsSection.vue:16-54 逐函数平移）：doctor / check / off / sync。
// run(kind)：① off 先弹确认对话框，取消则什么也不做；② 清就地错误，进行中=四钮一起禁用 + 转圈；
//           ③ 成功：报告标题 = 「{kind} · {路径}」，报告面板显示，RequestRefresh（doctor / check 是只读的，
//              但 Vue 也刷新总览——界面即自愈，照做）；off 发 ActivationOff；④ 失败：就地红字 + 错误消息条同文；
//           ⑤ 报告面板里做了修复：面板换成修复返回的新报告，再 RequestRefresh(Overview)（OpsSection.vue:34-37）。
// 报告类载荷是弱契约（JsonElement），形态判定与渲染都在 Views/Controls/ReportPanel。
namespace EngineGuiWinUI;

using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

/// <summary>状态与操作分区的可回放状态：开着的报告及其种类（标题 = 「种类 · 路径」，路径随总览行更新）。</summary>
public sealed record OpsSectionState(JsonElement? Report, string? Kind);

public sealed partial class OpsSection : UserControl, IProjectSection
{
    public string SectionId => "ops";
    public FrameworkElement? AnchorTarget => Box.TitleElement;

    private IDetailSectionHost? _host;
    private string _projectId = "";
    private string _root = "";
    private string? _kind;       // 当前开着的报告是哪个动作
    private bool _busy;
    private bool _alive = true;

    public OpsSection()
    {
        InitializeComponent();
        Box.Title = S("Ops.Title");
        UnreadableText.Text = S("Ops.Unreadable");
        DoctorBtn.Content = "doctor"; // 命令名字面量（OpsSection.vue:47-50；不是文案）
        CheckBtn.Content = "check";
        OffBtn.Content = "off";
        SyncBtn.Content = "sync";
        Report.IdPrefix = "Ops"; // 普通属性，代码侧赋（先于任何报告渲染）
        Report.CloseRequested += () => Report.SetReport(null); // 关闭报告：面板从树上消失
        Report.Fixed += _ => _host?.RequestRefresh(ProjectChange.Overview); // 修复落盘：重拉总览
        Unloaded += (_, _) => _alive = false;
        Loaded += (_, _) => _alive = true;
    }

    public void Init(IDetailSectionHost host, string projectId, object? restoredState)
    {
        _host = host;
        _projectId = projectId ?? "";
        Report.ProjectId = _projectId;
        Report.ShowMsg = host.ShowMsg; // 修复成功 / 失败的消息由面板发，经宿主落到页面消息条
        if (restoredState is OpsSectionState state)
        {
            _kind = state.Kind;
            Report.SetReport(state.Report); // 标题里的路径等 SetRow 带来总览行后再补
        }
    }

    public void SetRow(ProjectOverviewRow? row, ProjectChange reason)
    {
        if (row == null) return;
        _root = row.Root ?? "";
        var unreadable = row.IsError;
        UnreadableText.Visibility = unreadable ? Visibility.Visible : Visibility.Collapsed;
        ActionsPanel.Visibility = unreadable ? Visibility.Collapsed : Visibility.Visible;
        Report.Visibility = unreadable ? Visibility.Collapsed : Visibility.Visible; // 不可读时本区只有一行提示
        // 只更新不可读态与报告标题里的路径
        if (_kind != null && Report.Report != null) Report.Title = S("Ops.ReportTitle", _kind, _root);
    }

    public object? CaptureState() => new OpsSectionState(Report.Report, _kind);

    // ---- run(kind) ----

    private async void OnRunClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string kind }) return;
        await RunAsync(kind);
    }

    private async Task RunAsync(string kind)
    {
        if (_busy || _host == null) return;
        if (kind == "off")
        {
            // 确认对话框：取消 / Esc / 弹出失败都 → 什么也不做
            var confirmed = await ConfirmDialog.ConfirmAsync(XamlRoot, S("Ops.OffConfirmTitle"), S("Ops.OffConfirmMsg", _root), S("Ops.OffConfirmBtn"));
            if (!confirmed || !_alive || _host == null) return;
        }
        if (_busy) return;

        _busy = true;
        ErrText.Visibility = Visibility.Collapsed;
        UpdateBusy();
        try
        {
            var report = await Services.Api.PostProjectActionAsync(_projectId, kind);
            if (!_alive) return; // 页面已离开：过期响应丢弃
            _kind = kind;
            Report.ProjectId = _projectId;
            Report.Title = S("Ops.ReportTitle", kind, _root);
            Report.SetReport(report);
            _host.RequestRefresh(kind == "off" ? ProjectChange.ActivationOff : ProjectChange.Overview);
        }
        catch (Exception e)
        {
            if (!_alive) return;
            // 就地显示（如 check 无激活 profile 被拒）——顶栏消息离按钮太远，形同无反馈；两处同文
            var msg = S("Ops.KindFailed", kind, FailureText.Short(e, $"状态与操作 {kind} 失败")); // i18n-ignore: 诊断日志（不上屏）
            ErrText.Text = msg;
            ErrText.Visibility = Visibility.Visible;
            _host.ShowMsg(InfoBarSeverity.Error, msg);
        }
        finally
        {
            _busy = false;
            UpdateBusy();
        }
    }

    // 进行中：四个按钮一起禁用、OpsBusy 显示
    private void UpdateBusy()
    {
        DoctorBtn.IsEnabled = CheckBtn.IsEnabled = OffBtn.IsEnabled = SyncBtn.IsEnabled = !_busy;
        Busy.Visibility = _busy ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
