// 剪贴板（第二期跨期复用件，D-WN-16 / 11-design-p2.md §4.10）：流水线「复制」命令用，P5 复制 profile 路径再用。
// Windows.ApplicationModel.DataTransfer.Clipboard 壳内直调（无桥）。
// 文档原文（Clipboard.SetContent）：「Call this method only when the application is in the foreground, or when a
// debugger is attached. … If the content cannot be set to the clipboard (for example, because the application is
// not in the foreground), the method throws an exception.」——所以任何异常都捕获、记日志、返回 false，
// 调用方据此降级为「请手动复制」消息（PipelineBar.vue:31-33 的降级分支同语义，D-WN-15.9 不得静默）。
// 与 Vue 的平台差异（11-design-p2.md V-16）：Vue 只在浏览器拒绝剪贴板权限时降级；原生还会在窗口不在前台时发生。
namespace EngineGuiWinUI;

using Windows.ApplicationModel.DataTransfer;

internal static class NativeClipboard
{
    /// <summary>把文本写进系统剪贴板。成功返回 true；失败返回 false（已记诊断日志），不抛。</summary>
    public static bool TrySetText(string text) => TrySetText(text, out _);

    /// <summary>同上，并带出失败原因（第五期加的可选重载，D-WN-16 冻结规则允许加可选成员/重载：
    /// StackDetail.CopyFailed 的 {n1} 代入失败原因——异常消息是操作系统按系统语言给的短句；
    /// 原始类型与栈照旧进日志，成功时 error 为 null）。</summary>
    public static bool TrySetText(string text, out string? error)
    {
        try
        {
            var package = new DataPackage();
            package.SetText(text);
            Clipboard.SetContent(package);
        }
        catch (Exception e)
        {
            var stack = (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim() ?? "";
            ServerHost.Log($"剪贴板写入失败——降级为手动复制: [{e.GetType().FullName}] {e.Message} @ {stack}");
            error = e.Message;
            return false;
        }
        // Flush：让剪贴板内容在本应用退出后仍保留（不 Flush 时内容由本进程持有、随进程消失——
        // 与 Vue navigator.clipboard.writeText 的留存行为不一致）。Flush 失败不影响已写入的当前内容。
        try { Clipboard.Flush(); }
        catch (Exception e) { ServerHost.Log($"剪贴板 Flush 失败（内容仍可粘贴，仅不进剪贴板历史）: [{e.GetType().Name}] {e.Message}"); }
        error = null;
        return true;
    }
}
