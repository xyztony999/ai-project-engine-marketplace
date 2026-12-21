// 服务定位（骨架期静态单例；CommunityToolkit.Mvvm VM 与 EngineApi 的统一取用点）。
// 初始化次序保证：Program.Main 先 Configure（端口），Services 首次触达晚于窗口创建前配置——
// EngineApi BaseAddress 取到参数化端口。Window 在 MainWindow 构造器最早处登记（页面导航/选择器宿主用）。
namespace EngineGuiWinUI;

internal static class Services
{
    public static ShellViewModel Shell { get; } = new();
    public static EngineApi Api { get; } = new();

    /// <summary>版本检查服务（进程内单例，内存缓存 30 分钟；engine-gui-update-check D-UC-9）。</summary>
    public static UpdateCheckService UpdateCheck { get; } = new();

    /// <summary>主窗口（页面 Frame 导航入口 + FolderPicker 的 InitializeWithWindow 宿主）。</summary>
    public static MainWindow? Window { get; set; }

    // ---- 跨页面重建的一次性消息接力（语言切换等页面重建粒度场景下的保存成功提示） ----
    private static string? _pendingNotice;
    private static Microsoft.UI.Xaml.Controls.InfoBarSeverity _pendingSeverity =
        Microsoft.UI.Xaml.Controls.InfoBarSeverity.Success;

    /// <summary>接力一条待显消息（P1 既有签名不动；缺省成功类）。</summary>
    public static void SetPendingNotice(string message)
    {
        _pendingNotice = message;
        _pendingSeverity = Microsoft.UI.Xaml.Controls.InfoBarSeverity.Success;
    }

    /// <summary>接力一条待显消息 + 严重度（第五期加的可选重载：孵化被拒的提示用 Warning——
    /// D-WN-16 冻结规则允许加可选成员/重载，既有调用方不受影响）。</summary>
    public static void SetPendingNotice(string message, Microsoft.UI.Xaml.Controls.InfoBarSeverity severity)
    {
        _pendingNotice = message;
        _pendingSeverity = severity;
    }

    /// <summary>取走待显消息（取一次即清；P1 既有签名不动）。</summary>
    public static string? TakePendingNotice() => TakePendingNoticeFull().Message is { Length: > 0 } m ? m : null;

    /// <summary>取走待显消息 + 严重度（第五期加：向导创建成功的消息按严重度上屏——成功自动收、
    /// 被拒 Warning 手动关。两个 Take 同取一次即清，调用方按需取其一）。</summary>
    public static (string Message, Microsoft.UI.Xaml.Controls.InfoBarSeverity Severity) TakePendingNoticeFull()
    {
        var (n, sev) = (_pendingNotice, _pendingSeverity);
        _pendingNotice = null;
        _pendingSeverity = Microsoft.UI.Xaml.Controls.InfoBarSeverity.Success;
        return (n ?? "", sev);
    }
}
