// 横向换行布局（NonVirtualizingLayout 子类）：子项从左到右排，排不下就换到下一行——
// 卡片芯片行用（Vue 版 .chips 的 flex-wrap 对应物）；第二期起项目详情页的锚点胶囊行也用。
// 为什么自己写：WinAppSDK 1.8 的 ItemsRepeater 只带 StackLayout / UniformGridLayout，FlowLayout 不可用
// （XAML 编译器报 Unknown type，默认命名空间与 using:Microsoft.UI.Xaml.Controls 都解析不到）；不为此引第三方 UI 库。
// 用法：<ItemsRepeater><ItemsRepeater.Layout><local:WrapLayout /></ItemsRepeater.Layout>…</ItemsRepeater>
// 每个使用点各建一个实例（XAML 里逐处声明）；下面的测量缓存按实例存，不跨 ItemsRepeater 共用。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

public sealed class WrapLayout : NonVirtualizingLayout
{
    // 可用宽度为无穷大时的兜底上限（不应发生：卡片网格给的是有限宽度）
    private const double FallbackLimit = 1_000_000;

    // 最近一次测量：用的行宽上限、得到的最宽行宽（排列时沿用同一套断行，见 ArrangeOverride）
    private double _measureLimit = FallbackLimit;
    private double _measuredMaxWidth;

    protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)
    {
        var limit = double.IsInfinity(availableSize.Width) ? FallbackLimit : availableSize.Width;
        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        double lineWidth = 0, lineHeight = 0, maxWidth = 0, height = 0;
        foreach (var child in context.Children)
        {
            child.Measure(infinite);
            var size = child.DesiredSize;
            if (lineWidth > 0 && lineWidth + size.Width > limit)
            {
                height += lineHeight;
                maxWidth = Math.Max(maxWidth, lineWidth);
                lineWidth = 0;
                lineHeight = 0;
            }
            lineWidth += size.Width;
            lineHeight = Math.Max(lineHeight, size.Height);
        }
        height += lineHeight;
        maxWidth = Math.Max(maxWidth, lineWidth);
        _measureLimit = limit;
        _measuredMaxWidth = maxWidth;
        return new Size(maxWidth, height);
    }

    protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)
    {
        // 排列沿用测量时的行宽上限，只有排列宽度比「测量得到的最宽行」窄出 1 像素以上时才按它重新断行。
        // 按内容宽排列的宿主（右对齐 / 居中的 ItemsRepeater）排列宽度 = 期望宽度经布局取整，可能比期望宽度
        // 小零点几像素；若直接拿它当上限，量得下的一行会被拆开——第二期详情页的锚点胶囊行首排即中招
        // （两枚胶囊上下叠放；隔离实例量测：期望 155.33、排列 155）。拉伸排列的宿主（卡片芯片行）不受影响：
        // 它的排列宽度 = 测量时的可用宽度，两种算法结果相同。
        var limit = finalSize.Width < _measuredMaxWidth - 1 ? finalSize.Width : _measureLimit;
        double x = 0, y = 0, lineHeight = 0;
        foreach (var child in context.Children)
        {
            var size = child.DesiredSize;
            if (x > 0 && x + size.Width > limit)
            {
                y += lineHeight;
                x = 0;
                lineHeight = 0;
            }
            child.Arrange(new Rect(x, y, size.Width, size.Height));
            x += size.Width;
            lineHeight = Math.Max(lineHeight, size.Height);
        }
        return finalSize;
    }
}
