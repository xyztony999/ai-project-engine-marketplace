// 孵化向导（第五期，14-design-p5.md §4.5 / §4.6 / §4.9；D-P5-7 / D-P5-8）：页内三步 UserControl——
// 界面装配与步进编排在本类；字段校验 / 目录 / 预览值 / 建议推导在 IncubateWizardViewModel 与 IdeaImport。
// 生命周期（D-P5-9 / D-P5-10）：
//   InitializeAsync  页面 Loaded 时调一次（幂等）：defaultParentDirEffective 预填创建位置 + 引擎目录。
//   创建成功         SetPendingNotice（消息 + 严重度）→ NavigateToProject（跳新项目详情，不回列表）。
//   创建失败         AddWizErrBar 内联服务端短句，停在当前步可改可重试；进行下一动作时收起。
//   消息             一律经 MessageRequested 上抛，页面显示在页级消息条 AddMsgBar——本控件不发消息。
// 向导页脚范式（D-WN-16）：步骤胶囊 + 面板切换 + 自绘页脚（左上一步、右下一步）+ 回车 = 下一步
//（三个单行输入框绑回车；想法描述多行框回车 = 换行，不绑）。
namespace EngineGuiWinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
/// <summary>选栈目录行（数据条目 + 模板：UIElement 条目重赋 ItemsSource 会崩，README 布局约定）。</summary>
public sealed class CatalogRowVm{
    public string Name {
 get;
 }
    /// <summary>行内弱化文字（engine-stack-market D-SM-13.6 / F-4）：按 /api/engine/catalog 条目的 origin 取——
    /// origin==='engine'（legacy 投影）→ AddWiz.LegacyStack「{n1} · 旧版内置」；其余（library/缺省）→
    /// AddWiz.BundledStack「{n1} · 本地栈库」（去内置后不再一律标「引擎随发」）。</summary>
public string Bundled {
 get;
 }
    public bool Checked {
 get;
 }
    public CatalogRowVm(CatalogStack s, bool isChecked)    {
        Name = s.Name ?? "";
        Bundled = s.Origin == "engine"
            ? S("AddWiz.LegacyStack", s.Title ?? "")
            : S("AddWiz.BundledStack", s.Title ?? "");
        Checked = isChecked;
    }
    private static string S(string key, params object?[] args)    {
        var str = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)            str = str.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return str;
    }
}
public sealed partial class IncubateWizard : UserControl{
    private readonly IncubateWizardViewModel _vm = new();
    private int _step = 1;
    private bool _creating;
    private bool _initialized;
    /// <summary>上抛消息（severity, message）：页面显示在页级消息条 AddMsgBar。本控件自己不发消息。</summary>    
public event Action<InfoBarSeverity, string, bool>? MessageRequested;
    /// <summary>项目名/显示名两列当前是否宽态（独立验收问题 2 折行机制的幂等哨兵）。</summary>
    private bool _nameRowWide;
    /// <summary>折行变更去重：布局回调里直接改 ColumnDefinitions 会楔住该子树的重排（2026-12-12 隔离实测），
    /// 统一经 DispatcherQueue 推迟一拍执行（README 布局约定）。</summary>
    private bool _nameRowApplyQueued;
    public IncubateWizard()    {
        InitializeComponent();
        ApplyTexts();
        UpdateStep();
        UpdateButtons();
        // 窄窗折行（独立验收问题 2）：AdaptiveTrigger 在本壳从不激活——行自身 SizeChanged 触发，
        // 变更本体经 DispatcherQueue 推迟一拍（见字段注）；窗宽语义取 XamlRoot.Size.Width（有效像素）。
        NameRow.SizeChanged += (_, _) => QueueNameRowLayout();
    }
    private void QueueNameRowLayout()    {
        if (_nameRowApplyQueued) return;
        _nameRowApplyQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            _nameRowApplyQueued = false;
            ApplyNameRowLayout();
        });
    }
    /// <summary>宽态（内容宽 ≥ 860）= 项目名/显示名两列；窄态（缺省）= 单列上下排（F5：无截断）。
    /// 宽度语义取行自身 ActualWidth——左侧窗格壳（2026-12-13 方案 B）后内容区宽 ≠ 窗宽。</summary>
    private void ApplyNameRowLayout()    {
        var width = NameRow.ActualWidth;
        if (width <= 0) return; // 首次布局未完成（缺省即窄态，无需动作）
        bool wide = width >= 860;
        if (wide == _nameRowWide) return;
        _nameRowWide = wide;
        var cols = NameRow.ColumnDefinitions;
        if (wide && cols.Count == 1) cols.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        else if (!wide && cols.Count == 2) cols.RemoveAt(1);
        Grid.SetColumn(TitleColumn, wide ? 1 : 0);
        Grid.SetRow(TitleColumn, wide ? 0 : 1);
    }
    private static string S(string key, params object?[] args)    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
    private void ShowMessage(InfoBarSeverity severity, string text, bool autoClose = false) =>        MessageRequested?.Invoke(severity, text, autoClose);
    // ---- 文案装配 ----    
private void ApplyTexts()    {
        ApplyStepTexts();
        NameLabel.Text = S("AddWiz.ProjectName");
        NameHint.Text = S("AddWiz.ProjectNameHint");
        NameBox.PlaceholderText = S("AddWiz.NamePlaceholder");
        TitleLabel.Text = S("Wizard.DisplayName");
        TitleHint.Text = S("AddWiz.DisplayNameHint");
        TitleBox.PlaceholderText = S("Wizard.DisplayPlaceholder");
        ParentLabel.Text = S("AddWiz.LocationLabel");
        ParentHint.Text = S("AddWiz.LocationHint");
        ParentBox.PlaceholderText = S("AddWiz.ParentPlaceholder");
        ToolTipService.SetToolTip(ParentPickBtn, S("PageAdd.PickTip"));
        AutomationProperties.SetName(ParentPickBtn, S("PageAdd.PickLabel"));
        IdeaLabel.Text = S("AddWiz.IdeaLabel");
        IdeaHint.Text = S("AddWiz.IdeaHint");
        IdeaBox.PlaceholderText = S("AddWiz.IdeaPlaceholder");
        ImportBtnText.Text = S("AddWiz.ImportBtn");
        ToolTipService.SetToolTip(ImportBtn, S("AddWiz.ImportTip"));
        NoteLabel.Text = S("AddWiz.NoteLabel");
        NoteHint.Text = S("AddWiz.NoteHint");
        NoteBox.PlaceholderText = S("AddWiz.NotePlaceholder");
        OsCheck.Content = S("PageAdd.OsCheck");
        OsHint.Text = S("AddWiz.OsHint");
        LicenseLabel.Text = S("AddWiz.LicenseLabel");
        MitDesc.Text = S("AddWiz.LicenseMitDesc");
        ApacheDesc.Text = S("AddWiz.LicenseApacheDesc");
        HolderLabel.Text = S("AddWiz.HolderLabel");
        HolderHint.Text = S("AddWiz.HolderHint");
        CopyrightBox.PlaceholderText = S("AddWiz.HolderPlaceholder");
        GitNameMissing.Text = S("AddWiz.GitNameMissing");
        CopyrightErr.Text = S("AddWiz.HolderRequired");
        TaglineLabel.Text = S("AddWiz.TaglineLabel");
        TaglineHint.Text = S("AddWiz.TaglineHint");
        TaglineBox.PlaceholderText = S("AddWiz.TaglinePlaceholder");
        Step2Body.Text = FoldStep2Body(S("AddWiz.Step2Body"));
        PrevBtn.Content = S("Wizard.Prev");
        RefreshNextButton();
    }
    // 步骤条文字：开源开关关为三步（基本信息 / 选技术栈 / 预览确认），开为四步（多「选许可证」；D-OS-24）
    private void ApplyStepTexts()
    {
        StepText1.Text = S("AddWiz.StepBasic");
        if (_vm.OpenSource)
        {
            StepTextLicense.Text = S("AddWiz.Step2License");
            StepText2.Text = S("AddWiz.Step3Stacks");
            StepText3.Text = S("AddWiz.Step4Preview");
        }
        else
        {
            StepText2.Text = S("AddWiz.StepStacks");
            StepText3.Text = S("AddWiz.StepPreview");
        }
    }
    /// <summary>gui.wiz.step2Body 的值里有一个换行加 8 个空格（源文件排版遗留，逐字保留在串表里）；    /// 显示前做一次折叠：「换行后紧跟的空格或制表符」换成单个空格（14-design-p5.md §2.1 第 6 条）。</summary>    
private static string FoldStep2Body(string text) =>        System.Text.RegularExpressions.Regex.Replace(text, @"\r?\n[ \t]+", " ");
    /// <summary>页面 Loaded 时调一次（幂等）：settings 预填 + 引擎目录（与当前选哪个模式无关，D-P5-6）。</summary>    
public async Task InitializeAsync()    {
        if (_initialized) return;
        _initialized = true;
        await _vm.LoadSettingsAsync();
        ParentBox.Text = _vm.ParentDir;
 // 预填（取不到留空）        
var catalogTask = _vm.LoadCatalogAsync();
        RefreshCatalogUi();
        await catalogTask;
        RefreshCatalogUi();
        // 引擎目录回来后回填默认版权人（本机 git 用户名）与一句话简介初值（D-OS-24）
        if (CopyrightBox.Text.Trim().Length == 0 && !string.IsNullOrEmpty(_vm.GitUserName))
        {
            CopyrightBox.Text = _vm.GitUserName;
        }
        if (TaglineBox.Text.Trim().Length == 0)
        {
            TaglineBox.Text = _vm.TaglineFromIdea();
        }
        UpdateLicenseValidation();
 // 目录到达后刷新第 2 步（若已在该步，列表/空态即时上屏）
    }

    // ---- 步进 ----
    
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
        if (_vm.OpenSource && _step == 2 && !_vm.HolderOk) return;
        if (_step < TotalSteps)        {
            if (EnteringStacksStep()) RefreshStep2();
            if (EnteringLicenseStep()) RefreshLicenseStep();
            if (EnteringPreviewStep()) RefreshPreview();
            _step++;
            UpdateStep();
            UpdateButtons();
            return;
        }
        _ = CreateAsync();
    }
    // 三个单行输入框里回车 = 「下一步」（想法描述多行框不绑——回车是换行）    
private void OnStep1EnterKey(object sender, KeyRoutedEventArgs e)    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        if (!_vm.Step1Ok) return;
        OnNextClick(sender, e);
    }
    private void UpdateStep()    {
        Step1Panel.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        LicensePanel.Visibility = _vm.OpenSource && _step == 2 ? Visibility.Visible : Visibility.Collapsed;
        Step2Panel.Visibility = _step == (_vm.OpenSource ? 3 : 2) ? Visibility.Visible : Visibility.Collapsed;
        Step3Panel.Visibility = _step == TotalSteps ? Visibility.Visible : Visibility.Collapsed;
        StepPillLicense.Visibility = _vm.OpenSource ? Visibility.Visible : Visibility.Collapsed;
        // 到达过的步骤（序号 ≤ 当前步）= on 态；样式切换走本控件资源（代码侧 Resources[key] 只查元素自己的资源）
            ApplyStepPill(StepPill1, StepText1, 1);
            ApplyStepPill(StepPillLicense, StepTextLicense, 2);
            ApplyStepPill(StepPill2, StepText2, _vm.OpenSource ? 3 : 2);
            ApplyStepPill(StepPill3, StepText3, _vm.OpenSource ? 4 : 3);
}
    private void ApplyStepPill(Border pill, TextBlock text, int index)    {
        var on = index <= _step;
        pill.Style = (Style)Resources[on ? "WizStepOnBorder" : "WizStepOffBorder"];
        text.Style = (Style)Resources[on ? "WizStepOnText" : "WizStepOffText"];
    }
    // ---- 校验联动 ----    
private void OnNameChanged(object sender, TextChangedEventArgs e)    {
        _vm.Name = NameBox.Text ?? "";
        UpdateValidation();
    }
    private void OnTitleChanged(object sender, TextChangedEventArgs e) => _vm.Title = TitleBox.Text ?? "";
    private void OnParentChanged(object sender, TextChangedEventArgs e)    {
        _vm.ParentDir = ParentBox.Text ?? "";
        UpdateButtons();
    }
    private void OnIdeaChanged(object sender, TextChangedEventArgs e) => _vm.Idea = IdeaBox.Text ?? "";
    private void OnNoteChanged(object sender, TextChangedEventArgs e) => _vm.Note = NoteBox.Text ?? "";

    // ---- 开源开关与许可证步（D-OS-24）----
    private void OnOsCheckChanged(object sender, RoutedEventArgs e)    {
        _vm.OpenSource = OsCheck.IsChecked == true;
        ApplyStepTexts();
        UpdateStep();
        UpdateButtons();
    }
    private void OnLicenseRadioChanged(object sender, RoutedEventArgs e)    {
        _vm.License = ReferenceEquals(sender, ApacheRadio) && ApacheRadio.IsChecked == true ? "Apache-2.0" : "MIT";
    }
    private void OnCopyrightChanged(object sender, TextChangedEventArgs e)    {
        _vm.CopyrightHolder = CopyrightBox.Text ?? "";
        UpdateLicenseValidation();
    }
    private void OnTaglineChanged(object sender, TextChangedEventArgs e) => _vm.Tagline = TaglineBox.Text ?? "";
    private void RefreshLicenseStep()    {
        // 进入许可证步时若一句话简介为空，用想法描述的第一行回填（D-OS-24）
        if (_vm.Tagline.Trim().Length == 0)        {
            TaglineBox.Text = _vm.TaglineFromIdea();
        }
        UpdateLicenseValidation();
    }
    private void UpdateLicenseValidation()    {
        var missing = string.IsNullOrEmpty(_vm.GitUserName) && _vm.CopyrightHolder.Trim().Length == 0;
        GitNameMissing.Visibility = missing ? Visibility.Visible : Visibility.Collapsed;
        CopyrightErr.Visibility = _vm.HolderOk ? Visibility.Collapsed : Visibility.Visible;
        RefreshNextButton();
    }
    private void UpdateValidation()    {
        // 错误行只在「非空且不合法」时显示（Vue v-if="name && !nameOk"，WizardSteps.vue:142）        
var showErr = _vm.Name.Length > 0 && !_vm.NameOk;
        NameErr.Text = S("AddWiz.ProjectNameErr");
        NameErr.Visibility = showErr ? Visibility.Visible : Visibility.Collapsed;
        UpdateButtons();
    }
    private void UpdateButtons()    {
        PrevBtn.Visibility = _step > 1 ? Visibility.Visible : Visibility.Collapsed;
        PrevBtn.IsEnabled = !_creating;
        // Vue 页脚条件（WizardSteps.vue:201-202）：下一步在 step1 校验 !step1Ok || creating 时禁用；        // 末步（确认创建）在 creating || !step1Ok 时禁用——P5 按两步化页脚把「确认创建」放在第 3 步右钮
            RefreshNextButton();
}
    private void RefreshNextButton()    {
        NextBtn.Content = _creating ? S("Wizard.Creating") : (_step < TotalSteps ? S("Wizard.Next") : S("Wizard.ConfirmCreate"));
        var allowed = _vm.OpenSource && _step == 2
            ? _vm.HolderOk
            : (_step == (_vm.OpenSource ? 3 : 2) || _vm.Step1Ok);
        NextBtn.IsEnabled = !_creating && allowed;
    }
    private int TotalSteps => _vm.OpenSource ? 4 : 3;
    private bool EnteringLicenseStep() => _vm.OpenSource && _step == 1;
    private bool EnteringStacksStep() => _step == (_vm.OpenSource ? 2 : 1);
    private bool EnteringPreviewStep() => _step == (_vm.OpenSource ? 3 : 2);
    // ---- 第 2 步：选栈目录 ----    
private void RefreshStep2()    {
        RefreshCatalogUi();
    }
    private void RefreshCatalogUi()    {
        var line = _vm.CatalogLine();
        CatalogEmptyText.Text = line;
        var showEmpty = line.Length > 0;
        CatalogEmptyText.Visibility = showEmpty ? Visibility.Visible : Visibility.Collapsed;
        var showList = _vm.CatalogLoaded && _vm.Catalog.Count > 0;
        StackList.Visibility = showList ? Visibility.Visible : Visibility.Collapsed;
        if (showList)            StackList.ItemsSource = _vm.Catalog                .Select(s => new CatalogRowVm(s, _vm.SelectedStacks.Contains(s.Name ?? "")))                .ToList();
    }
    // 勾选状态回 VM（Tag 带栈名：x:Bind 模板根不设 DataContext，README 布局约定）    
private void OnStackCheckChanged(object sender, RoutedEventArgs e)    {
        try        {
            if (sender is not CheckBox {
 Tag: string name }
 || name.Length == 0) return;
            if (((CheckBox)sender).IsChecked == true) _vm.SelectedStacks.Add(name);
            else _vm.SelectedStacks.Remove(name);
        }
        catch (Exception ex) {
 FailureText.LogUnexpected(ex, "选栈勾选失败"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // ---- 第 3 步：预览 ----
    
private void RefreshPreview() => Preview.SetRows(_vm.PreviewRows());
    // ---- 创建（WizardSteps.vue:103-126 同构）----    
private async Task CreateAsync()    {
        if (_creating) return;
        _creating = true;
        UpdateButtons();
        HideErr();
        try        {
            var r = await _vm.CreateAsync();
            if (!r.Ok)            {
                // 内联错误且不离开：E-WIZ 系服务端短句（目标已存在是最常见的一种——改名/换目录可重试）
                    ShowErr(r.Error ?? "");
return;
            }
            Services.SetPendingNotice(r.Notice ?? "", r.NoticeSeverity);
            Services.Window?.NavigateToProject(new ProjectNavState(r.ProjectId ?? ""));
        }
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "孵化创建流程"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
     ShowErr(S("Wizard.CreateFailed"));
     }        finally        {            _creating = false;
     UpdateButtons();
     }    }    // ---- 错误条（照 OnboardingDialog：IsClosable=False，代码里同时切 Visibility 与 IsOpen）----
private void ShowErr(string text)    {
        ErrBar.Message = text;
        ErrBar.Visibility = Visibility.Visible;
        ErrBar.IsOpen = true;
    }
    private void HideErr()    {
        ErrBar.IsOpen = false;
        ErrBar.Visibility = Visibility.Collapsed;
    }
    // ---- 创建位置：FolderPicker（取消不动）----    
private async void OnPickParent(object sender, RoutedEventArgs e)    {
        var win = Services.Window;
        if (win == null) return;
        try        {
            var path = await NativePickers.PickFolderAsync(win);
            if (path != null) ParentBox.Text = path;
 // null = 用户取消，静默        
}
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "创建位置目录选择失败"); // i18n-ignore: 诊断日志（不上屏）
     }    }    // ---- 想法导入（D-P5-8 三态；WizardSteps.vue:54-101 同构）----
private async void OnImportClick(object sender, RoutedEventArgs e)    {
        try        {
            var win = Services.Window;
            if (win == null) return;
            var file = await NativePickers.PickIdeaFileAsync(win);
            if (file == null) return;
            // 取消：什么都不做、没有任何提示（H9）
                string text;
                try            {                text = await System.IO.File.ReadAllTextAsync(file.Path);
// 默认带 BOM 识别            
}
            catch (Exception ex)            {
                FailureText.LogUnexpected(ex, $"导入文件读取失败（{file.Name}）"); // i18n-ignore: 诊断日志（不上屏）
                ShowMessage(InfoBarSeverity.Error, S("AddWiz.FileReadFailed"));
                return;
            }
            long size;
            try {
 size = new System.IO.FileInfo(file.Path).Length;
 }
            catch {
 size = text.Length;
 }
            var v = IdeaImport.ValidateFile(file.Name ?? "", size, text);
            if (!v.Ok)            {
                ShowMessage(InfoBarSeverity.Error, v.Message);
 // 校验不过：报错、不动原文                
return;
            }
            var incoming = IdeaImport.JsTrim(text);
            if (IdeaImport.JsTrim(_vm.Idea).Length > 0)            {
                // 框已有内容：三选确认（替换/追加/取消，Esc = 取消；不绑回车——P2 ConfirmDialog 多选形态）                
var root = XamlRoot;
                if (root == null)                {
                    ServerHost.Log("导入三选确认：XamlRoot 不可用（按取消处理）");
                    return;
                }
                var existing = IdeaImport.JsTrim(_vm.Idea);
                var action = await ConfirmDialog.ChooseAsync(                    root,                    S("AddWiz.ImportTitle"),                    S("AddWiz.ImportConfirm", file.Name, incoming.Length, existing.Length),                    new List<ConfirmChoice>                    {
                        new(S("AddWiz.ImportReplace"), "replace"),                        new(S("AddWiz.ImportAppend"), "append"),                        new(S("Common.Cancel"), ""),                    }
);
                if (string.IsNullOrEmpty(action)) return;
            // 取消：不动原文、无提示
                _vm.ApplyImportText(incoming, action);
}
            else            {
                _vm.Idea = incoming;
            }
            // 为空：直接填入
            IdeaBox.Text = _vm.Idea; 
// 框同步（再触发 OnIdeaChanged 写回，同值无害）            // 成功提示：已导入 + （有建议时）已按导入内容建议 —— 两句逐字、中间换行（单消息位的合并形态）            
var hints = new List<string>            {
                S("AddWiz.Imported", file.Name, IdeaImport.JsTrim(_vm.Idea).Length),            }
;
            var suggested = _vm.Suggest(file.Name ?? "", incoming);
            if (suggested.Length > 0)            {
                hints.Add(suggested);
                NameBox.Text = _vm.Name;
                TitleBox.Text = _vm.Title;
                UpdateValidation();
            }
            ShowMessage(InfoBarSeverity.Success, string.Join("\n", hints));
        }
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "想法导入流程失败"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
}
    }
}
