// 确认对话框（第二期跨期复用件，D-WN-16 / 11-design-p2.md §4.9）：应用内确认，替代浏览器式弹窗。
// 两个入口（与 Vue store.confirmAction / confirmChoice 一一对应）：
//   await ConfirmDialog.ConfirmAsync(xamlRoot, title, message, confirmText) → bool
//       标题缺省 Confirm.DefaultTitle；确认钮文字缺省 Common.Ok；取消钮 Common.Cancel。
//       取消钮 = 取消；Esc = 取消（ContentDialog 自带，关掉即取消——本对话框不拦 Closing）；
//       回车 = 确认（内容上接隧道的 PreviewKeyDown，焦点在哪个页脚钮上回车都是确认）；点遮罩不关闭。
//   await ConfirmDialog.ChooseAsync(xamlRoot, title, message, choices) → string?（选中值；取消为 null）
//       各选项钮横排；Esc = 取消；不绑回车（防误触，store.js:34）。
// XamlRoot 必须由调用方显式传入（README 对话框约定；既例 Views/ProjectListPage.xaml.cs 的移除确认）。
// P2 只用到二选（两处 off）；多选形态留给 P5（导入三选）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

/// <summary>多选形态的一个选项：显示文字 + 选中后返回的值。</summary>
public sealed record ConfirmChoice(string Label, string Value);

public sealed partial class ConfirmDialog : ContentDialog
{
    private ConfirmDialog()
    {
        InitializeComponent();
        // 回车 = 确认：接在对话框根上的隧道事件——先于页脚钮自己的 KeyDown 到达；e.Handled 后钮不再响应
        PreviewKeyDown += OnPreviewKeyDown;
    }

    /// <summary>二选确认。返回 true = 用户确认；取消、Esc、对话框弹出失败（已记日志）都是 false。</summary>
    public static async Task<bool> ConfirmAsync(XamlRoot xamlRoot, string? title, string message, string? confirmText = null)
    {
        var dialog = new ConfirmDialog { XamlRoot = xamlRoot };
        dialog.SetTitle(title);
        dialog.MessageText.Text = message ?? "";
        dialog.CancelBtn.Content = S("Common.Cancel");
        dialog.OkBtn.Content = string.IsNullOrEmpty(confirmText) ? S("Common.Ok") : confirmText;
        await dialog.ShowSafeAsync();
        return dialog._result == true;
    }

    /// <summary>多选确认。返回被点选项的 Value；Esc、对话框弹出失败（已记日志）为 null。</summary>
    public static async Task<string?> ChooseAsync(XamlRoot xamlRoot, string? title, string message, IReadOnlyList<ConfirmChoice> choices)
    {
        var dialog = new ConfirmDialog { XamlRoot = xamlRoot, _choiceMode = true };
        dialog.SetTitle(title);
        dialog.MessageText.Text = message ?? "";
        dialog.ConfirmFoot.Visibility = Visibility.Collapsed;
        dialog.ChoicesPanel.Visibility = Visibility.Visible;
        foreach (var choice in choices)
        {
            var value = choice.Value; // 闭包捕获当次循环的值
            var btn = new Button { Content = choice.Label };
            btn.Click += (_, _) => dialog.SettleChoice(value);
            dialog.ChoicesPanel.Children.Add(btn);
        }
        await dialog.ShowSafeAsync();
        return dialog._value;
    }

    // 标题用显式 TextBlock：既要可换行，也要带 AutomationId（ConfirmTitle）
    private void SetTitle(string? title)
    {
        var block = new TextBlock
        {
            Text = string.IsNullOrEmpty(title) ? S("Confirm.DefaultTitle") : title!,
            Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"],
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetAutomationId(block, "ConfirmTitle");
        Title = block;
    }

    // 弹出失败（XamlRoot 无效、同 XamlRoot 上已有对话框等）不抛给调用方：记日志并按「取消」处理
    private async Task ShowSafeAsync()
    {
        try
        {
            await ShowAsync();
        }
        catch (Exception e)
        {
            FailureText.LogUnexpected(e, "确认对话框弹出失败（按取消处理）"); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // ---- 结果 ----

    private bool? _result;      // 二选：true = 确认；false / null = 取消（Esc 关闭时留 null）
    private string? _value;     // 多选：选中值；null = 取消
    private bool _choiceMode;
    private bool _settled;      // 防「确认钮双击」把 Hide() 调两次

    private void OnOkClick(object sender, RoutedEventArgs e) => Settle(true);
    private void OnCancelClick(object sender, RoutedEventArgs e) => Settle(false);

    private void Settle(bool ok)
    {
        if (_choiceMode || _settled) return;
        _settled = true;
        _result = ok;
        Hide();
    }

    private void SettleChoice(string? value)
    {
        if (!_choiceMode || _settled) return;
        _settled = true;
        _value = value;
        Hide();
    }

    private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_choiceMode) return; // 多选不绑回车（防误触）
        if (e.Key != VirtualKey.Enter) return;
        // 忽略自动重复：按住回车打开对话框，不放宽时不应立刻又确认
        if (e.KeyStatus.WasKeyDown) return;
        e.Handled = true; // 焦点在页脚钮上时，钮自己不再响应这次回车
        Settle(true);
    }

    private static string S(string key) => LocalizationService.GetString(key);
}
