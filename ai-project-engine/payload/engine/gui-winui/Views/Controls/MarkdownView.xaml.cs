// Markdown 渲染面（第三期跨期复用件，12-design-p3.md D-P3-4 / D-WN-16）：输入 Markdown 原文（raw=1 的 raw），
// 不消费服务端的 html；Markdig 解析（本文件）→ XAML 元素（MarkdownView.Render.cs）。
// 公开面（P5 只能加可选成员，D-WN-16 冻结规则）：
//   Markdown        依赖属性：Markdown 原文；赋值即触发后台解析 + 界面重建（带版本号，新结果到就丢旧的）
//   IdPrefix        根元素 AutomationId 前缀（文档分区传 "Docs" → 根 Id = DocsMarkdown）
//   LinkRequested   链接点击上抛：点击不自处，href 原样交给宿主（协议过滤/锚点/相对解析都是宿主的事，D-P3-5 第 6 条）
//   RenderCompleted 解析与重建完成（宿主用它把「加载中」切到正文——大文档解析可见期不闪空）
//   RenderFailed    本轮渲染失败（解析/构建异常，13 节验收问题一）：宿主把正文区切成失败态，不留白
//   LastRenderFailed 最近一轮渲染（当前 Markdown 值）是否失败——同一篇重开的「无需重新解析」短路必须排除失败结果
//   ScrollToAnchor  把指定自动标识的标题滚入视口（页内锚点；找不到不动）
// 控件自己不滚动，滚动由宿主给（D-WN-16 契约）。
// 解析线程：Task.Run + 版本号（D-WN-15.7）；一条静态管线、lock 串行执行（D-P3-4 第 4 条）。
namespace EngineGuiWinUI;

using Markdig;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

/// <summary>链接点击事件参数：href 是 Markdown 原文里的目标（未解析）。</summary>
public sealed class MarkdownLinkEventArgs : EventArgs
{
    public MarkdownLinkEventArgs(string href) => Href = href;
    public string Href { get; }
}

public sealed partial class MarkdownView : UserControl
{
    // 解析管线（静态一份，lock 串行——D-P3-4）；扩展只开五个：管道表格、自动标题标识（GitHub 风格，页内锚点用）、
    // YAML front matter、删除线、任务列表。其余不开（裸网址自动链接、脚注等）；不开 UsePreciseSourceLocation。
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
        .UseYamlFrontMatter()
        .UseEmphasisExtras(Markdig.Extensions.EmphasisExtras.EmphasisExtraOptions.Strikethrough)
        .UseTaskLists()
        .Build();

    private static readonly object ParseGate = new();

    private int _renderVer;          // 解析结果版本：快速换文档时旧结果到就丢（D-WN-15.6 的渲染侧对偶）
    private readonly Dictionary<string, int> _anchorIndex = new(StringComparer.Ordinal);          // 自动标识 → 块序号
    private readonly Dictionary<string, int> _anchorIndexLower = new(StringComparer.OrdinalIgnoreCase);

    public MarkdownView()
    {
        InitializeComponent();
        ApplyId();
    }

    // ---- 公开面 ----

    private string _idPrefix = "";
    /// <summary>根元素 AutomationId 前缀（文档分区传 Docs，P5 传 StackDetailFile；根 Id = {IdPrefix}Markdown）。</summary>
    public string IdPrefix
    {
        get => _idPrefix;
        set { _idPrefix = value ?? ""; ApplyId(); }
    }

    private void ApplyId() => AutomationProperties.SetAutomationId(this, _idPrefix + "Markdown");

    // UserControl 缺省没有自动化对等项——{IdPrefix}Markdown 要能按 AutomationId 查到（AutomationContainer.cs 头注）
    protected override AutomationPeer OnCreateAutomationPeer() => new ContainerAutomationPeer(this);

    public static readonly DependencyProperty MarkdownProperty = DependencyProperty.Register(
        nameof(Markdown), typeof(string), typeof(MarkdownView), new PropertyMetadata("", OnMarkdownChanged));

    /// <summary>Markdown 原文。</summary>
    public string Markdown
    {
        get => (string)GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value ?? "");
    }

    /// <summary>链接点击上抛（href 未解析，宿主决定锚点 / 外链 / 相对解析）。</summary>
    public event EventHandler<MarkdownLinkEventArgs>? LinkRequested;

    private void RaiseLinkRequested(string href) => LinkRequested?.Invoke(this, new MarkdownLinkEventArgs(href));

    /// <summary>一轮解析 + 元素重建完成（文档为空/解析失败也会触发，便于宿主收加载态）。</summary>
    public event Action? RenderCompleted;

    /// <summary>本轮渲染失败（解析或元素构建抛了异常）：宿主把正文区切成失败态，不留白（13 节验收问题一）。
    /// 渲染成功的收尾仍由 RenderCompleted 承担；失败时两个事件都会发，RenderFailed 在前。</summary>
    public event Action? RenderFailed;

    /// <summary>最近一轮渲染（当前 Markdown 值）是否失败。同一篇重开时的「无需重新解析」短路必须排除
    /// 失败结果——失败那轮的元素已被清空，短路会把「阅读态」盖在一块空控件上。</summary>
    public bool LastRenderFailed { get; private set; }

    /// <summary>把指定自动标识的标题滚入视口（页内锚点，D-P3-5 第 6 条）：标识精确匹配、大小写不敏感再试一次；
    /// 找不到不动。锚点滚动的完整体验（视口外远跳的估算回退）见 Render.cs 的 TryBringIntoView。</summary>
    public void ScrollToAnchor(string anchorId)
    {
        if (anchorId.Length == 0) return;
        var idx = _anchorIndex.TryGetValue(anchorId, out var i) ? i
            : _anchorIndexLower.TryGetValue(anchorId, out var j) ? j : -1;
        if (idx < 0) return;
        TryBringIntoView(idx);
    }

    // ---- 解析（后台）与重建（UI 线程） ----

    private static void OnMarkdownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((MarkdownView)d).RenderAsync();

    private async void RenderAsync()
    {
        var raw = Markdown;
        var ver = ++_renderVer;
        Markdig.Syntax.MarkdownDocument? doc = null;
        Exception? parseError = null;
        if (raw.Length > 0)
        {
            try
            {
                doc = await Task.Run(() =>
                {
                    lock (ParseGate) // 一条静态管线、串行执行（D-P3-4 第 4 条）
                    {
                        return Markdig.Markdown.Parse(raw, Pipeline);
                    }
                });
            }
            catch (Exception e)
            {
                // Markdig 解析按理不抛；真抛了不得静默——留痕，界面按失败态处理
                parseError = e;
            }
        }
        if (ver != _renderVer || raw != Markdown) return; // 已被新文档取代：丢弃
        if (parseError != null)
        {
            // 解析失败不再按空文档静默收场：正文区给失败态（13 节验收问题一）。过期结果已被上面的 guard 丢弃。
            FailureText.LogUnexpected(parseError, "Markdown 解析失败"); // i18n-ignore: 诊断日志（不上屏）
            LastRenderFailed = true;
            RenderFailed?.Invoke();
            RenderCompleted?.Invoke();
            return;
        }
        try
        {
            BuildBlocks(doc);
            LastRenderFailed = false;
        }
        catch (Exception e)
        {
            // 渲染失败不得打穿应用（async void 无人接异常）：留痕 + 清场 + 正文区换失败态（不得静默留白）
            FailureText.LogUnexpected(e, "Markdown 元素构建失败"); // i18n-ignore: 诊断日志（不上屏）
            _blocksOut.Clear();
            _textGroup = null;
            _anchorIndex.Clear();
            _anchorIndexLower.Clear();
            Blocks.Children.Clear();
            LastRenderFailed = true;
            RenderFailed?.Invoke();
        }
        if (_blocksOut.Count == 0 && raw.Length > 0)
            ServerHost.Log($"Markdown 渲染结果为空（原文 {raw.Length} 字符）——正常只对空文档发生，出现即为异常"); // 诊断留痕
        RenderCompleted?.Invoke();
    }
}
