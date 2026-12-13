// 文档分区（第三期，12-design-p3.md D-P3-2 / D-P3-7；DocsSection.vue 对应物）：详情页最后一个分区。
// 界面装配与编排在本类；取数与状态在 DocsSectionViewModel；树/正文/编辑在 FileViewPane（P5 复用件）；
// Markdown 渲染在 MarkdownView（P5 复用件）；相对链接解析在 DocLinks（共用一份，P5 不抄第二份）。
// 生命周期（D-P3-2）：
//   SetRow    只吃总览行。不可读行（row.Error 非空）→ 只显示不可读空态、不发任何请求；可读行 → Active/Stacks
//             快照变了才重取树（reason 一律忽略；重取树不动当前文档、引用面板与编辑框）。
//   404       文档族任一端点回 404（项目被移除）→ host.RequestRefresh(Overview)、自己不显示任何东西——
//             页面重拉总览后找不到该 id，走 P2-08「项目已不存在」流程。
//   保存成功  发 Common.Saved（4 秒自动收）并重读当前文档；不上抛 RequestRefresh（实测改文档不改总览行的
//             doctor 判定，Vue 同款——D-P3-2 第 10 条）。
//   CaptureState  DocsSectionState(ActivePath, RefsOpen)；编辑框内容、搜索词与结果、滚动位置不回放（R-11）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

/// <summary>一条搜索命中的显示行：Index=结果下标、Display=「路径:行号」（条目可读名）、Snippet=片段。</summary>
public sealed record SearchHitVm(int Index, string Display, string Snippet);

public sealed partial class DocsSection : UserControl, IProjectSection
{
    public string SectionId => "docs";
    public FrameworkElement? AnchorTarget => Box.TitleElement;

    private readonly DocsSectionViewModel _vm = new();
    private readonly MarkdownView _markdown = new();
    private IDetailSectionHost? _host;
    private DocsSectionState? _restore;    // 重建回放（Init 给一次，消费后清）
    private string? _pendingAnchor;        // 带路径加锚点的相对链接：先开文档，渲染完再滚（D-P3-5 第 6 条）
    private bool _renderPending;           // 等待 Markdown 解析与重建完成（大文档解析可见期不闪空）
    private string? _lastRaw;              // 当前正文的原文（取消编辑回阅读视图用）
    private List<SearchHit> _hits = new(); // 命中行（点击时按下标取 path）

    public DocsSection()
    {
        InitializeComponent();
        Box.Title = S("Docs.Title");
        UnreadableText.Text = S("Docs.Unreadable");
        SearchBox.PlaceholderText = S("Docs.SearchPlaceholder");
        SearchBtn.Content = S("Docs.SearchBtn");
        ToolTipService.SetToolTip(RefsBtn, S("Docs.RefsTip"));
        RefsState.Prefix = "DocsRefs";
        SearchState.Prefix = "DocsSearch";
        Pane.IdPrefix = "Docs";
        Pane.TreeWidth = 300;
        Pane.ViewMaxHeight = 560;
        Pane.ConfirmDiscard = true;
        Pane.DiscardDialogTexts = (S("Docs.DiscardTitle"), S("Docs.DiscardMsg"), S("Docs.DiscardBtn"));
        Pane.EditTip = S("Docs.EditTip");
        Pane.ApplyButtonTexts(S("Common.Edit"), S("Common.Save"), S("Common.Saving"), S("Common.Cancel"));
        Pane.Content = _markdown;
        _markdown.IdPrefix = "Docs";
        _markdown.LinkRequested += OnMarkdownLink;
        _markdown.RenderCompleted += OnMarkdownRendered;
        _markdown.RenderFailed += OnMarkdownRenderFailed;
        Pane.FileClick += OnPaneFileClick;
        Pane.EditClick += OnPaneEditClick;
        Pane.SaveClick += OnPaneSaveClick;
        Pane.CancelClick += OnPaneCancelClick;
        Pane.ShowContentPick(S("Docs.PickDoc")); // 正文未选文档
        Unloaded += (_, _) => _vm.Dispose();     // 分区卸载：在途结果作废（D-P3-3 第 5 条）
        Loaded += (_, _) => _vm.Revive();
    }

    public void Init(IDetailSectionHost host, string projectId, object? restoredState)
    {
        _host = host;
        var restored = restoredState as DocsSectionState;
        _restore = restored;
        _vm.Init(host, projectId, restored);
    }

    public object? CaptureState() => new DocsSectionState(_vm.ActivePath, _vm.RefsOpen);

    // ---- 总览行下发 ----

    public void SetRow(ProjectOverviewRow? row, ProjectChange reason)
    {
        if (row == null) return;
        if (row.IsError)
        {
            ShowUnreadable();
            return;
        }
        HideUnreadable();
        if (!_vm.TreeNeedsReload(row)) return;
        _ = LoadTreeAsync(row);
    }

    // 不可读：只这一行，工具条与两栏都不渲染，不发任何请求、没有一直转的加载态（Vue 缺口的纠错，D-P3-2 第 9 条）
    private void ShowUnreadable()
    {
        UnreadableText.Visibility = Visibility.Visible;
        Pane.Visibility = Visibility.Collapsed;
        _vm.Dispose(); // 在途结果一律作废，此后任何文档族请求都不发
    }

    private void HideUnreadable()
    {
        if (UnreadableText.Visibility != Visibility.Visible) return;
        UnreadableText.Visibility = Visibility.Collapsed;
        Pane.Visibility = Visibility.Visible;
        _vm.Revive();
    }

    // ---- 文档树 ----

    private async Task LoadTreeAsync(ProjectOverviewRow row)
    {
        try
        {
            await LoadTreeInnerAsync(row);
        }
        catch (Exception e)
        {
            // 后台链（_ =）没人接异常：留痕并给就地失败态，不打穿应用
            FailureText.LogUnexpected(e, "文档树装配失败"); // i18n-ignore: 诊断日志（不上屏）
            Pane.ShowTreeFailed(LocalizationService.GetString("Common.RequestFailed"));
        }
    }

    private async Task LoadTreeInnerAsync(ProjectOverviewRow row)
    {
        _vm.MarkTreeAttempted(row); // 发起取树时记快照：总览连发时不重复取树；失败的树也不在每次刷新时重试（Vue 取一次同口径）
        Pane.ShowTreeLoading();
        HideSearchPanel(); // 结果面板生命周期：重取树后消失（D-P3-7 第 5 条）
        var res = await _vm.LoadTreeAsync();
        if (res == null) return; // 过期/作废：静默放弃
        if (res.NotFound)
        {
            _host?.RequestRefresh(ProjectChange.Overview); // 项目已移除：交给页面（自己不显示任何东西）
            return;
        }
        if (!res.Ok)
        {
            Pane.ShowTreeFailed(res.ErrorText, res.SubText);
            return;
        }
        var sections = res.Value ?? new List<DocTreeSection>(); // Ok ⇒ 非空，防御兜底
        Pane.TreeItems = DocsSectionViewModel.BuildTreeData(sections);
        if (sections.Count == 0) Pane.ShowTreeEmpty(S("Docs.NoDocs"));

        // 回放（D-P3-2 第 7 条）：ActivePath 非空重新打开该文档（只读态），RefsOpen 展开并重取反链。
        // 编辑框内容、搜索词与结果、滚动位置不回放（页面重建粒度的固有代价）。
        var restore = _restore;
        _restore = null;
        if (restore != null && restore.ActivePath.Length > 0)
        {
            if (restore.RefsOpen) _vm.RefsOpen = true;
            await OpenDocAsync(restore.ActivePath);
        }
    }

    // ---- 打开文档 ----

    private async Task OpenDocAsync(string path, string? anchor = null)
    {
        _pendingAnchor = anchor;
        _vm.ActivePath = path;
        Pane.ActivePath = path;
        UpdateRefsButton();  // 选中文档后才出现「引用」钮
        Pane.ExitEdit();     // 打开文档重置编辑态（Vue openDoc 同款）
        _lastRaw = null;
        _renderPending = false;
        Pane.ShowContentLoading();
        if (_vm.RefsOpen) _ = LoadRefsAsync(); // 引用面板展开时随当前文档刷新（Vue 同款）

        var res = await _vm.OpenDocAsync(path);
        if (res == null) return;
        if (res.NotFound)
        {
            _host?.RequestRefresh(ProjectChange.Overview);
            return;
        }
        if (!res.Ok)
        {
            Pane.ShowContentFailed(res.ErrorText, res.SubText);
            return;
        }
        ShowMarkdownRaw(res.Value!.Raw, res.Value!.Editable); // Ok ⇒ 非空（见 DocOutcome 消费约定）
    }

    private void ShowMarkdownRaw(string raw, bool editable)
    {
        _lastRaw = raw;
        Pane.CanEdit = editable; // 读成功且 editable 才有「编辑」钮（读失败不置真）
        if (_markdown.Markdown == raw && !_markdown.LastRenderFailed)
        {
            // 同一篇（保存后内容未变重开等）：无需重新解析，直接就绪
            Pane.ShowReading();
            ScrollPendingAnchor();
            return;
        }
        _renderPending = true;
        Pane.ShowContentLoading(); // 解析完成前保持加载态（H4：先转圈后出内容）
        _markdown.Markdown = raw;
    }

    private void OnMarkdownRendered()
    {
        if (!_renderPending) return;
        _renderPending = false;
        Pane.ShowReading();
        ScrollPendingAnchor();
    }

    // 渲染失败（解析 / 元素构建异常）：正文区换失败态，不留白（13 节验收问题一的第二层——此前 catch 只写
    // 日志、RenderCompleted 照发，宿主把「阅读态」盖在一块空控件上）。异常细节在日志，界面给人话键。
    private void OnMarkdownRenderFailed()
    {
        if (!_renderPending) return;
        _renderPending = false;
        Pane.ShowContentFailed(S("Docs.RenderFailed"));
    }

    private void ScrollPendingAnchor()
    {
        if (_pendingAnchor == null) return;
        var anchor = _pendingAnchor;
        _pendingAnchor = null;
        _markdown.ScrollToAnchor(anchor);
    }

    // ---- 编辑保存 ----

    // 点「编辑」：重新取一次原文（拿磁盘上的最新内容，Vue 同款）；成功 EnterEdit；失败短句发页面消息条（§10 第 3 项纠错）
    private async void OnPaneEditClick()
    {
        try
        {
            var path = Pane.ActivePath;
            if (path.Length == 0) return;
            var res = await _vm.FetchRawAsync(path);
            if (res == null) return;
            if (res.NotFound)
            {
                _host?.RequestRefresh(ProjectChange.Overview);
                return;
            }
            if (!res.Ok)
            {
                _host?.ShowMsg(InfoBarSeverity.Error, res.ErrorText);
                return;
            }
            Pane.EnterEdit(res.Value!.Raw); // Ok ⇒ 非空
        }
        catch (Exception e) { FailureText.LogUnexpected(e, "进编辑失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // 保存：成功发 Common.Saved（4 秒自动收）并重读；失败错误条原样短句、留在编辑态内容不丢（D-P3-6 第 5 条）
    private async void OnPaneSaveClick()
    {
        try
        {
            var path = Pane.ActivePath;
            if (path.Length == 0 || Pane.IsSaving) return;
            Pane.IsSaving = true;
            var res = await _vm.SaveDocAsync(path, Pane.EditText);
            Pane.IsSaving = false;
            if (res == null) return;
            if (res.NotFound)
            {
                _host?.RequestRefresh(ProjectChange.Overview);
                return;
            }
            if (!res.Ok)
            {
                Pane.ShowEditError(res.ErrorText);
                return;
            }
            // 不上抛 RequestRefresh：实测保存不改总览行（doctor 判定不变），Vue 也只发消息并重读（D-P3-2 第 10 条）
            _host?.ShowMsg(InfoBarSeverity.Success, S("Common.Saved"), autoClose: true);
            await OpenDocAsync(path);
        }
        catch (Exception e) { FailureText.LogUnexpected(e, "保存流程失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // 取消：面板已做过未保存确认（改过才弹）；退编辑态回阅读视图，正文是上次保存的内容
    private void OnPaneCancelClick()
    {
        Pane.ExitEdit();
        if (_lastRaw != null)
        {
            if (_markdown.Markdown == _lastRaw && !_markdown.LastRenderFailed) Pane.ShowReading();
            else ShowMarkdownRaw(_lastRaw, Pane.CanEdit);
        }
        else
        {
            Pane.ShowContentPick(S("Docs.PickDoc"));
        }
    }

    private async void OnPaneFileClick(string path)
    {
        try { await OpenDocAsync(path); } // 树点击（面板已做过未保存确认）
        catch (Exception e) { FailureText.LogUnexpected(e, $"打开文档失败（{path}）"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // ---- 全文搜索 ----

    private void OnSearchBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        RunSearch(); // 回车等同点「搜索」（D-P3-7 第 1 条）
    }

    private void OnSearchClick(object sender, RoutedEventArgs e) => RunSearch();

    private async void RunSearch()
    {
        try
        {
            var q = SearchBox.Text.Trim();
            if (q.Length < 2) return; // 不足 2 字符不发请求、没有任何提示（与 Vue 一致；R-5 默认照搬）
            SearchBtn.IsEnabled = false; // 请求进行中禁用（D-P3-8 状态面表）
            DocOutcome<SearchResult>? res;
            try
            {
                res = await _vm.SearchDocsAsync(q);
            }
            finally
            {
                SearchBtn.IsEnabled = true;
            }
            if (res == null) return;
            if (res.NotFound)
            {
                _host?.RequestRefresh(ProjectChange.Overview);
                return;
            }
            if (!res.Ok)
            {
                // 搜索失败显示服务端短句（Vue 把任何错误显示成「无命中」的误导，纠错；D-P3-7 第 4 条）
                ShowSearchFailed(res.ErrorText, res.SubText);
                return;
            }
            ShowSearchHits(res.Value!); // Ok ⇒ 非空
        }
        catch (Exception e) { FailureText.LogUnexpected(e, "搜索失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    private void ShowSearchFailed(string text, string sub)
    {
        _hits = new List<SearchHit>();
        SearchState.Visibility = Visibility.Visible;
        SearchBody.Visibility = Visibility.Collapsed;
        SearchPanel.Visibility = Visibility.Visible;
        SearchState.Fail(text, sub);
    }

    private void ShowSearchHits(SearchResult result)
    {
        _hits = result.Hits ?? new List<SearchHit>();
        SearchState.Visibility = Visibility.Collapsed;
        SearchBody.Visibility = Visibility.Visible;
        SearchPanel.Visibility = Visibility.Visible;
        SearchCount.Text = _hits.Count == 0 ? S("Docs.SearchNoHits") : S("Docs.SearchHits", _hits.Count);
        HitsList.ItemsSource = _hits.Select((h, i) => new SearchHitVm(i, $"{h.Path}:{h.Line}", h.Snippet ?? "")).ToList();
    }

    private void HideSearchPanel()
    {
        _hits = new List<SearchHit>();
        SearchPanel.Visibility = Visibility.Collapsed;
        SearchState.Visibility = Visibility.Collapsed;
        SearchBody.Visibility = Visibility.Collapsed;
    }

    // 点命中：先做未保存确认，结果面板消失并打开该文档（不滚到命中行，Vue 同款）
    private async void OnHitClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is not Button { Tag: int index } || index < 0 || index >= _hits.Count) return;
            var path = _hits[index].Path; // 先取值——HideSearchPanel 会清空 _hits（实施期修正：原顺序在 await 后越界）
            if (!await Pane.ConfirmLoseEditsAsync()) return;
            HideSearchPanel();
            await OpenDocAsync(path);
        }
        catch (Exception ex) { FailureText.LogUnexpected(ex, "打开搜索命中失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // ---- 引用反链 ----

    private void OnRefsClick(object sender, RoutedEventArgs e)
    {
        if (_vm.ActivePath.Length == 0) return; // 选中文档后才有「引用」钮（防御）
        _vm.RefsOpen = !_vm.RefsOpen;
        UpdateRefsButton();
        if (_vm.RefsOpen) _ = LoadRefsAsync();
        else HideRefsPanel();
    }

    private void UpdateRefsButton()
    {
        var hasDoc = _vm.ActivePath.Length > 0;
        RefsBtn.Visibility = hasDoc ? Visibility.Visible : Visibility.Collapsed;
        if (!hasDoc) return;
        RefsBtn.Content = _vm.RefsOpen ? S("Docs.HideRefs") : S("Docs.RefsBtn"); // 展开时换名
        // 注意：代码侧 Resources[key] 只查元素自己的资源、不回退应用级（P2 实证）——安静钮样式在 App.xaml，
        // 选中态样式在本控件资源里，两处各查各的字典。
        RefsBtn.Style = (Style)(_vm.RefsOpen ? Resources["QuietButtonSelectedStyle"] : Application.Current.Resources["QuietButtonStyle"]);
    }

    private async Task LoadRefsAsync()
    {
        var path = _vm.ActivePath;
        if (path.Length == 0) return;
        RefsPanel.Visibility = Visibility.Visible;
        RefsScroll.Visibility = Visibility.Collapsed;
        RefsState.Visibility = Visibility.Visible;
        RefsState.Load(); // 加载态（Common.Loading）
        var res = await _vm.LoadRefsAsync(path);
        if (res == null) return;
        if (res.NotFound)
        {
            _host?.RequestRefresh(ProjectChange.Overview);
            return;
        }
        if (!res.Ok)
        {
            RefsState.Fail(res.ErrorText, res.SubText); // 失败显示短句
            return;
        }
        var refs = res.Value!; // Ok ⇒ 非空（见 DocOutcome 消费约定）
        RefByHead.Text = S("Docs.RefedBy", refs.RefedBy?.Count ?? 0);
        RefToHead.Text = S("Docs.RefsTo", refs.Refs?.Count ?? 0);
        FillRefColumn(RefByItems, RefByNone, refs.RefedBy);
        FillRefColumn(RefToItems, RefToNone, refs.Refs);
        RefsState.Visibility = Visibility.Collapsed;
        RefsScroll.Visibility = Visibility.Visible;
    }

    private static void FillRefColumn(ItemsRepeater list, TextBlock noneText, List<string>? paths)
    {
        var items = paths ?? new List<string>();
        list.ItemsSource = items;
        noneText.Text = LocalizationService.GetString("Common.None"); // 空列显示「无」
        noneText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void HideRefsPanel()
    {
        RefsPanel.Visibility = Visibility.Collapsed;
        RefsState.Visibility = Visibility.Collapsed;
        RefsScroll.Visibility = Visibility.Collapsed;
    }

    // 点反链条目：先做未保存确认，打开该文档；面板保持展开并随新文档刷新（OpenDocAsync 内）
    private async void OnRefItemClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is not Button { Tag: string path } || path.Length == 0) return;
            if (!await Pane.ConfirmLoseEditsAsync()) return;
            await OpenDocAsync(path);
        }
        catch (Exception ex) { FailureText.LogUnexpected(ex, "打开反链目标失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // ---- 链接策略（D-P3-5 第 6 条）----

    private void OnMarkdownLink(object? sender, MarkdownLinkEventArgs e)
    {
        var href = e.Href;
        if (href.Length == 0) return;
        // 页内锚点（# 开头、后面不是 /）：文档内找自动标识相同的标题滚到视口（找不到不动）
        if (href[0] == '#' && !href.StartsWith("#/"))
        {
            _markdown.ScrollToAnchor(href[1..]);
            return;
        }
        if (href.StartsWith("#/")) return; // 路由形态链接：不处理（原生没有 hash 路由）
        // 非白名单协议样式目标（javascript:/file:/vscode: 等）：渲染层已按普通文字呈现、到不了这里（D8 修复）——
        // 此守卫防渲染层回归：绝不能把它当相对路径解析出「非 Markdown 文档」的误导警告。
        if (NativeLauncher.IsSchemeStyleButDisallowed(href)) return;
        if (NativeLauncher.IsAllowedScheme(href))
        {
            _ = NativeLauncher.OpenAsync(href); // 只放行 http/https/mailto；打不开静默
            return;
        }
        // 相对链接：解析成项目根相对路径；越出项目根报错（手动关）、非 .md 警告（约 4 秒自动收）、否则打开
        var target = DocLinks.Resolve(_vm.ActivePath, href);
        if (target == null)
        {
            _host?.ShowMsg(InfoBarSeverity.Error, S("Docs.LinkEscapes", href));
            return;
        }
        if (!target.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
        {
            _host?.ShowMsg(InfoBarSeverity.Warning, S("Docs.NotMarkdown", target), autoClose: true);
            return;
        }
        var hash = href.IndexOf('#');
        _ = OpenDocAsync(target, hash >= 0 ? href[(hash + 1)..] : null);
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
