// 新建技术栈向导对话框（第五期，14-design-p5.md §4.3 / D-P5-5；StackWizardModal.vue 两步同构）：
// ContentDialog 两步（信息 → 预览确认），由 StacksPage 在点「+ 新建技术栈」后创建并 ShowAsync。
// 关闭途径（D-WN-17.8 全应用口径）：页脚步进到创建成功自 Hide、标题行右端自绘 ✕、ESC（不拦 Closing，
// 无需首启向导那个放行标志）；点对话框外的遮罩不关闭（ContentDialog 无轻消失，登记为与 Vue 的差异）。
// 创建：CreateStackAsync（不激活、不碰项目仓）；成功 CreatedStackName/CreatedNotice 供宿主接力消息并直达
// 详情（ShowAsync 返回后导航——ContentDialog 开着不能切页）；失败 StackWizErrBar 内联、留当前步可改可重试。
// 页脚范式（D-WN-16）：自绘页脚（左上一步、右下一步/确认创建）+ 单行输入框回车 = 下一步。
namespace EngineGuiWinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
public sealed partial class StackWizardDialog : ContentDialog{
    private readonly StackWizardViewModel _vm = new();
    private int _step = 1;
    private bool _creating;
    /// <summary>创建成功后宿主取用：新栈名（null = 未创建，走关闭/Esc）。</summary>    
public string? CreatedStackName {
 get;
 private set;
 }
    /// <summary>创建成功的接力消息（StackWiz.CreatedToast 代入栈名、判定与告警注/全绿注）。</summary>    
public string? CreatedNotice {
 get;
 private set;
 }
    public StackWizardDialog()    {
        InitializeComponent();
        ApplyTexts();
        LayerBackendCheck.IsChecked = true;
            // backend 初始勾选（Vue layers ref(['backend'])；控件初值要同步 VM 缺省）
            UpdateStep();
            UpdateButtons();
    
}
    private static string S(string key, params object?[] args)    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
    private void ApplyTexts()    {
        WizTitle.Text = S("StackWiz.StackTitle");
        ToolTipService.SetToolTip(CloseBtn, S("Common.Cancel"));
        AutomationProperties.SetName(CloseBtn, S("Common.Cancel"));
        StepText1.Text = S("StackWiz.StepInfo");
        StepText2.Text = S("StackWiz.StepPreview");
        NameLabel.Text = S("StackWiz.NameLabel");
        NameHint.Text = S("StackWiz.NameHint");
        NameBox.PlaceholderText = S("StackWiz.NamePlaceholder");
        DisplayNameLabel.Text = S("Wizard.DisplayName");
        DisplayNameHint.Text = S("StackWiz.DisplayHint");
        TitleBox.PlaceholderText = S("Wizard.DisplayPlaceholder");
        LayersLabel.Text = S("StackWiz.LayersLabel");
        LayersHint.Text = S("StackWiz.LayersHint");
        LayerBackendCheck.Content = S("StackWiz.LayerBackend");
        LayerFrontendCheck.Content = S("StackWiz.LayerFrontend");
        EnvLabel.Text = S("StackWiz.EnvLabel");
        EnvHint.Text = S("StackWiz.EnvHint");
        EnvBox.PlaceholderText = S("StackWiz.EnvPlaceholder");
        PrevBtn.Content = S("Wizard.Prev");
        RefreshNextButton();
    }
    // ---- 校验联动 ----    
private void OnNameChanged(object sender, TextChangedEventArgs e)    {
        _vm.Name = NameBox.Text ?? "";
        UpdateValidation();
    }
    private void OnTitleChanged(object sender, TextChangedEventArgs e) => _vm.Title = TitleBox.Text ?? "";
    private void OnEnvChanged(object sender, TextChangedEventArgs e)    {
        _vm.EnvText = EnvBox.Text ?? "";
        UpdateValidation();
    }
    private void OnLayerChanged(object sender, RoutedEventArgs e)    {
        _vm.LayerBackend = LayerBackendCheck.IsChecked == true;
        _vm.LayerFrontend = LayerFrontendCheck.IsChecked == true;
    }
    private void UpdateValidation()    {
        // 错误行只在「非空且不合法」时显示（Vue v-if="name && !nameOk" / "envList.length && !envOk"）        
var showNameErr = _vm.Name.Length > 0 && !_vm.NameOk;
        NameErr.Text = S("StackWiz.NameErr");
        NameErr.Visibility = showNameErr ? Visibility.Visible : Visibility.Collapsed;
        var showEnvErr = _vm.EnvList.Count > 0 && !_vm.EnvOk;
        EnvErr.Text = S("StackWiz.EnvErr");
        EnvErr.Visibility = showEnvErr ? Visibility.Visible : Visibility.Collapsed;
        UpdateButtons();
    }
    // ---- 步进 ----    
private void OnCloseClick(object sender, RoutedEventArgs e) => Hide();
    private void OnPrevClick(object sender, RoutedEventArgs e)    {
        HideErr();
        if (_step <= 1) return;
        _step--;
        UpdateStep();
        UpdateButtons();
    }
    private void OnNextClick(object sender, RoutedEventArgs e)    {
        HideErr();
        if (_creating) return;
        if (_step == 1 && !_vm.Step1Ok) return;
        if (_step < 2)        {
            Preview.SetRows(_vm.PreviewRows());
            _step++;
            UpdateStep();
            UpdateButtons();
            return;
        }
        _ = CreateAsync();
    }
    // 单行输入框里按回车 = 「下一步」（对话框无内置按钮，回车自己接；P1 向导同款）    
private void OnEnterKey(object sender, KeyRoutedEventArgs e)    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        if (e.KeyStatus.WasKeyDown) return;
            // 忽略自动重复（P2 ConfirmDialog 同语义）
            OnNextClick(sender, e);
    
}
    private void UpdateStep()    {
        Step1Panel.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        Step2Panel.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;
        ApplyStepPill(StepPill1, StepText1, 1);
        ApplyStepPill(StepPill2, StepText2, 2);
    }
    private void ApplyStepPill(Border pill, TextBlock text, int index)    {
        var on = index <= _step;
        pill.Style = (Style)RootPanel.Resources[on ? "WizStepOnBorder" : "WizStepOffBorder"];
        text.Style = (Style)RootPanel.Resources[on ? "WizStepOnText" : "WizStepOffText"];
    }
    private void UpdateButtons()    {
        PrevBtn.Visibility = _step > 1 ? Visibility.Visible : Visibility.Collapsed;
        PrevBtn.IsEnabled = !_creating;
        RefreshNextButton();
    }
    private void RefreshNextButton()    {
        // 两步本意（设计 §4.3 与 Vue 的出入）：第 2 步右钮就是「确认创建」，不再多点一次没有变化的「下一步」
        NextBtn.Content = _creating ? S("Wizard.Creating") : (_step < 2 ? S("Wizard.Next") : S("Wizard.ConfirmCreate"));
        NextBtn.IsEnabled = !_creating && (_step == 2 || _vm.Step1Ok);
    }

    // ---- 创建（StackWizardModal.vue:27-46 同构）----

    private async Task CreateAsync()    {
        if (_creating) return;
        _creating = true;
        UpdateButtons();
        HideErr();
        try        {
            var r = await _vm.CreateAsync();
            if (!r.Ok)            {
                // E-STK 系服务端短句，内联可改可重试（重名是最常见的一种——改名即可）
                ShowErr(r.Error ?? "");
return;
            }
            CreatedStackName = r.CreatedName;
            CreatedNotice = r.Notice;
            Hide();
 // 宿主在 ShowAsync 返回后接力消息并直达详情（对话框开着不能切页）        
}
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "新建技术栈流程"); // i18n-ignore: 诊断日志（不上屏）
 ShowErr(S("Wizard.CreateFailed"));
}
        finally        {
            _creating = false;
            UpdateButtons();
        }
    }
    // ---- 错误条（照 OnboardingDialog：IsClosable=False，代码里同时切 Visibility 与 IsOpen）----    
private void ShowErr(string text)    {
        ErrBar.Message = text;
        ErrBar.Visibility = Visibility.Visible;
        ErrBar.IsOpen = true;
    }
    private void HideErr()    {
        ErrBar.IsOpen = false;
        ErrBar.Visibility = Visibility.Collapsed;
    }
}
