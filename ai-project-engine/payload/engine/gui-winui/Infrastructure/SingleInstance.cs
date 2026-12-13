// 单实例（D-WN-1/D-WN-3）：命名 Mutex（缺省 Global\engine-gui-winui，--mutex-name 参数化供冒烟隔离）
// + 二启聚焦既有窗口。FindWindowW 精确标题优先、失败回退枚举窗口含标题匹配。
// 标题候选按 zh-CN/en-US 双语言取值——窗口标题随界面语言而变，两候选覆盖任一语言启动的实例。
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EngineGuiWinUI;

internal static class SingleInstance
{
    private static string _mutexName = LaunchOptions.DefaultMutexName;
    private const string WindowTitleKey = "Shell.WindowTitle"; // resw 键（外壳唯一标题事实源）
    private static Mutex? _mutex;

    public static void Configure(string mutexName) => _mutexName = mutexName;

    public static bool TryAcquire()
    {
        try
        {
            _mutex = new Mutex(true, _mutexName, out bool createdNew);
            if (createdNew) return true;
            _mutex.Dispose();
            _mutex = null;
            ServerHost.Log($"Mutex {_mutexName} 已被持有 → 聚焦既有窗口后退出");
            FocusExisting();
            return false;
        }
        catch (Exception e)
        {
            ServerHost.Log($"单实例 Mutex 创建失败（受限环境，退化放行）: {e.Message}");
            return true;
        }
    }

    private static void FocusExisting()
    {
        foreach (var hwnd in FindWindowsByTitleCandidates())
        {
            NativeMethods.ShowWindow(hwnd, NativeMethods.SwRestore); // 最小化态先还原
            NativeMethods.SetForegroundWindow(hwnd);
            return;
        }
        ServerHost.Log("未找到既有窗口（可能已关闭）——直接退出");
    }

    // 双语言候选：精确标题命中优先；未命中回退枚举窗口含标题匹配（历轮语义，标题随语言漂移的兜底）
    private static IEnumerable<IntPtr> FindWindowsByTitleCandidates()
    {
        var titles = new[]
        {
            LocalizationService.GetStringIn("zh-CN", WindowTitleKey),
            LocalizationService.GetStringIn("en-US", WindowTitleKey),
        };
        var found = new List<IntPtr>();
        foreach (var title in titles.Where(t => !string.IsNullOrEmpty(t)))
        {
            var exact = NativeMethods.FindWindowW(null, title);
            if (exact != IntPtr.Zero) found.Add(exact);
        }
        if (found.Count > 0) return found;
        return FindWindowsByTitleContains(titles);
    }

    private static IEnumerable<IntPtr> FindWindowsByTitleContains(string[] titles)
    {
        var found = new List<IntPtr>();
        uint selfPid = (uint)Environment.ProcessId;
        NativeMethods.EnumWindows((hwnd, _) =>
        {
            if (!NativeMethods.IsWindowVisible(hwnd)) return true;
            NativeMethods.GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == selfPid || pid == 0) return true;
            var sb = new System.Text.StringBuilder(256);
            if (NativeMethods.GetWindowTextW(hwnd, sb, sb.Capacity) <= 0) return true;
            var text = sb.ToString();
            if (titles.Any(t => text.Contains(t, StringComparison.Ordinal)))
            {
                found.Add(hwnd);
                return false; // 命中即停
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }
}

internal static class NativeMethods
{
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindowW(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    public const int SwRestore = 9;

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowTextW(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);
}
