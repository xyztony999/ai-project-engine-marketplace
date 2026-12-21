// 外壳 ViewModel（D-WN-1.3/D-WN-1.4）：启动状态机 + 主题/语言决策逻辑 + 首启向导触发条件。
// 窗口视觉副作用（主题应用/导航）由 MainWindow 直接执行——VM 不持 WinUI 控件引用。
// 主题状态收敛在本 VM（CurrentTheme 唯一事实源）：导航条切换钮/设置页/首启向导三入口共用。
// 2026-12-11：菜单栏移除后，原先的菜单命令与请求事件（退出/刷新总览/关于/切主题）随之删除——
// 入口都在界面上直接可见，不再经 VM 中转。
// 启动失败分因（engine-gui-update-check D-UC-10）：BootFailureKey 存本次失败对应的文案键
// （缺 engine-root → Shell.BootFailedNoEngine；缺 node / 端口超时 → Shell.BootFailed），语言切换按原因重取。
namespace EngineGuiWinUI;

using CommunityToolkit.Mvvm.ComponentModel;

public enum ShellBootState { Booting, Ready, Failed }

public partial class ShellViewModel : ObservableObject
{
    // partial 属性形态（MVVMTK0045 WinRT 场景 AOT 兼容指引）。
    // partial 属性不可带初始化器（CS8050）——缺省值在构造器赋。
    [ObservableProperty]
    public partial ShellBootState BootState { get; set; }

    [ObservableProperty]
    public partial string BootMessage { get; set; }

    /// <summary>启动失败原因对应的串表键（构造器初始化 Shell.BootFailed；BootAsync 失败时按 ServerStartResult 更新）。</summary>
    [ObservableProperty]
    public partial string BootFailureKey { get; set; }

    /// <summary>主题已应用事件（参数 dark|light）——外壳即时换肤 + 导航条图标/设置页选中态联动。</summary>
    public event EventHandler<string>? ThemeChanged;

    /// <summary>引擎设置已变化（CurrentSettings 被页面刷新时）——导航条引擎信息随之重装配。</summary>
    public event EventHandler? SettingsChanged;

    /// <summary>主题状态唯一事实源（dark|light；settings.theme 缺省 dark，server.js engine.js 实读）。</summary>
    public string CurrentTheme { get; private set; } = "dark";

    /// <summary>功能模块显示形态已变化事件（参数 cards|list|board）——已打开的详情页分区就地换形态；设置页选中态联动。</summary>
    public event EventHandler<string>? ModuleLayoutChanged;

    /// <summary>显示形态唯一事实源（cards|list|board；settings.moduleLayout 缺省 cards，server.js / engine.js 实读）。</summary>
    public string CurrentModuleLayout { get; private set; } = "cards";

    /// <summary>最近一次 GET/PUT /api/settings 的留存（导航条引擎信息、首启向导触发条件与预填）。</summary>
    public SettingsInfo? CurrentSettings { get; private set; }

    public ShellViewModel()
    {
        BootState = ShellBootState.Booting;
        BootMessage = "";
        BootFailureKey = BootFailure.NodeKey;
    }

    public void SetBootState(ShellBootState state, string message = "")
    {
        BootState = state;
        if (message.Length > 0) BootMessage = message;
    }

    /// <summary>D-WN-3 启动序列：探活→复用｜spawn→等待≤20s；随后 GET /api/settings 应用语言与主题
    /// （服务端 settings 为双客户端事实源）。引擎解析失败（裸 build 无引擎闭包）不阻断骨架启动。
    /// 启动失败按 ServerStartResult 分因取文案键（engine-gui-update-check D-UC-10）。</summary>
    public async Task BootAsync(CancellationToken ct)
    {
        SetBootState(ShellBootState.Booting, LocalizationService.GetString("Shell.BootStarting"));
        ServerStartResult result;
        try
        {
            result = await ServerHost.EnsureServerAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return; // 窗口已关
        }
        if (result != ServerStartResult.Started)
        {
            BootFailureKey = BootFailure.KeyFor(result);
            SetBootState(ShellBootState.Failed, LocalizationService.GetString(BootFailureKey));
            return;
        }
        await ApplyServerPreferencesAsync();
        SetBootState(ShellBootState.Ready);
    }

    /// <summary>GET /api/settings → 语言 + 主题即应用（与 Vue 过渡客户端共用同键）。失败仅记日志不阻断。</summary>
    public async Task ApplyServerPreferencesAsync()
    {
        try
        {
            var settings = await Services.Api.GetSettingsAsync();
            NoteSettings(settings);
            LocalizationService.SetLanguage(settings.LangOrAuto);
            ApplyThemeLocal(settings.ThemeOrDark);
        }
        catch (Exception e)
        {
            // 带异常类型与栈首帧：空 Message 的异常（如部分 WinRT/网络栈异常）在日志中可直接定位来源
            var stack = string.Join(" <- ", (e.StackTrace ?? "").Split('\n').Take(6).Select(l => l.Trim()));
            ServerHost.Log($"GET /api/settings 失败（默认语言/主题继续）: [{e.GetType().FullName}] {e.Message} @ {stack}");
            LocalizationService.SetLanguage("auto");
            ApplyThemeLocal("dark");
        }
    }

    /// <summary>主题即时应用（不落库）：菜单切换预览/设置页/首启向导预览共用入口。</summary>
    public void ApplyThemeLocal(string theme)
    {
        CurrentTheme = theme == "light" ? "light" : "dark";
        ThemeChanged?.Invoke(this, CurrentTheme);
    }

    /// <summary>首启向导完成后更新留存 settings（onboarded=true，向导完成即不再触发）。</summary>
    public void NoteOnboarded(SettingsInfo updated) => NoteSettings(updated);

    /// <summary>页面每次取到/保存 settings 后回填（列表页刷新、详情页、设置页加载与保存）——导航条引擎信息跟着变；
    /// 显示形态也在这里合流（D-PM-12，Gate 1 第二轮 I2-3）——传进来的永远是服务端当前值。</summary>
    public void NoteSettings(SettingsInfo updated)
    {
        CurrentSettings = updated;
        ApplyModuleLayoutLocal(updated.ModuleLayoutOrCards);
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>形态即时应用（不落库）：值没变就不发事件——NoteSettings 每次取设置都会走到这里。壳事件从这里发出。</summary>
    public void ApplyModuleLayoutLocal(string layout)
    {
        var next = layout is "list" or "board" ? layout : "cards";
        if (next == CurrentModuleLayout) return;
        CurrentModuleLayout = next;
        ModuleLayoutChanged?.Invoke(this, CurrentModuleLayout);
    }

    /// <summary>先落库成功再应用（PUT /api/settings {moduleLayout}）——与 SetThemeAsync 的次序相反是有意的：
    /// 本项要求失败有提示，所以异常原样抛给调用方；SetThemeAsync 的落盘失败只记日志（PersistThemeAsync）。
    /// 「应用」落在 NoteSettings 里（它多了一句合流），这里不用再调 ApplyModuleLayoutLocal。</summary>
    public async Task SetModuleLayoutAsync(string layout)
    {
        var r = await Services.Api.PutSettingsAsync(new { moduleLayout = layout });
        NoteSettings(r);
    }

    /// <summary>主题应用 + 落库（PUT /api/settings {theme}，保留式写入——双客户端同键事实源）。</summary>
    public async Task SetThemeAsync(string theme)
    {
        ApplyThemeLocal(theme);
        await PersistThemeAsync(theme);
    }

    /// <summary>设置页/导航条切主题后调用：落库（PUT /api/settings {theme}）。</summary>
    public async Task PersistThemeAsync(string theme)
    {
        try
        {
            await Services.Api.PutSettingsAsync(new { theme });
        }
        catch (Exception e)
        {
            ServerHost.Log($"PUT /api/settings(theme) 失败: {e.Message}");
        }
    }
}
