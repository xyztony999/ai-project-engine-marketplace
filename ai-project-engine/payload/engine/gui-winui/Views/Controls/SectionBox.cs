// 分区容器（第二期跨期复用件，D-WN-16 / 11-design-p2.md §4.10）：Vue .detail-section 对应物——
// 卡片底 + 描边、内距 14×16，= 可选标题行（标题 + 右侧可选工具区）+ 内容。
//   Prefix   AutomationId 前缀：根 {Prefix}Section、标题 {Prefix}Title（锚点断言用）
//   Title    分区标题；空串 = 不出标题行（流水线条无标题）
//   Tools    标题行右侧的可选工具区（UIElement）
//   Content  分区正文（ContentControl 自带的依赖属性——分区把它直接写成子内容）
// 外观（卡片 + 标题行）在 App.xaml 的类型样式里（TargetType=SectionBox 的模板），本类只管四个属性与 AutomationId。
// 用法：<local:SectionBox x:Name="Box" Prefix="Ops" Title="…"><StackPanel>…</StackPanel></local:SectionBox>
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

public sealed partial class SectionBox : ContentControl
{
    public SectionBox()
    {
        IsTabStop = false;
        // 不设 DefaultStyleKey：外观来自 App.xaml 里 TargetType=SectionBox 的类型样式（应用级隐式样式），
        // 不走 themes/generic.xaml（本工程没有 Themes 目录，保持现状）
        RegisterPropertyChangedCallback(TitleProperty, (_, _) => ApplyTitle());
        RegisterPropertyChangedCallback(PrefixProperty, (_, _) => ApplyIds());
    }

    /// <summary>AutomationId 前缀（如 Pipeline / Ops / Activate / History）。</summary>
    public static readonly DependencyProperty PrefixProperty = DependencyProperty.Register(
        nameof(Prefix), typeof(string), typeof(SectionBox), new PropertyMetadata(""));

    public string Prefix
    {
        get => (string)GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value ?? "");
    }

    /// <summary>分区标题；空串 = 不出标题行。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(SectionBox), new PropertyMetadata(""));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value ?? "");
    }

    /// <summary>标题行右侧的工具区（UIElement，可空）。</summary>
    public static readonly DependencyProperty ToolsProperty = DependencyProperty.Register(
        nameof(Tools), typeof(object), typeof(SectionBox), new PropertyMetadata(null));

    public object? Tools
    {
        get => GetValue(ToolsProperty);
        set => SetValue(ToolsProperty, value);
    }

    // 模板部件（App.xaml 的模板里）
    private const string PartHead = "PART_HeadRow";
    private const string PartTitle = "PART_Title";

    private Grid? _head;
    private TextBlock? _titleText;

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _head = GetTemplateChild(PartHead) as Grid;
        _titleText = GetTemplateChild(PartTitle) as TextBlock;
        ApplyTitle();
        ApplyIds();
    }

    private void ApplyTitle()
    {
        // 模板未应用时只记状态，OnApplyTemplate 后补
        if (_head != null) _head.Visibility = Title.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyIds()
    {
        // 根 Id 挂在本控件上并自给自动化对等项——Border 容器没有对等项，挂在模板根上查不到（AutomationContainer.cs 头注）
        AutomationProperties.SetAutomationId(this, Prefix + "Section");
        if (_titleText != null) AutomationProperties.SetAutomationId(_titleText, Prefix + "Title");
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ContainerAutomationPeer(this);

    /// <summary>标题元素——分区的锚点滚动目标（IProjectSection.AnchorTarget）；没有标题行时为 null。</summary>
    public FrameworkElement? TitleElement => _titleText;
}
