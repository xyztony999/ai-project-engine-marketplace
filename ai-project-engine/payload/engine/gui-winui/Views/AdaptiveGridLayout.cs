// 自适应等宽网格（NonVirtualizingLayout 子类）——CSS `grid-template-columns: repeat(auto-fill, minmax(420px, 1fr))` 的对应物：
// 按可用宽度算列数（每列至少 MinItemWidth），列宽等分撑满；末行不满时靠左排、后面留空；同一行的项等高。
// 为什么不用自带的 UniformGridLayout：它做不到「撑满 + 末行靠左」——ItemsJustification=Start 不撑满，
// 其余取值把末行分散/居中（真机截图：8 个项目 3 列时末行两张卡被摆到两侧）。
// 用法：<ItemsRepeater><ItemsRepeater.Layout><views:AdaptiveGridLayout MinItemWidth="420" /></ItemsRepeater.Layout>…</ItemsRepeater>
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

public sealed class AdaptiveGridLayout : NonVirtualizingLayout
{
    /// <summary>每列最小宽度；列宽在它之上随可用宽度等分撑满。</summary>
    public double MinItemWidth { get; set; } = 420;
    public double ColumnSpacing { get; set; } = 14;
    public double RowSpacing { get; set; } = 14;

    // 可用宽度为无穷大时的兜底上限（不应发生：网格的上级是关了横向滚动的 ScrollViewer）
    private const double FallbackWidth = 1_000_000;

    private (int Columns, double ItemWidth) Grid(double width)
    {
        var min = Math.Max(1, MinItemWidth);
        var gap = Math.Max(0, ColumnSpacing);
        var columns = Math.Max(1, (int)Math.Floor((width + gap) / (min + gap)));
        return (columns, Math.Max(0, (width - gap * (columns - 1)) / columns));
    }

    // 按列数把子项切成行
    private static IEnumerable<IReadOnlyList<UIElement>> Rows(IReadOnlyList<UIElement> children, int columns)
    {
        for (var i = 0; i < children.Count; i += columns)
            yield return children.Skip(i).Take(columns).ToList();
    }

    protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? FallbackWidth : availableSize.Width;
        var (columns, itemWidth) = Grid(width);
        double height = 0;
        foreach (var row in Rows(context.Children, columns))
        {
            double rowHeight = 0;
            foreach (var child in row)
            {
                child.Measure(new Size(itemWidth, double.PositiveInfinity));
                rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
            }
            height += rowHeight + RowSpacing;
        }
        if (context.Children.Count > 0) height -= RowSpacing;
        return new Size(width, Math.Max(0, height));
    }

    protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)
    {
        var (columns, itemWidth) = Grid(finalSize.Width);
        double y = 0;
        foreach (var row in Rows(context.Children, columns))
        {
            double rowHeight = 0;
            foreach (var child in row) rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
            var x = 0.0;
            foreach (var child in row)
            {
                // 行内所有项撑到该行最大高度（卡片底边对齐），与 CSS grid 的 stretch 一致。
                // 注意：WinUI 的 Arrange 会按子元素自身的 HorizontalAlignment 在矩形内收缩/定位——
                // 卡片按钮必须 Stretch（App.xaml ProjectCardButtonStyle 显式声明），Left 会缩成期望宽、
                // 视觉上卡片不满槽位（2026-12-12 命中错位排查实证）。
                child.Arrange(new Rect(x, y, itemWidth, rowHeight));
                x += itemWidth + ColumnSpacing;
            }
            y += rowHeight + RowSpacing;
        }
        return finalSize;
    }
}
