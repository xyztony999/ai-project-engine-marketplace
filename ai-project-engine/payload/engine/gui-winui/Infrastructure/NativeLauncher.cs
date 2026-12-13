// 外链统一出口（第三期跨期件，D-WN-16 / 12-design-p3.md D-P3-10）：关于页私有方法的提炼版——
// 协议白名单收在一处，文档里的链接与关于页走同一条路。只放行 http: / https: / mailto: 三个协议；
// 打不开时静默（与 Vue 默认行为一致），不加提示文案；结果与失败写 ServerHost.Log。
// MarkdownView 的渲染级过滤（javascript:/file:/vscode: 等协议样式的目标渲染成普通文字、不给点击）
// 复用 IsAllowedScheme——同一份白名单（12-design-p3.md D-P3-5 第 6 条）。
namespace EngineGuiWinUI;

using Windows.System;

public static class NativeLauncher
{
    /// <summary>协议白名单：http / https / mailto。href 无协议（相对链接、页内锚点）返回 false——
    /// 本方法只判「交给系统处理器」的形态，相对链接由宿主走 DocLinks.Resolve。</summary>
    public static bool IsAllowedScheme(string href) =>
        Uri.TryCreate(href, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto";

    /// <summary>带协议样式但协议不在白名单内（javascript:/file:/vscode: 等）→ true：渲染层按普通文字
    /// 呈现、不给点击（12-design-p3.md D-P3-5 第 6 条 / §9 D8；独立验收 D8 修复）。相对链接与页内锚点
    /// 没有协议样式（Uri.TryCreate Absolute 失败）→ false：照常渲染成链接，由宿主经 DocLinks 解析。
    /// 注意不能直接拿 IsAllowedScheme 当「可点否」——它对无协议目标也返回 false，直接套用会把相对链接
    /// 打成普通文字；渲染级过滤必须用本判定，与 IsAllowedScheme 共用同一份白名单。</summary>
    public static bool IsSchemeStyleButDisallowed(string href) =>
        Uri.TryCreate(href, UriKind.Absolute, out var _) && !IsAllowedScheme(href);

    /// <summary>打开外链（系统浏览器 / 邮件应用）。打不开时静默（记日志），不抛。</summary>
    public static async Task OpenAsync(string url)
    {
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !uri.IsWellFormedOriginalString())
            {
                ServerHost.Log($"外链打开跳过（非绝对或非法 URL）: {url}");
                return;
            }
            var ok = await Launcher.LaunchUriAsync(uri);
            ServerHost.Log(ok ? $"外链打开: {url}" : $"外链没有可用的处理器（系统返回未启动）: {url}");
        }
        catch (Exception e)
        {
            // Launcher 直调失败（无处理器、URI 非法等）不抛给调用方：留痕即静默
            FailureText.LogUnexpected(e, $"外链打开失败: {url}"); // i18n-ignore: 诊断日志（不上屏）
        }
    }
}
