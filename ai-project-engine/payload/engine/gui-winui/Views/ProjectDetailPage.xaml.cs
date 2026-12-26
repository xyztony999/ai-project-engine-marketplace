// 项目详情页（第二期，11-design-p2.md §1.6–§1.9 / §4.2）：详情页壳——页头导航行、项目头、分区列、消息条、页级状态面板。
// 本类实现 IDetailSectionHost（分区的宿主）。
//
// 生命周期与数据流（§1.8）：
//   OnNavigatedTo   读 e.Parameter → ProjectNavState；base（ApplyStrings）；各分区 Init（带回放状态）
//   Loaded          启动 LoadAsync（幂等：只启动一次）；参数不是 ProjectNavState 时记下「项目不存在」，到 Loaded 才回列表
//                   （导航进行中不发第二次导航——这种重入在 WinUI 里不稳）；Unloaded 取消并丢弃在途结果
//   LoadAsync       GET /api/overview 与 GET /api/settings 并行
//                   ├ 找不到该 id → 待显消息 PageDetail.GoneToast → 回项目列表（P2-08）
//                   ├ 找到       → 页头套用行 → 刷新窗口标题 → 各分区 SetRow(row, Overview)
//                   └ 失败       → 页级失败态（引擎不可用 / 服务端短句 / PageDetail.LoadFailed）（P2-09）
//   RequestRefresh  分区写操作后：重拉 /api/overview → 页头 → 各分区 SetRow(row, reason)；在途时合并为再拉一次
//                   └ 重拉后找不到该 id（期间项目被删）→ 同「项目不存在」分支；重拉因别的原因失败 → 消息条 + 诊断日志，
//                     页面上已有的内容不动
// settings 并行取是为了版本尾注的「当前引擎版本」，并顺带回填 Shell.NoteSettings。settings 失败不致命：记日志，
// 版本取 Shell.CurrentSettings?.EngineVersion。Vue 这里是 Promise.all 一损俱损、随后误报「项目已不存在」（V-9）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;

/// <summary>锚点胶囊（页头导航行右侧）：分区 id + 胶囊文字（取自分区登记表的胶囊键）。</summary>
public sealed record NavPillVm(string SectionId, string Text);

public sealed partial class ProjectDetailPage : PageBase, IDetailSectionHost
{
    public ProjectDetailViewModel Vm { get; } = new();

    private readonly List<(DetailSectionItem Item, IProjectSection Section)> _sections = new();
    private ProjectNavState? _nav;           // 导航参数；null = 参数不对（按「项目不存在」处理）
    private string? _engineVer;
    private CancellationTokenSource? _cts;
    private int _loadSeq;                    // 页面每次进入一个加载序号：await 之后序号不符即丢弃（D-WN-15.6）
    private bool _loadStarted;               // Loaded 幂等：只启动一次
    private bool _refreshing;
    private bool _refreshPending;            // 在途时合并为再拉一次
    private ProjectChange _pendingReason;
    private bool _installingMissing;         // 缺栈一键安装在途（防重入）

    private bool IsAlive => _cts is { IsCancellationRequested: false };

    public ProjectDetailPage()
    {
        InitializeComponent();
        WireInfoBar(DetailMsgBar);
        DetailState.Prefix = "Detail";       // 普通属性，代码侧赋
        BuildSections();
        Loaded += OnPageLoaded;
        Unloaded += OnPageUnloaded;
        // 尾注的前景是代码侧直接赋的资源画刷——主题切换时重取（直接赋的画刷会停在取它时的那一套主题上）
        PageRoot.ActualThemeChanged += (_, _) => ApplyTailBrush();
    }

    // 窗口标题按页覆盖（P2-05）：{备注或路径} — {应用名}；总览到达后随页头更新
    public override string? WindowTitle =>
        Vm.HasRow ? S("PageDetail.WindowTitle", Vm.Title, S("Shell.WindowTitle")) : null;

    protected override void ApplyStrings()
    {
        DetailBackLink.Content = S("PageDetail.Back");
        DetailRebindBtn.Content = S("PageDetail.RebindBtn");
        DetailNoteSaveBtn.Content = S("Common.Save");
        DetailNoteCancelBtn.Content = S("Common.Cancel");
        DetailRebindApplyBtn.Content = S("PageDetail.RebindApply");
        DetailRebindCancelBtn.Content = S("Common.Cancel");
        DetailNoteBox.PlaceholderText = S("PageDetail.NotePlaceholder");
        DetailRebindBox.PlaceholderText = S("PageDetail.RebindPlaceholder");
        DetailOsAutoRadio.Content = S("PageDetail.OsOptAuto");
        DetailOsOpenRadio.Content = S("PageDetail.OsOptOpen");
        DetailOsClosedRadio.Content = S("PageDetail.OsOptClosed");
        DetailOsSaveBtn.Content = S("Common.Save");
        DetailOsCancelBtn.Content = S("Common.Cancel");
        DetailMissingInstallBtn.Content = S("PageDetail.MissingInstallBtn");
        DetailMissingMarketLink.Content = S("PageDetail.MissingMarketLink");
        BuildPills();
        Vm.ReapplyTexts();
    }

    // ---- 分区列与锚点胶囊：按登记表生成（加分区 = 一条登记 + 一个分区控件） ----

    private void BuildSections()
    {
        foreach (var item in DetailSectionRegistry.Items)
        {
            IProjectSection section;
            try
            {
                section = DetailSectionRegistry.Create(item);
            }
            catch (Exception e)
            {
                // 分区控件实例化失败不得拖垮整页：留痕并跳过这一条（页头与其它分区照常）
                FailureText.LogUnexpected(e, $"分区控件实例化失败（{item.Id}）"); // i18n-ignore: 诊断日志（不上屏）
                continue;
            }
            _sections.Add((item, section));
            SectionsHost.Children.Add((UIElement)section);
        }
    }

    private void BuildPills()
    {
        // 锚点胶囊 = 登记表中「进锚点导航」的条目按次序生成，文字取胶囊键（缺键时取串原样返回键名，页头上直接可观测）
        DetailNavPills.ItemsSource = DetailSectionRegistry.AnchorNav
            .Select(i => new NavPillVm(i.Id, S(i.EffectivePillKey ?? "")))
            .ToList();
    }

    private void OnPillClick(object sender, RoutedEventArgs e)
    {
        // 锚点胶囊 = 滚动定位，不改可见性（D-WN-14.4）
        if (sender is not Button { Tag: string id }) return;
        var target = _sections.FirstOrDefault(s => s.Item.Id == id).Section;
        if (target != null) ScrollToAnchor(target.AnchorTarget ?? (FrameworkElement)target, id);
    }

    /// <summary>把目标滚到视口顶部附近：目标 = 当前纵向偏移 + 目标左上角相对 DetailScroll 的纵坐标 − 8 像素，夹到不小于 0。
    /// 页面内容不够高时滚到头为止。</summary>
    private void ScrollToAnchor(FrameworkElement target, string id)
    {
        try
        {
            var top = target.TransformToVisual(DetailScroll).TransformPoint(new Point(0, 0));
            var offset = Math.Max(0, DetailScroll.VerticalOffset + top.Y - 8);
            // ChangeView 的返回值不当失败信号：视图改动在下一拍生效，目标偏移被夹到可滚范围之内时它也返回 false
            // （隔离实例实证：锚点已滚到位、返回 false）。滚没滚到由冒烟按目标元素在视口里的位置断言。
            DetailScroll.ChangeView(null, offset, null);
        }
        catch (Exception e)
        {
            FailureText.LogUnexpected(e, $"锚点滚动失败（id={id}）"); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // ---- 导航进入 / 页面加载 ----

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e); // ApplyStrings（含锚点胶囊）
        _nav = e.Parameter as ProjectNavState;
        if (_nav == null)
        {
            // 只记日志并记下「项目不存在」状态，等到 Loaded 再走项目不存在分支
            ServerHost.Log($"项目详情页导航参数不是 ProjectNavState（{(e.Parameter == null ? "null" : e.Parameter.GetType().Name)}）——按「项目不存在」处理");
        }
        foreach (var (item, section) in _sections)
        {
            object? restored = null;
            try { restored = _nav?.Sections != null && _nav.Sections.TryGetValue(item.Id, out var st) ? st : null; }
            catch (Exception ex) { FailureText.LogUnexpected(ex, $"读取分区回放状态失败（{item.Id}）"); } // i18n-ignore: 诊断日志（不上屏）
            try { section.Init(this, _nav?.ProjectId ?? "", restored); }
            catch (Exception ex) { FailureText.LogUnexpected(ex, $"分区装配失败（{item.Id}）"); } // i18n-ignore: 诊断日志（不上屏）
        }
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        // 待显消息（第五期补：孵化向导创建成功的消息要落到详情页——P2 设计只给列表页加了这一行，
        // 14-design-p5.md §0.1 / §4.2）。成功自动收、Warning（孵化被拒）手动关。
        var (msg, severity) = Services.TakePendingNoticeFull();
        if (msg.Length > 0) ShowMsg(DetailMsgBar, severity, msg, autoClose: severity != InfoBarSeverity.Warning);
        if (_nav == null)
        {
            Gone(); // 参数不对：项目不存在分支（P2-08）
            return;
        }
        if (_loadStarted) return; // 幂等：只启动一次
        _loadStarted = true;
        _ = LoadAsync(_cts.Token);
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        _loadSeq++;            // 在途结果一律丢弃
        _cts?.Cancel();        // 并取消请求
    }

    /// <summary>项目不存在（P2-08）：待显消息接力到列表页（列表页 Loaded 时取一次并显示为错误消息），回项目列表。</summary>
    private void Gone()
    {
        ServerHost.Log($"项目详情：项目不在总览里（id={_nav?.ProjectId}）——返回列表");
        Services.SetPendingNotice(S("PageDetail.GoneToast"));
        _nav = null; // 防重入
        Services.Window?.NavigateToTag(NavigationRegistry.ProjectsTag);
    }

    // ---- 首次加载：overview 与 settings 并行 ----

    private async Task LoadAsync(CancellationToken ct)
    {
        var id = _nav!.ProjectId;
        var seq = ++_loadSeq;
        DetailState.Load();

        var settingsTask = SettingsSafeAsync();
        List<ProjectOverviewRow> rows;
        try
        {
            rows = await Api.GetOverviewAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (Exception e)
        {
            if (ct.IsCancellationRequested || seq != _loadSeq) return;
            // 页级失败态：引擎不可用（PageList.EngineDown + 短句）/ 服务端短句 / PageDetail.LoadFailed（§3.5）
            var (text, sub) = FailureText.Panel(e, "项目详情加载失败"); // i18n-ignore: 诊断日志（不上屏）
            if (e is not EngineApiException { Local: false }) text = S("PageDetail.LoadFailed");
            DetailState.Fail(text, sub);
            return;
        }

        SettingsInfo? settings = null;
        try { settings = await settingsTask; } catch { /* SettingsSafeAsync 自己兜底，不会抛 */ }
        if (ct.IsCancellationRequested || seq != _loadSeq) return;

        var row = rows.FirstOrDefault(r => r.Id == id);
        if (row == null)
        {
            Gone();
            return;
        }
        _engineVer = settings?.Ok == true ? settings.EngineVersion : Shell.CurrentSettings?.EngineVersion;
        ApplyRow(row, ProjectChange.Overview);
    }

    /// <summary>settings 并行取：成功回填 Shell.NoteSettings（导航条引擎信息保持最新）；失败只记日志，不致命。</summary>
    private static async Task<SettingsInfo?> SettingsSafeAsync()
    {
        try
        {
            var settings = await Services.Api.GetSettingsAsync();
            Services.Shell.NoteSettings(settings);
            return settings;
        }
        catch (Exception e)
        {
            FailureText.LogUnexpected(e, "项目详情 GET /api/settings 失败（版本尾注回退用外壳留存的引擎版本）"); // i18n-ignore: 诊断日志（不上屏）
            return null;
        }
    }

    /// <summary>把总览行下发给页头与全部分区，并刷新窗口标题。</summary>
    private void ApplyRow(ProjectOverviewRow row, ProjectChange reason)
    {
        Vm.Apply(row, _engineVer);
        ApplyTailBrush();
        RefreshWindowTitle();
        foreach (var (_, section) in _sections)
        {
            try { section.SetRow(row, reason); }
            catch (Exception e) { FailureText.LogUnexpected(e, $"分区 SetRow 失败（{section.SectionId}）"); } // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // 尾注颜色：落后时告警色，否则次级色。直接赋的资源画刷不随主题切换，ActualThemeChanged 时重取。
    private void ApplyTailBrush()
    {
        try
        {
            TailRun.Foreground = (Brush)Application.Current.Resources[Vm.TailStale ? "SystemFillColorCautionBrush" : "TextFillColorSecondaryBrush"];
        }
        catch (Exception e)
        {
            FailureText.LogUnexpected(e, "版本尾注着色失败"); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // ---- IDetailSectionHost ----

    void IDetailSectionHost.ShowMsg(InfoBarSeverity severity, string text, bool autoClose) =>
        ShowMsg(DetailMsgBar, severity, text, autoClose);

    /// <summary>分区写操作后：重拉总览 → 页头 → 各分区 SetRow(row, reason)。在途时合并为再拉一次；
    /// 合并时只要有一个请求带 ActivationOff 就按 ActivationOff 下发（只有激活分区对它有反应，多给无害）。</summary>
    public void RequestRefresh(ProjectChange reason)
    {
        // 合并：只要有一个请求带 ActivationOff 就按 ActivationOff；否则有一个带 StackInstalled 就按 StackInstalled
        var merged = reason;
        if (_refreshPending)
        {
            if (_pendingReason == ProjectChange.ActivationOff || reason == ProjectChange.ActivationOff) merged = ProjectChange.ActivationOff;
            else if (_pendingReason == ProjectChange.StackInstalled || reason == ProjectChange.StackInstalled) merged = ProjectChange.StackInstalled;
        }
        _pendingReason = merged;
        _refreshPending = true;
        if (!_refreshing) _ = RefreshLoopAsync();
    }

    // ---- 页头：缺技术栈一键安装（engine-stack-market D-SM-14.2） ----
    // 按 missingStacks 顺序逐个 POST /api/stack-market/install {name}；首个失败即停并显示服务端短句（成功的保留）；
    // 全部（或部分）成功 → 成功消息条 + 重拉总览（StackInstalled → 激活区重取 /profiles），缺栈面板随新数据消失。
    private async void OnMissingInstallClick(object sender, RoutedEventArgs e)
    {
        if (_installingMissing || !IsAlive) return;
        var names = Vm.MissingStackNames;
        if (names.Count == 0) return;
        _installingMissing = true;
        DetailMissingInstallBtn.IsEnabled = false;
        var okMsgs = new List<string>();
        string? failMsg = null;
        try
        {
            foreach (var name in names)
            {
                try
                {
                    var r = await Api.InstallStackAsync(name);
                    okMsgs.Add(S("PageStacks.InstalledToast", name, r.Version ?? ""));
                }
                catch (Exception ex)
                {
                    if (!IsAlive) return;
                    failMsg = ex is EngineApiException { Local: false } ae
                        ? ServerRejected(ae, "一键安装缺失技术栈") // i18n-ignore: 诊断日志（不上屏）
                        : MissingInstallFailed(ex);
                    break; // 首个失败即停，其余不继续
                }
            }
        }
        finally
        {
            _installingMissing = false;
            if (IsAlive) DetailMissingInstallBtn.IsEnabled = true;
        }
        if (!IsAlive) return;
        if (failMsg != null) ShowMsg(DetailMsgBar, InfoBarSeverity.Error, failMsg);
        if (okMsgs.Count == 0) return;
        if (failMsg == null)
            ShowMsg(DetailMsgBar, InfoBarSeverity.Success, string.Join(S("Common.SemicolonSeparator"), okMsgs), autoClose: true);
        // 缺栈面板与激活区复选清单随新数据更新（ActivateSection 对 StackInstalled 重取 /profiles）
        RequestRefresh(ProjectChange.StackInstalled);
    }

    private void OnMissingMarketClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToStacksMarket();

    private static string ServerRejected(EngineApiException ae, string where)
    {
        ServerHost.Log($"{where}（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
        return ae.Message;
    }

    private static string MissingInstallFailed(Exception ex)
    {
        FailureText.LogUnexpected(ex, "一键安装缺失技术栈"); // i18n-ignore: 诊断日志（不上屏）
        return S("PageStacks.ActionFailed");
    }

    private async Task RefreshLoopAsync()
    {
        _refreshing = true;
        var ct = _cts?.Token ?? CancellationToken.None;
        try
        {
            while (_refreshPending && IsAlive)
            {
                var reason = _pendingReason;
                _refreshPending = false;
                var seq = ++_loadSeq;
                List<ProjectOverviewRow> rows;
                try
                {
                    rows = await Api.GetOverviewAsync(ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception e)
                {
                    if (ct.IsCancellationRequested || seq != _loadSeq) return;
                    // 写后重拉失败：按 §3.5 显示失败、记诊断日志，页面上已有的内容不动
                    var (text, _) = FailureText.Panel(e, "项目详情重拉失败"); // i18n-ignore: 诊断日志（不上屏）
                    ShowMsg(DetailMsgBar, InfoBarSeverity.Error, text);
                    return;
                }
                if (ct.IsCancellationRequested || seq != _loadSeq) return;
                var row = rows.FirstOrDefault(r => r.Id == _nav?.ProjectId);
                if (row == null)
                {
                    Gone(); // 期间项目被删：同「项目不存在」分支
                    return;
                }
                ApplyRow(row, reason);
            }
        }
        finally
        {
            _refreshing = false;
        }
    }

    // ---- 无参重建的状态回放（D-WN-13.3）----

    public override object? CaptureState()
    {
        var states = new Dictionary<string, object?>();
        foreach (var (item, section) in _sections)
        {
            try { states[item.Id] = section.CaptureState(); }
            catch (Exception e) { FailureText.LogUnexpected(e, $"分区 CaptureState 失败（{item.Id}）"); } // i18n-ignore: 诊断日志（不上屏）
        }
        return new ProjectNavState(_nav?.ProjectId ?? "", states);
    }

    // ---- 返回 ----

    private void OnBackClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToTag(NavigationRegistry.ProjectsTag);

    // ---- 页头：备注内联编辑（DetailView.vue:62-78）----

    // 面板未开：预填当前备注、展开、按钮文字变「收起备注」；已开：收起（不保存）
    private void OnNoteToggleClick(object sender, RoutedEventArgs e)
    {
        if (Vm.NoteEditing)
        {
            Vm.NoteEditing = false;
            return;
        }
        DetailNoteBox.Text = Vm.Note;
        Vm.NoteEditing = true;
        DetailNoteBox.Focus(FocusState.Programmatic);
    }

    private void OnNoteSaveClick(object sender, RoutedEventArgs e) => _ = SaveNoteAsync();

    private void OnNoteCancelClick(object sender, RoutedEventArgs e) => Vm.NoteEditing = false;

    // 输入框回车 = 保存，Esc = 收起不保存
    private void OnNoteBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            _ = SaveNoteAsync();
        }
        else if (e.Key == VirtualKey.Escape)
        {
            e.Handled = true;
            Vm.NoteEditing = false;
        }
    }

    private async Task SaveNoteAsync()
    {
        if (!Vm.NoteEditing || !Vm.ToolsEnabled) return;
        var outcome = await Vm.SaveNoteAsync(DetailNoteBox.Text);
        if (!IsAlive) return;
        if (outcome.ErrMsg != null)
        {
            ShowMsg(DetailMsgBar, InfoBarSeverity.Error, outcome.ErrMsg); // 失败：面板保持展开
            return;
        }
        Vm.NoteEditing = false;
        ShowMsg(DetailMsgBar, InfoBarSeverity.Success, outcome.OkMsg ?? "", autoClose: true);
        RequestRefresh(ProjectChange.Overview);
    }

    // ---- 页头：改绑（DetailView.vue:80-99）----

    // 面板未开：预填当前路径、展开；已开：收起。按钮文字不变
    private void OnRebindToggleClick(object sender, RoutedEventArgs e)
    {
        if (Vm.RebindOpen)
        {
            Vm.RebindOpen = false;
            return;
        }
        DetailRebindBox.Text = Vm.Path;
        Vm.RebindOpen = true;
        DetailRebindBox.Focus(FocusState.Programmatic);
    }

    private void OnRebindApplyClick(object sender, RoutedEventArgs e) => _ = ApplyRebindAsync();

    private void OnRebindCancelClick(object sender, RoutedEventArgs e) => Vm.RebindOpen = false;

    private void OnRebindBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            _ = ApplyRebindAsync();
        }
        else if (e.Key == VirtualKey.Escape)
        {
            e.Handled = true;
            Vm.RebindOpen = false;
        }
    }

    private async Task ApplyRebindAsync()
    {
        if (!Vm.RebindOpen || !Vm.ToolsEnabled) return;
        var root = DetailRebindBox.Text.Trim();
        if (root == Vm.Path)
        {
            Vm.RebindOpen = false; // 路径不改：直接收起，没有提示，也不发请求
            return;
        }
        var outcome = await Vm.ApplyRebindAsync(root);
        if (!IsAlive) return;
        if (outcome.ErrMsg != null)
        {
            ShowMsg(DetailMsgBar, InfoBarSeverity.Error, outcome.ErrMsg); // 失败：改绑面板保持展开
            return;
        }
        Vm.RebindOpen = false;
        ShowMsg(DetailMsgBar, InfoBarSeverity.Success, outcome.OkMsg ?? "", autoClose: true);
        RequestRefresh(ProjectChange.Overview);
    }

    // ---- 页头：开源标注（D-OS-23；结构照备注面板）----

    // 面板未开：按当前生效的手动标注预选单选、展开；已开：收起（不保存）
    private void OnOsToggleClick(object sender, RoutedEventArgs e)
    {
        if (Vm.OsEditing)
        {
            Vm.OsEditing = false;
            return;
        }
        var current = Vm.OsManualValue;
        if (current == true) DetailOsOpenRadio.IsChecked = true;
        else if (current == false) DetailOsClosedRadio.IsChecked = true;
        else DetailOsAutoRadio.IsChecked = true;
        Vm.OsEditing = true;
    }

    private void OnOsSaveClick(object sender, RoutedEventArgs e) => _ = SaveOpenSourceAsync();

    private void OnOsCancelClick(object sender, RoutedEventArgs e) => Vm.OsEditing = false;

    // 面板内 Esc = 收起不保存（单选钮上按 Esc 同）
    private void OnOsPanelKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Escape) return;
        e.Handled = true;
        if (!Vm.OsSaving) Vm.OsEditing = false;
    }

    private async Task SaveOpenSourceAsync()
    {
        if (!Vm.OsEditing || !Vm.ToolsEnabled) return;
        bool? value = DetailOsOpenRadio.IsChecked == true ? true
            : DetailOsClosedRadio.IsChecked == true ? false
            : null;
        if (value == Vm.OsManualValue)
        {
            Vm.OsEditing = false; // 选中的值与当前生效的手动标注相同：直接收起，不发请求
            return;
        }
        var outcome = await Vm.SaveOpenSourceAsync(value);
        if (!IsAlive) return;
        if (outcome.ErrMsg != null)
        {
            ShowMsg(DetailMsgBar, InfoBarSeverity.Error, outcome.ErrMsg); // 失败：面板保持展开
            return;
        }
        Vm.OsEditing = false;
        ShowMsg(DetailMsgBar, InfoBarSeverity.Success, outcome.OkMsg ?? "", autoClose: true);
        RequestRefresh(ProjectChange.Overview);
    }

    // ---- 页头：重新激活（原组合幂等重放，DetailView.vue:44-59）----

    private async void OnReactivateClick(object sender, RoutedEventArgs e)
    {
        var outcome = await Vm.ReactivateAsync();
        if (!IsAlive) return;
        if (outcome.ErrMsg != null)
        {
            ShowMsg(DetailMsgBar, InfoBarSeverity.Error, outcome.ErrMsg); // 被门禁拒绝：失败 + 原因（V-1）
            return;
        }
        ShowMsg(DetailMsgBar, InfoBarSeverity.Success, outcome.OkMsg ?? "", autoClose: true);
        RequestRefresh(ProjectChange.Overview);
    }
}
