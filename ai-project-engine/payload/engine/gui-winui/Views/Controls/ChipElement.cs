// 代码侧生成芯片（第二期）：与 App.xaml 的 ChipTemplate 同构（同 ChipVm、同两个样式、同提示）。
// 模板只服务于 ItemsRepeater 的数据项；报告面板的判定/状态芯片、流水线的当前/已交付芯片、历史的动作芯片、
// 激活区的「链内」芯片都是单枚、由代码建——走这里，保证与列表卡/详情页头的芯片一个观感。
// 画刷仍以 ThemeResource 存在 Style 内（明暗切换时 XAML 侧自动重估），这里不直接碰 Foreground。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;

internal static class ChipElement
{
    /// <summary>建一枚芯片。margin 为 null 时用与 ChipTemplate 相同的外边距（右 6、下 3）。</summary>
    public static Border Create(ChipVm chip, Thickness? margin = null)
    {
        var border = new Border
        {
            Style = chip.BorderStyle,
            Margin = margin ?? new Thickness(0, 0, 6, 3),
            Child = new TextBlock { Style = chip.TextStyle, Text = chip.Text },
        };
        if (chip.Tip.Length > 0) ToolTipService.SetToolTip(border, chip.Tip); // 空串会弹空白提示框
        return border;
    }

    /// <summary>给代码建的元素补可读名（AutomationProperties.Name）——按钮内容不是纯文字串时 UIA 推不出名字。</summary>
    public static void Name(FrameworkElement el, string name) => AutomationProperties.SetName(el, name);
}
