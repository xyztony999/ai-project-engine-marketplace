// 关于页（D-WN-6.5）：品牌头 + 信息四行 + 开源五行。外链 = Infrastructure/NativeLauncher（第三期自本页私有方法
// 提炼，D-P3-10——协议白名单收在一处，文档链接与关于页走同一条路）；客户端版本读程序集版本（csproj Version=1.0.4，
// 与 Vue 过渡客户端 package.json 版本同值）；引擎 CLI/位置来自 GET /api/settings。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

public sealed partial class AboutPage : PageBase
{
    // AboutView.vue REPO 同值（外链契约：浏览器/系统处理器打开，不在应用内导航）
    private const string RepoUrl = "https://github.com/xyztony999/ai-project-engine";

    public AboutPage()
    {
        InitializeComponent();
    }

    // 窗口标题按页覆盖（D-WN-13.6）：gui.app.titleAbout 格式（App.vue:39 同源），含应用名
    public override string? WindowTitle => S("PageAbout.WindowTitle", S("Shell.WindowTitle"));

    // 内容列垂直居中（内容不高时）：宿主 Grid 的最小高度 = 滚动区可视高度。
    // ScrollViewer 给内容的高度约束是无穷大，拿不到视口高，只能在这里按实际尺寸回填。
    private void OnAboutScrollSizeChanged(object sender, SizeChangedEventArgs e) =>
        AboutHost.MinHeight = e.NewSize.Height;

    private static string AppVersion
    {
        get
        {
            var v = typeof(AboutPage).Assembly.GetName().Version;
            return v == null ? "—" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    protected override void ApplyStrings()
    {
        HeadTitleRun.Text = S("Shell.WindowTitle");
        HeadVerRun.Text = AppVersion;
        TaglineText.Text = S("PageAbout.Tagline");

        InfoHead.Text = S("PageAbout.InfoTitle");
        ClientVerKey.Text = S("PageAbout.ClientVer");
        EngineCliKey.Text = S("PageAbout.EngineCli");
        EngineRootKey.Text = S("PageAbout.EngineRoot");
        RuntimeKey.Text = S("PageAbout.Runtime");
        RuntimeValue.Text = S("PageAbout.RuntimeValue");
        ClientVerValue.Text = AppVersion;

        OpenHead.Text = S("PageAbout.OpenTitle");
        RepoKey.Text = S("PageAbout.Repo");
        RepoLink.Content = RepoUrl.Replace("https://", ""); // Vue 同形态：显示裸域名路径
        ReleasesKey.Text = S("PageAbout.Releases");
        ReleasesLink.Content = S("PageAbout.Releases");
        IssuesKey.Text = S("PageAbout.Issues");
        IssuesLink.Content = S("PageAbout.Issues");
        LicenseKey.Text = S("PageAbout.License");
        LicenseValue.Text = S("PageAbout.LicenseValue");
        ManualKey.Text = S("PageAbout.Manual");
        ManualValue.Text = S("PageAbout.ManualValue");

        _ = LoadEngineInfoAsync();
    }

    private async Task LoadEngineInfoAsync()
    {
        try
        {
            var s = await Api.GetSettingsAsync();
            EngineCliValue.Text = s.Ok ? s.EngineVersion ?? "—" : "—";
            EngineRootValue.Text = s.Ok ? s.EffectiveRoot ?? "—" : "—";
        }
        catch (Exception e)
        {
            EngineCliValue.Text = "—";
            EngineRootValue.Text = "—";
            ServerHost.Log($"关于页读取引擎信息失败: {e.Message}");
        }
    }

    // ---- 外链：经 NativeLauncher（第三期提炼，D-P3-10——协议白名单收在一处，文档链接与关于页同路） ----
    private void OnRepoClick(object sender, RoutedEventArgs e) => _ = NativeLauncher.OpenAsync(RepoUrl);

    private void OnReleasesClick(object sender, RoutedEventArgs e) => _ = NativeLauncher.OpenAsync($"{RepoUrl}/releases");

    private void OnIssuesClick(object sender, RoutedEventArgs e) => _ = NativeLauncher.OpenAsync($"{RepoUrl}/issues");
}
