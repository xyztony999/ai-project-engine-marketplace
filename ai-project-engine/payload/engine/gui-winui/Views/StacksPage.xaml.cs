// 技术栈页（第五期 14-design-p5.md §4.1 + engine-stack-market D-SM-12 同页两段式）：
// 头行 + 两枚分段按钮（已安装 / 技术栈广场）+ 已安装段（缺栈面板 + 态区 + 栈卡网格）+ 广场段
// （搜索/层筛选/刷新 + 态区 + 广场卡网格）。
// 取数：Loaded 一次 GetStacksAsync（已安装段）；广场段首次切到才发 GET /api/stack-market（懒加载，D-SM-12.1）；
// 切换只切两段 Visibility，不重建页面；捕获/回放 StacksNavState（D-SM-12.1 / §3.3）。
// 加载 / 空 / 失败三态走 StatePanel（前缀 Stacks / StacksMarket）；广场失败不影响已安装段、不弹对话框。
// 安装/更新统一走 POST /api/stack-market/install {name}（成功重拉广场命中 60s 索引缓存 + 重拉已安装清单）；
// 缺栈行与广场卡共用同一端点（D-SM-14.2）。新建：StackWizardDialog → 成功 SetPendingNotice + 直达详情。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

public sealed partial class StacksPage : PageBase
{
    private readonly StacksViewModel _vm = new();
    private bool _loadStarted;
    private bool _marketTab;                 // 当前段：false = 已安装（默认），true = 技术栈广场
    private bool _pendingMarketFromNav;      // OnNavigatedTo 收到的 StacksNavState(Market:true)
    private bool _marketLoaded;              // 广场列表至少成功拉过一次
    private bool _marketLoading;
    private bool _marketFailed;
    private int _marketSeq;                  // 过期响应丢弃（与详情页同一口径）
    private List<MarketCardVm> _marketAll = new();
    private string? _marketFilterLayer;      // null = 全部层
    private bool _syncingMarketFilter;       // 重建筛选控件期间不理会 SelectionChanged
    private bool _installingMissing;
    private bool _installingAll;

    public StacksPage()
    {
        InitializeComponent();
        WireInfoBar(MsgBar);
        Loaded += OnPageLoaded;
    }

    // 窗口标题按页覆盖（D-WN-13.6）：gui.app.titleStacks 格式，含应用名（二启聚焦按「含应用名」匹配）
    public override string? WindowTitle => S("PageStacks.WindowTitle", S("Shell.WindowTitle"));

    /// <summary>语言切换等无参重建：回放当前段（D-SM-12.1 / §3.3）。</summary>
    public override object? CaptureState() => new StacksNavState(_marketTab);

    protected override void ApplyStrings()
    {
        StacksTitle.Text = S("PageStacks.Title");
        StacksNewBtn.Content = S("PageStacks.NewBtn");
        ToolTipService.SetToolTip(StacksNewBtn, S("PageStacks.NewBtn"));
        StacksInstallAllBtn.Content = S("PageStacks.InstallAllBtn");
        ToolTipService.SetToolTip(StacksInstallAllBtn, S("PageStacks.InstallAllBtn"));
        StacksSettingsLink.Content = S("PageStacks.CheckEngineSettings");
        StacksTabInstalled.Content = S("PageStacks.TabInstalled");
        StacksTabMarket.Content = S("PageStacks.TabMarket");
        AutomationProperties.SetName(StacksTabInstalled, S("PageStacks.TabInstalled"));
        AutomationProperties.SetName(StacksTabMarket, S("PageStacks.TabMarket"));
        StacksMissingTitle.Text = S("PageStacks.MissingTitle");
        StacksMarketSearchBox.PlaceholderText = S("PageStacks.MarketSearchPlaceholder");
        StacksMarketRefreshBtn.Content = S("PageStacks.MarketRefresh");
        ToolTipService.SetToolTip(StacksMarketRefreshBtn, S("PageStacks.MarketRefresh"));
        StacksMarketRetryBtn.Content = S("Shell.BtnRetry");
        RebuildLayerFilter();
        UpdateTabVisuals();
        // 已加载的卡片文本带在 VM 投影里；语言切换走整页重建（新实例重取数），无需逐卡刷新
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        // 带参导航：StacksNavState(Market:true) 直接落技术栈广场段（项目详情「去技术栈广场」/广场详情返回链接）
        if (e.Parameter is StacksNavState state) _pendingMarketFromNav = state.Market;
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        if (_loadStarted) return;
        _loadStarted = true;
        // 待显消息（技术栈详情删除成功回列表的接力消息靠它；成功自动收、告警手动关，D-SM-13.4）
        var (msg, severity) = Services.TakePendingNoticeFull();
        if (msg.Length > 0) ShowMsg(MsgBar, severity, msg, autoClose: severity != InfoBarSeverity.Warning);
        _ = InitAsync();
    }

    private async Task InitAsync()
    {
        await ReloadInstalledAsync();
        if (_pendingMarketFromNav)
        {
            _pendingMarketFromNav = false;
            SelectTab(market: true);
        }
    }

    // ---- 已安装段 ----

    private async Task ReloadInstalledAsync()
    {
        ShowInstalledState(PanelState.Loading, "", showSettingsLink: false);
        try
        {
            var list = await Api.GetStacksAsync();
            _vm.Fill(list);
            StacksEngineVersion.Text = _vm.EngineVersionText;
            CardsGrid.ItemsSource = _vm.Cards;
            ApplyMissingPanel();
            if (_vm.Cards.Count == 0) ShowInstalledState(PanelState.Empty, _vm.EmptyText, showSettingsLink: false);
            else ShowInstalledState(PanelState.None, "", showSettingsLink: false);
        }
        catch (Exception ex)
        {
            // 失败态：主文本按 FailureText 跨期契约（503 =「引擎不可用」），服务端短句进副文本下屏
            // 「到设置页检查引擎位置」链接 Vue 对任何错误都给（StacksView.vue:42），同形
            var (text, sub) = FailureText.Panel(ex, "技术栈清单");  // i18n-ignore: 诊断日志（不上屏）
            StacksMissingPanel.Visibility = Visibility.Collapsed;
            ShowInstalledState(PanelState.Failed, text, sub, showSettingsLink: true);
        }
    }

    private void ShowInstalledState(PanelState state, string text, string sub = "", bool showSettingsLink = false)
    {
        StacksStatePanel.State = state;
        StacksStatePanel.Text = text;
        StacksStatePanel.SubText = sub;
        CardsGrid.Visibility = state == PanelState.None && _vm.Cards.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        StacksSettingsLink.Visibility = state == PanelState.Failed && showSettingsLink ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyMissingPanel()
    {
        StacksMissingTitle.Text = S("PageStacks.MissingTitle");
        StacksMissingList.ItemsSource = _vm.MissingRows;
        StacksMissingPanel.Visibility = _vm.MissingRows.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // 缺栈行「一键安装」：POST /api/stack-market/install {name}；失败 InfoBar 服务端短句、按钮恢复（D-SM-14.2/3）
    private async void OnMissingInstallClick(object sender, RoutedEventArgs e)
    {
        if (_installingMissing) return;
        if (sender is not FrameworkElement { Tag: string name } || name.Length == 0) return;
        _installingMissing = true;
        var ok = false;
        try
        {
            var r = await Api.InstallStackAsync(name);
            ShowMsg(MsgBar, InfoBarSeverity.Success, InstallToastText(name, r), autoClose: true);
            ok = true;
        }
        catch (Exception ex)
        {
            ShowMsg(MsgBar, InfoBarSeverity.Error, ActionFailureText(ex, "一键安装缺失技术栈")); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            _installingMissing = false;
        }
        if (ok) await ReloadInstalledAsync();
    }

    // 「安装全部官方栈」：一次把广场里尚未安装的官方栈按序装进本地栈库（旧版内置/残留不再需要逐个点安装；
    // 本地已有同名自建栈的会按服务端 E-STK-6 跳过并计入失败，不影响其余栈）。
    private async void OnInstallAllOfficialClick(object sender, RoutedEventArgs e)
    {
        if (_installingAll) return;
        _installingAll = true;
        StacksInstallAllBtn.IsEnabled = false;
        StacksInstallAllBtn.Content = S("PageStacks.InstallAllRunning");
        try
        {
            var market = await Api.GetStackMarketAsync();
            var targets = (market.Stacks ?? new List<StackMarketItem>())
                .Where(s => s.Tier == "official" && !s.Installed && !string.IsNullOrEmpty(s.Name))
                .ToList();
            if (targets.Count == 0)
            {
                ShowMsg(MsgBar, InfoBarSeverity.Informational, S("PageStacks.InstallAllNone"), autoClose: true);
                return;
            }
            var okCount = 0;
            var failures = new List<string>();
            foreach (var t in targets)
            {
                try
                {
                    await Api.InstallStackAsync(t.Name!);
                    okCount++;
                }
                catch (Exception ex)
                {
                    failures.Add($"{t.Name}: {ActionFailureText(ex, "安装全部官方栈")}"); // i18n-ignore: 诊断日志（不上屏）
                }
            }
            if (failures.Count == 0)
                ShowMsg(MsgBar, InfoBarSeverity.Success, S("PageStacks.InstallAllDone", okCount), autoClose: true);
            else
                ShowMsg(MsgBar, InfoBarSeverity.Error, S("PageStacks.InstallAllPartial", okCount, failures.Count, failures[0]), autoClose: false);
        }
        catch (Exception ex)
        {
            ShowMsg(MsgBar, InfoBarSeverity.Error, ActionFailureText(ex, "安装全部官方栈")); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            _installingAll = false;
            StacksInstallAllBtn.IsEnabled = true;
            StacksInstallAllBtn.Content = S("PageStacks.InstallAllBtn");
            await ReloadInstalledAsync();
            if (_marketLoaded) await LoadMarketAsync(refresh: false);
        }
    }

    // ---- 分段切换（D-SM-12.1） ----

    private void OnTabInstalledClick(object sender, RoutedEventArgs e) => SelectTab(market: false);

    private void OnTabMarketClick(object sender, RoutedEventArgs e) => SelectTab(market: true);

    private void SelectTab(bool market)
    {
        var changed = _marketTab != market;
        _marketTab = market;
        UpdateTabVisuals();
        InstalledPanel.Visibility = market ? Visibility.Collapsed : Visibility.Visible;
        MarketPanel.Visibility = market ? Visibility.Visible : Visibility.Collapsed;
        if (market && !_marketLoaded && !_marketLoading) _ = LoadMarketAsync(refresh: false);
        if (changed && !market) { /* 切回已安装段：数据保持，无需重拉 */ }
    }

    private void UpdateTabVisuals()
    {
        var accent = (Style)Application.Current.Resources["AccentButtonStyle"];
        var quiet = (Style)Application.Current.Resources["QuietButtonStyle"];
        StacksTabInstalled.Style = _marketTab ? quiet : accent;
        StacksTabMarket.Style = _marketTab ? accent : quiet;
    }

    // ---- 技术栈广场段（D-SM-12.3） ----

    private void RebuildLayerFilter()
    {
        _syncingMarketFilter = true;
        try
        {
            StacksMarketLayerFilter.Items.Clear();
            StacksMarketLayerFilter.Items.Add(new ComboBoxItem { Content = S("PageStacks.MarketLayerAll") });
            foreach (var layer in StacksViewModel.MarketLayers)
                StacksMarketLayerFilter.Items.Add(new ComboBoxItem { Content = layer });
            StacksMarketLayerFilter.SelectedIndex = 0;
            _marketFilterLayer = null;
        }
        finally
        {
            _syncingMarketFilter = false;
        }
    }

    private async Task LoadMarketAsync(bool refresh)
    {
        if (_marketLoading) return;
        _marketLoading = true;
        var seq = ++_marketSeq;
        StacksMarketGrid.Visibility = Visibility.Collapsed;
        StacksMarketRetryBtn.Visibility = Visibility.Collapsed;
        StacksMarketStatePanel.Load();
        try
        {
            var list = await Api.GetStackMarketAsync(refresh);
            if (seq != _marketSeq) return;
            _marketFailed = false;
            _marketLoaded = true;
            var engineVer = _vm.EngineVersionRaw.Length > 0 ? _vm.EngineVersionRaw : (Shell.CurrentSettings?.EngineVersion ?? "");
            _marketAll = StacksViewModel.BuildMarket(list, engineVer);
            RefreshMarketView();
        }
        catch (Exception ex)
        {
            if (seq != _marketSeq) return;
            _marketFailed = true;
            var sub = "";
            if (ex is EngineApiException { Local: false } ae)
            {
                sub = ae.Message;
                ServerHost.Log($"技术栈广场加载（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
            }
            else
            {
                FailureText.LogUnexpected(ex, "技术栈广场加载失败"); // i18n-ignore: 诊断日志（不上屏）
            }
            StacksMarketStatePanel.Fail(S("PageStacks.MarketFailed"), sub);
            StacksMarketRetryBtn.Visibility = Visibility.Visible;
            StacksMarketGrid.Visibility = Visibility.Collapsed;
        }
        finally
        {
            _marketLoading = false;
        }
    }

    private void RefreshMarketView()
    {
        if (_marketFailed) return;
        var filtered = StacksViewModel.FilterMarket(_marketAll, StacksMarketSearchBox.Text, _marketFilterLayer);
        if (_marketAll.Count == 0)
        {
            StacksMarketStatePanel.Empty(S("PageStacks.MarketEmpty"));
            StacksMarketRetryBtn.Visibility = Visibility.Collapsed;
            StacksMarketGrid.Visibility = Visibility.Collapsed;
            return;
        }
        if (filtered.Count == 0)
        {
            StacksMarketStatePanel.Empty(S("PageStacks.MarketNoResults"));
            StacksMarketRetryBtn.Visibility = Visibility.Collapsed;
            StacksMarketGrid.Visibility = Visibility.Collapsed;
            return;
        }
        StacksMarketStatePanel.State = PanelState.None;
        StacksMarketRetryBtn.Visibility = Visibility.Collapsed;
        StacksMarketGrid.ItemsSource = filtered;
        StacksMarketGrid.Visibility = Visibility.Visible;
    }

    private void OnMarketSearchChanged(object sender, TextChangedEventArgs e)
    {
        if (_marketLoaded) RefreshMarketView();
    }

    private void OnMarketLayerChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingMarketFilter) return;
        var idx = StacksMarketLayerFilter.SelectedIndex;
        _marketFilterLayer = idx >= 1 && idx - 1 < StacksViewModel.MarketLayers.Length
            ? StacksViewModel.MarketLayers[idx - 1]
            : null;
        if (_marketLoaded) RefreshMarketView();
    }

    private void OnMarketRefreshClick(object sender, RoutedEventArgs e)
    {
        if (!_marketLoading) _ = LoadMarketAsync(refresh: true);
    }

    private void OnMarketRetryClick(object sender, RoutedEventArgs e)
    {
        if (!_marketLoading) _ = LoadMarketAsync(refresh: false);
    }

    // 整卡点击进广场详情：从 OriginalSource 沿视觉树向上走——经过嵌套 ButtonBase（操作钮）即排除
    // （与 ProjectListPage.OnCardClick 同款；真实鼠标点在卡内文字/空白时 OriginalSource 是模板子元素）
    private void OnMarketCardClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string name } || name.Length == 0) return;
        var src = e.OriginalSource as DependencyObject;
        while (src != null && !ReferenceEquals(src, sender))
        {
            if (src is Microsoft.UI.Xaml.Controls.Primitives.ButtonBase) return;
            src = VisualTreeHelper.GetParent(src);
        }
        Services.Window?.NavigateToMarketStack(new StackMarketNavState(name));
    }

    // 广场卡操作钮（安装/更新）：按钮立即禁用 + 进行中文案 → POST /api/stack-market/install → 成功重拉广场
    // （命中 60s 索引缓存）+ 已安装清单 + 顶部成功消息条；失败 Error InfoBar 服务端短句、按钮恢复（D-SM-12.3）
    private async void OnMarketActionClick(object sender, RoutedEventArgs e)
    {
        // 内层钮点击会冒泡到整卡 OnMarketCardClick——由那里的视觉树 ButtonBase 判定排除，这里不拦事件
        if (sender is not FrameworkElement { Tag: string name } || name.Length == 0) return;
        var card = _marketAll.FirstOrDefault(c => c.Name == name);
        if (card == null || card.Busy || !card.ActionEnabled) return;
        card.Busy = true;
        var ok = false;
        try
        {
            var r = await Api.InstallStackAsync(name);
            ShowMsg(MsgBar, InfoBarSeverity.Success, InstallToastText(name, r), autoClose: true);
            ok = true;
        }
        catch (Exception ex)
        {
            card.Busy = false;
            ShowMsg(MsgBar, InfoBarSeverity.Error, ActionFailureText(ex, "技术栈广场安装/更新")); // i18n-ignore: 诊断日志（不上屏）
        }
        if (!ok) return;
        await LoadMarketAsync(refresh: false);
        await ReloadInstalledAsync();
    }

    private static string InstallToastText(string name, StackInstallResult r)
    {
        var ver = r.Version ?? "";
        var used = r.UsedBy?.Count ?? 0;
        if (r.Status == "updated")
            return used > 0
                ? S("PageStacks.UpdateToastInUse", name, ver, used)
                : S("PageStacks.UpdateToast", name, ver);
        return S("PageStacks.InstalledToast", name, ver);
    }

    // 服务端短句原样显示（Local=false）；本机异常记日志 + PageStacks.ActionFailed 兜底
    private static string ActionFailureText(Exception ex, string where)
    {
        if (ex is EngineApiException { Local: false } ae)
        {
            ServerHost.Log($"{where}（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
            return ae.Message;
        }
        FailureText.LogUnexpected(ex, where);
        return S("PageStacks.ActionFailed");
    }

    // ---- 交互 ----

    // 整卡点击进详情：卡内使用方链接发起的点击若冒泡到这里，以 OriginalSource 区分并忽略（列表页同款）
    private void OnCardClick(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, sender)) return;
        // 卡内链接发起的点击
        if (sender is not FrameworkElement { Tag: string name }) return;
        Services.Window?.NavigateToStack(new StackNavState(name));
    }

    // 使用方链接 → 项目详情（P2 的带参入口）
    private void OnUsedByClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string id } || id.Length == 0) return;
        Services.Window?.NavigateToProject(new ProjectNavState(id));
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToTag(NavigationRegistry.SettingsTag);

    // 新建技术栈向导（对话框）：确认创建成功 → 消息接力 + 直达新栈详情（对话框关闭后）
    private async void OnNewClick(object sender, RoutedEventArgs e)
    {
        var root = XamlRoot;
        if (root == null)
        {
            ServerHost.Log("新建技术栈向导：XamlRoot 不可用");
            return;
        }
        try
        {
            var dialog = new StackWizardDialog { XamlRoot = root };
            await dialog.ShowAsync();
            if (dialog.CreatedStackName == null) return;
            // 关闭 / Esc：无副作用
            Services.SetPendingNotice(dialog.CreatedNotice ?? "");
            Services.Window?.NavigateToStack(new StackNavState(dialog.CreatedStackName));
        }
        catch (Exception ex)
        {
            FailureText.LogUnexpected(ex, "新建技术栈向导流程"); // i18n-ignore: 诊断日志（不上屏）
        }
    }
}
