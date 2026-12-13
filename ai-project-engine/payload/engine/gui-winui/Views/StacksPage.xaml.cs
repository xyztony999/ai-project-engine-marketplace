// 技术栈列表页（第五期，14-design-p5.md §4.1 / D-P5-2；StacksView.vue 同构）：头行 + 栈卡自适应网格 + 态区。
// 取数：Loaded 一次 GetStacksAsync（D-P5-9 页面自取；页面无缓存，从详情返回自然最新）。
// 加载 / 空 / 失败三态走 StatePanel（D-P5-9 前缀 Stacks）；失败附「到设置页检查引擎位置」链接（Vue 同形）。
// 新建：StackWizardDialog（对话框）→ 成功 SetPendingNotice + NavigateToStack 直达详情（Vue onWizardCreated 同构）。
namespace EngineGuiWinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
public sealed partial class StacksPage : PageBase{
    private readonly StacksViewModel _vm = new();
    private bool _loadStarted;
    public StacksPage()    {
        InitializeComponent();
        Loaded += OnPageLoaded;
    }
    // 窗口标题按页覆盖（D-WN-13.6）：gui.app.titleStacks 格式，含应用名（二启聚焦按「含应用名」匹配）    
public override string? WindowTitle => S("PageStacks.WindowTitle", S("Shell.WindowTitle"));
    protected override void ApplyStrings()    {
        StacksTitle.Text = S("PageStacks.Title");
        StacksNewBtn.Content = S("PageStacks.NewBtn");
        ToolTipService.SetToolTip(StacksNewBtn, S("PageStacks.NewBtn"));
        StacksSettingsLink.Content = S("PageStacks.CheckEngineSettings");
        // 已加载的卡片文本带在 VM 投影里；语言切换走整页重建（新实例重取数），无需逐卡刷新    
}
    private void OnPageLoaded(object sender, RoutedEventArgs e) => _ = LoadAsync();
    private async Task LoadAsync()    {
        if (_loadStarted) return;
        _loadStarted = true;
        ShowState(PanelState.Loading, "", showSettingsLink: false);
        try        {
            var list = await Api.GetStacksAsync();
            _vm.Fill(list);
            StacksEngineVersion.Text = _vm.EngineVersionText;
            CardsGrid.ItemsSource = _vm.Cards;
            if (_vm.Cards.Count == 0)                ShowState(PanelState.Empty, S("PageStacks.Empty"), showSettingsLink: false);
            else                ShowState(PanelState.None, "", showSettingsLink: false);
        }
        catch (Exception ex)        {
            // 失败态：主文本按 FailureText 跨期契约（503 =「引擎不可用」），服务端短句进副文本下屏
            //（独立验收问题 3 修复、主会话拍板 A：短句含「缺哪个文件/哪个根坏了」，不能只有泛化提示）。
            // 「到设置页检查引擎位置」链接 Vue 对任何错误都给（StacksView.vue:42），同形
            var (text, sub) = FailureText.Panel(ex, "技术栈清单");  // i18n-ignore: 诊断日志（不上屏）
ShowState(PanelState.Failed, text, sub, showSettingsLink: true);
}
    }
    private void ShowState(PanelState state, string text, string sub = "", bool showSettingsLink = false)    {
        StacksStatePanel.State = state;
        StacksStatePanel.Text = text;
        StacksStatePanel.SubText = sub;
        CardsGrid.Visibility = state == PanelState.None && _vm.Cards.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        StacksSettingsLink.Visibility = state == PanelState.Failed && showSettingsLink ? Visibility.Visible : Visibility.Collapsed;
    }
    // ---- 交互 ----    
// 整卡点击进详情：卡内使用方链接发起的点击若冒泡到这里，以 OriginalSource 区分并忽略（列表页同款）    
private void OnCardClick(object sender, RoutedEventArgs e)    {
        if (!ReferenceEquals(e.OriginalSource, sender)) return;
 // 卡内链接发起的点击        
if (sender is not FrameworkElement {
 Tag: string name }
) return;
        Services.Window?.NavigateToStack(new StackNavState(name));
    }
    // 使用方链接 → 项目详情（P2 的带参入口）    
private void OnUsedByClick(object sender, RoutedEventArgs e)    {
        if (sender is not FrameworkElement {
 Tag: string id }
 || id.Length == 0) return;
        Services.Window?.NavigateToProject(new ProjectNavState(id));
    }
    private void OnSettingsClick(object sender, RoutedEventArgs e) =>        Services.Window?.NavigateToTag(NavigationRegistry.SettingsTag);
    // 新建技术栈向导（对话框）：确认创建成功 → 消息接力 + 直达新栈详情（对话框关闭后）    
private async void OnNewClick(object sender, RoutedEventArgs e)    {
        var root = XamlRoot;
        if (root == null)        {
            ServerHost.Log("新建技术栈向导：XamlRoot 不可用");
            return;
        }
        try        {
            var dialog = new StackWizardDialog {
 XamlRoot = root }
;
            await dialog.ShowAsync();
            if (dialog.CreatedStackName == null) return;
            // 关闭 / Esc：无副作用
            Services.SetPendingNotice(dialog.CreatedNotice ?? "");
            Services.Window?.NavigateToStack(new StackNavState(dialog.CreatedStackName));
        
}
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "新建技术栈向导流程"); // i18n-ignore: 诊断日志（不上屏）
}
    }
}
