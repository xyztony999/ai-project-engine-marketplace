// 关于页（D-WN-6.5）：品牌头 + 信息四行 + 版本检查（engine-gui-update-check D-UC-6）+ 开源五行。
// 外链 = Infrastructure/NativeLauncher（第三期自本页私有方法提炼，D-P3-10——协议白名单收在一处，文档链接与关于页
// 走同一条路）；仓库/发布/问题反馈链接与更新检查同源（UpdateCheckCore 常量，D-UC-4）。
// 客户端版本读程序集版本（UpdateCheckCore.CurrentClientVersion，与更新检查比较同一份值）；
// 引擎 CLI/位置来自 GET /api/settings；版本检查段 = 客户端线（client-v* 正式 Release）+ 引擎线（v* tags），
// 进入/重建时按 30 分钟缓存刷新（force=false），手动「检查更新」强制新请求；失败静默显示轻声态。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

public sealed partial class AboutPage : PageBase
{
    private string? _engineVersion;
    private string? _downloadUrl;
    private string? _assetName;
    private string? _assetUrl;
    private bool _downloading;
    private CancellationTokenSource? _downloadCts;
    private bool _alive = true;
    private bool _settingsLoaded;
    private bool _loggedClientVersionUnknown;

    public AboutPage()
    {
        InitializeComponent();
        Services.UpdateCheck.Changed += OnUpdateCheckChanged;
        Unloaded += OnPageUnloaded;
    }

    // 窗口标题按页覆盖（D-WN-13.6）：gui.app.titleAbout 格式（App.vue:39 同源），含应用名
    public override string? WindowTitle => S("PageAbout.WindowTitle", S("Shell.WindowTitle"));

    // 内容列垂直居中（内容不高时）：宿主 Grid 的最小高度 = 滚动区可视高度。
    // ScrollViewer 给内容的高度约束是无穷大，拿不到视口高，只能在这里按实际尺寸回填。
    private void OnAboutScrollSizeChanged(object sender, SizeChangedEventArgs e) =>
        AboutHost.MinHeight = e.NewSize.Height;

    private void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        _alive = false;
        Services.UpdateCheck.Changed -= OnUpdateCheckChanged;
        try { _downloadCts?.Cancel(); } catch { /* 已释放 */ }
    }

    private void OnUpdateCheckChanged(object? sender, EventArgs e)
    {
        if (_alive) RenderUpdate();
    }

    private static string AppVersion => UpdateCheckCore.CurrentClientVersion;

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

        UpdateHead.Text = S("PageAbout.UpdateTitle");
        ClientLatestKey.Text = S("PageAbout.ClientLatest");
        EngineLatestKey.Text = S("PageAbout.EngineLatest");
        CheckBtn.Content = S("PageAbout.CheckBtn");
        AutomationProperties.SetName(CheckBtn, S("PageAbout.CheckBtn"));
        DownloadBtn.Content = S("PageAbout.UpdateDownload");
        AutomationProperties.SetName(DownloadBtn, S("PageAbout.UpdateDownload"));
        DownloadInstallerBtn.Content = S("PageAbout.DownloadInstaller");
        AutomationProperties.SetName(DownloadInstallerBtn, S("PageAbout.DownloadInstaller"));
        AutomationProperties.SetName(UpdateRing, S("PageAbout.Checking"));

        OpenHead.Text = S("PageAbout.OpenTitle");
        RepoKey.Text = S("PageAbout.Repo");
        RepoLink.Content = UpdateCheckCore.RepoUrl.Replace("https://", ""); // Vue 同形态：显示裸域名路径
        ReleasesKey.Text = S("PageAbout.Releases");
        ReleasesLink.Content = S("PageAbout.Releases");
        IssuesKey.Text = S("PageAbout.Issues");
        IssuesLink.Content = S("PageAbout.Issues");
        LicenseKey.Text = S("PageAbout.License");
        LicenseValue.Text = S("PageAbout.LicenseValue");
        ManualKey.Text = S("PageAbout.Manual");
        ManualValue.Text = S("PageAbout.ManualValue");

        _ = RefreshUpdateCheckAsync(force: false);
        RenderUpdate();
        _ = LoadEngineInfoAsync();
    }

    private async Task LoadEngineInfoAsync()
    {
        try
        {
            var s = await Api.GetSettingsAsync();
            if (!_alive) return;
            EngineCliValue.Text = s.Ok ? s.EngineVersion ?? "—" : "—";
            EngineRootValue.Text = s.Ok ? s.EffectiveRoot ?? "—" : "—";
            _engineVersion = s.Ok ? s.EngineVersion : null;
            _settingsLoaded = true;
            Shell.NoteSettings(s); // 壳层更新提示条经 CurrentSettings 取内置引擎版本（D-UC-5）
            RenderUpdate();
        }
        catch (Exception e)
        {
            ServerHost.Log($"关于页读取引擎信息失败: {e.Message}");
            if (!_alive) return;
            EngineCliValue.Text = "—";
            EngineRootValue.Text = "—";
            _engineVersion = null;
            _settingsLoaded = true;
            RenderUpdate();
        }
    }

    private async Task RefreshUpdateCheckAsync(bool force)
    {
        try
        {
            await Services.UpdateCheck.CheckAsync(force);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception e)
        {
            ServerHost.Log($"关于页检查更新失败: [{e.GetType().Name}] {e.Message}");
        }
        if (_alive) RenderUpdate();
    }

    // ---- 版本检查段渲染（D-UC-6 状态表）：客户端线与引擎线独立显示 ----
    private void RenderUpdate()
    {
        if (!_alive) return;
        var svc = Services.UpdateCheck;
        var snapshot = svc.Snapshot;
        var checking = svc.IsChecking || snapshot == null;
        var clientEval = UpdateCheckCore.EvaluateClient(snapshot, AppVersion);
        var engineEval = UpdateCheckCore.EvaluateEngine(snapshot, _engineVersion);
        var clientChecking = checking || clientEval.State == UpdateClientState.Checking;
        // 内置引擎版本（GET /api/settings）未回来前不先报「没读到」——引擎状态行暂收起，回来后再按结果渲染
        var engineChecking = checking || !_settingsLoaded || engineEval.State == UpdateEngineState.Checking;

        // 检查中保留上次值（无则 —）；完成后显示该线最新值（失败 / 无结果 —）
        ClientLatest.Text = clientChecking ? snapshot?.LatestClient ?? "—" : clientEval.LatestVersion ?? "—";
        EngineLatest.Text = checking ? snapshot?.LatestEngine ?? "—" : engineEval.LatestVersion ?? "—";

        CheckBtn.IsEnabled = !svc.IsChecking;
        UpdateRing.IsActive = svc.IsChecking;
        UpdateRing.Visibility = svc.IsChecking ? Visibility.Visible : Visibility.Collapsed;

        if (clientChecking)
        {
            UpdateStatusText.Text = S("PageAbout.Checking");
        }
        else
        {
            switch (clientEval.State)
            {
                case UpdateClientState.UpdateAvailable:
                    UpdateStatusText.Text = S("PageAbout.ClientNewAvailable", clientEval.LatestVersion ?? "—", AppVersion);
                    break;
                case UpdateClientState.UpToDate:
                    UpdateStatusText.Text = S("PageAbout.ClientUpToDate");
                    break;
                case UpdateClientState.CurrentUnknown:
                    if (!_loggedClientVersionUnknown)
                    {
                        _loggedClientVersionUnknown = true;
                        ServerHost.Log($"更新检查: 当前客户端版本无法解析: {AppVersion}");
                    }
                    UpdateStatusText.Text = S("PageAbout.UpdateUnavailable");
                    break;
                default:
                    UpdateStatusText.Text = S("PageAbout.UpdateUnavailable");
                    break;
            }
        }

        // 下载按钮：仅客户端有新版本时可见；目标 URL 写入 HelpText（不点开真实浏览器也能核对）
        // 应用内下载按钮：Release 带合格资产（*-setup-win-x64.exe 优先、回落 *-win-x64.zip，URL 白名单）时才出现
        if (!checking && clientEval.State == UpdateClientState.UpdateAvailable)
        {
            _downloadUrl = PickDownloadUrl(snapshot);
            DownloadBtn.Visibility = Visibility.Visible;
            AutomationProperties.SetHelpText(DownloadBtn, _downloadUrl);
            _assetName = snapshot?.LatestClientAssetName;
            _assetUrl = snapshot?.LatestClientAssetUrl;
            var canInstall = !string.IsNullOrEmpty(_assetName) && UpdateCheckCore.IsAllowedAssetUrl(_assetUrl);
            DownloadInstallerBtn.Visibility = canInstall ? Visibility.Visible : Visibility.Collapsed;
            if (canInstall) AutomationProperties.SetHelpText(DownloadInstallerBtn, _assetUrl);
        }
        else
        {
            _downloadUrl = null;
            _assetName = null;
            _assetUrl = null;
            DownloadBtn.Visibility = Visibility.Collapsed;
            DownloadInstallerBtn.Visibility = Visibility.Collapsed;
        }

        if (engineChecking)
        {
            EngineStatusText.Visibility = Visibility.Collapsed;
            return;
        }
        EngineStatusText.Visibility = Visibility.Visible;
        switch (engineEval.State)
        {
            case UpdateEngineState.Behind:
                EngineStatusText.Style = (Style)Application.Current.Resources["CautionTextBlockStyle"];
                EngineStatusText.Text = S("PageAbout.EngineBehind", _engineVersion ?? "—", engineEval.LatestVersion ?? "—");
                break;
            case UpdateEngineState.UpToDate:
                EngineStatusText.Style = (Style)Application.Current.Resources["HintTextBlockStyle"];
                EngineStatusText.Text = S("PageAbout.EngineUpToDate");
                break;
            case UpdateEngineState.CurrentUnknown:
                EngineStatusText.Style = (Style)Application.Current.Resources["HintTextBlockStyle"];
                EngineStatusText.Text = S("PageAbout.EngineVersionUnknown");
                break;
            default:
                EngineStatusText.Style = (Style)Application.Current.Resources["HintTextBlockStyle"];
                EngineStatusText.Text = S("PageAbout.UpdateUnavailable");
                break;
        }
    }

    private static string PickDownloadUrl(UpdateCheckSnapshot? snapshot)
    {
        if (snapshot == null) return UpdateCheckCore.ReleasesUrl;
        var candidate = new ReleaseCandidate(snapshot.LatestClientTag ?? "", false, false, snapshot.LatestClientUrl, null);
        return UpdateCheckCore.PickReleaseUrl(candidate);
    }

    // ---- 版本检查交互（D-UC-6 第 4 条） ----
    private void OnCheckUpdateClick(object sender, RoutedEventArgs e)
    {
        if (Services.UpdateCheck.IsChecking) return;
        _ = RefreshUpdateCheckAsync(force: true);
        RenderUpdate();
    }

    private void OnDownloadUpdateClick(object sender, RoutedEventArgs e) =>
        _ = NativeLauncher.OpenAsync(_downloadUrl ?? UpdateCheckCore.ReleasesUrl);

    // 应用内下载安装包（2026-12-21 增量）：手动触发，非静默安装。下载到 %TEMP%/engine-gui-updates，
    // 完成后 .exe 直接启动安装程序、.zip 打开所在文件夹；取消/失败只改状态文案并记日志，不弹错。
    private async void OnDownloadInstallerClick(object sender, RoutedEventArgs e)
    {
        if (_downloading || string.IsNullOrEmpty(_assetUrl) || string.IsNullOrEmpty(_assetName)) return;
        _downloading = true;
        DownloadInstallerBtn.IsEnabled = false;
        DownloadProgress.Value = 0;
        DownloadProgress.Visibility = Visibility.Visible;
        DownloadStatusText.Text = S("PageAbout.Downloading", 0);
        DownloadStatusText.Visibility = Visibility.Visible;
        _downloadCts = new CancellationTokenSource();
        try
        {
            var progress = new Progress<(long Done, long Total)>(p =>
            {
                if (!_alive) return;
                var pct = p.Total > 0 ? (int)Math.Min(100, p.Done * 100 / p.Total) : 0;
                DownloadProgress.Value = pct;
                DownloadStatusText.Text = S("PageAbout.Downloading", pct);
            });
            var path = await UpdateCheckService.DownloadUpdateAssetAsync(_assetUrl!, _assetName!, progress, _downloadCts.Token);
            if (!_alive) return;
            if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                DownloadStatusText.Text = S("PageAbout.DownloadedExe", path);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
            }
            else
            {
                DownloadStatusText.Text = S("PageAbout.DownloadedZip", path);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
            }
        }
        catch (OperationCanceledException)
        {
            if (_alive) DownloadStatusText.Text = S("PageAbout.DownloadCanceled");
        }
        catch (Exception ex)
        {
            ServerHost.Log($"关于页下载安装包失败: [{ex.GetType().Name}] {ex.Message}");
            if (_alive) DownloadStatusText.Text = S("PageAbout.DownloadFailed");
        }
        finally
        {
            _downloading = false;
            if (_alive)
            {
                DownloadInstallerBtn.IsEnabled = true;
                DownloadProgress.Visibility = Visibility.Collapsed;
            }
        }
    }

    // ---- 外链：经 NativeLauncher（第三期提炼，D-P3-10——协议白名单收在一处，文档链接与关于页同路） ----
    private void OnRepoClick(object sender, RoutedEventArgs e) => _ = NativeLauncher.OpenAsync(UpdateCheckCore.RepoUrl);

    private void OnReleasesClick(object sender, RoutedEventArgs e) => _ = NativeLauncher.OpenAsync(UpdateCheckCore.ReleasesUrl);

    private void OnIssuesClick(object sender, RoutedEventArgs e) => _ = NativeLauncher.OpenAsync($"{UpdateCheckCore.RepoUrl}/issues");
}
