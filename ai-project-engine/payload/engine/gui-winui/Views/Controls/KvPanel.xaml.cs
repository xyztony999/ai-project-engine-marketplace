// 键/值 预览表（第五期 P5 内部件）：SetRows 一次性重建全部行——行轻量，预览只在步进/输入变化时重算，
// 条目即元素的重赋问题（23-impl-p4.md §5.2）不适用（宿主是普通 StackPanel，不是 ItemsRepeater）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

public sealed partial class KvPanel : UserControl
{
    private static Style KeyStyle => (Style)Application.Current.Resources["MonoCaptionStyle"];
    private static Style ValueStyle => (Style)Application.Current.Resources["BodyTextBlockStyle"];
    private static Style ValueMonoStyle => (Style)Application.Current.Resources["MonoCaptionStyle"];

    public KvPanel()
    {
        InitializeComponent();
    }

    /// <summary>重建预览行：(键, 值, 值是否等宽)。路径类值等宽 + 文字可选中（D-WN-17.4/17.6）。</summary>
    public void SetRows(System.Collections.Generic.IReadOnlyList<(string Key, string Value, bool Mono)> rows)
    {
        Host.Children.Clear();
        foreach (var (key, value, mono) in rows)
        {
            var grid = new Grid { ColumnSpacing = 12 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var keyBlock = new TextBlock { Text = key, Style = KeyStyle, VerticalAlignment = VerticalAlignment.Top };
            Grid.SetColumn(keyBlock, 0);
            grid.Children.Add(keyBlock);

            var valueBlock = new TextBlock
            {
                Text = value,
                Style = mono ? ValueMonoStyle : ValueStyle,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = mono,
            };
            Grid.SetColumn(valueBlock, 1);
            grid.Children.Add(valueBlock);

            Host.Children.Add(grid);
        }
    }
}
