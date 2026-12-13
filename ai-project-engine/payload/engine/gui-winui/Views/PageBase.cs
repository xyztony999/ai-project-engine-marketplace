// 可复用页面基类（骨架期交付面）：全部页面继承于此——
//   · S(key[, n1, n2…])  resw 取串统一入口（LocalizationService，D-WN-5）；带参形态对齐 gui 字典
//                        t(key, {n1,n2}) 占位符语义（{n1}/{n2}/{n3} 顺序替换）；
//   · ApplyStrings()     子类覆写，设置页面全部文案；导航进入时自动执行一次；
//   · 后端访问           经 Services.Api（Infrastructure/EngineApi.cs 封装）；
//   · 壳服务             经 Services.Shell / Services.Window（导航/主题/首启向导入口）；
//   · 语言切换           外壳经 Frame 重新 Navigate 当前页（页面重建粒度，D-WN-5.2）——
//                       新实例 OnNavigatedTo → ApplyStrings 即新语言文案，子类无感知。
//   第二期（D-WN-13 / D-WN-16）新增：CaptureState（重建回放）、WindowTitle / RefreshWindowTitle（窗口标题
//   按页覆盖）、ShowMsg（消息条自两页私有实现上提）、OnNavigatedFrom 停掉未到期的自动收起。
// 注：XAML 页面 partial 类为 public（XamlCompiler 要求），基类必须同为 public。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

public abstract class PageBase : Page
{
    /// <summary>resw 取串（当前语言）。</summary>
    protected static string S(string key) => LocalizationService.GetString(key);

    /// <summary>resw 取串 + {n1}..{n3} 占位符顺序替换（对齐 gui 字典 t(key, {n1,n2}) 语义）。</summary>
    protected static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }

    /// <summary>本机服务客户端（统一经封装调用，页面不直接持 HttpClient）。</summary>
    protected static EngineApi Api => Services.Api;

    /// <summary>外壳 ShellViewModel（菜单命令/主题/语言联动）。</summary>
    protected static ShellViewModel Shell => Services.Shell;

    /// <summary>页面文案装配：导航进入时调用。语言切换经整页重建自然走此处。</summary>
    protected virtual void ApplyStrings() { }

    /// <summary>InfoBar 关闭即折叠。已关闭的 InfoBar 高度为零，但放在 StackPanel 里仍会被 Spacing 计入缝隙
    /// （2026-12-11 真机量测：列表页顶部凭空多出两道间距）——构造器里对本页全部 InfoBar 调用一次。</summary>
    protected static void WireInfoBar(InfoBar bar)
    {
        bar.Visibility = Visibility.Collapsed;
        bar.Closed += (_, _) => bar.Visibility = Visibility.Collapsed;
    }

    /// <summary>展开并显示 InfoBar（与 WireInfoBar 成对使用）。</summary>
    protected static void OpenInfoBar(InfoBar bar, InfoBarSeverity severity, string message)
    {
        bar.Severity = severity;
        bar.Message = message;
        bar.Visibility = Visibility.Visible;
        bar.IsOpen = true;
    }

    /// <summary>收起 InfoBar（与 OpenInfoBar 成对使用；定时自动收起用）。</summary>
    protected static void CloseInfoBar(InfoBar bar)
    {
        bar.IsOpen = false;
        bar.Visibility = Visibility.Collapsed;
    }

    // ---- 消息条（Vue setMsg 对应物）：成功类 4 秒自动收起，错误类手动关闭 ----
    // 2026-12-11 第二期自列表页/设置页两份私有实现上提（D-WN-16 等价重构）：调用方传自己的 InfoBar，
    // 项目详情页的分区经 IDetailSectionHost.ShowMsg 也落到这里。每个页面实例一个定时器。
    private DispatcherTimer? _msgTimer;
    private InfoBar? _msgTimerBar;

    /// <summary>打开消息条；autoClose 时 4 秒后收起（后一条消息会重置计时）。</summary>
    protected void ShowMsg(InfoBar bar, InfoBarSeverity severity, string message, bool autoClose = false)
    {
        OpenInfoBar(bar, severity, message);
        _msgTimer?.Stop();
        if (!autoClose) return;
        _msgTimerBar = bar;
        if (_msgTimer == null)
        {
            _msgTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            _msgTimer.Tick += (_, _) =>
            {
                _msgTimer!.Stop();
                // DispatcherTimer.Tick 里抛出的异常没人接——收起失败至少留痕
                try { if (_msgTimerBar != null) CloseInfoBar(_msgTimerBar); }
                catch (Exception e) { ServerHost.Log($"消息条自动收起失败: [{e.GetType().Name}] {e.Message}"); }
            };
        }
        _msgTimer.Start();
    }

    // ---- 导航（第二期，D-WN-13） ----

    /// <summary>页面无参重建（语言切换、首启向导完成后外壳重新 Navigate 当前页）时的状态回放：
    /// 返回可用于重建本页的对象，外壳把它作为 Navigate 的参数再传入（D-WN-13.3）。缺省无状态。
    /// 带参数的页面必须重写——否则重建后丢参数（如详情页的项目 id）。</summary>
    public virtual object? CaptureState() => null;

    /// <summary>本页窗口标题（须含应用名 Shell.WindowTitle——单实例二启聚焦按「含标题」匹配，D-WN-13.6）；
    /// null = 用应用名（缺省）。依赖数据的标题在数据到达后调 RefreshWindowTitle()。</summary>
    public virtual string? WindowTitle => null;

    /// <summary>标题依赖的数据变了 → 让外壳重取标题（写 Title 与 AppWindow.Title）。</summary>
    protected void RefreshWindowTitle() => Services.Window?.RefreshWindowTitle();

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ApplyStrings();
    }

    protected override void OnNavigatedFrom(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        _msgTimer?.Stop(); // 页面已离开：未到期的自动收起不必再触发（页面不缓存，旧实例不再显示）
    }
}
