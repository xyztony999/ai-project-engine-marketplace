// 技术栈广场详情页（engine-stack-market D-SM-12.4 / §3.2）：二级页，归属「技术栈」页签。
// 取数：GET /api/stack-market/:name（详情）+ GET /api/settings（当前引擎版本，供 min_engine 提示代入；失败不致命）。
// 四态：加载｜失败（StatePanel StackMarketDetail 主文案 StackMarket.LoadFailed + 副文本=服务端短句 + 重试钮）｜
// 404 不存在（StackMarket.Missing + BackToList）｜正常（信息区 + 只读文件预览 + 操作钮）。
// 文件预览：FileViewPane（IdPrefix=StackMarketFile，CanEdit 恒 false）左树（files 相对路径映射逻辑路径复用
// StackFileProjection）+ 右正文（MarkdownView 渲染 .md / 等宽原文显示 yaml/json）；单文件预览失败在正文区显示
// StackMarket.PreviewFailed + 服务端短句（不弹对话框）。
// 安装/更新：POST /api/stack-market/install {name} → 成功消息条（InstalledToast/UpdateToast/UpdateToastInUse）→
// 重拉详情刷新状态；失败 Error InfoBar 服务端短句 + 按钮恢复（D-SM-12.3 操作流）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

public sealed partial class StackMarketDetailPage : PageBase
{
    private readonly MarkdownView _markdown = new();
    private readonly TextBlock _rawView = new()
    {
        Style = (Style)Application.Current.Resources["MonoCaptionStyle"],
        TextWrapping = TextWrapping.Wrap,
        IsTextSelectionEnabled = true,
    };
    private FileViewPane? _pane;
    private string _name = "";
    private int _seq;
    private StackMarketDetail? _detail;
    private string? _engineVersion;
    private bool _busy;
    private bool _renderPending;
    private bool _loading;

    public StackMarketDetailPage()
    {
        InitializeComponent();
        WireInfoBar(MsgBar);
        Loaded += OnPageLoaded;
    }

    // 窗口标题按页覆盖（D-SM-12.4 / §3.2）：StackMarket.WindowTitle 格式（栈名 — 技术栈广场 — 应用名）
    public override string? WindowTitle =>
        _name.Length > 0 ? S("StackMarket.WindowTitle", _name, S("Shell.WindowTitle")) : null;

    /// <summary>语言切换等无参重建：回放栈名（D-SM-12.4）。</summary>
    public override object? CaptureState() => new StackMarketNavState(_name);

    protected override void ApplyStrings()
    {
        BackLink.Content = S("StackMarket.Back");
        MissingText.Text = S("StackMarket.Missing");
        BackToListLink.Content = S("StackMarket.BackToList");
        GuideTitle.Text = S("StackMarket.GuideTitle");
        GuideSub.Text = S("StackMarket.PickFile");
        FilesBox.Title = S("StackMarket.FilesTitle");
        RetryBtn.Content = S("Shell.BtnRetry");
        AuthorLabel.Text = S("StackMarket.Author");
        MaintainersLabel.Text = S("StackMarket.Maintainers");
        SourceLabel.Text = S("StackMarket.Source");
        ToolTipService.SetToolTip(SourceLink, S("StackMarket.OpenRepo"));
        VersionLabel.Text = S("StackMarket.Version");
        MinEngineLabel.Text = S("StackMarket.MinEngine");
        DescLabel.Text = S("StackMarket.Description");
        TitleText.Text = _name;
        if (_detail != null) ApplyDetail(_detail);
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is StackMarketNavState state) _name = state.Name ?? "";
        TitleText.Text = _name;
        RefreshWindowTitle();
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e) => _ = LoadAsync();

    private async Task LoadAsync()
    {
        if (_name.Length == 0) { ShowMissing(); return; }
        if (_loading) return;
        _loading = true;
        var seq = ++_seq;
        ShowStateLoading();
        StackMarketDetail? detail = null;
        Exception? err = null;
        try { detail = await Api.GetStackMarketDetailAsync(_name); }
        catch (Exception ex) { err = ex; }
        if (err is EngineApiException de && de.StatusCode == 404)
        {
            _loading = false;
            ShowMissing();
            return;
        }
        if (err != null)
        {
            _loading = false;
            var sub = "";
            if (err is EngineApiException { Local: false } ae)
            {
                sub = ae.Message;
                ServerHost.Log($"广场详情加载（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
            }
            else
            {
                FailureText.LogUnexpected(err, "广场详情加载失败"); // i18n-ignore: 诊断日志（不上屏）
            }
            ShowStateFailed(sub);
            return;
        }
        // 当前引擎版本（min_engine 提示代入 {n2}）：失败不致命，退用外壳缓存的设置
        SettingsInfo? settings = null;
        try { settings = await Api.GetSettingsAsync(); }
        catch { settings = null; }
        if (seq != _seq) { _loading = false; return; }
        _loading = false;
        if (settings?.Ok == true) _engineVersion = settings.EngineVersion;
        else _engineVersion = Shell.CurrentSettings?.EngineVersion ?? "";
        _detail = detail;
        ApplyDetail(detail!);
    }

    private void ApplyDetail(StackMarketDetail d)
    {
        NormalPanel.Visibility = Visibility.Visible;
        MissingPanel.Visibility = Visibility.Collapsed;
        StateHost.Visibility = Visibility.Collapsed;
        TitleText.Text = d.Name ?? _name;
        var title = d.Title ?? "";
        SubText.Text = title;
        SubText.Visibility = title.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        AuthorText.Text = d.Author ?? "";
        var maintainers = StackMarketProjection.MaintainersText(d.Maintainers);
        MaintainersText.Text = maintainers;
        MaintainersRow.Visibility = maintainers.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        var repoUrl = d.RepoUrl ?? "";
        SourceLink.Content = repoUrl;
        SourceLink.Visibility = repoUrl.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        VersionText.Text = d.Version ?? "";
        MinEngineText.Text = d.MinEngine ?? "";
        DescText.Text = string.IsNullOrEmpty(d.Description) ? S("StackMarket.NoDescription") : d.Description!;
        var installedVersion = !string.IsNullOrEmpty(d.InstalledVersion) ? d.InstalledVersion : (d.Version ?? "");
        InstalledNote.Text = S("StackMarket.InstalledNote", installedVersion);
        InstalledNote.Visibility = d.Installed ? Visibility.Visible : Visibility.Collapsed;
        var compatible = d.Compatible;
        IncompatibleText.Text = compatible ? "" : S("StackMarket.Incompatible", d.MinEngine ?? "", _engineVersion ?? "");
        IncompatibleText.Visibility = compatible ? Visibility.Collapsed : Visibility.Visible;
        ApplyActionState();
        ShowFiles(d);
        RefreshWindowTitle();
    }

    private void ApplyActionState()
    {
        if (_detail == null) return;
        var st = StackMarketProjection.Action(_detail.Installed, _detail.UpdateAvailable, _detail.Compatible, _busy, _detail.MinEngine, _engineVersion);
        ActionBtn.Content = st.Text;
        ActionBtn.IsEnabled = st.Enabled;
        AutomationProperties.SetName(ActionBtn, st.Text);
        ToolTipService.SetToolTip(ActionBtn, st.Tip);
    }

    private void ShowStateLoading()
    {
        NormalPanel.Visibility = Visibility.Collapsed;
        MissingPanel.Visibility = Visibility.Collapsed;
        StateHost.Visibility = Visibility.Visible;
        DetailStatePanel.Load();
        RetryBtn.Visibility = Visibility.Collapsed;
        RefreshWindowTitle();
    }

    private void ShowStateFailed(string sub)
    {
        NormalPanel.Visibility = Visibility.Collapsed;
        MissingPanel.Visibility = Visibility.Collapsed;
        StateHost.Visibility = Visibility.Visible;
        DetailStatePanel.Fail(S("StackMarket.LoadFailed"), sub);
        RetryBtn.Visibility = Visibility.Visible;
        RefreshWindowTitle();
    }

    private void ShowMissing()
    {
        NormalPanel.Visibility = Visibility.Collapsed;
        StateHost.Visibility = Visibility.Collapsed;
        MissingPanel.Visibility = Visibility.Visible;
        RefreshWindowTitle();
    }

    // ---- 文件预览（只读） ----

    private void ShowFiles(StackMarketDetail d)
    {
        var logical = StackMarketProjection.LogicalFiles(_name, d.Files);
        if (logical.Count == 0)
        {
            PaneHost.Visibility = Visibility.Collapsed;
            return;
        }
        EnsurePane();
        PaneHost.Visibility = Visibility.Visible;
        _pane!.TreeItems = StackFileProjection.TreeData(logical);
        ShowGuide();
    }

    private void EnsurePane()
    {
        if (_pane != null) return;
        var pane = new FileViewPane
        {
            IdPrefix = "StackMarketFile",
            TreeWidth = 280,
            ViewMaxHeight = 420,
            ConfirmDiscard = false, // 只读预览：没有编辑态
        };
        pane.ApplyButtonTexts(S("Common.Edit"), S("Common.Save"), S("Common.Saving"), S("Common.Cancel"));
        pane.Content = _markdown;
        _markdown.IdPrefix = "StackMarketFile";
        _markdown.RenderCompleted += OnMarkdownRendered;
        pane.FileClick += OnPaneFileClick;
        pane.EditClick += () => { /* 只读预览：CanEdit 恒 false，无编辑钮 */ };
        _pane = pane;
        PaneHost.Content = pane;
    }

    private void OnMarkdownRendered()
    {
        if (!_renderPending) return;
        _renderPending = false;
        _pane?.ShowReading();
        _pane?.ScrollContentToTop();
    }

    private void ShowGuide()
    {
        if (_pane == null) return;
        if (!ReferenceEquals(_pane.Content, GuidePanel))
        {
            DetachFromParent(GuidePanel, FilesHost);
            GuidePanel.Visibility = Visibility.Visible;
            _pane.Content = GuidePanel;
        }
        _pane.ShowReading();
        _pane.ScrollContentToTop();
    }

    // 把 XAML 声明的元素从当前父级摘下（Panel / ContentControl / Border 三种父级形态都处理）：
    // 分区模板尚未应用时 el.Parent 可能为 null，但元素仍在宿主 Grid.Children 里——一并摘除，避免
    // 重新挂进 FileViewPane 正文区时抛「Element is already the child of another element」。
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

    private async void OnPaneFileClick(string path)
    {
        try { await OpenFileAsync(path); }
        catch (Exception ex) { FailureText.LogUnexpected(ex, $"广场文件预览失败（{path}）"); } // i18n-ignore: 诊断日志（不上屏）
    }

    private async Task OpenFileAsync(string logicalPath)
    {
        if (_pane == null) return;
        var seq = ++_seq;
        _pane.ActivePath = logicalPath;
        _pane.ExitEdit();
        _pane.CanEdit = false;
        _renderPending = false;
        _pane.ShowContentLoading();
        StackMarketFileContent? file = null;
        Exception? err = null;
        var rel = StackMarketProjection.RelPath(_name, logicalPath);
        try { file = await Api.GetStackMarketFileAsync(_name, rel); }
        catch (Exception ex) { err = ex; }
        if (seq != _seq) return;
        if (err != null)
        {
            var sub = "";
            if (err is EngineApiException { Local: false } ae)
            {
                sub = ae.Message;
                ServerHost.Log($"广场文件预览（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
            }
            else
            {
                FailureText.LogUnexpected(err, "广场文件预览失败"); // i18n-ignore: 诊断日志（不上屏）
            }
            _pane.ShowContentFailed(S("StackMarket.PreviewFailed"), sub);
            return;
        }
        var raw = file!.Raw ?? "";
        if ((file.Kind ?? "markdown") == "raw")
        {
            _rawView.Text = raw;
            _pane.Content = _rawView;
            _pane.ShowReading();
            _pane.ScrollContentToTop();
            return;
        }
        _pane.Content = _markdown;
        if (_markdown.Markdown == raw)
        {
            _pane.ShowReading();
            _pane.ScrollContentToTop();
            return;
        }
        _renderPending = true;
        _pane.ShowContentLoading();
        _markdown.Markdown = raw;
    }

    // ---- 操作（安装 / 更新） ----

    private async void OnActionClick(object sender, RoutedEventArgs e)
    {
        if (_busy || _detail == null) return;
        var d = _detail;
        _busy = true;
        ApplyActionState();
        var ok = false;
        try
        {
            var r = await Api.InstallStackAsync(_name);
            ShowMsg(MsgBar, InfoBarSeverity.Success, ToastText(_name, r), autoClose: true);
            ok = true;
        }
        catch (Exception ex)
        {
            var msg = ex is EngineApiException { Local: false } ae
                ? ae.Message
                : ActionFailure(ex);
            ShowMsg(MsgBar, InfoBarSeverity.Error, msg);
        }
        finally
        {
            _busy = false;
        }
        if (!ok)
        {
            ApplyActionState();
            return;
        }
        // 重拉详情刷新 installed/updateAvailable/installedVersion（服务端索引缓存 60s，不重发网络）
        await LoadAsync();
    }

    private static string ToastText(string name, StackInstallResult r)
    {
        var ver = r.Version ?? "";
        var used = r.UsedBy?.Count ?? 0;
        if (r.Status == "updated")
            return used > 0
                ? S("PageStacks.UpdateToastInUse", name, ver, used)
                : S("PageStacks.UpdateToast", name, ver);
        return S("PageStacks.InstalledToast", name, ver);
    }

    private static string ActionFailure(Exception ex)
    {
        FailureText.LogUnexpected(ex, "技术栈广场安装/更新"); // i18n-ignore: 诊断日志（不上屏）
        return S("PageStacks.ActionFailed");
    }

    // ---- 导航 / 外部链接 ----

    private void OnBackClick(object sender, RoutedEventArgs e) => GoMarket();

    private void OnBackToListClick(object sender, RoutedEventArgs e) => GoMarket();

    private void OnRetryClick(object sender, RoutedEventArgs e)
    {
        if (!_loading) _ = LoadAsync();
    }

    private void GoMarket() => Services.Window?.NavigateToStacksMarket();

    private void OnSourceClick(object sender, RoutedEventArgs e)
    {
        var url = _detail?.RepoUrl ?? "";
        if (url.Length == 0) return;
        if (!NativeLauncher.IsAllowedScheme(url)) return;
        _ = NativeLauncher.OpenAsync(url);
    }
}
