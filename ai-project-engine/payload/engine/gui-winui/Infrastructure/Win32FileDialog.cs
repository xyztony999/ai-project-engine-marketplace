// Win32 经典对话框互操作（独立验收问题 1 的最终落点，第三候选，2026-12-12 冒烟会话实施）：
// unpackaged 无包身份的发布形态下，前两个候选在本机全部实测不可用——
//   ① Windows.Storage.Pickers：Pick*Async 静默失败 + COMException「某个异步操作没有正常启动。」入日志
//     （隔离实例与真机复测一致，24-impl-p5.md §12.2 / §1.3）；
//   ② IFileOpenDialog（COM coclass DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7，comdlg32 InprocServer32）：
//     本机 CoCreateInstance 成功但对象 QI 任何 IFileDialog/IFileOpenDialog/IModalWindow 一律 E_NOINTERFACE——
//     .NET 8 与 .NET Framework、专用 STA 线程 + OleInitialize、显式 CLSCTX_INPROC_SERVER 五种激活策略全部
//     复现（独立探针五策略实测，冒烟工程师 2026-12-12；该机器级 COM 类失效不因调用方而异，应用代码无从修复）；
//     另注意 [ComImport] coclass 上「new + 强转」在本运行时不触发 CoCreateInstance（QI 亦 E_NOINTERFACE）。
//   ③ 老式 GetOpenFileNameW / SHBrowseForFolderW（comdlg32/shell32 纯 P/Invoke，无 COM 类激活）：本机实测
//     对话框正常弹出（探针钩子收到 WM_INITDIALOG / BFFM_INITIALIZED）。样式为经典对话框——可用的旧样式
//     优于打不开的新样式；调用方语义（取消 = null、选中 = 绝对路径、调用方校验）不变。
// GetOpenFileName 模组自带消息泵（模态、界面保持响应）；SHBrowseForFolder 同为模态。取消静默返回 null
//（调用方语义），真实失败抛异常（调用方 catch 进日志——比静默 null 可诊断，见独立验收「用户得不到任何反馈」教训）。
namespace EngineGuiWinUI;

using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

internal static class Win32FileDialog
{
    private const uint OFN_FILEMUSTEXIST = 0x1000;
    private const uint OFN_PATHMUSTEXIST = 0x800;
    private const uint OFN_HIDEREADONLY = 0x4;
    private const uint OFN_NOCHANGEDIR = 0x8;
    private const uint BIF_RETURNONLYFSDIRS = 0x1;

    /// <summary>打开文件（file）/文件夹（folder）对话框。返回所选绝对路径；用户取消返回 null。
    /// filters = 文件过滤下拉（名称/模式都用模式串本身，语言中立；P6 的 R9 禁显示串硬编码，措辞键后续入表可换），
    /// 老式对话框自动补「*.*」兜底（Vue 的 accept 是提示、仍可选中其它类型，doc.pdf 分支因此可达）。</summary>
    public static string? Pick(Window window, bool folder, (string Name, string Pattern)[]? filters = null)
    {
        var owner = WinRT.Interop.WindowNative.GetWindowHandle(window);
        return folder ? PickFolder(owner) : PickFile(owner, filters);
    }

    // GetOpenFileNameW 崩溃修复记（2026-12-12）：Marshal.Copy(char[]) 的长度参数是「字符数」，乘 2 才是字节数——
    // 清零长度必须 ≤ AllocCoTaskMem 字节数 / 2，否则 Memmove 越界、进程级致命错误（无法 try/catch）。

    private static string? PickFile(IntPtr owner, (string Name, string Pattern)[]? filters)
    {
        var filterText = string.Join("\0",
            (filters ?? Array.Empty<(string, string)>()).Select(f => $"{f.Name}\0{f.Pattern}")
            .Append("*.*\0*.*").Append(string.Empty));
        var fileBuf = Marshal.AllocCoTaskMem(65536); // 32K 字符，超 E-DOC-2 上限几个量级
        try
        {
            Marshal.Copy(new char[32768], 0, fileBuf, 32768); // 预清零（首字符必须 NUL）：nMaxFile=32768 字符，
            // 缓冲 65536 字节恰好容纳；清零长度必须按「字符数 ≤ 字节数/2」给——曾写成 65536 个字符（=131072 字节）
            // 越界堆写，进程致命崩溃 0x80131506（2026-12-12 主会话真机点击实炸）
            var ofn = new OpenFileNameW
            {
                lStructSize = Marshal.SizeOf<OpenFileNameW>(),
                hwndOwner = owner,
                lpstrFilter = filterText,
                lpstrFile = fileBuf,
                nMaxFile = 32768,
                lpstrTitle = string.Empty,
                Flags = unchecked((int)(OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_HIDEREADONLY | OFN_NOCHANGEDIR)),
            };
            var ok = GetOpenFileNameW(ref ofn);
            if (ok) return Marshal.PtrToStringUni(ofn.lpstrFile);
            var err = CommDlgExtendedError();
            if (err == 0) return null; // 用户取消
            throw new InvalidOperationException($"GetOpenFileNameW 失败（CommDlgExtendedError=0x{err:X}）"); // i18n-ignore: 诊断日志（不上屏）
        }
        finally { Marshal.FreeCoTaskMem(fileBuf); }
    }

    private delegate int BrowseCallbackDelegate(IntPtr hwnd, uint msg, IntPtr lp, IntPtr data);

    private static string? PickFolder(IntPtr owner)
    {
        BrowseCallbackDelegate cb = BrowseProc;
        var displayBuf = Marshal.AllocCoTaskMem(520); // MAX_PATH 字符的显示名缓冲（shell32 要求非空）
        var pidl = IntPtr.Zero;
        try
        {
            var bi = new BrowseInfoW
            {
                hwndOwner = owner,
                lpszTitle = string.Empty,
                ulFlags = BIF_RETURNONLYFSDIRS, // 不带 BIF_NEWDIALOGSTYLE：老样式不经 OLE/跨进程机制
                lpfn = Marshal.GetFunctionPointerForDelegate(cb),
                pszDisplayName = displayBuf,
            };
            pidl = SHBrowseForFolderW(ref bi);
            if (pidl == IntPtr.Zero) return null; // 用户取消
            var path = new System.Text.StringBuilder(260);
            if (!SHGetPathFromIDListW(pidl, path)) return null;
            return path.ToString();
        }
        finally
        {
            if (pidl != IntPtr.Zero) Marshal.FreeCoTaskMem(pidl);
            Marshal.FreeCoTaskMem(displayBuf);
        }
    }

    // SHBrowseForFolder 的回调：本应用无动作（老样式不需要初始化回调）
    private static int BrowseProc(IntPtr hwnd, uint msg, IntPtr lp, IntPtr data) => 0;

    private struct OpenFileNameW
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpstrFilter;
        public IntPtr lpstrCustomFilter;
        public int nMaxCustomFilter;
        public int nFilterIndex;
        public IntPtr lpstrFile;
        public int nMaxFile;
        public IntPtr lpstrFileTitle;
        public int nMaxFileTitle;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpstrInitialDir;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpstrTitle;
        public int Flags;
        public ushort nFileOffset;
        public ushort nFileExtension;
        public IntPtr lpstrDefExt;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public IntPtr lpTemplateName;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetOpenFileNameW(ref OpenFileNameW ofn);

    [DllImport("comdlg32.dll")]
    private static extern int CommDlgExtendedError();

    private struct BrowseInfoW
    {
        public IntPtr hwndOwner;
        public IntPtr pidlRoot;
        public IntPtr pszDisplayName;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpszTitle;
        public uint ulFlags;
        public IntPtr lpfn;
        public IntPtr lParam;
        public int iImage;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHBrowseForFolderW(ref BrowseInfoW bi);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SHGetPathFromIDListW(IntPtr pidl, [MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszPath);
}
