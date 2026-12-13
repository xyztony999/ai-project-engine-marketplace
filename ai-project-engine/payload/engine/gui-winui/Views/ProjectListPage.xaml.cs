// 项目列表页（默认页，NavigationRegistry.ProjectsTag）：全宽自适应卡片网格 / 汇总带 / 升级横幅 / 移除确认 / 空态；
// 数据面经 ProjectListViewModel。整卡点击 → MainWindow.NavigateToProject(ProjectNavState)——
// 第二期起详情页已登记，带项目 id 导航。新建项目入口在本页头行（2026-12-13 从外壳移入：分体按钮，
// 主半边进添加页缺省模式、下拉「接入已有项目」带参直达手动表单）；空态卡另保留一枚「添加项目」钮。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

public sealed partial class ProjectListPage : PageBase
{
    public ProjectListViewModel Vm { get; } = new();

    public ProjectListPage()
    {
        InitializeComponent();
        WireInfoBar(MsgBar);
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // 跨页接力消息（第二期：详情页发现「项目已不存在」后回列表，经 Services.PendingNotice 接力一次）
        var pending = Services.TakePendingNotice();
        if (pending != null) ShowMsg(MsgBar, InfoBarSeverity.Error, pending);
        _ = RunRefreshAsync();
    }

    protected override void ApplyStrings()
    {
        PageTitle.Text = S("Shell.NavProjects");
        RefreshBtn.Content = S("PageList.Refresh");
        ToolTipService.SetToolTip(RefreshBtn, S("PageList.RefreshTip"));
        EmptyText.Text = S("PageList.Empty");
        EmptyAddBtn.Content = S("PageList.Add");
        EngineDownBar.Title = S("PageList.EngineDown");
        // 头行新建入口：「+ 从想法新建」（与技术栈页「+ 新建技术栈」同形，加号是语言无关符号）+ 下拉「接入已有项目」
        var addLabel = "+ " + S("PageAdd.ModeWizardTitle");
        AddSplitText.Text = addLabel;
        AutomationProperties.SetName(AddSplit, addLabel);
        AddManualItem.Text = S("PageAdd.ModeManualTitle");
    }

    private async Task RunRefreshAsync()
    {
        try
        {
            await Vm.RefreshAsync();
        }
        catch (Exception e)
        {
            ServerHost.Log($"列表刷新异常: [{e.GetType().FullName}] {e.Message} @ {e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}");
            ShowMsg(MsgBar, InfoBarSeverity.Error, S("PageList.RefreshFailed", e.Message));
        }
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e) => _ = RunRefreshAsync();

    private void OnEmptyAddClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToTag(NavigationRegistry.AddTag);

    // ---- 头行新建入口（2026-12-13 从外壳移入本页）----

    /// <summary>分体按钮主半边：进添加项目页的缺省模式（从想法新建，旗舰动线）。</summary>
    private void OnAddSplitClick(SplitButton sender, SplitButtonClickEventArgs args) =>
        Services.Window?.NavigateToTag(NavigationRegistry.AddTag);

    /// <summary>下拉「接入已有项目」：带模式参数直达手动表单（省一次模式卡点选；页内两模式卡仍可互切）。</summary>
    private void OnAddManualClick(object sender, RoutedEventArgs e) =>
        Services.Window?.NavigateToAdd(AddProjectPage.ManualModeParam);

    // ---- 卡片交互 ----
    // 卡片按钮与卡内「移除」钮用 Tag（x:Bind Id）标识所属项目，不读 DataContext：ItemsRepeater 不会给带 x:DataType
    // 的模板根设 DataContext（x:Bind 经 IDataTemplateExtension 直送数据项），按 DataContext 匹配会静默落空。

    /// <summary>整卡点击进详情（经外壳统一导航，带项目 id 的状态对象；D-WN-13.2）。
    /// 卡内「移除」钮是嵌套 Button——其点击的 OriginalSource 在 Remove 钮子树内（ButtonBase 或其模板子元素），
    /// 沿视觉树向上会经过另一个 ButtonBase——据此排除 Remove 钮点击（不再用 ReferenceEquals==sender：
    /// 真实鼠标点卡内文字/空白时 OriginalSource 是模板内子元素而非 Button 本身，旧守卫拒绝一切子元素命中 →
    /// 人手点不动、UIA Invoke 恰好能过——2026-12-12 独立验收 + F-RC/F-RC-P 断言确认）。</summary>
    private void OnCardClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string id }) return;
        // 从 OriginalSource 沿视觉树向上走：经过嵌套 ButtonBase（Remove 钮）→ 排除
        var src = e.OriginalSource as Microsoft.UI.Xaml.DependencyObject;
        while (src != null && !ReferenceEquals(src, sender))
        {
            if (src is Microsoft.UI.Xaml.Controls.Primitives.ButtonBase) return;
            src = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(src);
        }
        Services.Window?.NavigateToProject(new ProjectNavState(id));
    }

    // 悬停/移出卡片、或键盘焦点进出卡内移除钮 → 显隐移除钮
    private void OnCardPointerEntered(object sender, PointerRoutedEventArgs e) => SetHovered(sender, true);

    private void OnCardPointerExited(object sender, PointerRoutedEventArgs e) => SetHovered(sender, false);

    private void OnRemoveGotFocus(object sender, RoutedEventArgs e) => SetHovered(sender, true);

    private void OnRemoveLostFocus(object sender, RoutedEventArgs e) => SetHovered(sender, false);

    private void SetHovered(object sender, bool hovered)
    {
        // 卡片按钮与卡内移除钮的 Tag 都是项目 id
        if (CardOf(sender) is { } card) card.Hovered = hovered;
    }

    /// <summary>元素（卡片按钮 / 卡内移除钮）所属的卡片视图模型：按它的 Tag（项目 id）在当前卡列表里找。</summary>
    private ProjectCardVm? CardOf(object sender) =>
        sender is FrameworkElement { Tag: string id } ? Vm.Cards.FirstOrDefault(c => c.Id == id) : null;

    // 移除（应用内 ContentDialog 确认 → DELETE → 重拉）
    private async void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string id }) return;
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = S("PageList.RemoveTitle"),
            Content = new TextBlock { Text = S("PageList.RemoveMsg"), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = S("PageList.RemoveBtn"),
            CloseButtonText = S("Common.Cancel"),
            DefaultButton = ContentDialogButton.Primary,
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var err = await Vm.RemoveAsync(id);
        if (err != null) ShowMsg(MsgBar, InfoBarSeverity.Error, err);
    }

    // ---- 一键升级幂等重放（sync 静默 → activate 原组合；refused 门禁短句入错误消息） ----
    private async void OnUpgradeAllClick(object sender, RoutedEventArgs e)
    {
        var (okMsg, failMsg) = await Vm.UpgradeAllAsync();
        if (okMsg.Length > 0) ShowMsg(MsgBar, InfoBarSeverity.Success, okMsg, autoClose: true);
        if (failMsg.Length > 0) ShowMsg(MsgBar, InfoBarSeverity.Error, failMsg);
    }

    // 消息条（成功类 4s 自动收起，错误类手动关闭）：第二期起用 PageBase.ShowMsg（原页内私有实现上提）
}
