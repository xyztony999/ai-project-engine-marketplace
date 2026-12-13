// 原生系统选择器（独立验收问题 1 修复，2026-12-12）：走 Win32 经典对话框（GetOpenFileNameW /
// SHBrowseForFolderW，Win32FileDialog.cs——纯 P/Invoke，无 COM 类激活）。
// 前两个候选在本 unpackaged 发布形态都不可用（详见 Win32FileDialog.cs 头注与 24-impl-p5.md §12.2）：
//   ① Windows.Storage.Pickers：Pick*Async 静默失败 + COMException 入日志；
//   ② IFileOpenDialog COM coclass（comdlg32 InprocServer32）：本机激活成功但对象 QI 任何对话框接口
//     一律 E_NOINTERFACE（机器级；.NET 8 / .NET Framework / STA+OleInitialize / 显式 INPROC 五策略复现，
//     独立探针留档；另 [ComImport] coclass 上「new+强转」在本运行时不触发 CoCreateInstance）。
// 经典对话框模态自带消息泵（界面保持响应），取消返回 null（调用方语义不变）；三个既有调用方
//（添加页手动表单 / 孵化向导创建位置 / 设置页引擎位置）与 PickIdeaFileAsync 的返回形状
//（PickedFile.Path/Name）零改动。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;

/// <summary>想法导入所选文件（返回 path；Name 供消息与字段建议用）。</summary>
public sealed record PickedFile(string Path, string Name);

internal static class NativePickers
{
    /// <summary>系统文件夹选择对话框。返回所选绝对路径；用户取消返回 null。</summary>
    public static Task<string?> PickFolderAsync(Window window) =>
        Task.FromResult(Win32FileDialog.Pick(window, folder: true));

    /// <summary>系统文件选择对话框（想法描述导入，第五期）。返回所选文件（Path/Name 用，
    /// 字节数由调用方经 FileInfo 取）；用户取消返回 null。
    /// 过滤 .md/.markdown/.txt（ideaImport.mjs 的 IMPORT_ACCEPT），下拉另有「*.*」兜底：
    /// Vue 对话框的 accept 是提示、仍可切全部选中其它类型，doc.pdf 的校验分支因此可达（14-design-p5.md §4.6）。</summary>
    public static Task<PickedFile?> PickIdeaFileAsync(Window window)
    {
        var path = Win32FileDialog.Pick(window, folder: false,
            new[] { ("*.md;*.markdown;*.txt", "*.md;*.markdown;*.txt") });
        return Task.FromResult(path == null ? null : new PickedFile(path, System.IO.Path.GetFileName(path)));
    }
}
