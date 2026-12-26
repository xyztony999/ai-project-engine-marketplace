// 技术栈详情页（第五期 14-design-p5.md §4.2 / D-P5-3 / D-P5-4；engine-stack-market D-SM-13 改造）。
// 编排在本类（形态同文档分区 DocsSection：界面装配就近、纯投影在 VM / StackFileProjection）。
// 取数（D-P5-3）：并行两个请求——GetStacksAsync（清单摘要：标题/分层/环境变量/资产计数/作者/版本/来源）
// 与 GetStackAsync(name)（详情：files/usedBy/source/editable/dir/...），互不阻塞；详情 404 = 不存在态；
// 其余失败 = 分区失败态 + 服务端短句（引擎不可用附去设置链接）。
// 文件查看编辑（D-SM-13.1/2）：始终创建 FileViewPane（IdPrefix=StackDetailFile，宿主管树/读/存）+
// MarkdownView（.md）+ 等宽只读原文（.yaml/.json）+ DocLinks（链接策略与 P3 文档分区同一份）；
// 文件读写走新栈文件端点 GET/PUT /api/stacks/:name/file（不再依赖引擎目录注册项与 docs 端点）。
// 只读/可编辑：source=local 的 .md 可编辑（editable=true 才出「编辑」钮）；official/community/legacy 全部只读 +
// 页头下方 StackDetailReadOnlyHint。
// 删除（D-SM-13.3/4）：ConfirmDialog 二次确认（文案按 source 区分）→ POST /api/stacks/:name/remove {yes:true}；
// removed → 待显消息 + 回技术栈页；refused → Warning InfoBar + 头下阻止项目面板（链接跳项目详情）；
// 其它错误 → Error InfoBar（服务端短句；本地异常用 StackDetail.RemoveFailed 兜底）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

/// <summary>引导面板直达入口的行（组第一个文件：标签 = 文件名）。</summary>
public sealed record StackGuideBtnVm(string Label, string Full);

public sealed partial class StackDetailPage : PageBase
{
    private readonly MarkdownView _markdown = new();
    private readonly TextBlock _rawView = new()
    {
        Style = (Style)Application.Current.Resources["MonoCaptionStyle"],
        TextWrapping = TextWrapping.Wrap,
        IsTextSelectionEnabled = true,
    };
    private FileViewPane? _pane;
    private string _name = "";                   // 栈名（导航参数；无参重建经 CaptureState 回放）
    private int _seq;                            // 请求序号：页面已离开/已重建时迟到的响应不落值（D-P5-10）
    private StacksList? _list;
    private StackDetail? _detail;
    private string _dir = "";                    // 本地栈目录（复制路径用；detail.dir 或 stacksDir/name）
    private string _source = "";                 // 来源：official|community|local|legacy
    private string _version = "";                // 版本（删除确认文案用）
    private string? _lastRaw;                    // 当前正文的原文（取消编辑回阅读视图用）
    private string _lastKind = "markdown";       // markdown | raw
    private bool _lastEditable;                  // 当前正文 .md 是否可编辑
    private bool _renderPending;                 // 等待 Markdown 解析与重建完成
    private string? _pendingAnchor;              // 带锚点的相对链接：先开文件，渲染完再滚（DocsSection 同款）
    private bool _removing;

    public StackDetailPage()
    {
        InitializeComponent();
        WireInfoBar(MsgBar);
        Loaded += OnPageLoaded;
    }

    // 窗口标题按页覆盖（D-P5-1 / D-WN-13.6）：gui.app.titleStackDetail 格式（栈名 — 技术栈 — 应用名）
    public override string? WindowTitle =>
        _name.Length > 0 ? S("StackDetail.WindowTitle", _name, S("Shell.WindowTitle")) : null;

    /// <summary>重建回放（D-P5-1）：语言切换等无参重建时把栈名作为参数再传入。</summary>
    public override object? CaptureState() => new StackNavState(_name);

    protected override void ApplyStrings()
    {
        BackLink.Content = S("StackDetail.Back");
        MissingText.Text = S("StackDetail.Missing");
        BackToListLink.Content = S("StackDetail.BackToList");
        TitleText.Text = _name;
        CopyPathBtn.Content = S("StackDetail.CopyPath");
        ToolTipService.SetToolTip(CopyPathBtn, S("StackDetail.CopyPath"));
        RemoveBtn.Content = S("StackDetail.RemoveBtn");
        RemoveBlockedText.Text = S("StackDetail.RemoveBlockedHint");
        ReadOnlyHint.Text = S("StackDetail.ReadOnlyHint");
        FilesBox.Title = S("StackDetail.FilesTitle");
        SettingsLink.Content = S("PageStacks.CheckEngineSettings");
        NoUsedByText.Text = S("StackDetail.NoUsedByHint");
        GuideTitle.Text = S("StackDetail.GuideTitle");
        GuideSub.Text = S("StackDetail.GuideSub");
        _pane?.ApplyButtonTexts(S("Common.Edit"), S("Common.Save"), S("Common.Saving"), S("Common.Cancel"));
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        // 带参导航（D-P5-1）：是 StackNavState → 记栈名；不是（无参且无状态可回放）→ 落「不存在」态
        if (e.Parameter is StackNavState state) _name = state.Name ?? "";
        TitleText.Text = _name;
        RefreshWindowTitle();
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        // 待显消息（新建技术栈成功、删除成功回列表的接力消息靠它；成功自动收、被拒 Warning 手动关）
        var (msg, severity) = Services.TakePendingNoticeFull();
        if (msg.Length > 0) ShowMsg(MsgBar, severity, msg, autoClose: severity != InfoBarSeverity.Warning);
        _ = LoadAsync();
    }

    // ---- 取数与页面三态 ----

    private async Task LoadAsync()
    {
        if (_name.Length == 0)
        {
            ShowMissing();
            return;
        }
        var seq = ++_seq;
        ShowLoading();
        StacksList? list = null;
        StackDetail? detail = null;
        Exception? sumErr = null;
        Exception? detErr = null;
        var summaryTask = Api.GetStacksAsync();
        var detailTask = Api.GetStackAsync(_name);
        try { list = await summaryTask; }
        catch (Exception ex) { sumErr = ex; }
        try { detail = await detailTask; }
        catch (Exception ex) { detErr = ex; }
        if (seq != _seq) return;
        _list = list;
        _detail = detail;
        // 404 = 技术栈不存在（含名字不合路由正则的 404；引擎不可用 503 不落这里）
        if (detErr is EngineApiException de && de.StatusCode == 404)
        {
            ShowMissing();
            return;
        }
        var summary = list == null ? null : StacksViewModel.Find(list, _name);
        _source = detail?.Source ?? summary?.Source ?? "";
        _version = detail?.Version ?? summary?.Version ?? "";
        _dir = !string.IsNullOrEmpty(detail?.Dir)
            ? detail!.Dir!
            : (list?.Engine?.StacksDir is { Length: > 0 } sd ? sd.TrimEnd('\\', '/') + "\\" + _name : "");
        if (detErr != null)
        {
            // 详情失败（其它）：分区失败态 + 短句；引擎不可用时附去设置链接
            var (text, _) = FailureText.Panel(detErr, "栈详情"); // i18n-ignore: 诊断日志（不上屏）
            ShowHeader(sumErr);
            ShowSectionState(text, showSettingsLink: FailureText.IsEngineDown(detErr));
            return;
        }
        ShowHeader(sumErr);
        if (sumErr != null)
        {
            var (text, _) = FailureText.Panel(sumErr, "技术栈清单"); // i18n-ignore: 诊断日志（不上屏）
            if (detail == null)
            {
                ShowSectionState(text, showSettingsLink: FailureText.IsEngineDown(sumErr));
                return;
            }
        }
        ShowFiles();
    }

    private void ShowLoading()
    {
        NormalPanel.Visibility = Visibility.Visible;
        MissingPanel.Visibility = Visibility.Collapsed;
        SetHeadParts(titleOnly: true);
        FilesBox.Visibility = Visibility.Visible;
        PaneHost.Visibility = Visibility.Collapsed;
        StateHost.Visibility = Visibility.Visible;
        SettingsLink.Visibility = Visibility.Collapsed;
        RemoveBlockedPanel.Visibility = Visibility.Collapsed;
        DetailStatePanel.Load(); // Common.Loading
    }

    private void ShowMissing()
    {
        // 不存在态：提示 + 「回技术栈列表」
        NormalPanel.Visibility = Visibility.Collapsed;
        MissingPanel.Visibility = Visibility.Visible;
        RefreshWindowTitle();
    }

    private void ShowHeader(Exception? sumErr)
    {
        NormalPanel.Visibility = Visibility.Visible;
        MissingPanel.Visibility = Visibility.Collapsed;
        var summary = _list == null ? null : StacksViewModel.Find(_list, _name);
        SetHeadParts(titleOnly: summary == null || sumErr != null);
        // 显示名（清单里的 title，非空才显示）
        var title = summary?.Title ?? "";
        SubText.Text = title;
        SubText.Visibility = title.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        // 芯片（清单里没有本栈时不显示；与栈卡同一投影——StackCardVm.BuildChips：layers → env → assets → 作者 → 版本 → 来源）
        if (summary != null && sumErr == null)
        {
            ChipsList.ItemsSource = StackCardVm.BuildChips(summary);
            ChipsList.Visibility = Visibility.Visible;
            var showParseErr = !summary.ParseOk;
            ParseErrorText.Text = S("PageStacks.ParseFailed", summary.ParseError ?? "");
            ParseErrorText.Visibility = showParseErr ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            ChipsList.ItemsSource = null;
            ChipsList.Visibility = Visibility.Collapsed;
            ParseErrorText.Visibility = Visibility.Collapsed;
        }
        // 复制钮只在拿到本地栈目录时显示
        CopyPathBtn.Visibility = _dir.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        // 删除钮：详情到达且非 legacy（旧版内置栈不在本地库，无从删除）
        RemoveBtn.Visibility = _detail != null && _source != "legacy" ? Visibility.Visible : Visibility.Collapsed;
        RemoveBtn.IsEnabled = !_removing;
        // 只读提示：官方/社区/旧版内置全部只读（source != local）
        ReadOnlyHint.Visibility = _detail != null && _source != "local" ? Visibility.Visible : Visibility.Collapsed;
        // 使用方行：清单失败（头部只显示栈名）时不显示
        if (summary != null && sumErr == null) ShowUsedBy();
        else
        {
            UsedByRow.Visibility = Visibility.Collapsed;
            NoUsedByText.Visibility = Visibility.Collapsed;
        }
        RefreshWindowTitle();
    }

    private void SetHeadParts(bool titleOnly)
    {
        if (titleOnly)
        {
            SubText.Visibility = Visibility.Collapsed;
            ChipsList.Visibility = Visibility.Collapsed;
            ParseErrorText.Visibility = Visibility.Collapsed;
            UsedByRow.Visibility = Visibility.Collapsed;
            NoUsedByText.Visibility = Visibility.Collapsed;
            CopyPathBtn.Visibility = Visibility.Collapsed;
            RemoveBtn.Visibility = Visibility.Collapsed;
            ReadOnlyHint.Visibility = Visibility.Collapsed;
        }
    }

    // 使用方行（详情请求回来之前这一行不显示；usedBy 为空给提示）
    private void ShowUsedBy()
    {
        var usedBy = _detail?.UsedBy ?? new List<StackUsedBy>();
        if (usedBy.Count > 0)
        {
            UsedByText.Text = S("StackDetail.UsedByLine", usedBy.Count);
            UsedByList.ItemsSource = usedBy.Select(UsedByVm.Link).ToList();
            UsedByRow.Visibility = Visibility.Visible;
            NoUsedByText.Visibility = Visibility.Collapsed;
        }
        else
        {
            UsedByRow.Visibility = Visibility.Collapsed;
            NoUsedByText.Visibility = Visibility.Visible;
        }
    }

    private void ShowSectionState(string text, bool showSettingsLink)
    {
        NormalPanel.Visibility = Visibility.Visible;
        MissingPanel.Visibility = Visibility.Collapsed;
        FilesBox.Visibility = Visibility.Visible;
        PaneHost.Visibility = Visibility.Collapsed;
        StateHost.Visibility = Visibility.Visible;
        DetailStatePanel.Fail(text);
        SettingsLink.Visibility = showSettingsLink ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---- 资产文件分区（D-SM-13.1；始终 FileViewPane，不再依赖引擎目录注册项） ----

    private void ShowFiles()
    {
        FilesBox.Visibility = Visibility.Visible;
        StateHost.Visibility = Visibility.Collapsed;
        EnsurePane();
        PaneHost.Visibility = Visibility.Visible;
        var files = _detail?.Files ?? new List<string>();
        if (files.Count == 0)
        {
            _pane!.ShowTreeEmpty(S("Common.None"));
            ShowGuide();
            return;
        }
        _pane!.TreeItems = StackFileProjection.TreeData(files);
        ShowGuide();
    }

    private void EnsurePane()
    {
        if (_pane != null) return;
        var pane = new FileViewPane
        {
            IdPrefix = "StackDetailFile",
            TreeWidth = 280,       // Vue styles.css:625 左栏 280
            ViewMaxHeight = 420,   // Vue styles.css:629 限高
            ConfirmDiscard = true, // 取消编辑要确认（文案沿用 P3 的 Docs.Discard*）
        };
        pane.DiscardDialogTexts = (S("Docs.DiscardTitle"), S("Docs.DiscardMsg"), S("Docs.DiscardBtn"));
        pane.ApplyButtonTexts(S("Common.Edit"), S("Common.Save"), S("Common.Saving"), S("Common.Cancel"));
        pane.Content = _markdown;
        _markdown.IdPrefix = "StackDetailFile";
        _markdown.LinkRequested += OnMarkdownLink;
        _markdown.RenderCompleted += OnMarkdownRendered;
        pane.FileClick += OnPaneFileClick;
        pane.EditClick += OnPaneEditClick;
        pane.SaveClick += OnPaneSaveClick;
        pane.CancelClick += OnPaneCancelClick;
        _pane = pane;
        PaneHost.Content = pane;
    }

    // 引导面板（未选文件）：标题 + 说明 + 直达钮行（每组第一个文件，最多 6 个）。
    // 面板本体在页面 XAML（GuidePanel，页面树里常 Collapsed）——挂进 FileViewPane 正文区时先从页面树
    // 摘下来（WinUI 不允许带父元素再挂到新父级：「Element is already the child of another element」）；
    // 已挂在本面板正文区时不重复赋值。钮行是数据条目 + 模板，重赋 ItemsSource 安全。
    private void ShowGuide()
    {
        if (_pane == null) return;
        var files = _detail?.Files ?? new List<string>();
        GuideBtns.ItemsSource = StackFileProjection.GuideEntries(files)
            .Select(e => new StackGuideBtnVm(e.Label, e.Full))
            .ToList();
        if (!ReferenceEquals(_pane.Content, GuidePanel))
        {
            DetachFromParent(GuidePanel, FilesHost);
            GuidePanel.Visibility = Visibility.Visible;
            _pane.Content = GuidePanel; // 从页面树搬进面板正文区（未选文件的引导）
        }
        _pane.ShowReading();
        _pane.ScrollContentToTop();
    }

    // 把 XAML 声明的元素从当前父级摘下（Panel / ContentControl / Border 三种父级形态都处理）；
    // 分区模板尚未应用时 el.Parent 可能为 null 但元素仍在宿主 Grid.Children 里——一并摘除（engine-stack-market 实证）
    private static void DetachFromParent(FrameworkElement el, Panel fallbackHost)
    {
        switch (el.Parent)
        {
            case Panel p: p.Children.Remove(el); break;
            case ContentControl cc: cc.Content = null; break;
            case Border b: b.Child = null; break;
        }
        if (fallbackHost.Children.Contains(el)) fallbackHost.Children.Remove(el);
    }

    // ---- 打开 / 编辑 / 保存（面板不发消息，反馈全由本页发——D-P3-6 契约） ----

    private async void OnPaneFileClick(string path)
    {
        try { await OpenFileAsync(path); }
        catch (Exception ex) { FailureText.LogUnexpected(ex, $"打开栈文件失败（{path}）"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // 引导面板直达钮（Tag 带完整路径：x:Bind 模板根不设 DataContext，README 布局约定）
    private async void OnGuideBtnClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is not Button { Tag: string path } || path.Length == 0) return;
            await OpenFileAsync(path);
        }
        catch (Exception ex) { FailureText.LogUnexpected(ex, "引导面板打开文件失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    private async Task OpenFileAsync(string path, string? anchor = null)
    {
        if (_pane == null) return;
        var seq = ++_seq;
        _pane.ActivePath = path;
        _pane.ExitEdit(); // 打开文件重置编辑态（DocsSection 同款）
        _lastRaw = null;
        _lastKind = "markdown";
        _lastEditable = false;
        _renderPending = false;
        _pendingAnchor = anchor;
        // 「编辑」是当前文件读结果的属性：读完成前先摘掉上一文件的钮
        _pane.CanEdit = false;
        _pane.Content = _markdown;
        _pane.ShowContentLoading();
        StackFileContent? file = null;
        Exception? err = null;
        try { file = await Api.GetStackFileAsync(_name, path); }
        catch (Exception ex) { err = ex; }
        if (seq != _seq) return;
        if (err != null)
        {
            // 读失败：内容区显示服务端短句（「只支持 .md/.yaml/.json」「ENOENT」是普通错误，不进引擎不可用态）
            var (text, _) = FailureText.Panel(err, $"读取栈文件（{path}）"); // i18n-ignore: 诊断日志（不上屏）
            _pane.ShowContentFailed(text);
            return;
        }
        ShowFileRaw(file!);
    }

    private void ShowFileRaw(StackFileContent file)
    {
        _lastRaw = file.Raw ?? "";
        _lastKind = file.Kind ?? "markdown";
        _lastEditable = _lastKind == "markdown" && file.Editable;
        ShowCachedContent();
    }

    // 把 _lastRaw/_lastKind/_lastEditable 呈现到面板（首次读成功与取消编辑回阅读态共用）
    private void ShowCachedContent()
    {
        if (_pane == null || _lastRaw == null)
        {
            ShowGuide();
            return;
        }
        if (_lastKind == "raw")
        {
            // yaml/json：等宽原文只读，无编辑钮
            _rawView.Text = _lastRaw;
            _pane.Content = _rawView;
            _pane.CanEdit = false;
            _pane.ShowReading();
            ScrollSettled();
            return;
        }
        _pane.Content = _markdown;
        _pane.CanEdit = _lastEditable; // 读成功且 editable 才有「编辑」钮
        if (_markdown.Markdown == _lastRaw)
        {
            _pane.ShowReading();
            ScrollSettled();
            return;
        }
        _renderPending = true;
        _pane.ShowContentLoading(); // 解析完成前保持加载态
        _markdown.Markdown = _lastRaw;
    }

    private void OnMarkdownRendered()
    {
        if (!_renderPending) return;
        _renderPending = false;
        _pane?.ShowReading();
        ScrollSettled();
    }

    // 正文就绪后的滚动：带锚点滚到锚点（渲染完成才能定位），否则回顶部
    private void ScrollSettled()
    {
        if (_pane == null) return;
        var anchor = _pendingAnchor;
        _pendingAnchor = null;
        if (anchor != null) _markdown.ScrollToAnchor(anchor);
        else _pane.ScrollContentToTop();
    }

    // 点「编辑」：重新取一次原文（拿磁盘上的最新内容）；只有 .md 且 editable 才进编辑态
    private async void OnPaneEditClick()
    {
        try
        {
            var path = _pane?.ActivePath ?? "";
            if (path.Length == 0) return;
            var seq = ++_seq;
            StackFileContent? file = null;
            Exception? err = null;
            try { file = await Api.GetStackFileAsync(_name, path); }
            catch (Exception ex) { err = ex; }
            if (seq != _seq) return;
            if (err != null)
            {
                var (text, _) = FailureText.Panel(err, "进编辑读取栈文件"); // i18n-ignore: 诊断日志（不上屏）
                ShowMsg(MsgBar, InfoBarSeverity.Error, text);
                return;
            }
            if ((file!.Kind ?? "markdown") != "markdown" || !file.Editable) return;
            _pane!.EnterEdit(file.Raw ?? "");
        }
        catch (Exception e) { FailureText.LogUnexpected(e, "进编辑失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // 保存：成功发 Common.Saved（4 秒自动收）并重读；失败错误条原样短句、留在编辑态内容不丢
    private async void OnPaneSaveClick()
    {
        try
        {
            var path = _pane?.ActivePath ?? "";
            if (path.Length == 0 || _pane!.IsSaving) return;
            _pane.IsSaving = true;
            Exception? err = null;
            try { await Api.SaveStackFileAsync(_name, path, _pane.EditText); }
            catch (Exception ex) { err = ex; }
            _pane.IsSaving = false;
            if (err is EngineApiException { Local: true } contract)
            {
                FailureText.LogUnexpected(contract, "保存栈文件（载荷契约）"); // i18n-ignore: 诊断日志（不上屏）
                _pane.ShowEditError(S("Docs.SaveFailed")); // 非服务端错误：兜底人话（P3 同口径）
                return;
            }
            if (err != null)
            {
                var (text, _) = FailureText.Panel(err, "保存栈文件"); // i18n-ignore: 诊断日志（不上屏）
                _pane.ShowEditError(text); // 服务端短句原样；留在编辑态
                return;
            }
            ShowMsg(MsgBar, InfoBarSeverity.Success, S("Common.Saved"), autoClose: true);
            await OpenFileAsync(path);
        }
        catch (Exception e) { FailureText.LogUnexpected(e, "保存流程失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // 取消：面板已做过未保存确认（改过才弹）；退编辑态回阅读视图，正文是上次保存的内容
    private void OnPaneCancelClick()
    {
        _pane!.ExitEdit();
        ShowCachedContent();
    }

    // ---- 正文里的链接（与 P3 文档分区同一份策略，D-P3-5 第 6 条 / 14-design-p5.md §4.2） ----
    private void OnMarkdownLink(object? sender, MarkdownLinkEventArgs e)
    {
        try
        {
            var href = e.Href;
            if (href.Length == 0) return;
            // 页内锚点：文档内找自动标识相同的标题滚到视口（找不到不动）
            if (href[0] == '#' && !href.StartsWith("#/"))
            {
                _markdown.ScrollToAnchor(href[1..]);
                return;
            }
            if (href.StartsWith("#/")) return;
            // 路由形态链接：不处理（原生没有 hash 路由）；非白名单协议样式目标：渲染层已按普通文字呈现
            if (NativeLauncher.IsSchemeStyleButDisallowed(href)) return;
            if (NativeLauncher.IsAllowedScheme(href))
            {
                _ = NativeLauncher.OpenAsync(href); // 只放行 http/https/mailto；打不开静默
                return;
            }
            // 相对链接：DocLinks.Resolve 解析成逻辑路径（P3 的唯一实现，不抄第二份）
            var fromPath = _pane?.ActivePath ?? "";
            var target = DocLinks.Resolve(fromPath, href);
            if (target == null)
            {
                ShowMsg(MsgBar, InfoBarSeverity.Error, S("Docs.LinkEscapes", href)); // 越出项目根：手动关
                return;
            }
            if (!target.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            {
                ShowMsg(MsgBar, InfoBarSeverity.Warning, S("Docs.NotMarkdown", target), autoClose: true); // 非 .md：4 秒自动收
                return;
            }
            var hash = href.IndexOf('#');
            _ = OpenFileAsync(target, hash >= 0 ? href[(hash + 1)..] : null); // 当作点了那个文件项（同一面板打开）
        }
        catch (Exception ex) { FailureText.LogUnexpected(ex, $"链接点击失败（{e.Href}）"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // ---- 复制本地栈目录 / 删除 / 导航 ----

    private void OnCopyPathClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_dir.Length == 0) return;
            if (NativeClipboard.TrySetText(_dir, out var error))
                ShowMsg(MsgBar, InfoBarSeverity.Success, S("StackDetail.Copied"), autoClose: true);
            else
                ShowMsg(MsgBar, InfoBarSeverity.Error, S("StackDetail.CopyFailed", error ?? ""));
        }
        catch (Exception ex) { FailureText.LogUnexpected(ex, "复制栈目录路径失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // 删除（D-SM-13.3/4）：确认框文案区分官方/社区（含版本、可从广场重装）与本地自建（不可恢复）
    private async void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (_removing || _detail == null) return;
        var root = XamlRoot;
        if (root == null) return;
        var name = _name;
        var message = _source == "local"
            ? S("StackDetail.RemoveConfirmLocal", name)
            : S("StackDetail.RemoveConfirmOfficial", name, _version);
        var confirmed = await ConfirmDialog.ConfirmAsync(root, S("StackDetail.RemoveTitle"), message, S("StackDetail.RemoveBtn"));
        if (!confirmed) return; // 取消 / Esc：不做事
        _removing = true;
        RemoveBtn.IsEnabled = false;
        try
        {
            var r = await Api.RemoveStackAsync(name);
            if (r.Status == "removed")
            {
                Services.SetPendingNotice(S("StackDetail.RemoveToast", name));
                Services.Window?.NavigateToTag(NavigationRegistry.StacksTag);
                return;
            }
            if (r.Status == "refused")
            {
                // 被项目引用：Warning InfoBar（手动关）+ 头下阻止项目面板；不跳走、栈仍在
                var projects = r.Projects ?? new List<StackRemoveProject>();
                ShowMsg(MsgBar, InfoBarSeverity.Warning, S("StackDetail.RemoveBlockedMsg", name, projects.Count));
                ShowRemoveBlocked(projects);
                return;
            }
            ShowMsg(MsgBar, InfoBarSeverity.Error, S("StackDetail.RemoveFailed"));
        }
        catch (Exception ex)
        {
            if (ex is EngineApiException { Local: false } ae)
            {
                ServerHost.Log($"删除技术栈（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
                ShowMsg(MsgBar, InfoBarSeverity.Error, ae.Message);
            }
            else
            {
                FailureText.LogUnexpected(ex, "删除技术栈失败"); // i18n-ignore: 诊断日志（不上屏）
                ShowMsg(MsgBar, InfoBarSeverity.Error, S("StackDetail.RemoveFailed"));
            }
        }
        finally
        {
            _removing = false;
            RemoveBtn.IsEnabled = true;
        }
    }

    private void ShowRemoveBlocked(List<StackRemoveProject> projects)
    {
        RemoveBlockedText.Text = S("StackDetail.RemoveBlockedHint");
        RemoveBlockedLinks.ItemsSource = projects
            .Select(p => UsedByVm.Link(new StackUsedBy(p.Id ?? "", p.Root ?? "", p.Note)))
            .ToList();
        RemoveBlockedPanel.Visibility = Visibility.Visible;
    }

    // 被拒面板里的项目链接 → 项目详情（解除关联后回来重进详情即可删）
    private void OnRemoveBlockedClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string id } || id.Length == 0) return;
        Services.Window?.NavigateToProject(new ProjectNavState(id));
    }

    private void OnBackClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToTag(NavigationRegistry.StacksTag);

    private void OnBackToListClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToTag(NavigationRegistry.StacksTag);

    private void OnSettingsClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToTag(NavigationRegistry.SettingsTag);

    // 使用方链接 → 项目详情（P2 的带参入口）
    private void OnUsedByClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string id } || id.Length == 0) return;
        Services.Window?.NavigateToProject(new ProjectNavState(id));
    }
}
