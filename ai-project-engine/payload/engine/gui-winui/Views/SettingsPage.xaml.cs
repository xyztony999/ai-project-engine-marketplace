// 设置页（D-WN-6.4）：五节与 SettingsView.vue 一一对应（第三节为功能模块的显示形态，D-PM-12 / D-PM-8 8.5）。全部 PUT /api/settings 逐键提交（保留式写入）；
// 语言切换 = PUT lang → LocalizationService.SetLanguage（外壳重建 chrome 与当前页——页面重建粒度即反馈，
// Vue「已保存语言偏好」toast 不随迁，IA 微调登记实施记录）；主题切换 = Shell.SetThemeAsync（即时应用+落库，
// 与 Vue 顶栏/设置页共享 settings.theme 同键事实源）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

public sealed partial class SettingsPage : PageBase
{
    private SettingsInfo? _current;

    public SettingsPage()
    {
        InitializeComponent();
        WireInfoBar(MsgBar);
        WireInfoBar(VerifyBar);
        // 导航条右端的主题钮在任何页都可切——本页选中态要跟着变
        Shell.ThemeChanged += OnShellThemeChanged;
        Unloaded += (_, _) => Shell.ThemeChanged -= OnShellThemeChanged;
        Shell.ModuleLayoutChanged += OnShellModuleLayoutChanged;
        Unloaded += (_, _) => Shell.ModuleLayoutChanged -= OnShellModuleLayoutChanged;
    }

    private void OnShellThemeChanged(object? sender, string theme) => UpdateThemeButtons();

    private void OnShellModuleLayoutChanged(object? sender, string layout) => UpdateModuleLayoutButtons();

    protected override void ApplyStrings()
    {
        EngineHead.Text = S("PageSettings.EngineTitle");
        EngineHint.Text = S("PageSettings.EngineHint");
        RootBox.PlaceholderText = S("PageSettings.EnginePlaceholder");
        SaveEngineBtn.Content = S("Common.Save");
        RestoreAutoBtn.Content = S("PageSettings.AutoDetectRestore");
        UnsavedHint.Text = S("PageSettings.UnsavedHint");
        ToolTipService.SetToolTip(PickBtn, S("PageSettings.PickTip"));
        AutomationProperties.SetName(PickBtn, S("PageSettings.PickLabel"));

        StyleHead.Text = S("PageSettings.StyleTitle");
        StyleHint.Text = S("PageSettings.StyleHint");
        // 选项卡的文字必须在这里赋值：按钮内容是「色样 + 文字」面板，文字块单独命名——
        // 此前两个主题钮从未被赋内容，渲染成两个空壳（2026-12-11 用户真机反馈「按钮没出来」）。
        ThemeDarkLabel.Text = S("PageSettings.ThemeDarkDefault");
        ThemeLightLabel.Text = S("PageSettings.ThemeLight");
        AutomationProperties.SetName(ThemeDarkBtn, ThemeDarkLabel.Text);
        AutomationProperties.SetName(ThemeLightBtn, ThemeLightLabel.Text);

        ModuleLayoutHead.Text = S("Modules.LayoutLabel");
        ModuleLayoutHint.Text = S("PageSettings.ModuleLayoutHint");
        // 选项卡文字在这里赋值：取设置失败也不出空壳；语言切换走整页重建自然换语言（Gate 1 第二轮 I2-10）
        ModuleLayoutCardsBtn.Content = S("PageSettings.ModuleLayoutCardsDefault");
        ModuleLayoutListBtn.Content = S("Modules.LayoutList");
        ModuleLayoutBoardBtn.Content = S("Modules.LayoutBoard");

        LangHead.Text = S("PageSettings.LangTitle");
        LangHint.Text = S("PageSettings.LangHint");

        ParentHead.Text = S("PageSettings.ParentTitle");
        ParentHint.Text = S("PageSettings.ParentHint");
        ParentBox.PlaceholderText = S("PageSettings.ParentPlaceholder");
        SaveParentBtn.Content = S("Common.Save");
        ParentResetBtn.Content = S("PageSettings.ParentResetBtn");

        _ = LoadAsync();
        UpdateModuleLayoutButtons();
    }

    // ---- 加载当前生效（GET /api/settings → 表单/显示面） ----
    private async Task LoadAsync()
    {
        try
        {
            var s = await Api.GetSettingsAsync();
            _current = s;
            Shell.NoteSettings(s); // 导航条引擎信息随之刷新
            RootBox.Text = s.EffectiveRoot ?? "";
            ParentBox.Text = s.DefaultParentDir ?? "";
            UpdateEngineDisplay();
            UpdateParentButtons();
            UpdateThemeButtons();
            UpdateLangButtons();
            UpdateModuleLayoutButtons();
            // 跨语言重建的消息接力（如语言保存成功提示——重建后仍可见一次）
            var pending = Services.TakePendingNotice();
            if (pending != null) ShowMsg(MsgBar, InfoBarSeverity.Success, pending, autoClose: true);
        }
        catch (EngineApiException e)
        {
            _current = new SettingsInfo(null, null, null, null, false, null, null, null, null, Ok: false, Error: e.Message);
            UpdateEngineDisplay();
        }
        finally
        {
        }
    }

    // ---- 第一节：引擎位置 ----
    private void UpdateEngineDisplay()
    {
        var s = _current;
        if (s == null) return;
        var okNow = s.Ok;
        var engineChanged = RootBox.Text.Trim() != (s.EffectiveRoot ?? "");
        SaveEngineBtn.IsEnabled = engineChanged && RootBox.Text.Trim().Length > 0;
        RestoreAutoBtn.IsEnabled = okNow && s.Source == "manual";
        UnsavedHint.Visibility = engineChanged && RootBox.Text.Trim().Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        CurrentEffectiveText.Text = okNow
            ? $"{S("PageSettings.CurrentEffective")}{s.EffectiveRoot}"
            : $"{S("PageSettings.CurrentEffective")}{S("PageSettings.UnavailableParen")}";
        var sourceText = !okNow
            ? S("PageSettings.Unavailable")
            : s.Source == "manual" ? S("PageSettings.SourceManual") : S("PageSettings.SourceAuto");
        SourceText.Text = okNow
            ? $"{S("PageSettings.SourceLabel")}{sourceText} · engine-cli {s.EngineVersion ?? "?"}"
            : $"{S("PageSettings.SourceLabel")}{sourceText}";
        if (!okNow && !string.IsNullOrEmpty(s.Error))
        {
            EngineErrorText.Text = s.Error;
            EngineErrorText.Visibility = Visibility.Visible;
        }
        else
        {
            EngineErrorText.Visibility = Visibility.Collapsed;
        }
    }

    private void OnEngineInputChanged(object sender, TextChangedEventArgs e) => UpdateEngineDisplay();

    private async void OnSaveEngine(object sender, RoutedEventArgs e)
    {
        await SaveEngineAsync(RootBox.Text.Trim().Length > 0 ? RootBox.Text.Trim() : null);
    }

    private async void OnRestoreAuto(object sender, RoutedEventArgs e)
    {
        await SaveEngineAsync(null);
    }

    private async Task SaveEngineAsync(string? engineRoot)
    {
        SaveEngineBtn.IsEnabled = RestoreAutoBtn.IsEnabled = false;
        CloseInfoBar(VerifyBar);
        try
        {
            var r = await Api.PutSettingsAsync(new { engineRoot });
            _current = r;
            Shell.NoteSettings(r);
            RootBox.Text = r.EffectiveRoot ?? "";
            UpdateEngineDisplay();
            ShowMsg(MsgBar, InfoBarSeverity.Success, S("PageSettings.EngineSaved"), autoClose: true);
        }
        catch (EngineApiException ex)
        {
            OpenInfoBar(VerifyBar, InfoBarSeverity.Error, S("PageSettings.VerifyFailed", ex.Message)); // 服务端校验短句直显
        }
        finally
        {
            UpdateEngineDisplay();
        }
    }

    private async void OnPickFolder(object sender, RoutedEventArgs e)
    {
        var win = Services.Window;
        if (win == null) return;
        try
        {
            var path = await NativePickers.PickFolderAsync(win);
            if (path != null) RootBox.Text = path;
        }
        catch (Exception ex)
        {
            ServerHost.Log($"FolderPicker 打开失败: {ex.Message}");
            ShowMsg(MsgBar, InfoBarSeverity.Error, S("PageAdd.PickFailed"));
        }
    }

    // ---- 第二节：样式风格（选项卡：选中=强调色描边） ----
    private void UpdateThemeButtons()
    {
        var dark = Shell.CurrentTheme == "dark";
        ThemeDarkBtn.Style = ChoiceStyle(dark);
        ThemeLightBtn.Style = ChoiceStyle(!dark);
    }

    private async void OnThemeDark(object sender, RoutedEventArgs e) => await SetThemeAsync("dark");

    private async void OnThemeLight(object sender, RoutedEventArgs e) => await SetThemeAsync("light");

    private async Task SetThemeAsync(string theme)
    {
        try
        {
            await Shell.SetThemeAsync(theme); // 即时应用（Shell 事件→外壳与本页选中态）+ PUT {theme} 落库
            ShowMsg(MsgBar, InfoBarSeverity.Success, S("PageSettings.ThemeSaved", S(theme == "light" ? "PageSettings.ThemeLight" : "PageSettings.ThemeDark")), autoClose: true);
        }
        catch (EngineApiException ex)
        {
            ShowMsg(MsgBar, InfoBarSeverity.Error, S("PageSettings.ThemeSaveFailed", ex.Message));
        }
    }

    // ---- 第三节：功能模块的显示形态（D-PM-12；与详情页分区标题行两处同步）----
    private void UpdateModuleLayoutButtons()
    {
        var layout = Shell.CurrentModuleLayout;
        ModuleLayoutCardsBtn.Style = ChoiceStyle(layout == "cards");
        ModuleLayoutListBtn.Style = ChoiceStyle(layout == "list");
        ModuleLayoutBoardBtn.Style = ChoiceStyle(layout == "board");
        AutomationProperties.SetItemStatus(ModuleLayoutCardsBtn, layout == "cards" ? "on" : "off");
        AutomationProperties.SetItemStatus(ModuleLayoutListBtn, layout == "list" ? "on" : "off");
        AutomationProperties.SetItemStatus(ModuleLayoutBoardBtn, layout == "board" ? "on" : "off");
    }

    private async void OnModuleLayoutCards(object sender, RoutedEventArgs e) => await SetModuleLayoutAsync("cards");

    private async void OnModuleLayoutList(object sender, RoutedEventArgs e) => await SetModuleLayoutAsync("list");

    private async void OnModuleLayoutBoard(object sender, RoutedEventArgs e) => await SetModuleLayoutAsync("board");

    private async Task SetModuleLayoutAsync(string layout)
    {
        if (layout == Shell.CurrentModuleLayout) return;
        try
        {
            await Shell.SetModuleLayoutAsync(layout);
            var name = layout switch
            {
                "list" => S("Modules.LayoutList"),
                "board" => S("Modules.LayoutBoard"),
                _ => S("Modules.LayoutCards"),
            };
            ShowMsg(MsgBar, InfoBarSeverity.Success, S("PageSettings.ModuleLayoutSaved", name), autoClose: true);
        }
        catch (EngineApiException ex)
        {
            ShowMsg(MsgBar, InfoBarSeverity.Error, S("Modules.LayoutSaveFailed", ex.Message));
        }
    }

    // ---- 第四节：语言 ----
    private void UpdateLangButtons()
    {
        var lang = LocalizationService.CurrentLang;
        LangAutoBtn.Content = lang == "auto"
            ? S("PageSettings.LangAuto") + S("Common.Paren", S(LocalizationService.Normalize("auto") == "zh-CN" ? "PageSettings.LangIsZh" : "PageSettings.LangIsEn")) // 括注取串（P6 §4.5 #6）
            : S("PageSettings.LangAuto");
        LangZhBtn.Content = S("PageSettings.LangZh");
        LangEnBtn.Content = S("PageSettings.LangEn");
        LangAutoBtn.Style = ChoiceStyle(lang == "auto");
        LangZhBtn.Style = ChoiceStyle(lang == "zh-CN");
        LangEnBtn.Style = ChoiceStyle(lang == "en");
    }

    /// <summary>选项卡样式：选中=强调色描边，未选中=卡片描边（App.xaml ChoiceCard* 两式）。</summary>
    private static Style ChoiceStyle(bool selected) => (Style)Application.Current.Resources[
        selected ? "ChoiceCardSelectedStyle" : "ChoiceCardButtonStyle"];

    private async void OnLangAuto(object sender, RoutedEventArgs e) => await SetLangAsync("auto");

    private async void OnLangZh(object sender, RoutedEventArgs e) => await SetLangAsync("zh-CN");

    private async void OnLangEn(object sender, RoutedEventArgs e) => await SetLangAsync("en");

    private async Task SetLangAsync(string lang)
    {
        try
        {
            await Api.PutSettingsAsync(new { lang }); // 服务端热更新（API 错误串随新语言）
            LocalizationService.SetLanguage(lang); // 触发外壳重建 chrome + 当前页（即时生效）
            // 成功提示在 SetLanguage 之后取串：S() 跟随当前语言——先取串会拼出旧语言的 toast（P6 元素级冒烟
            // 泄漏扫描抓获：zh→en 后 InfoBar 弹「已保存语言偏好」，26-impl-p6.md「冒烟与反向验证」）
            Services.SetPendingNotice(S("PageSettings.LangSaved"));
        }
        catch (EngineApiException ex)
        {
            ShowMsg(MsgBar, InfoBarSeverity.Error, S("PageSettings.LangSaveFailed", ex.Message));
        }
    }

    // ---- 第五节：新建项目默认位置 ----
    private void UpdateParentButtons()
    {
        var s = _current;
        if (s == null) return;
        var changed = ParentBox.Text.Trim() != (s.DefaultParentDir ?? "");
        SaveParentBtn.IsEnabled = changed;
        ParentResetBtn.IsEnabled = changed;
        ParentEffectiveText.Text = $"{S("PageSettings.PlatformDefault")}{s.DefaultParentDirEffective ?? "—"}";
    }

    private void OnParentInputChanged(object sender, TextChangedEventArgs e) => UpdateParentButtons();

    private async void OnSaveParent(object sender, RoutedEventArgs e)
    {
        await SaveParentAsync(ParentBox.Text.Trim().Length > 0 ? ParentBox.Text.Trim() : null, savedMsg: true);
    }

    private async void OnResetParent(object sender, RoutedEventArgs e)
    {
        await SaveParentAsync(null, savedMsg: false);
    }

    private async Task SaveParentAsync(string? value, bool savedMsg)
    {
        SaveParentBtn.IsEnabled = ParentResetBtn.IsEnabled = false;
        try
        {
            var r = await Api.PutSettingsAsync(new { defaultParentDir = value });
            _current = r;
            Shell.NoteSettings(r);
            ParentBox.Text = r.DefaultParentDir ?? "";
            ShowMsg(MsgBar, InfoBarSeverity.Success, S(savedMsg ? "PageSettings.ParentSaved" : "PageSettings.ParentResetToast"), autoClose: true);
        }
        catch (EngineApiException ex)
        {
            ShowMsg(MsgBar, InfoBarSeverity.Error, S("PageSettings.ParentSaveFailed", ex.Message));
        }
        finally
        {
            UpdateParentButtons();
        }
    }

    // 消息条（成功类 4s 自动收起，错误类手动关闭）：第二期起用 PageBase.ShowMsg（原页内私有实现上提）。
    // 窗口标题按页覆盖（D-WN-13.6）：gui.app.titleSettings 格式，含应用名。
    public override string? WindowTitle => S("PageSettings.WindowTitle", S("Shell.WindowTitle"));
}
