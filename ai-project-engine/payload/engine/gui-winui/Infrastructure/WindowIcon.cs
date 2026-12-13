// 窗口图标（标题栏左上角 / 任务栏 / Alt+Tab）。WinUI 桌面窗口类注册时用的是框架默认图标，
// 不会自动取 exe 资源里的 <ApplicationIcon>——须显式 WM_SETICON 贴上，否则标题栏是 WinUI 默认窗口图标
// （2026-12-10 真机实测：仅设 csproj ApplicationIcon 时资源管理器图标已对、标题栏仍是默认图标）。
// 图标源=csproj <ApplicationIcon>（Assets/engine-gui.ico，品牌六尺寸），csc 以 IDI_APPLICATION 编号嵌入。
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace EngineGuiWinUI;

internal static class WindowIcon
{
    private const int WM_SETICON = 0x0080;
    private const int ICON_SMALL = 0;
    private const int ICON_BIG = 1;
    private const int IMAGE_ICON = 1;
    private const int SM_CXSMICON = 49;
    private const int SM_CYSMICON = 50;
    private static readonly IntPtr IdiApplication = new(32512);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImage(IntPtr hInst, IntPtr name, int type, int cx, int cy, int fuLoad);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    public static void Apply(Window window)
    {
        try
        {
            var hwnd = WindowNative.GetWindowHandle(window);
            var hInst = GetModuleHandle(null);
            var big = LoadIcon(hInst, IdiApplication); // 系统默认大图标尺寸（随当前 DPI）
            var small = LoadImage(hInst, IdiApplication, IMAGE_ICON, GetSystemMetrics(SM_CXSMICON), GetSystemMetrics(SM_CYSMICON), 0);
            if (big == IntPtr.Zero || small == IntPtr.Zero)
            {
                ServerHost.Log("窗口图标：exe 资源里取不到品牌图标（ApplicationIcon 未生效？）——保持默认图标");
                return;
            }
            SendMessage(hwnd, WM_SETICON, (IntPtr)ICON_BIG, big);
            SendMessage(hwnd, WM_SETICON, (IntPtr)ICON_SMALL, small);
        }
        catch (Exception e)
        {
            ServerHost.Log($"窗口图标设置失败: {e.Message}"); // 图标属观感项，不阻断启动
        }
    }
}
