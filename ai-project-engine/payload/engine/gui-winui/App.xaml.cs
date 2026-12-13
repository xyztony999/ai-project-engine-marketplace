// engine-gui Windows 原生客户端（engine-gui-winui-native D-WN-1）：全原生 XAML 应用入口。
// 主题不设 RequestedTheme（跟随系统，D-WN-2.4）；外壳 RootGrid 承担即时切换 + 标题栏配色联动。
namespace EngineGuiWinUI;

public partial class App : Microsoft.UI.Xaml.Application
{
    private MainWindow? _window;

    public App()
    {
        InitializeComponent();
        // 布局环追踪开到 High（WinAppSDK 1.6+）：框架只在「布局环崩溃临近」时才记录，健康会话零开销；记录的是
        // 崩溃前最后几轮布局里哪些元素的测量/排列尺寸在来回跳，写进原生调试输出与崩溃转储。它不走托管异常——
        // 取证靠以调试器身份拉起壳进程去接（tools/smoke-ui 的 --dbgout，2026-12-13 /fix 栈详情布局环竞态）。
        DebugSettings.LayoutCycleTracingLevel = Microsoft.UI.Xaml.LayoutCycleTracingLevel.High;
        // 日志带异常类型 + 栈首帧：布局死循环这类 XAML 原生 failfast（0xc000027b，见 2026-12-12 技术栈
        // 阅读器滚动崩溃）只看 Message 定位不了分支，栈首帧直接指到打环的度量/排列代码。
        UnhandledException += (_, e) =>
        {
            var ex = e.Exception;
            var frames = (ex?.StackTrace ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Take(6);
            var extra = "";
            if (ex != null && ex.Message != e.Message) extra += $"\n  事件消息: {e.Message}"; // i18n-ignore: 诊断日志（不上屏）
            if (ex?.Data is { Count: > 0 } data)
                foreach (System.Collections.DictionaryEntry d in data)
                    extra += $"\n  异常数据 {d.Key}: {d.Value}"; // i18n-ignore: 诊断日志（不上屏）
            ServerHost.Log($"未处理异常（继续运行）: [{ex?.GetType().FullName ?? "?"}] 0x{ex?.HResult:X8} {ex?.Message}{extra}\n  栈首帧: {string.Join("\n  ", frames)}");
        };
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();
    }
}
