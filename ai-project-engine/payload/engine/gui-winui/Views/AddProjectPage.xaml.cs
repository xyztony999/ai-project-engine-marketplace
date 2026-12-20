// 添加项目页（第五期恢复双模式，14-design-p5.md §4.4 / D-P5-6；AddView.vue 同构）：
// 页首两张模式卡（单选）+ 下方只显示选中模式的面板。默认「从想法新建」（AddView.vue:12 旗舰动线优先；
// overview R-9 的建议值——与 P1 现状的唯一差别是首屏选中态）。
// 两个面板常驻、Visibility 切换：切换模式不丢已输入内容和已加载的目录（Vue 是卸载重建、输入全丢，不照搬）。
// 取数时机：页面 Loaded 一次性发 settings（预填创建位置）与引擎目录，与当前选哪个模式无关（WizardSteps.vue:32-41）。
// 孵化向导的上抛消息落页级消息条 AddMsgBar；手动表单原有的 ErrorBar 与行为不动（成功回列表）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

public sealed partial class AddProjectPage : PageBase
{
    /// <summary>壳窗格新建入口下拉「接入已有项目」带参直达手动表单用的导航参数（MainWindow.OnAddManualClick）。</summary>
    public const string ManualModeParam = "manual";

    /// <summary>当前模式（wizard = 从想法新建[缺省]；manual = 接入已有项目）。</summary>
    private string _mode = "wizard";
    private bool _loadStarted;
    /// <summary>模式带当前是否宽态两列（独立验收问题 2 折行机制的幂等哨兵）。</summary>
    private bool _modeBandWide;
    /// <summary>折行变更去重：布局回调里直接改 ColumnDefinitions 会楔住该子树的重排（2026-12-12 隔离实测：
    /// 窄→宽的 SizeChanged 里 Add 列后 band 宽度冻结 470），统一经 DispatcherQueue 推迟一拍（README 布局约定）。</summary>
    private bool _modeBandApplyQueued;
    private bool _windowResizeHooked;

    // 开源开关预勾状态机（D-OS-24，与 Vue 的 D-OS-18 同一套）：
    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _osDetectTimer;
    private int _osDetectSeq;           // 每次请求带递增序号，响应到达时序号不符就丢弃
    private bool _osTouched;            // 本次路径下用户点过复选框；路径变化时清空
    private bool? _osDetected;          // 最近一次识别结果（isOpen）；识别中或失败时为 null
    private bool _settingOsCheck;       // 代码回填复选框时抑制 Touched 误记

    public AddProjectPage()
    {
        InitializeComponent();
        WireInfoBar(ErrorBar);
        WireInfoBar(AddMsgBar);
        // 孵化向导的上抛消息落页级消息条：成功类（导入完成/建议）4 秒自动收，错误类手动关（D-P5-7）
        Wizard.MessageRequested += (severity, message, _) =>
            ShowMsg(AddMsgBar, severity, message, autoClose: severity == InfoBarSeverity.Success);
        Loaded += OnPageLoaded;
        Unloaded += OnPageUnloaded;
        // 窄窗折行（独立验收问题 2）：AdaptiveTrigger 在本壳从不激活——触发源 = 模式带自身 SizeChanged
        // + 外壳 Window.SizeChanged（Loaded/Unloaded 成对订阅）；变更本体推迟一拍执行（见字段注）。
        AddModeBand.SizeChanged += (_, _) => QueueModeBandLayout();
        // 开源识别防抖（D-OS-24）：RootBox 变化后 400 毫秒发一次识别请求
        _osDetectTimer = DispatcherQueue.CreateTimer();
        _osDetectTimer.Interval = TimeSpan.FromMilliseconds(400);
        _osDetectTimer.IsRepeating = false;
        _osDetectTimer.Tick += (_, _) => _ = DetectOpenSourceAsync();
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        _osDetectTimer?.Stop();
        _osDetectSeq++; // 在途识别结果一律丢弃
        if (Services.Window != null && _windowResizeHooked)
        {
            Services.Window.SizeChanged -= OnWindowSizeChanged;
            _windowResizeHooked = false;
        }
    }

    private void OnWindowSizeChanged(object sender, Microsoft.UI.Xaml.WindowSizeChangedEventArgs args) =>
        QueueModeBandLayout();

    /// <summary>宽态（内容宽 ≥ 900）= 两等分列；窄态（缺省）= 单列上下排（F5：拉窄上下排列、无截断）。
    /// 宽度语义取模式带自身 ActualWidth——左侧窗格壳（2026-12-13 方案 B）后内容区宽 ≠ 窗宽，
    /// 再按 XamlRoot（窗）宽判宽窄会在窄窗格下误开两列挤压卡片。</summary>
    private void QueueModeBandLayout()
    {
        if (_modeBandApplyQueued) return;
        _modeBandApplyQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            _modeBandApplyQueued = false;
            ApplyModeBandLayout();
        });
    }

    private void ApplyModeBandLayout()
    {
        var width = AddModeBand.ActualWidth;
        if (width <= 0) return; // 首次布局未完成（缺省即窄态，无需动作）
        bool wide = width >= 900;
        if (wide == _modeBandWide) return;
        _modeBandWide = wide;
        var cols = AddModeBand.ColumnDefinitions;
        if (wide && cols.Count == 1) cols.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        else if (!wide && cols.Count == 2) cols.RemoveAt(1);
        Grid.SetColumn(AddModeWizardBtn, wide ? 1 : 0);
        Grid.SetRow(AddModeWizardBtn, wide ? 0 : 1);
    }

    // 窗口标题按页覆盖（D-WN-13.6）：gui.app.titleAdd 格式（App.vue:37 同源），含应用名
    public override string? WindowTitle => S("PageAdd.WindowTitle", S("Shell.WindowTitle"));

    // 带模式参数的导航（2026-12-13 窗格新建入口下拉「接入已有项目」直达手动表单）：
    // 参数缺省/「wizard」= 缺省旗舰动线不动；语言切换/首启向导完成的重建经 CaptureState 回放当前模式。
    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is string mode && mode == ManualModeParam) SelectMode(ManualModeParam);
    }

    public override object? CaptureState() => _mode;

    protected override void ApplyStrings()
    {
        BackLink.Content = S("PageAdd.Back");
        PageTitle.Text = S("PageAdd.Title");
        AddHeadDesc.Text = S("PageAdd.HeadDesc");
        AutomationProperties.SetName(AddModeBand, S("PageAdd.ModeBandLabel")); // 模式带的辅助名称（Vue aria-label）
        ModeManualTitle.Text = S("PageAdd.ModeManualTitle");
        ModeManualDesc.Text = S("PageAdd.ModeManualDesc");
        AutomationProperties.SetName(AddModeManualBtn, S("PageAdd.ModeManualTitle"));
        ModeWizardTitle.Text = S("PageAdd.ModeWizardTitle");
        ModeWizardDesc.Text = S("PageAdd.ModeWizardDesc");
        AutomationProperties.SetName(AddModeWizardBtn, S("PageAdd.ModeWizardTitle"));
        RootLabel.Text = S("PageAdd.RootLabel");
        RootBox.PlaceholderText = S("PageAdd.RootPlaceholder");
        NoteLabel.Text = S("PageAdd.NoteLabel");
        NoteBox.PlaceholderText = S("PageAdd.NotePlaceholder");
        AddOsCheck.Content = S("PageAdd.OsCheck");
        SubmitBtn.Content = S("PageAdd.Submit");
        ToolTipService.SetToolTip(PickBtn, S("PageAdd.PickTip"));
        AutomationProperties.SetName(PickBtn, S("PageAdd.PickLabel"));
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        if (!_windowResizeHooked && Services.Window != null)
        {
            Services.Window.SizeChanged += OnWindowSizeChanged;
            _windowResizeHooked = true;
            QueueModeBandLayout(); // 已在屏上时补一次初判（如页面构造先于窗口最终尺寸）
        }
        if (_loadStarted) return;
        _loadStarted = true;
        _ = Wizard.InitializeAsync(); // settings 预填 + 引擎目录（与当前选哪个模式无关）
    }

    // ---- 模式切换（两个面板常驻、Visibility 切换；输入不丢）----

    private void OnModeManualClick(object sender, RoutedEventArgs e) => SelectMode("manual");

    private void OnModeWizardClick(object sender, RoutedEventArgs e) => SelectMode("wizard");

    private void SelectMode(string mode)
    {
        if (_mode == mode) return;
        _mode = mode;
        UpdateMode();
    }

    private void UpdateMode()
    {
        var manual = _mode == "manual";
        AddManualPanel.Visibility = manual ? Visibility.Visible : Visibility.Collapsed;
        AddWizardPanel.Visibility = manual ? Visibility.Collapsed : Visibility.Visible;
        // 选中 = 强调色描边 + 弱底 + 半粗（设置页选项卡既例：样式键两枚，代码按当前值切）
        AddModeManualBtn.Style = (Style)(manual
            ? Application.Current.Resources["ChoiceCardSelectedStyle"]
            : Application.Current.Resources["ChoiceCardButtonStyle"]);
        AddModeWizardBtn.Style = (Style)(manual
            ? Application.Current.Resources["ChoiceCardButtonStyle"]
            : Application.Current.Resources["ChoiceCardSelectedStyle"]);
    }

    // ---- 手动表单（P1 行为不变）----

    private void OnBackClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToTag(NavigationRegistry.ProjectsTag);

    private void OnRootKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            _ = SubmitAsync();
        }
    }

    private async void OnPickFolder(object sender, RoutedEventArgs e)
    {
        var win = Services.Window;
        if (win == null) return;
        try
        {
            var path = await NativePickers.PickFolderAsync(win);
            if (path != null) RootBox.Text = path; // null = 用户取消，静默（AddView.vue:22 同语义）
        }
        catch (Exception ex)
        {
            ServerHost.Log($"FolderPicker 打开失败: {ex.Message}");
            ShowError(S("PageAdd.PickFailed"));
        }
    }

    private void OnSubmitClick(object sender, RoutedEventArgs e) => _ = SubmitAsync();

    // ---- 开源开关与预勾（D-OS-24：状态机与 Vue 的 D-OS-18 相同）----

    private void OnRootChanged(object sender, TextChangedEventArgs e)
    {
        _osDetectTimer?.Stop();
        _osDetectSeq++;        // 在途识别结果一律丢弃
        _osTouched = false;    // 路径变了就是另一个项目
        _osDetected = null;
        var root = RootBox.Text.Trim();
        if (root.Length == 0)
        {
            // 空闲：路径为空 → 未勾、说明行不显示
            SetOsChecked(false);
            SetOsHint("");
            return;
        }
        // 路径变化：清空说明行，400 毫秒防抖后发识别请求
        SetOsHint("");
        _osDetectTimer?.Start();
    }

    private void OnOsCheckChanged(object sender, RoutedEventArgs e)
    {
        if (_settingOsCheck) return;
        _osTouched = true;
    }

    private void SetOsChecked(bool value)
    {
        _settingOsCheck = true;
        try { AddOsCheck.IsChecked = value; }
        finally { _settingOsCheck = false; }
    }

    private void SetOsHint(string text)
    {
        AddOsHint.Text = text;
        AddOsHint.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task DetectOpenSourceAsync()
    {
        var root = RootBox.Text.Trim();
        if (root.Length == 0) return;
        var seq = ++_osDetectSeq;
        SetOsHint(S("PageAdd.OsDetecting"));
        try
        {
            var os = await Api.DetectOpenSourceAsync(root);
            if (seq != _osDetectSeq) return; // 竞态：路径已变或已有更新的请求
            _osDetected = os.IsOpen;
            if (!_osTouched) SetOsChecked(os.IsOpen);
            if (!os.IsOpen)
            {
                SetOsHint(S("PageAdd.OsHintNone"));
            }
            else if (os.Source == "license-file")
            {
                SetOsHint(S("PageAdd.OsHintFile", os.Detail ?? ""));
            }
            else
            {
                SetOsHint(S("PageAdd.OsHintPkg", os.Detail ?? ""));
            }
        }
        catch (Exception ex)
        {
            if (seq != _osDetectSeq) return;
            _osDetected = null;
            if (!_osTouched) SetOsChecked(false);
            SetOsHint(S("PageAdd.OsHintFailed", FailureText.Short(ex, "开源识别失败"))); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    private async Task SubmitAsync()
    {
        var root = RootBox.Text.Trim();
        var note = NoteBox.Text.Trim();
        CloseInfoBar(ErrorBar);
        if (root.Length == 0)
        {
            ShowError(S("PageAdd.RootRequired"));
            return;
        }
        SubmitBtn.IsEnabled = false;
        try
        {
            // 提交规则（D-OS-24）：复选框状态不等于「最近识别结果的 isOpen（没有就按假）」才发布尔；
            // 不改开关 = 不发字段 = 一直按自动识别
            bool? openSource = null;
            var checkedNow = AddOsCheck.IsChecked == true;
            if (checkedNow != (_osDetected ?? false)) openSource = checkedNow;
            await Api.AddProjectAsync(root, note, openSource);
            Services.Window?.NavigateToTag(NavigationRegistry.ProjectsTag); // 添加完回列表（D0 确认）
        }
        catch (EngineApiException ex)
        {
            ShowError(S("PageAdd.AddFailed", ex.Message)); // 服务端 E-ROOT 系中文短句直显
        }
        catch (Exception ex)
        {
            ShowError(S("PageAdd.AddFailed", ex.Message));
        }
        finally
        {
            SubmitBtn.IsEnabled = true;
        }
    }

    private void ShowError(string message) => OpenInfoBar(ErrorBar, InfoBarSeverity.Error, message);
}
