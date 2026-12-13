// 流水线条（第二期，11-design-p2.md §4.4；PipelineBar.vue:20-55 逐函数平移）：阶段点 + 当前阶段芯片 + 下一步命令复制。
// 数据 GET .../pipeline（强类型 PipelineResult）。阶段标题、状态、命令全部是服务端数据，客户端不重造。
// 四态：加载 / 失败（StatePanel，不发消息条——Vue 也不发）｜无索引（成功且 current == null：一行灰字，
//       reason == "bad-yaml" 显示「INDEX 无法解析」，否则「无流水线索引」）｜已交付 ｜ 进行中。
// 取数时机：第一次拿到非空 row 时取一次；不可读行也取（项目目录没了服务端返回无索引）；之后的刷新不重取。
// 与 Vue 的差异 V-3：Vue 把「加载中」和「取数失败」都显示成无索引行，原生分成三态。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

public sealed partial class PipelineBarSection : UserControl, IProjectSection
{
    public string SectionId => "pipeline";

    /// <summary>流水线条无标题——返回 null，页面回退到分区根元素作为锚点目标。</summary>
    public FrameworkElement? AnchorTarget => Box.TitleElement;

    private IDetailSectionHost? _host;
    private string _projectId = "";
    private bool _fetched;       // 只取一次
    private bool _loadedOk;
    private int _loadSeq;        // 过期响应丢弃（D-WN-15.6）
    private bool _alive = true;
    private string? _nextCommand;

    public PipelineBarSection()
    {
        InitializeComponent();
        CopyBtn.Content = S("Pipeline.CopyBtn");
        LabelText.Text = S("Pipeline.Label");
        State.Prefix = "Pipeline"; // 普通属性，代码侧赋
        Visibility = Visibility.Collapsed; // 拿到总览行并开始取数时才出现
        Loaded += (_, _) =>
        {
            _alive = true;
            // 取数在途时被卸载（结果已丢弃）→ 重新挂回后补取一次，不停在「加载中」
            if (_fetched && !_loadedOk && _host != null) _ = LoadAsync();
        };
        Unloaded += (_, _) => { _alive = false; _loadSeq++; };
    }

    public void Init(IDetailSectionHost host, string projectId, object? restoredState)
    {
        _host = host;
        _projectId = projectId ?? "";
    }

    public void SetRow(ProjectOverviewRow? row, ProjectChange reason)
    {
        if (row == null || _fetched) return; // 只取一次；不可读行也取
        _ = LoadAsync();
    }

    public object? CaptureState() => null; // 每次进页面重取，无可回放的状态

    private async Task LoadAsync()
    {
        _fetched = true;
        _loadedOk = false;
        var seq = ++_loadSeq;
        Visibility = Visibility.Visible;
        State.Load();
        ShowOnly(State);
        try
        {
            var pipe = await Services.Api.GetPipelineAsync(_projectId);
            if (!_alive || seq != _loadSeq) return;
            _loadedOk = true;
            Render(pipe);
        }
        catch (Exception e)
        {
            if (!_alive || seq != _loadSeq) return;
            // 取数抛错：就地失败态；不发消息条（Vue 也不发）。非服务端异常已由 FailureText 记日志
            var (text, sub) = FailureText.Panel(e, "流水线取数失败"); // i18n-ignore: 诊断日志（不上屏）
            State.Fail(text, sub);
        }
    }

    private void Render(PipelineResult pipe)
    {
        var stages = pipe.Stages ?? new List<PipelineStage>();
        var current = pipe.Current;

        if (current == null)
        {
            // 无索引 / INDEX 无法解析（界面只区分这两种；no-modules 时 current 并不为 null，不显示 reason）
            NoIndexText.Text = S("Pipeline.BarPrefix") + (pipe.Reason == "bad-yaml" ? S("Pipeline.BadYaml") : S("Pipeline.NoIndex"));
            ShowOnly(NoIndexText);
            return;
        }

        // 阶段点轨道
        Track.Children.Clear();
        foreach (var stage in stages)
        {
            var styleKey = stage.Status switch { "complete" => "DotCompleteStyle", "in_progress" => "DotProgressStyle", _ => "DotPendingStyle" };
            var icon = new FontIcon
            {
                Glyph = (stage.Status switch { "complete" => (char)0xE930, "in_progress" => (char)0xEA3B, _ => (char)0xEA3A }).ToString(),
                Style = (Style)Resources[styleKey],
            };
            // 每个点对读屏报「阶段标题 · 状态」，同时作悬停提示（PipelineBar.vue:46 的 :title 同文）
            var tip = S("Pipeline.StageTip", stage.Title, stage.Status);
            AutomationProperties.SetName(icon, tip);
            ToolTipService.SetToolTip(icon, tip);
            FrameworkElement dot = icon;
            if (stage.Id == current)
            {
                // 当前阶段外套一圈强调色圆环——不只靠颜色区分
                dot = new Border
                {
                    Style = (Style)Resources["DotRingStyle"],
                    Width = 20,
                    Height = 20,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = icon,
                };
            }
            Track.Children.Add(dot);
        }

        if (current == "delivered")
        {
            ChipHost.Content = ChipElement.Create(new ChipVm(S("Pipeline.Delivered"), "ChipOkBorderStyle", "ChipOkStyle"), new Thickness(0));
        }
        else
        {
            // currentTitle()：找不到对应阶段时显示已交付（PipelineBar.vue:20-23）
            var stageTitle = stages.FirstOrDefault(s => s.Id == current)?.Title ?? S("Pipeline.Delivered");
            var chipEl = ChipElement.Create(new ChipVm(S("Pipeline.Current", stageTitle), "ChipBorderStyle", "ChipPlainStyle"), new Thickness(0));
            AutomationProperties.SetAutomationId((FrameworkElement)chipEl.Child, "PipelineCurrent");
            ChipHost.Content = chipEl;
        }

        // 命令为空时不显示命令与复制钮（已交付时没有下一步命令）
        _nextCommand = string.IsNullOrEmpty(pipe.NextCommand) ? null : pipe.NextCommand;
        var hasCommand = _nextCommand != null;
        CommandText.Text = _nextCommand ?? "";
        CommandBox.Visibility = hasCommand ? Visibility.Visible : Visibility.Collapsed;
        CopyBtn.Visibility = hasCommand ? Visibility.Visible : Visibility.Collapsed;

        ShowOnly(Bar);
    }

    private void ShowOnly(FrameworkElement visible)
    {
        State.Visibility = ReferenceEquals(visible, State) ? Visibility.Visible : Visibility.Collapsed;
        NoIndexText.Visibility = ReferenceEquals(visible, NoIndexText) ? Visibility.Visible : Visibility.Collapsed;
        Bar.Visibility = ReferenceEquals(visible, Bar) ? Visibility.Visible : Visibility.Collapsed;
    }

    // 复制（PipelineBar.vue:25-34）：成功 → 「命令已复制」；失败（窗口不在前台等）→ 降级「请手动复制」。
    // 两种都是普通消息（Vue 的降级分支也是普通消息），4 秒自动收。
    private void OnCopyClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var cmd = _nextCommand;
        if (string.IsNullOrEmpty(cmd) || _host == null) return;
        var ok = NativeClipboard.TrySetText(cmd);
        _host.ShowMsg(InfoBarSeverity.Success, S(ok ? "Pipeline.Copied" : "Pipeline.ManualCopy", cmd), autoClose: true);
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
