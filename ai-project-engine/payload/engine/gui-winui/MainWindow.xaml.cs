// 主窗口（D-WN-1/D-WN-2/D-WN-3/D-WN-7）：自绘顶栏 + Mica 降级链 + 左侧导航窗格 + server 生命周期。
// 2026-12-25 /fix：恢复 Vue 老客户端的 40px 自绘顶栏（品牌砖 + 「engine 工作台」+ 主题切换钮；系统 caption
// 按钮经 extend-into-titlebar 透过自绘顶栏），左侧 NavigationView 窗格保留。D-WN-2 的「标准系统标题栏」
// 句面按本轮修订；主题切换从窗格底部菜单项迁回顶栏右侧。
// 2026-12-13 左侧窗格壳（用户拍板方案 B）：设置/关于入 FooterMenuItems；引擎信息与主题切换钮入 PaneFooter——
// NavTools 绝对定位覆盖层移除。新建项目入口不在外壳上：首版放窗格顶，用户指出受窗格折叠影响
//（模板的 ListSizeCompact 态把窗格压到 48px 图标栏并把 PaneCustomContent 左对齐，按钮被裁切），
// 改放「项目」页头行（ProjectListPage）。
// 2026-12-21 /fix：主题切换从 PaneFooter 里的按钮改为底部菜单项（排在设置之上，收起只剩图标），
// 引擎信息行在窗格收起时隐藏——按钮在 48px 图标栏里会被挤扁。
// 2026-12-11 整改（菜单栏移除）语义保持：壳上不留菜单栏，命令各有归宿。
// 第二期（D-WN-13）：页签点击走 ItemInvoked、高亮随「归属页签」在 RootFrame.Navigated 里同步；二级页带状态对象
// 导航（NavigateToProject）；无参重建改为回放当前页的 CaptureState()；窗口标题按页覆盖（PageBase.WindowTitle）。
// WebView2/桥/命令分发协议已随全原生形态移除（D-WN-1）。
// 版本检查（engine-gui-update-check D-UC-5/D-UC-8/D-UC-10）：启动就绪后后台自动查一轮（单飞+30 分钟缓存，失败静默）；
// 顶部 UpdateBar 显示客户端新版本（Informational）或内置引擎落后（Warning），可关闭（本次会话记住）；
// 启动失败按 ShellViewModel.BootFailureKey 的原因键取文案（缺 engine-root vs 缺 node/超时），语言切换按原因重取。
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace EngineGuiWinUI;

public sealed partial class MainWindow : Window
{
    private AppWindow? _appWindow;
    private CancellationTokenSource? _bootCts;
    private bool _bootReady;
    private bool _updateCheckStarted;
    private bool _closingUpdateBar;
    private string _currentTheme = "dark"; // 服务端 settings.theme 缺省（server.js engine.js readSettings 实读）
    private bool _customTitleBar;          // extend-into-titlebar 已启用（不支持/失败时顶栏折叠、回退系统标题栏）

    public MainWindow()
    {
        // WinUI3 unpackaged 自定义入口（DISABLE_XAML_GENERATED_MAIN）下 UI 线程可能缺 SynchronizationContext
        // ——await 续体落线程池，后续所有元素读写抛 RPC_E_WRONG_THREAD「应用程序调用一个已为另一线程
        // 整理的接口」（元素级冒烟实证的空消息 COMException 真因）。显式安装 DispatcherQueue 同步上下文
        // （WinUI3 官方形态）——全部异步 boot/页面链路的续体自此回 UI 线程。
        if (SynchronizationContext.Current == null)
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(
                    new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()));
                ServerHost.Log($"sync ctx: 已安装 {SynchronizationContext.Current?.GetType().Name}");
            }
            catch (Exception e)
            {
                ServerHost.Log($"sync ctx 安装失败: [{e.GetType().Name}] {e.Message}");
            }
        }
        ServerHost.Log($"sync ctx: 当前={SynchronizationContext.Current?.GetType().FullName ?? "<null>"}");
        InitializeComponent();
        Services.Window = this; // 页面导航入口 + FolderPicker 宿主（页面业务轮起用）
        WindowIcon.Apply(this); // 标题栏/任务栏品牌图标（exe 资源须显式贴到窗口类，见 WindowIcon.cs 头注）
        ApplyBackdrop(); // D-WN-2.3 降级链：Mica(22621+) → Acrylic(22000+) → 纯色窗底（整窗透出）
        _appWindow = AppWindow.GetFromWindowId(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)));
        TryEnableCustomTitleBar();

        BuildNavItems();
        WireShell();
        ApplyShellStrings();

        RootGrid.ActualThemeChanged += (_, _) => { ApplyTitleBarThemeColors(); ApplyThemeToggle(); };
        RootGrid.Loaded += (_, _) => ApplyTitleBarThemeColors();
        ApplyTitleBarThemeColors(); // D-WN-2.1：标题栏前景随明暗主题配色；背景留 null 交 backdrop
        LocalizationService.LanguageChanged += OnLanguageChanged;

        Closed += (_, _) =>
        {
            LocalizationService.LanguageChanged -= OnLanguageChanged;
            Services.UpdateCheck.Changed -= OnUpdateCheckChanged;
            ServerHost.Shutdown();   // 收尸双保险之优雅路径（Job Object 兜崩溃/强杀，D-WN-3.3）
            _bootCts?.Cancel();
        };
        _ = BootAsync();
    }

    // ---- D-WN-2.3 Mica 降级链（上轮真机验证过的分支语义平移；全原生后 Mica 整窗可见） ----
    private void ApplyBackdrop()
    {
        int build = Environment.OSVersion.Version.Build;
        if (build >= 22621)
        {
            SystemBackdrop = new MicaBackdrop();
            ServerHost.Log("backdrop=Mica（build>=22621）");
        }
        else if (build >= 22000)
        {
            SystemBackdrop = new DesktopAcrylicBackdrop();
            ServerHost.Log("backdrop=DesktopAcrylic（22000..22620）");
        }
        else
        {
            ServerHost.Log($"backdrop=纯色窗底（build={build}<22000，Mica/Acrylic 特性不支持）");
        }
    }

    // 内容树瞬断期（跨线程续体已由 sync-ctx 安装根治；锁屏/断连等残余场景）元素写可能抛 COMException——
    // 写统一走 UiWrite 逐写兜底（按调用点节流日志，不熔断——瞬断可自愈，boot 收尾另有重试）；
    // 健康会话（用户真机）零触发。
    private readonly HashSet<string> _uiWriteLogged = new();

    private void UiWrite(Action write, string what)
    {
        try { write(); }
        catch (Exception e)
        {
            // 内容树瞬断（会话锁屏/断连期）可自愈（元素级冒烟实证：树恢复后元素可见）——逐写兜底不熔断；
            // 每调用点仅记首条失败日志，避免死树期日志风暴。
            if (_uiWriteLogged.Add(what))
                ServerHost.Log($"UI 写失败（{what}）——内容树瞬断，由 boot 收尾重试恢复: [{e.GetType().Name}] {e.Message}");
        }
    }

    // 会话断连/窗口内容树失效时 ActualTheme/RequestedTheme 等 FrameworkElement 属性抛空消息 COMException
    // （元素级冒烟实证，本会话多次复现）——读取统一走此兜底：降级 dark 并记日志，绝不打断 boot/业务链。
    private ElementTheme SafeActualTheme()
    {
        try { return RootGrid.ActualTheme; }
        catch (Exception e)
        {
            ServerHost.Log($"ActualTheme 暂不可读（降级 dark）: [{e.GetType().Name}] {e.Message}");
            return ElementTheme.Dark;
        }
    }

    // ---- 自绘顶栏（2026-12-25 /fix）：extend-into-titlebar + 40px 品牌顶栏 + 系统 caption 按钮透过 ----
    // Vue 老客户端 40px 顶栏同款：品牌渐变砖 + 「engine 工作台」+ 主题切换钮；左侧 NavigationView 窗格保留。
    // 窗口按钮仍由系统绘制（贴靠布局/读屏/关闭钮红悬停不丢），这里只把按钮底色透明化、前景随主题；
    // 拖拽区 = TitleBarDragRegion（品牌区 + 中间空白），主题钮在它右列（不在拖拽区，交互不受影响）。
    private void TryEnableCustomTitleBar()
    {
        if (_appWindow == null) return;
        try
        {
            if (!AppWindowTitleBar.IsCustomizationSupported())
            {
                ServerHost.Log("自绘顶栏：系统不支持标题栏定制，回退系统标题栏");
                TitleBarShell.Visibility = Visibility.Collapsed; // 行高 Auto → 整行收起
                return;
            }
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(TitleBarDragRegion);
            _customTitleBar = true;
            TitleBarShell.Loaded += (_, _) => ApplyTitleBarInsets();
            TitleBarShell.SizeChanged += (_, _) => ApplyTitleBarInsets();
            ApplyTitleBarInsets();
            ServerHost.Log("自绘顶栏：已启用（extend-into-titlebar）");
        }
        catch (Exception e)
        {
            ServerHost.Log($"自绘顶栏启用失败，回退系统标题栏: [{e.GetType().Name}] {e.Message}");
            _customTitleBar = false;
            try
            {
                ExtendsContentIntoTitleBar = false;
                SetTitleBar(null);
                TitleBarShell.Visibility = Visibility.Collapsed;
            }
            catch { /* 已回退 */ }
        }
    }

    // 右侧系统 caption 按钮区占位：RightInset 是物理像素，XAML 列宽是逻辑像素（按 RasterizationScale 折算）。
    private void ApplyTitleBarInsets()
    {
        if (_appWindow == null || !_customTitleBar) return;
        try
        {
            var scale = TitleBarShell.XamlRoot?.RasterizationScale ?? 1.0;
            var raw = _appWindow.TitleBar.RightInset;
            var inset = raw > 0 ? raw / scale : 138.0;
            if (double.IsNaN(inset) || inset <= 0) inset = 138.0;
            if (Math.Abs(TitleBarRightInset.Width.Value - inset) > 0.5)
                TitleBarRightInset.Width = new GridLength(inset);
        }
        catch (Exception e)
        {
            ServerHost.Log($"自绘顶栏 inset 计算失败（保持缺省 138）: [{e.GetType().Name}] {e.Message}");
        }
    }

    private void OnTitleThemeClick(object sender, RoutedEventArgs e) => _ = ToggleThemeAsync();

    private void ApplyTitleBarThemeColors()
    {
        if (_appWindow == null) return;
        bool dark = SafeActualTheme() != ElementTheme.Light;
        var fg = dark ? Color.FromArgb(255, 0xd7, 0xe0, 0xe8) : Color.FromArgb(255, 0x1f, 0x2a, 0x37);
        var dim = dark ? Color.FromArgb(255, 0x84, 0x94, 0xa4) : Color.FromArgb(255, 0x5f, 0x70, 0x86);
        _appWindow.TitleBar.ForegroundColor = fg;
        _appWindow.TitleBar.ButtonForegroundColor = fg;
        if (!_customTitleBar)
        {
            // 系统标题栏回退路径：保持 2026-12-25 前行为（背景留 null 交 backdrop）
            return;
        }
        // 自绘顶栏：系统按钮底透出自绘顶栏（色值照 Vue .wc-btn：文字色 9% / 16% 悬停与按下；关闭钮悬停由系统保红）
        var tb = _appWindow.TitleBar;
        tb.InactiveForegroundColor = dim;
        tb.ButtonInactiveForegroundColor = dim;
        tb.ButtonBackgroundColor = Colors.Transparent;
        tb.ButtonInactiveBackgroundColor = Colors.Transparent;
        tb.ButtonHoverForegroundColor = fg;
        tb.ButtonPressedForegroundColor = fg;
        tb.ButtonHoverBackgroundColor = dark ? Color.FromArgb(24, 255, 255, 255) : Color.FromArgb(24, 0, 0, 0);
        tb.ButtonPressedBackgroundColor = dark ? Color.FromArgb(41, 255, 255, 255) : Color.FromArgb(41, 0, 0, 0);
        // BackgroundColor 不设：顶栏底由 XAML 的 LayerFillColorDefaultBrush 自绘
    }

    // ---- 导航模型：NavigationRegistry 单一事实源 → 窗格项生成 + Frame 导航 ----
    // 图标给 compact 窗格（窗格收起后仅剩图标）保持可辨识；取 Segoe Fluent Icons 常用字形。
    private void BuildNavItems()
    {
        Nav.MenuItems.Clear();
        Nav.FooterMenuItems.Clear();
        foreach (var item in NavigationRegistry.Tabs)
        {
            var nvi = new NavigationViewItem { Content = item.Title, Tag = item.Tag, Icon = new FontIcon { Glyph = PaneGlyph(item.Tag) } };
            if (item.InPaneFooter) Nav.FooterMenuItems.Add(nvi);
            else Nav.MenuItems.Add(nvi);
        }
        Nav.SelectedItem = Nav.MenuItems.OfType<NavigationViewItem>().FirstOrDefault();
    }

    private static string PaneGlyph(string tag) => tag switch
    {
        NavigationRegistry.ProjectsTag => "\uE8B7",  // Folder
        NavigationRegistry.StacksTag => "\uE81E",    // MapLayers
        NavigationRegistry.SettingsTag => "\uE713",  // SettingS
        NavigationRegistry.AboutTag => "\uE946",     // Info
        _ => "\uE7C3",                               // Page（兜底）
    };

    /// <summary>按 tag 在主菜单区与窗格脚部两个集合里找窗格项（高亮同步与程序化选中共用）。</summary>
    private NavigationViewItem? FindNavItem(string tag) =>
        Nav.MenuItems.OfType<NavigationViewItem>().FirstOrDefault(i => (string?)i.Tag == tag)
        ?? Nav.FooterMenuItems.OfType<NavigationViewItem>().FirstOrDefault(i => (string?)i.Tag == tag);

    // 第二期（D-WN-13.4）：页签点击改走 ItemInvoked——「用户每次点页签项都触发，包括已选中的那一项」；
    // 程序化改选中（下面 NavigateTo 与 OnRootFrameNavigated 里的高亮同步）不触发本事件，所以不需要抑制标志。
    // 只处理 SelectionChanged 时有两个问题：详情页把「项目」页签点亮后，再点「项目」不触发 SelectionChanged，
    // 回不了列表；若沿用 SelectionChanged 又在 Navigated 里设选中项，处理器会把二级页顶回页签页。
    private void OnNavItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer is not NavigationViewItem { Tag: string tag }) return;
        NavigateTo(tag);
    }

    /// <summary>按注册 tag 导航（页签外页面/壳上按钮统一入口；页面经 Services.Window 调用）。</summary>
    public void NavigateToTag(string tag) => NavigateTo(tag);

    private void NavigateTo(string tag)
    {
        var entry = NavigationRegistry.Find(tag);
        if (entry == null) return;
        if (entry.IsTab)
        {
            // 页签页：先把高亮同步过去（程序化改选中不触发 ItemInvoked）
            var item = FindNavItem(tag);
            if (item != null && !ReferenceEquals(Nav.SelectedItem, item)) Nav.SelectedItem = item;
        }
        // 导航一律显式做：页签外页面直达；同页签再入 = 新实例重建（如「再点一次项目页签回列表」、添加完成回列表的数据重拉）
        RootFrame.Navigate(entry.PageType);
    }

    /// <summary>项目卡进入详情（D-WN-13.2）：二级页一律带状态对象导航（至少含项目 id）。</summary>
    public void NavigateToProject(ProjectNavState state)
    {
        var entry = NavigationRegistry.Find(NavigationRegistry.ProjectTag);
        if (entry == null)
        {
            ServerHost.Log($"项目详情页未登记（ProjectTag；project={state.ProjectId}）");
            return;
        }
        RootFrame.Navigate(entry.PageType, state);
    }

    /// <summary>栈卡 / 新建技术栈成功进入栈详情（第五期，D-P5-1）：带栈名的状态对象导航。
    /// 归属页签高亮与窗口标题在 Navigated 里随动（与 NavigateToProject 同一路径）。</summary>
    public void NavigateToStack(StackNavState state)
    {
        var entry = NavigationRegistry.Find(NavigationRegistry.StackDetailTag);
        if (entry == null)
        {
            ServerHost.Log($"栈详情页未登记（StackDetailTag；stack={state.Name}）");
            return;
        }
        RootFrame.Navigate(entry.PageType, state);
    }

    /// <summary>技术栈广场详情页进入（engine-stack-market D-SM-12.4 / §3.3）：带栈名的状态对象导航。
    /// 归属页签高亮与窗口标题在 Navigated 里随动（与 NavigateToStack 同一路径）。</summary>
    public void NavigateToMarketStack(StackMarketNavState state)
    {
        var entry = NavigationRegistry.Find(NavigationRegistry.StackMarketDetailTag);
        if (entry == null)
        {
            ServerHost.Log($"技术栈广场详情页未登记（StackMarketDetailTag；stack={state.Name}）");
            return;
        }
        RootFrame.Navigate(entry.PageType, state);
    }

    /// <summary>直达技术栈页的「技术栈广场」段（D-SM-12.1 / §3.3）：项目详情「去技术栈广场」与广场详情返回链接
    /// 都走这里；带 StacksNavState(Market:true) 导航，页签高亮在 Navigated 里随归属页签同步。</summary>
    public void NavigateToStacksMarket()
    {
        RootFrame.Navigate(typeof(StacksPage), new StacksNavState(Market: true));
    }

    /// <summary>重新 Navigate 到当前页并回放它的状态（语言切换、首启向导完成后用；D-WN-13.3）——
    /// 带参数的页面（如详情页的项目 id）无参重建会丢参数，所以把 CaptureState() 作为参数再传入。</summary>
    private void RebuildCurrentPage()
    {
        if (RootFrame.Content is not Page page) return;
        RootFrame.Navigate(page.GetType(), (page as PageBase)?.CaptureState());
    }

    // 导航完成后：窗格项高亮随「当前页归属页签」同步（D-WN-13.4）+ 窗口标题按页覆盖（D-WN-13.6）。
    // 新建入口不再随页显隐：SplitButton 常驻窗格顶（compose 语义，2026-12-13 方案 B）。
    private void OnRootFrameNavigated(object sender, Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        var ownerTag = NavigationRegistry.OwnerTagOf(RootFrame.Content?.GetType() ?? e.SourcePageType);
        if (ownerTag != null)
        {
            var item = FindNavItem(ownerTag);
            if (item != null && !ReferenceEquals(Nav.SelectedItem, item)) Nav.SelectedItem = item;
        }
        ApplyWindowTitle();
    }

    /// <summary>窗口标题按页覆盖（D-WN-13.6）：当前页的 PageBase.WindowTitle，缺省应用名。
    /// 页面在标题依赖的数据变化后（如详情页总览到达、备注保存后）调用。</summary>
    public void RefreshWindowTitle() => UiWrite(ApplyWindowTitle, "WindowTitle");

    private void ApplyWindowTitle()
    {
        var title = (RootFrame.Content as PageBase)?.WindowTitle ?? S("Shell.WindowTitle");
        Title = title; // 窗口标题（单实例二启聚焦按「含应用名」匹配，D-WN-13.6）
        if (_appWindow != null) _appWindow.Title = title; // 任务栏/Alt-Tab 语境同步
    }

    // ---- 壳上按钮与事件（引擎信息钮/主题切换项/窗格新建入口） ----
    private void WireShell()
    {
        var shell = Services.Shell;
        shell.ThemeChanged += (_, theme) => ApplyTheme(theme);
        shell.SettingsChanged += (_, _) => UiWrite(ApplyBadge, "ApplyBadge");
        shell.SettingsChanged += (_, _) => UiWrite(ApplyUpdateBar, "UpdateBar.settings");
        Services.UpdateCheck.Changed += OnUpdateCheckChanged;
        RootFrame.Navigated += OnRootFrameNavigated;
        // 窗格开合与形态一变就重算引擎信息行的显隐（模板套上前状态还没定，Loaded 再补一次）
        Nav.RegisterPropertyChangedCallback(NavigationView.IsPaneOpenProperty, (_, _) => ApplyPaneFooterVisibility());
        Nav.DisplayModeChanged += (_, _) => ApplyPaneFooterVisibility();
        Nav.Loaded += (_, _) => ApplyPaneFooterVisibility();
    }

    private void OnUpdateCheckChanged(object? sender, EventArgs e) => UiWrite(ApplyUpdateBar, "UpdateBar");

    private void OnBadgeClick(object sender, RoutedEventArgs e) => NavigateTo(NavigationRegistry.SettingsTag);

    // 窗格没拉开时（收成 48px 图标栏，或 Minimal 模式下整块收起）引擎信息行放不下，整块隐藏。
    // 只看 IsPaneOpen：展开模式下被用户收起时 DisplayMode 不变（仍是 Expanded），按形态判断会漏掉这种收起。
    private void ApplyPaneFooterVisibility()
    {
        var visibility = Nav.IsPaneOpen ? Visibility.Visible : Visibility.Collapsed;
        if (PaneFooterPanel.Visibility != visibility) PaneFooterPanel.Visibility = visibility;
    }

    /// <summary>添加项目页直达（「项目」页头新建入口的导航出口，2026-12-13）：mode = AddProjectPage.ManualModeParam
    /// 带参进手动表单；其余值进缺省模式。页内两模式卡仍可随时互切。</summary>
    public void NavigateToAdd(string mode) => RootFrame.Navigate(typeof(AddProjectPage), mode);

    private async Task ToggleThemeAsync()
    {
        var next = Services.Shell.CurrentTheme == "light" ? "dark" : "light";
        try
        {
            await Services.Shell.SetThemeAsync(next); // 应用（ThemeChanged→ApplyTheme）+ 落库
        }
        catch (Exception ex)
        {
            ServerHost.Log($"主题切换失败: [{ex.GetType().Name}] {ex.Message}");
        }
    }

    // ---- D-WN-2.4 明暗主题跟随：RootGrid 即时切换 + PUT /api/settings {theme}（双客户端同键事实源） ----
    private void ApplyTheme(string theme)
    {
        _currentTheme = theme == "light" ? "light" : "dark"; // 仅图标/提示联动用；事实源=ShellViewModel.CurrentTheme
        ApplyThemeToggle();
        TryApplyRootTheme();
    }

    // 窗口内容树未就绪时 set_RequestedTheme 抛 COMException（元素级冒烟实证，空 Message/WinRT HR）——
    // 挂 RootGrid.Loaded 后补应用一次；Loaded 已触发后的正常切换直接生效。
    private bool _themeRetryHooked;

    private void TryApplyRootTheme()
    {
        var elementTheme = _currentTheme == "light" ? ElementTheme.Light : ElementTheme.Dark;
        try
        {
            RootGrid.RequestedTheme = elementTheme;
        }
        catch (Exception e)
        {
            ServerHost.Log($"RequestedTheme 暂不可设（Loaded 后补应用）: [{e.GetType().Name}] {e.Message}");
            if (!_themeRetryHooked)
            {
                _themeRetryHooked = true;
                RootGrid.Loaded += (_, _) => { _themeRetryHooked = false; TryApplyRootTheme(); };
            }
        }
    }

    // 顶栏右侧主题钮：图标与提示都表示「点了会切到什么」——当前浅色→太阳「切到深色」，当前深色→月亮「切到浅色」
    private void ApplyThemeToggle()
    {
        bool light = _currentTheme == "light";
        UiWrite(() =>
        {
            TitleThemeIcon.Glyph = light ? "\uE708" : "\uE706";
            var tip = S(light ? "Shell.ToDark" : "Shell.ToLight");
            AutomationProperties.SetName(TitleThemeToggle, tip);
            ToolTipService.SetToolTip(TitleThemeToggle, tip);
        }, "ThemeToggle.icon");
    }

    // ---- 文案装配（D-WN-5）：壳 chrome 全代码侧取串；语言切换经 ApplyShellStrings + 页面重建刷新 ----
    private string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }

    private void ApplyShellStrings()
    {
        // 窗口标题按页覆盖：当前页的 PageBase.WindowTitle，缺省应用名（第二期前这里恒为 Shell.WindowTitle）
        ApplyWindowTitle();
        UiWrite(() =>
        {
            TitleBarBrandWord.Text = S("Shell.WorkbenchWord"); // 顶栏品牌词「工作台 / Workbench」，跟语言切换
            foreach (var item in Nav.MenuItems.OfType<NavigationViewItem>().Concat(Nav.FooterMenuItems.OfType<NavigationViewItem>()))
            {
                var entry = NavigationRegistry.Find((string?)item.Tag ?? "");
                if (entry != null) item.Content = entry.Title;
            }

            BootMsg.Text = S("Shell.BootStarting");
            BootErrorBar.Message = S(Services.Shell.BootFailureKey);
            BootRetry.Content = S("Shell.BtnRetry");
            BootExit.Content = S("Shell.BtnExit");
        }, "ApplyShellStrings.chrome");
        ApplyBadge();
        ApplyThemeToggle();
        UiWrite(ApplyUpdateBar, "UpdateBar.strings");
    }

    // ---- 壳层更新提示条（engine-gui-update-check D-UC-8） ----
    // 客户端新版本优先（Informational），否则内置引擎落后（Warning）；用户本次会话关闭后不再自动弹出。
    private void ApplyUpdateBar()
    {
        var svc = Services.UpdateCheck;
        if (svc.ShellNoticeDismissed)
        {
            HideUpdateBar();
            return;
        }
        var snapshot = svc.Snapshot;
        var currentClient = UpdateCheckCore.CurrentClientVersion;
        var client = UpdateCheckCore.EvaluateClient(snapshot, currentClient);
        if (client.State == UpdateClientState.UpdateAvailable)
        {
            UpdateBar.Severity = InfoBarSeverity.Informational;
            UpdateBar.Message = S("Shell.UpdateAvailable", client.LatestVersion ?? "", currentClient);
            UpdateBarBtn.Content = S("Shell.ViewAbout");
            AutomationProperties.SetName(UpdateBarBtn, S("Shell.ViewAbout"));
            ShowUpdateBar();
            return;
        }
        var engineVersion = Services.Shell.CurrentSettings is { Ok: true } settings ? settings.EngineVersion : null;
        var engine = UpdateCheckCore.EvaluateEngine(snapshot, engineVersion);
        if (engine.State == UpdateEngineState.Behind && !string.IsNullOrEmpty(engineVersion))
        {
            UpdateBar.Severity = InfoBarSeverity.Warning;
            UpdateBar.Message = S("Shell.EngineBehind", engineVersion, engine.LatestVersion ?? "");
            UpdateBarBtn.Content = S("Shell.ViewAbout");
            AutomationProperties.SetName(UpdateBarBtn, S("Shell.ViewAbout"));
            ShowUpdateBar();
            return;
        }
        HideUpdateBar();
    }

    private void ShowUpdateBar()
    {
        if (UpdateBar.Visibility != Visibility.Visible) UpdateBar.Visibility = Visibility.Visible;
        if (UpdateBar.IsOpen) return;
        _closingUpdateBar = true;
        try { UpdateBar.IsOpen = true; }
        finally { _closingUpdateBar = false; }
    }

    private void HideUpdateBar()
    {
        _closingUpdateBar = true;
        try
        {
            if (UpdateBar.IsOpen) UpdateBar.IsOpen = false;
            if (UpdateBar.Visibility != Visibility.Collapsed) UpdateBar.Visibility = Visibility.Collapsed;
        }
        finally { _closingUpdateBar = false; }
    }

    private void OnUpdateBarClosed(InfoBar sender, InfoBarClosedEventArgs args)
    {
        if (_closingUpdateBar) return;
        Services.UpdateCheck.DismissShellNotice();
        UiWrite(HideUpdateBar, "UpdateBar.closed");
    }

    private void OnUpdateBarAction(object sender, RoutedEventArgs e) => NavigateTo(NavigationRegistry.AboutTag);

    /// <summary>导航条引擎信息（App.vue .nav-badge 同形）：「engine-cli 版本 · 引擎目录名（来源）」，点击进设置页。</summary>
    private void ApplyBadge()
    {
        var s = Services.Shell.CurrentSettings;
        UiWrite(() =>
        {
            if (s == null)
            {
                BadgeBtn.Visibility = Visibility.Collapsed;
                return;
            }
            BadgeBtn.Visibility = Visibility.Visible;
            if (!s.Ok)
            {
                BadgeText.Text = S("PageList.EngineDown");
                ToolTipService.SetToolTip(BadgeBtn, S("Shell.BadgeEngineDownTip"));
                return;
            }
            var root = s.EffectiveRoot ?? "";
            var parts = root.Split('\\', '/');
            var tail = parts.Length > 0 ? parts[^1] : "";
            var src = s.Source == "manual" ? S("Shell.SourceManualShort") : S("Shell.SourceAutoShort");
            BadgeText.Text = $"engine-cli {s.EngineVersion ?? "?"} · {tail}{S("Common.Paren", src)}"; // 括注取串（P6 §4.5 #1）
            ToolTipService.SetToolTip(BadgeBtn, S("Shell.BadgeTip", root, src));
        }, "ApplyBadge.text");
    }

    // 语言切换 → chrome 重装配 + 当前页重建（页面重建粒度，D-WN-5.2/D-WN-11 回访项）。
    // 重建带当前页的状态（D-WN-13.3）：新实例 OnNavigatedTo → ApplyStrings 即新语言，带参页面不丢参数。
    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        ApplyShellStrings();
        if (RootFrame.Content is Page && _bootReady) RebuildCurrentPage();
    }

    // ---- D-WN-3 启动序列：探活→复用｜spawn→等待≤20s→应用服务端偏好→导航默认页；失败落壳原生错误态 ----
    private async Task BootAsync()
    {
        try
        {
            await BootAsyncCore();
        }
        catch (OperationCanceledException)
        {
            return; // 窗口关闭
        }
        catch (Exception ex)
        {
            // fire-and-forget 任务链上的异常不可观测（UnobservedTaskException）——显式落日志并落错误态
            var stack = string.Join(" <- ", (ex.StackTrace ?? "").Split('\n').Take(5).Select(l => l.Trim()));
            ServerHost.Log($"boot 异常: [{ex.GetType().FullName}] {ex.Message} @ {stack}");
            UiWrite(() =>
            {
                BootRing.IsActive = false;
                BootErrorBar.IsOpen = true;
                BootActions.Visibility = Visibility.Visible;
            }, "BootPanel.booterror");
        }
    }

    private async Task BootAsyncCore()
    {
        _bootCts = new CancellationTokenSource();
        var ct = _bootCts.Token;
        UiWrite(() =>
        {
            BootPanel.Visibility = Visibility.Visible;
            BootRing.IsActive = true;
            BootRing.Visibility = Visibility.Visible;
            BootMsg.Visibility = Visibility.Visible;
            BootErrorBar.IsOpen = false;
            BootActions.Visibility = Visibility.Collapsed;
        }, "BootPanel.show");

        try
        {
            await Services.Shell.BootAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return; // 窗口已关
        }

        if (Services.Shell.BootState == ShellBootState.Failed)
        {
            UiWrite(() =>
            {
                BootRing.IsActive = false;
                BootRing.Visibility = Visibility.Collapsed;
                BootMsg.Visibility = Visibility.Collapsed;
                BootErrorBar.Message = S(Services.Shell.BootFailureKey);
                BootErrorBar.IsOpen = true;
                BootActions.Visibility = Visibility.Visible;
            }, "BootPanel.error");
            return;
        }

        ServerHost.Log("boot: ready——收启动遮罩");
        _bootReady = true;
        FinalizeBootUi();
        ScheduleBootFinalizeRetry(); // 内容树瞬断时收尾失败（遮罩未收）→ 每秒重试至成功
        ServerHost.Log("boot: 完成");
    }

    // boot 收尾：收遮罩 → chrome 装配 → 导航默认页 → 首启向导。各步经 UiWrite 兜底，
    // 遮罩未收（瞬断期写失败）由 ScheduleBootFinalizeRetry 每秒重试本方法直至收起。
    private void FinalizeBootUi()
    {
        UiWrite(() => BootPanel.Visibility = Visibility.Collapsed, "BootPanel.hide");
        ApplyShellStrings();
        if (!_navigated)
            UiWrite(() => { NavigateTo(NavigationRegistry.Default.Tag); _navigated = true; }, "NavigateTo.default");
        if (!_onboardingStarted)
        {
            _onboardingStarted = true;
            _ = MaybeOnboardingAsync(); // D-WN-6.6：onboarded=false 时弹首启向导（全新用户首启路径）
        }
        if (!_updateCheckStarted)
        {
            _updateCheckStarted = true;
            _ = StartupUpdateCheckAsync(); // D-UC-5：启动就绪后后台自动查一轮（不阻塞启动、失败静默）
        }
    }

    // 启动自动检查（每次进程最多一轮；结果经 UpdateCheck.Changed 刷新壳层提示条，完成后再兜底 ApplyUpdateBar 一次）
    private async Task StartupUpdateCheckAsync()
    {
        try
        {
            await Services.UpdateCheck.CheckAsync(force: false);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception e)
        {
            ServerHost.Log($"启动更新检查失败: [{e.GetType().Name}] {e.Message}");
            return;
        }
        UiWrite(ApplyUpdateBar, "UpdateBar.startup");
    }

    private bool _navigated;
    private bool _onboardingStarted;

    private void ScheduleBootFinalizeRetry()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        var tries = 0;
        t.Tick += (_, _) =>
        {
            tries++;
            bool hidden;
            try { hidden = BootPanel.Visibility == Visibility.Collapsed; }
            catch { hidden = false; }
            if (hidden || !_bootReady || tries > 15) { t.Stop(); return; }
            FinalizeBootUi();
        };
        t.Start();
    }

    // ---- D-WN-6.6 首启向导：settings.onboarded 非 true 时弹（新装机/清空 settings.json）；完成回列表刷新 ----
    private async Task MaybeOnboardingAsync()
    {
        var s = Services.Shell.CurrentSettings;
        if (s == null) { ServerHost.Log("onboarding: CurrentSettings 为空——跳过"); return; }
        if (s.Onboarded) { ServerHost.Log("onboarding: 已完成——跳过"); return; }
        ServerHost.Log($"首启向导触发（onboarded=false）XamlRoot={RootGrid.XamlRoot != null}");
        // boot 收尾早于窗口首帧时 XamlRoot 尚未挂载（ContentDialog.ShowAsync 必须 XamlRoot）——等待就绪 ≤15s
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while ((RootGrid.XamlRoot == null || !RootGrid.IsLoaded) && sw.Elapsed.TotalSeconds < 15)
            await Task.Delay(200);
        var xamlRoot = RootGrid.XamlRoot;
        if (xamlRoot == null)
        {
            ServerHost.Log("首启向导跳过：XamlRoot 15s 未就绪");
            return;
        }
        var dialog = new OnboardingDialog(s)
        {
            XamlRoot = xamlRoot,
        };
        try
        {
            await dialog.ShowAsync();
        }
        catch (Exception ex)
        {
            // fire-and-forget 任务链上的异常不可观测（UnobservedTaskException）——显式落日志
            ServerHost.Log($"首启向导弹出失败: [{ex.GetType().FullName}] {ex.Message}");
            return;
        }
        // 向导完成 → 当前页（列表）重建拉数据（引擎位置/默认位置可能已变更）
        RebuildCurrentPage();
    }

    private void OnBootRetry(object sender, RoutedEventArgs e)
    {
        ServerHost.Log("启动错误态：用户点重试");
        _ = BootAsync();
    }

    private void OnBootExit(object sender, RoutedEventArgs e) => Close();
}
