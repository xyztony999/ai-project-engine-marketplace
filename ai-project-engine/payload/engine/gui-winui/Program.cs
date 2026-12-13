// 自定义入口（DISABLE_XAML_GENERATED_MAIN）：启动参数解析与单实例 Mutex 均在窗口创建前执行（D-WN-1/D-WN-3）。
namespace EngineGuiWinUI;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // 冒烟隔离三参数之一：--port / --mutex-name（第三参数=隔离 USERPROFILE/HOME/TEMP 由 smoke.ps1 环境注入）
        var opts = LaunchOptions.Parse(args);
        ServerHost.Configure(opts.Port);
        SingleInstance.Configure(opts.MutexName);
        WinRT.ComWrappersSupport.InitializeComWrappers();
        // 二启：聚焦既有实例即退出（Mutex 创建失败不阻断——退化放行并记日志，历轮语义）
        if (!SingleInstance.TryAcquire()) return 0;
        Microsoft.UI.Xaml.Application.Start(_ => new App());
        return 0;
    }
}
