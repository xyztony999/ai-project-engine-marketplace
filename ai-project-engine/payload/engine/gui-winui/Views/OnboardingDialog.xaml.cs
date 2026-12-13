// 首启向导（D-WN-6.6）：ContentDialog 三步（引擎位置/创建位置/样式风格），OnboardingModal.vue 同构。
// 完成 PUT {onboarded:true, theme, engineRoot?, defaultParentDir?}（保留式逐键同服务端语义）；
// 主题步即时预览（Shell.ApplyThemeLocal）；失败留向导内可修正（Vue finish() 错误处理同语义）。
// 页脚按钮自绘（见 OnboardingDialog.xaml 头注）：PrevBtn 在左、NextBtn 在右；回车等同「下一步」。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

public sealed partial class OnboardingDialog : ContentDialog
{
    private int _step = 1;
    private string _theme = "dark";
    private readonly SettingsInfo? _settings;

    public OnboardingDialog(SettingsInfo? settings)
    {
        _settings = settings;
        _theme = settings?.ThemeOrDark ?? Services.Shell.CurrentTheme;
        InitializeComponent();
        ApplyStrings();
        Prefill();
        // 手动指定 → 路径行显现（Vue v-if="!autoDetect" 同语义）
        ManualRadio.Checked += (_, _) => ManualPathRow.Visibility = Visibility.Visible;
        AutoRadio.Checked += (_, _) => ManualPathRow.Visibility = Visibility.Collapsed;
        UpdateStep();
    }

    private void ApplyStrings()
    {
        Title = S("Onboard.Welcome");
        Step1Label.Text = S("Onboard.StepEngine");
        Step2Label.Text = S("Onboard.StepParent");
        Step3Label.Text = S("Onboard.StepTheme");

        IntroText.Text = ComposeIntro();
        AutoRadio.Content = S("Onboard.AutoDetectRec");
        ManualRadio.Content = S("Onboard.ManualSpec");
        EngineRootBox.PlaceholderText = S("PageSettings.EnginePlaceholder");
        ToolTipService.SetToolTip(PickBtn, S("PageAdd.PickTip"));
        AutomationProperties.SetName(PickBtn, S("PageAdd.PickLabel"));

        // 说明句里嵌着创建位置的当前值——必须在输入框预填之后再拼。
        // 此前在这里直接取 ParentBox.Text（当时还是空串），第 2 步显示成「现在先用默认（）」（2026-12-11 用户截图）。
        ParentLabel.Text = S("Onboard.ParentLabel");
        ParentBox.PlaceholderText = S("PageSettings.ParentPlaceholder");

        Step3Text.Text = S("Onboard.Step3Body");
        ThemeDarkBtn.Content = S("PageSettings.ThemeDarkDefault");
        ThemeLightBtn.Content = S("PageSettings.ThemeLight");

        PrevBtn.Content = S("Wizard.Prev");
        ErrBar.Title = S("Onboard.Welcome");
    }

    // gui.onboard.step1Intro + 默认自动探测（GUI/壳 所在仓） + 探测结果 —— Vue 模板组合句逐语义
    private string ComposeIntro()
    {
        var s = ComposeS();
        var tail = s.Ok ? S("Onboard.Detected", s.EffectiveRoot ?? "", s.EngineVersion ?? "?") : "";
        return $"{S("Onboard.Step1Intro")} {S("Onboard.ByDefault")}{S("Onboard.AutoDetect")}{S("Onboard.AutoDetectLoc")}{tail}{S("Common.SentenceEnd")}"; // 句末标点取串（P6 §4.5 #5）
    }

    private SettingsInfo ComposeS() =>
        _settings ?? new SettingsInfo(null, null, null, null, false, null, null, null, null, Ok: false, Error: null);

    private void Prefill()
    {
        var s = ComposeS();
        EngineRootBox.Text = s.EffectiveRoot ?? "";
        ParentBox.Text = s.DefaultParentDirEffective ?? "";
        ParentBox.TextChanged += (_, _) => UpdateStep2Text();
        UpdateStep2Text();
    }

    private void UpdateStep2Text() => Step2Text.Text = S("Onboard.Step2Body", ParentBox.Text);

    private void UpdateStep()
    {
        Panel1.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        Panel2.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;
        Panel3.Visibility = _step == 3 ? Visibility.Visible : Visibility.Collapsed;
        // 当前步 accent、其余次级
        var accent = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["AccentFillColorDefaultBrush"];
        var secondary = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"];
        Step1Label.Foreground = _step == 1 ? accent : secondary;
        Step2Label.Foreground = _step == 2 ? accent : secondary;
        Step3Label.Foreground = _step == 3 ? accent : secondary;

        PrevBtn.Visibility = _step > 1 ? Visibility.Visible : Visibility.Collapsed;
        NextBtn.Content = _step < 3 ? S("Wizard.Next") : S("Onboard.FinishBtn");
        UpdateThemeButtons();
    }

    private void UpdateThemeButtons()
    {
        ThemeDarkBtn.Style = (Style)(_theme == "dark"
            ? Application.Current.Resources["AccentButtonStyle"]
            : Application.Current.Resources["DefaultButtonStyle"]);
        ThemeLightBtn.Style = (Style)(_theme != "dark"
            ? Application.Current.Resources["AccentButtonStyle"]
            : Application.Current.Resources["DefaultButtonStyle"]);
    }

    // ---- 步进：页脚「← 上一步」回退、「下一步 →」/「完成」前进；ESC/空白处关闭一律取消（向导必须完成） ----
    private void OnPrevClick(object sender, RoutedEventArgs e)
    {
        if (_step <= 1) return;
        _step--;
        UpdateStep();
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (_step < 3)
        {
            _step++;
            UpdateStep();
            return;
        }
        _ = FinishAsync();
    }

    // 输入框里按回车 = 点「下一步」（对话框不再有内置按钮，回车要自己接）
    private void OnEnterKey(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        OnNextClick(sender, e);
    }

    // 保存成功后自己调 Hide()——OnClosing 据此放行。
    // ContentDialog.Hide() 同样会触发 Closing（Result 也是 None）：不设标志的话，自己的 Hide() 会被下面的
    // 「ESC 一律取消」拦掉——设置其实已落库，但向导留在第 3 步不关，看起来就是「完成点了没反应」
    // （2026-12-11 用户真机反馈；首期起就有。UIA 冒烟只查了 settings.json，没查对话框是否消失）。
    private bool _completed;

    private void OnClosing(ContentDialog sender, ContentDialogClosingEventArgs args)
    {
        if (_completed) return;
        // 其余关闭（ESC 等）一律取消——向导必须走完成（onboarded 落库前不弹二次）
        args.Cancel = true;
    }

    private async Task FinishAsync()
    {
        NextBtn.IsEnabled = false;
        ErrBar.IsOpen = false;
        ErrBar.Visibility = Visibility.Collapsed;
        try
        {
            var patch = new Dictionary<string, object?> { ["onboarded"] = true, ["theme"] = _theme };
            var manual = ManualRadio.IsChecked == true;
            if (manual && EngineRootBox.Text.Trim().Length > 0) patch["engineRoot"] = EngineRootBox.Text.Trim();
            if (ParentBox.Text.Trim().Length > 0) patch["defaultParentDir"] = ParentBox.Text.Trim();
            var result = await Services.Api.PutSettingsAsync(patch);
            Services.Shell.NoteOnboarded(result);
            Services.Shell.ApplyThemeLocal(_theme); // 预览即终态（同值）
            ServerHost.Log("首启向导完成（onboarded=true 落库）");
            _completed = true;
            Hide();
        }
        catch (EngineApiException ex)
        {
            ErrBar.Message = ex.Message; // 服务端中文短句（引擎路径校验失败等）留向导内修正
            ErrBar.Visibility = Visibility.Visible;
            ErrBar.IsOpen = true;
        }
        catch (Exception ex)
        {
            // 非服务端错误同样留在向导里，并进日志留痕（不得静默）
            ServerHost.Log($"首启向导保存失败: [{ex.GetType().Name}] {ex.Message}");
            ErrBar.Message = ex.Message;
            ErrBar.Visibility = Visibility.Visible;
            ErrBar.IsOpen = true;
        }
        finally
        {
            NextBtn.IsEnabled = true;
        }
    }

    // ---- 主题预览与手动路径 ----
    private async void OnPickFolder(object sender, RoutedEventArgs e)
    {
        var win = Services.Window;
        if (win == null) return;
        try
        {
            var path = await NativePickers.PickFolderAsync(win);
            if (path != null)
            {
                EngineRootBox.Text = path;
                ManualRadio.IsChecked = true;
            }
        }
        catch (Exception ex)
        {
            ServerHost.Log($"FolderPicker 打开失败: {ex.Message}");
        }
    }

    private void OnThemeDark(object sender, RoutedEventArgs e)
    {
        _theme = "dark";
        Services.Shell.ApplyThemeLocal("dark"); // 即时预览
        UpdateThemeButtons();
    }

    private void OnThemeLight(object sender, RoutedEventArgs e)
    {
        _theme = "light";
        Services.Shell.ApplyThemeLocal("light");
        UpdateThemeButtons();
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
