// 带自动化对等项的容器（第二期）：项目详情页上「只做容器」的 Grid / StackPanel（以及拿 ContentControl 当外壳的 Border）需要在 UIA 树里
// 带 AutomationId 出现（11-design-p2.md §4.13 的容器 Id；冒烟按它们断言上屏 / 消失，如 DetailHead、
// DetailNoteEdit、ActivateBizList、OpsReportChecks）。
// 为什么要自写类：WinUI 的 Panel / Border / ContentControl / UserControl 缺省没有自动化对等项，光设
// AutomationProperties.AutomationId（乃至 AccessibilityView）不会进 UIA 树——隔离实例实证：这些 Id 一律查不到，
// 「消失」类断言因此会恒真。给元素设 AutomationProperties.Name 也能生出对等项，但那要给每个容器编一条文案；
// 这里改由类型重写 OnCreateAutomationPeer 直接给对等项，不新增文案。
// （ItemsRepeater 自带对等项类，设 AutomationProperties.AccessibilityView="Control" 即可进树，不必用本类。）
// 对等项报成「分组」（Group）；FrameworkElementAutomationPeer 缺省报 Custom。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

/// <summary>容器的自动化对等项：控件类型 = 分组（Group）。</summary>
public sealed class ContainerAutomationPeer : FrameworkElementAutomationPeer
{
    public ContainerAutomationPeer(FrameworkElement owner) : base(owner) { }

    protected override string GetClassNameCore() => "Container";

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
}

/// <summary>带自动化对等项的 Grid（布局行为与 Grid 完全相同）。</summary>
public sealed class AutomationGrid : Grid
{
    protected override AutomationPeer OnCreateAutomationPeer() => new ContainerAutomationPeer(this);
}

/// <summary>带自动化对等项的 StackPanel（布局行为与 StackPanel 完全相同）。</summary>
public sealed class AutomationStackPanel : StackPanel
{
    protected override AutomationPeer OnCreateAutomationPeer() => new ContainerAutomationPeer(this);
}

/// <summary>带自动化对等项的 ContentControl：给不方便换类型的容器（如 Border——它是密封类）当外壳——
/// 外壳带 AutomationId，内容原样放进去；缺省内容对齐是拉伸（ContentControl 缺省靠左）。</summary>
public sealed class AutomationContentControl : ContentControl
{
    public AutomationContentControl()
    {
        IsTabStop = false;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ContainerAutomationPeer(this);
}
