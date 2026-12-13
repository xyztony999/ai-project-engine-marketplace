// 历史（第二期，11-design-p2.md §4.8；HistorySection.vue 逐函数平移）：六类写操作（wizard/activate/off/sync/fix/doc-edit）
// 倒序时间线。数据 GET .../history?limit=n（数组，新的在前；元素 {ts, action, combo, result, summary, detail} 是弱契约——
// 落盘的旧行可能是更早的格式，一律 JsonRead 容错读）。
// · 时间：UTC ISO → 本地时区 + 界面语言短格式（Infrastructure/LocalTime.cs；不要直接截 UTC 串——Vue 修过的 8 小时偏差）。
// · 动作芯片：孵化 / 激活 = 绿；摘除 / 修复 = 琥珀；同步 / 改文档 / 其它 = 灰；悬停 = action 原码；不认识的动作直接显示原码。
// · 旧格式摘要改写（HistorySection.vue:32-36，PlainSummary）。
// · 展开更多：条目数 ≥ 当前 limit 时出现（limit 是 20 给 50，否则给 200）；初次取 20 条。
// · 与 Vue 的差异：每次 SetRow 都重取（保留当前 limit，不保留展开行——页内写操作之后历史自动跟上，V-2）；
//   取数失败显示失败态（Vue 按空列表显示，V-4）。history 不依赖引擎，不可读行照常取。
namespace EngineGuiWinUI;

using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

/// <summary>历史分区的可回放状态：当前的取数条数上限。</summary>
public sealed record HistorySectionState(int Limit);

/// <summary>历史行（只读投影）：时间 / 动作芯片 / 摘要 / 展开内容。行内元素不设 AutomationId，按各自文本找。</summary>
public sealed class HistoryRowVm
{
    public int Index { get; init; }
    public string Time { get; init; } = "";
    public ChipVm Action { get; init; } = new("", "ChipBorderStyle", "ChipPlainStyle");
    public string Summary { get; init; } = "";
    public string DetailJson { get; init; } = "";
    /// <summary>行的可读名（AutomationProperties.Name）：时间、动作、摘要依次用空格接起来，空片段跳过。</summary>
    public string AccessibleName => string.Join(" ", new[] { Time, Action.Text, Summary }.Where(part => part.Length > 0));
}

public sealed partial class HistorySection : UserControl, IProjectSection
{
    public string SectionId => "history";
    public FrameworkElement? AnchorTarget => Box.TitleElement;

    private const int FirstLimit = 20;
    private const int MidLimit = 50;
    private const int MaxLimit = 200; // 服务端单次最多给 200 条（lib/history.js）

    private IDetailSectionHost? _host;
    private string _projectId = "";
    private int _limit = FirstLimit;
    private int _loadSeq;         // 过期响应丢弃（D-WN-15.6）
    private bool _alive = true;
    private int _openIndex = -1;  // openKey 语义：同一时刻只有一行展开

    public HistorySection()
    {
        InitializeComponent();
        Box.Title = S("History.Title");
        State.Prefix = "History"; // 普通属性，代码侧赋
        Unloaded += (_, _) => { _alive = false; _loadSeq++; };
        Loaded += (_, _) => _alive = true;
    }

    public void Init(IDetailSectionHost host, string projectId, object? restoredState)
    {
        _host = host;
        _projectId = projectId ?? "";
        if (restoredState is HistorySectionState state) _limit = state.Limit;
    }

    // 每次拿到 / 重拉总览后都重取（保留当前 limit，不保留展开行）
    public void SetRow(ProjectOverviewRow? row, ProjectChange reason)
    {
        if (row == null) return;
        _ = LoadAsync();
    }

    public object? CaptureState() => new HistorySectionState(_limit);

    private async Task LoadAsync()
    {
        var seq = ++_loadSeq;
        _openIndex = -1;
        List.Visibility = Visibility.Collapsed;
        MoreBtn.Visibility = Visibility.Collapsed;
        Legend.Visibility = Visibility.Collapsed;
        State.Load();
        try
        {
            var entries = await Services.Api.GetHistoryAsync(_projectId, _limit);
            if (!_alive || seq != _loadSeq) return;
            if (entries.Count == 0)
            {
                State.Empty(S("History.Empty"));
                return;
            }
            List.ItemsSource = entries.Select((e, i) => new HistoryRowVm
            {
                Index = i,
                Time = LocalTime.Format(JsonRead.Str(e, "ts")),
                Action = ActionChip(JsonRead.Str(e, "action") ?? ""),
                Summary = PlainSummary(JsonRead.Str(e, "summary")),
                DetailJson = DetailText(e),
            }).ToList();
            List.Visibility = Visibility.Visible;
            State.State = PanelState.None; // 有条目：状态面板整块收起（否则「加载中…」会留在列表上方）
            // 展开更多：够数才出现；文字里的数 = 下一次的 limit
            MoreBtn.Content = S("History.More", _limit == FirstLimit ? MidLimit : MaxLimit);
            MoreBtn.Visibility = entries.Count >= _limit ? Visibility.Visible : Visibility.Collapsed;
            Legend.Text = S("History.Legend");
            Legend.Visibility = Visibility.Visible;
        }
        catch (Exception e)
        {
            if (!_alive || seq != _loadSeq) return;
            // 取数失败：就地失败态，不发消息条（非服务端异常已由 FailureText 记日志）
            var (text, sub) = FailureText.Panel(e, "历史取数失败"); // i18n-ignore: 诊断日志（不上屏）
            State.Fail(text, sub);
        }
    }

    // ---- 行投影 ----

    /// <summary>动作芯片：颜色按动作类别，标签是界面语言的动词，悬停保留引擎原码（HistorySection.vue:28-30）。</summary>
    private static ChipVm ActionChip(string action) => new(
        action switch
        {
            "wizard" => S("History.ActionWizard"),
            "activate" => S("History.ActionActivate"),
            "off" => S("History.ActionOff"),
            "sync" => S("History.ActionSync"),
            "fix" => S("History.ActionFix"),
            "doc-edit" => S("History.ActionDocEdit"),
            _ => action, // 不认识的动作直接显示原码
        },
        action switch { "wizard" or "activate" => "ChipOkBorderStyle", "off" or "fix" => "ChipWarnBorderStyle", _ => "ChipBorderStyle" },
        action switch { "wizard" or "activate" => "ChipOkStyle", "off" or "fix" => "ChipWarnStyle", _ => "ChipPlainStyle" },
        action);

    /// <summary>展开内容：detail 的两格缩进 JSON（JSON.stringify(e.detail, null, 2) 的对应物）；没有 detail 给空串，
    /// detail 为 null 给 "null"（与 JS 一致）。</summary>
    private static string DetailText(JsonElement entry) =>
        JsonRead.Has(entry, "detail") ? JsonRead.Pretty(JsonRead.Get(entry, "detail")) : "";

    // 兼容旧格式摘要（HistorySection.vue:32-36；server 2026-10-29 起源头直白化；已落盘的旧行按原格式改写显示）：
    //   ① 「 ⊕ […]」→「，技术栈 a、b」（方括号里按逗号拆开、去空白、用「、」连接）  ② ∅ →「（无）」
    //   ③ 结尾的「 · activated」→「 · 已生效」                                        ④ 开头的「sync · 」→「同步 · 」
    // .NET 的 ^ $ 在末尾换行前也能匹配；要写成 \A 与 \z 才等于 JS 不带 m 标志的 ^ $。
    private static readonly Regex LegacyStackJoin = new(@" ⊕ \[([^\]]*)\]", RegexOptions.Compiled);
    private static readonly Regex LegacyActivatedSuffix = new(@" · activated\z", RegexOptions.Compiled);
    private static readonly Regex LegacySyncPrefix = new(@"\Async · ", RegexOptions.Compiled);

    public static string PlainSummary(string? summary)
    {
        var text = summary ?? "";
        text = LegacyStackJoin.Replace(text, m => S("History.LegacyStackJoin",
            string.Join(S("Common.ListSeparator"), m.Groups[1].Value.Split(',').Select(x => x.Trim())))); // 清单分隔符取串（P6 §4.6-C）
        text = text.Replace("∅", S("History.LegacyNone")); // JS 的 /∅/g：全部替换
        text = LegacyActivatedSuffix.Replace(text, S("History.LegacyActivated"));
        text = LegacySyncPrefix.Replace(text, S("History.LegacySyncPrefix"));
        return text;
    }

    // ---- 展开：同一时刻只有一行展开 ----

    // 行号取自 Expander 的 Tag（x:Bind Index）：带 x:DataType 的模板根没有 DataContext，不能按 DataContext 认行
    private void OnRowExpanding(object sender, ExpanderExpandingEventArgs e)
    {
        if (sender is not Expander { Tag: int index }) return;
        var previous = _openIndex;
        _openIndex = index;
        if (previous < 0 || previous == index) return;
        if (List.TryGetElement(previous) is Expander old && old.IsExpanded) // 未实现（不在视口里）时返回 null
        {
            try { old.IsExpanded = false; }
            catch (Exception ex) { ServerHost.Log($"历史行收起失败: [{ex.GetType().Name}] {ex.Message}"); }
        }
    }

    // 展开更多：limit 是 20 给 50，否则给 200；点击把 limit 置为该数并重取
    private void OnMoreClick(object sender, RoutedEventArgs e)
    {
        _limit = _limit == FirstLimit ? MidLimit : MaxLimit;
        _ = LoadAsync();
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
