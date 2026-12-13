// 技术栈详情页（第五期，14-design-p5.md §4.2 / D-P5-3 / D-P5-4；StackDetailView.vue 同构）。
// 编排在本类（形态同文档分区 DocsSection：界面装配就近、纯投影在 VM / StackFileProjection）。
// 取数（D-P5-3）：并行两个请求——GetStacksAsync（清单摘要：标题/分层/环境变量/资产计数 + engine.projectId）
// 与 GetStackAsync(name)（files/usedBy），互不阻塞；404 = 不存在态；其余失败 = 分区失败态 + 服务端短句；
// 清单失败时头部只显示栈名、不显示注册钮（Vue 有一个点了没反应的注册钮——原生不照搬，出入 #4）。
// 文件查看编辑（D-P5-4）：FileViewPane（IdPrefix=StackDetailFile，宿主管树/读/存）+ MarkdownView +
// DocLinks（链接策略与 P3 文档分区同一份）；engineProjectId 为 null 时不实例化面板、不发任何读/存。
// 与 Vue 的五处出入（设计 §4.2 登记，全部不照搬 Vue 的缺口）：读失败不出「编辑」、取消编辑要确认、
// 注册成功立刻重拉清单、清单失败不显示注册钮、正文相对链接可点并在同一面板打开目标文件。
namespace EngineGuiWinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
/// <summary>引导面板直达入口的行（组第一个文件：标签 = 文件名）。</summary>
public sealed record StackGuideBtnVm(string Label, string Full);
public sealed partial class StackDetailPage : PageBase{
    private readonly MarkdownView _markdown = new();
    private FileViewPane? _pane;
              // 惰性创建：引擎目录未注册时不实例化（设计 §4.2）
                  private string _name = "";
// 栈名（导航参数；无参重建经 CaptureState 回放）
    private int _seq;
// 请求序号：页面已离开/已重建时迟到的响应不落值（D-P5-10）    
private StacksList? _list;
    private StackDetail? _detail;
    private string? _engineRoot;
    private string? _engineProjectId;
    private string? _lastRaw;
                 // 当前正文的原文（取消编辑回阅读视图用）
                     private bool _renderPending;
// 等待 Markdown 解析与重建完成（大文档解析可见期不闪空）
    private string? _pendingAnchor;
// 带锚点的相对链接：先开文件，渲染完再滚（DocsSection 同款）    
private bool _registering;
    public StackDetailPage()    {
        InitializeComponent();
        WireInfoBar(MsgBar);
        Loaded += OnPageLoaded;
    }
    // 窗口标题按页覆盖（D-P5-1 / D-WN-13.6）：gui.app.titleStackDetail 格式（栈名 — 技术栈 — 应用名）    
public override string? WindowTitle =>        _name.Length > 0 ? S("StackDetail.WindowTitle", _name, S("Shell.WindowTitle")) : null;
    /// <summary>重建回放（D-P5-1）：语言切换等无参重建时把栈名作为参数再传入。</summary>    
public override object? CaptureState() => new StackNavState(_name);
    protected override void ApplyStrings()    {
        BackLink.Content = S("StackDetail.Back");
        MissingText.Text = S("StackDetail.Missing");
        BackToListLink.Content = S("StackDetail.BackToList");
        TitleText.Text = _name;
        CopyPathBtn.Content = S("StackDetail.CopyPath");
        ToolTipService.SetToolTip(CopyPathBtn, S("StackDetail.CopyPath"));
        FilesBox.Title = S("StackDetail.FilesTitle");
        SettingsLink.Content = S("PageStacks.CheckEngineSettings");
        NotRegisteredText.Text = S("StackDetail.NotRegistered");
        RegisterBtn.Content = S("StackDetail.RegisterNow");
        PickFileText.Text = S("StackDetail.PickFile");
        NoUsedByText.Text = S("StackDetail.NoUsedByHint");
        GuideTitle.Text = S("StackDetail.GuideTitle");
        GuideSub.Text = S("StackDetail.GuideSub");
        _pane?.ApplyButtonTexts(S("Common.Edit"), S("Common.Save"), S("Common.Saving"), S("Common.Cancel"));
    }
    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)    {
        base.OnNavigatedTo(e);
        // 带参导航（D-P5-1）：是 StackNavState → 记栈名；不是（无参且无状态可回放）→ 落「不存在」态        
if (e.Parameter is StackNavState state) _name = state.Name ?? "";
        TitleText.Text = _name;
        RefreshWindowTitle();
    }
    private void OnPageLoaded(object sender, RoutedEventArgs e)    {
        // 待显消息（新建技术栈成功的消息靠它接力；成功自动收、被拒 Warning 手动关）        
var (msg, severity) = Services.TakePendingNoticeFull();
        if (msg.Length > 0) ShowMsg(MsgBar, severity, msg, autoClose: severity != InfoBarSeverity.Warning);
        _ = LoadAsync();
    }
    // ---- 取数与页面三态（D-P5-3 的五条组合表）----    
private async Task LoadAsync()    {
        if (_name.Length == 0)        {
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
        try {
 list = await summaryTask;
 }
        catch (Exception ex) {
 sumErr = ex;
 }
        try {
 detail = await detailTask;
 }
        catch (Exception ex) {
 detErr = ex;
 }
        if (seq != _seq) return;
        _list = list;
 // 过期响应丢弃（D-P5-10）
     _detail = detail;
     _engineRoot = list?.Engine?.Root;
     _engineProjectId = list?.Engine?.ProjectId;
// 404 = 技术栈不存在（含名字不合路由正则的 404；引擎不可用 503 不落这里——D-P5-11）        
if (detErr is EngineApiException de && de.StatusCode == 404)        {
            ShowMissing();
            return;
        }
        ShowHeader(sumErr);
        if (detErr != null)        {
            // 详情失败（其它）：分区失败态 + 短句；引擎不可用时附去设置链接（§4.9）
                var (text, _) = FailureText.Panel(detErr, "栈详情"); // i18n-ignore: 诊断日志（不上屏）
    ShowSectionState(text, showSettingsLink: FailureText.IsEngineDown(detErr));
return;
        }
        if (sumErr != null)        {
            // 清单失败 + 详情成功：头部只显示栈名；分区显示清单失败短句；不显示「立即注册」（出入 #4）
                var (text, _) = FailureText.Panel(sumErr, "技术栈清单"); // i18n-ignore: 诊断日志（不上屏）
    ShowSectionState(text, showSettingsLink: FailureText.IsEngineDown(sumErr));
return;
        }
        ShowFiles();
    }
    private void ShowLoading()    {
        NormalPanel.Visibility = Visibility.Visible;
        MissingPanel.Visibility = Visibility.Collapsed;
        SetHeadParts(titleOnly: true);
        FilesBox.Visibility = Visibility.Visible;
        PaneHost.Visibility = Visibility.Collapsed;
        UnregisteredPanel.Visibility = Visibility.Collapsed;
        StateHost.Visibility = Visibility.Visible;
        SettingsLink.Visibility = Visibility.Collapsed;
        DetailStatePanel.Load();
 // Common.Loading
    }

    private void ShowMissing()
    {
        // 不存在态：提示 + 「回技术栈列表」（Vue 句末句号不搬——原生显示「提示 + 链接」两段）
        NormalPanel.Visibility = Visibility.Collapsed;
        MissingPanel.Visibility = Visibility.Visible;
        RefreshWindowTitle();
    
}
    private void ShowHeader(Exception? sumErr)    {
        NormalPanel.Visibility = Visibility.Visible;
        MissingPanel.Visibility = Visibility.Collapsed;
        var summary = _list == null ? null : StacksViewModel.Find(_list, _name);
        SetHeadParts(titleOnly: summary == null || sumErr != null);
        // 显示名（清单里的 title，非空才显示）        
var title = summary?.Title ?? "";
        SubText.Text = title;
        SubText.Visibility = title.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        // 芯片（清单里没有本栈时不显示；与栈卡同一投影——StackCardVm.BuildChips）        
if (summary != null && sumErr == null)        {
            ChipsList.ItemsSource = StackCardVm.BuildChips(summary);
            ChipsList.Visibility = Visibility.Visible;
            var showParseErr = !summary.ParseOk;
            ParseErrorText.Text = S("PageStacks.ParseFailed", summary.ParseError ?? "");
            ParseErrorText.Visibility = showParseErr ? Visibility.Visible : Visibility.Collapsed;
        }
        else        {
            ChipsList.ItemsSource = null;
            ChipsList.Visibility = Visibility.Collapsed;
            ParseErrorText.Visibility = Visibility.Collapsed;
        }
        // 复制钮只在拿到 engine.root 且非空时显示        
var hasRoot = !string.IsNullOrEmpty(_engineRoot);
        CopyPathBtn.Visibility = hasRoot ? Visibility.Visible : Visibility.Collapsed;
        // 使用方行：清单失败（头部只显示栈名）时不显示（设计 §4.2 的组合表）        
if (summary != null && sumErr == null) ShowUsedBy();
        RefreshWindowTitle();
    }
    private void SetHeadParts(bool titleOnly)    {
        if (titleOnly)        {
            SubText.Visibility = Visibility.Collapsed;
            ChipsList.Visibility = Visibility.Collapsed;
            ParseErrorText.Visibility = Visibility.Collapsed;
            UsedByRow.Visibility = Visibility.Collapsed;
            NoUsedByText.Visibility = Visibility.Collapsed;
        }
    }
    // 使用方行（详情请求回来之前这一行不显示；usedBy 为空给提示）    
private void ShowUsedBy()    {
        var usedBy = _detail?.UsedBy ?? new List<StackUsedBy>();
        if (usedBy.Count > 0)        {
            UsedByText.Text = S("StackDetail.UsedByLine", usedBy.Count);
            UsedByList.ItemsSource = usedBy.Select(UsedByVm.Link).ToList();
            UsedByRow.Visibility = Visibility.Visible;
            NoUsedByText.Visibility = Visibility.Collapsed;
        }
        else        {
            UsedByRow.Visibility = Visibility.Collapsed;
            NoUsedByText.Visibility = Visibility.Visible;
        }
    }
    private void ShowSectionState(string text, bool showSettingsLink)    {
        NormalPanel.Visibility = Visibility.Visible;
        MissingPanel.Visibility = Visibility.Collapsed;
        FilesBox.Visibility = Visibility.Visible;
        PaneHost.Visibility = Visibility.Collapsed;
        UnregisteredPanel.Visibility = Visibility.Collapsed;
        StateHost.Visibility = Visibility.Visible;
        DetailStatePanel.Fail(text);
        SettingsLink.Visibility = showSettingsLink ? Visibility.Visible : Visibility.Collapsed;
    }
    // ---- 资产文件分区（D-P5-4）----    
private void ShowFiles()    {
        FilesBox.Visibility = Visibility.Visible;
        StateHost.Visibility = Visibility.Collapsed;
        var files = _detail?.Files ?? new List<string>();
        if (_engineProjectId == null)        {
            // 引擎目录未注册：不实例化 FileViewPane、不发任何读/存（Vue 的守卫 StackDetailView.vue:50 同语义）
            PaneHost.Visibility = Visibility.Collapsed;
            UnregisteredPanel.Visibility = Visibility.Visible;
return;
        }
        UnregisteredPanel.Visibility = Visibility.Collapsed;
        EnsurePane();
        PaneHost.Visibility = Visibility.Visible;
        if (files.Count == 0)        {
            _pane!.ShowTreeEmpty(S("Common.None"));
            ShowGuide();
            return;
        }
        _pane!.TreeItems = StackFileProjection.TreeData(files);
        ShowGuide();
    }
    private void EnsurePane()    {
        if (_pane != null) return;
        var pane = new FileViewPane        {
            IdPrefix = "StackDetailFile",            TreeWidth = 280,      // Vue styles.css:625 左栏 280            ViewMaxHeight = 420,  
// Vue styles.css:629 限高            ConfirmDiscard = true, 
// 取消编辑要确认（出入 #2；文案沿用 P3 的 Docs.Discard*）        
}
;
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
    // 引导面板（未选文件）：标题 + 说明 + 直达钮行（每组第一个文件，最多 6 个）。    // 面板本体在页面 XAML（GuidePanel，页面树里常 Collapsed）——挂进 FileViewPane 正文区时先从页面树    // 摘下来（WinUI 不允许带父元素再挂到新父级：「Element is already the child of another element」，    // 隔离实例探针实证）；已挂在本面板正文区时不重复赋值。钮行是数据条目 + 模板，重赋 ItemsSource 安全。    
private void ShowGuide()    {
        if (_pane == null) return;
        var files = _detail?.Files ?? new List<string>();
        GuideBtns.ItemsSource = StackFileProjection.GuideEntries(files)            .Select(e => new StackGuideBtnVm(e.Label, e.Full))            .ToList();
        if (!ReferenceEquals(_pane.Content, GuidePanel))        {
            DetachFromParent(GuidePanel);
            GuidePanel.Visibility = Visibility.Visible;
            _pane.Content = GuidePanel;
 // 从页面树搬进面板正文区（未选文件的引导）        
}
        _pane.ShowReading();
        _pane.ScrollContentToTop();
    }
    // 把 XAML 声明的元素从当前父级摘下（Panel / ContentControl / Border 三种父级形态都处理）    
private static void DetachFromParent(FrameworkElement el)    {
        switch (el.Parent)        {
            case Panel p: p.Children.Remove(el);
 break;
            case ContentControl cc: cc.Content = null;
 break;
            case Border b: b.Child = null;
 break;
        }
    }
    // ---- 打开 / 编辑 / 保存（面板不发消息，反馈全由本页发——D-P3-6 契约）----    
private async void OnPaneFileClick(string path)    {
        try {
 await OpenFileAsync(path);
 }
        catch (Exception ex) {
 FailureText.LogUnexpected(ex, $"打开栈文件失败（{path}）"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // 引导面板直达钮（Tag 带完整路径：x:Bind 模板根不设 DataContext，README 布局约定）
    
private async void OnGuideBtnClick(object sender, RoutedEventArgs e)    {
        try        {
            if (sender is not Button {
 Tag: string path }
 || path.Length == 0) return;
            await OpenFileAsync(path);
        }
        catch (Exception ex) {
 FailureText.LogUnexpected(ex, "引导面板打开文件失败"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
        }
    
}
    private async Task OpenFileAsync(string path, string? anchor = null)    {
        if (_pane == null || _engineProjectId == null) return;
        var seq = ++_seq;
        _pane.ActivePath = path;
        _pane.ExitEdit();
        // 打开文件重置编辑态（DocsSection 同款）
            _lastRaw = null;
            _renderPending = false;
            _pendingAnchor = anchor;
// 「编辑」是当前文件读结果的属性：读完成前先摘掉上一文件的钮（C11/C18：读失败不留编辑钮）
    _pane.CanEdit = false;
    _pane.Content = _markdown;
    _pane.ShowContentLoading();
    DocRaw? doc = null;
    Exception? err = null;
    try        {            doc = await Api.GetDocRawAsync(_engineProjectId, path);
}
        catch (Exception ex) {
 err = ex;
 }
        if (seq != _seq) return;
        if (err != null)        {
            // 读失败：内容区显示服务端短句（「仅支持 .md」「ENOENT」是普通错误，不进引擎不可用态——D-P5-11）
                var (text, _) = FailureText.Panel(err, $"读取栈文件（{path}）"); // i18n-ignore: 诊断日志（不上屏）
    _pane.ShowContentFailed(text);
return;
        }
        ShowMarkdownRaw(doc!.Raw, doc.Editable);
 // Ok ⇒ 非空    
}
    private void ShowMarkdownRaw(string raw, bool editable)    {
        _lastRaw = raw;
        _pane!.Content = _markdown;
        _pane.CanEdit = editable;
 // 读成功且 editable 才有「编辑」钮（读失败不置真——出入 #1）        
if (_markdown.Markdown == raw)        {
            _pane.ShowReading();
            ScrollSettled();
            return;
        }
        _renderPending = true;
        _pane.ShowContentLoading();
 // 解析完成前保持加载态
     _markdown.Markdown = raw;
}
    private void OnMarkdownRendered()    {
        if (!_renderPending) return;
        _renderPending = false;
        _pane?.ShowReading();
        ScrollSettled();
    }
    // 正文就绪后的滚动：带锚点滚到锚点（渲染完成才能定位），否则回顶部（设计 §4.2 链接表）    
private void ScrollSettled()    {
        if (_pane == null) return;
        var anchor = _pendingAnchor;
        _pendingAnchor = null;
        if (anchor != null) _markdown.ScrollToAnchor(anchor);
        else _pane.ScrollContentToTop();
    }
    // 点「编辑」：重新取一次原文（拿磁盘上的最新内容）；成功 EnterEdit；失败短句发页面消息条（不进编辑态）    
private async void OnPaneEditClick()    {
        try        {
            var path = _pane?.ActivePath ?? "";
            if (path.Length == 0 || _engineProjectId == null) return;
            var seq = ++_seq;
            DocRaw? doc = null;
            Exception? err = null;
            try {
 doc = await Api.GetDocRawAsync(_engineProjectId, path);
 }
            catch (Exception ex) {
 err = ex;
 }
            if (seq != _seq) return;
            if (err != null)            {
                var (text, _) = FailureText.Panel(err, "进编辑读取栈文件"); // i18n-ignore: 诊断日志（不上屏）
     ShowMsg(MsgBar, InfoBarSeverity.Error, text);
return;
            }
            _pane!.EnterEdit(doc!.Raw);
        }
        catch (Exception e) {
 FailureText.LogUnexpected(e, "进编辑失败"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // 保存：成功发 Common.Saved（4 秒自动收）并重读；失败错误条原样短句、留在编辑态内容不丢
    
private async void OnPaneSaveClick()    {
        try        {
            var path = _pane?.ActivePath ?? "";
            if (path.Length == 0 || _pane!.IsSaving || _engineProjectId == null) return;
            _pane.IsSaving = true;
            Exception? err = null;
            try {
 await Api.SaveDocAsync(_engineProjectId, path, _pane.EditText);
 }
            catch (Exception ex) {
 err = ex;
 }
            _pane.IsSaving = false;
            if (err is EngineApiException {
 Local: true }
 contract)            {
                FailureText.LogUnexpected(contract, "保存栈文件（载荷契约）"); // i18n-ignore: 诊断日志（不上屏）
     _pane.ShowEditError(S("Docs.SaveFailed"));
// 非服务端错误：兜底人话（P3 同口径）                
return;
            }
            if (err != null)            {
                var (text, _) = FailureText.Panel(err, "保存栈文件"); // i18n-ignore: 诊断日志（不上屏）
     _pane.ShowEditError(text);
// 服务端短句原样（E-DOC 系）；留在编辑态                
return;
            }
            ShowMsg(MsgBar, InfoBarSeverity.Success, S("Common.Saved"), autoClose: true);
            await OpenFileAsync(path);
        }
        catch (Exception e) {
 FailureText.LogUnexpected(e, "保存流程失败"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // 取消：面板已做过未保存确认（改过才弹）；退编辑态回阅读视图，正文是上次保存的内容
    
private void OnPaneCancelClick()    {
        _pane!.ExitEdit();
        if (_lastRaw != null)        {
            if (_markdown.Markdown == _lastRaw) _pane.ShowReading();
            else ShowMarkdownRaw(_lastRaw, _pane.CanEdit);
        }
        else        {
            ShowGuide();
        }
    }
    // ---- 正文里的链接（与 P3 文档分区同一份策略，D-P3-5 第 6 条 / 14-design-p5.md §4.2）----    
private void OnMarkdownLink(object? sender, MarkdownLinkEventArgs e)    {
        try        {
            var href = e.Href;
            if (href.Length == 0) return;
            // 页内锚点：文档内找自动标识相同的标题滚到视口（找不到不动）            
if (href[0] == '#' && !href.StartsWith("#/"))            {
                _markdown.ScrollToAnchor(href[1..]);
                return;
            }
            if (href.StartsWith("#/")) return;
            // 路由形态链接：不处理（原生没有 hash 路由）            // 非白名单协议样式目标：渲染层已按普通文字呈现（守卫防回归——P3 D8 同款）            
if (NativeLauncher.IsSchemeStyleButDisallowed(href)) return;
            if (NativeLauncher.IsAllowedScheme(href))            {
                _ = NativeLauncher.OpenAsync(href);
 // 只放行 http/https/mailto；打不开静默
     return;
     }            // 相对链接：DocLinks.Resolve 解析成引擎根相对路径（P3 的唯一实现，不抄第二份）
var fromPath = _pane?.ActivePath ?? "";
            var target = DocLinks.Resolve(fromPath, href);
            if (target == null)            {
                ShowMsg(MsgBar, InfoBarSeverity.Error, S("Docs.LinkEscapes", href));
 // 越出项目根：手动关                
return;
            }
            if (!target.EndsWith(".md", StringComparison.OrdinalIgnoreCase))            {
                ShowMsg(MsgBar, InfoBarSeverity.Warning, S("Docs.NotMarkdown", target), autoClose: true);
 // 非 .md：4 秒自动收                
return;
            }
            var hash = href.IndexOf('#');
            _ = OpenFileAsync(target, hash >= 0 ? href[(hash + 1)..] : null);
 // 当作点了那个文件项（同一面板打开）        
}
        catch (Exception ex) {
 FailureText.LogUnexpected(ex, $"链接点击失败（{e.Href}）"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // ---- 复制 profile 路径 / 注册引擎目录 / 导航 ----
    
private void OnCopyPathClick(object sender, RoutedEventArgs e)    {
        try        {
            var root = _engineRoot;
            if (string.IsNullOrEmpty(root)) return;
            // 路径 = engine.root 去掉尾部连续的 \ 或 /，接 \profiles\ 与栈名（StackDetailView.vue:94 同语义）            
var path = root.TrimEnd('\\', '/') + "\\profiles\\" + _name;
            if (NativeClipboard.TrySetText(path, out var error))                ShowMsg(MsgBar, InfoBarSeverity.Success, S("StackDetail.Copied"), autoClose: true);
            else                ShowMsg(MsgBar, InfoBarSeverity.Error, S("StackDetail.CopyFailed", error ?? ""));
        }
        catch (Exception ex) {
 FailureText.LogUnexpected(ex, "复制 profile 路径失败"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
        }
    
}
    private async void OnRegisterClick(object sender, RoutedEventArgs e)    {
        if (_registering || string.IsNullOrEmpty(_engineRoot)) return;
        _registering = true;
        RegisterBtn.IsEnabled = false;
        RegisterBtn.Content = S("StackDetail.Registering");
        try        {
            await Api.AddProjectAsync(_engineRoot!, S("StackDetail.EngineNote"));
            ShowMsg(MsgBar, InfoBarSeverity.Success, S("StackDetail.Registered"), autoClose: true);
            // 注册成功后重拉清单（出入 #3：Vue 不刷新、要重开页面才看得到树；原生立刻出现文件树）            
await LoadAsync();
        }
        catch (Exception ex)        {
            var (text, _) = FailureText.Panel(ex, "注册引擎目录"); // i18n-ignore: 诊断日志（不上屏）
     ShowMsg(MsgBar, InfoBarSeverity.Error, S("StackDetail.RegisterFailed", text));
}
        finally        {
            _registering = false;
            RegisterBtn.IsEnabled = true;
            RegisterBtn.Content = S("StackDetail.RegisterNow");
        }
    }
    private void OnBackClick(object sender, RoutedEventArgs e) =>        Services.Window?.NavigateToTag(NavigationRegistry.StacksTag);
    private void OnBackToListClick(object sender, RoutedEventArgs e) =>        Services.Window?.NavigateToTag(NavigationRegistry.StacksTag);
    private void OnSettingsClick(object sender, RoutedEventArgs e) =>        Services.Window?.NavigateToTag(NavigationRegistry.SettingsTag);
    // 使用方链接 → 项目详情（P2 的带参入口）    
private void OnUsedByClick(object sender, RoutedEventArgs e)    {
        if (sender is not FrameworkElement {
 Tag: string id }
 || id.Length == 0) return;
        Services.Window?.NavigateToProject(new ProjectNavState(id));
    }
}
