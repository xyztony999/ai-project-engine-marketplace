// 版本检查服务（engine-gui-update-check 00-decisions D-UC-3/D-UC-5/D-UC-9）：
//   专用 HttpClient 匿名访问 GitHub REST（releases 客户端线 + tags 引擎线并行取数，8 秒整体超时，
//   分页 ≤5 页，失败静默只记一行诊断日志）；单飞 + 30 分钟内存缓存 + 手动 force；不存凭据、不发 Authorization、
//   不写 settings / 本地文件。结果只存进程内存（Snapshot），Changed 事件在调用方（UI）上下文触发。
namespace EngineGuiWinUI;

using System.Net.Http;
using System.Text.RegularExpressions;

public sealed class UpdateCheckService
{
    private const int PageSize = 100;
    private const int MaxPages = 5;
    private static readonly TimeSpan LineTimeout = TimeSpan.FromSeconds(8);

    private readonly object _gate = new();
    private readonly HttpClient _http;
    private readonly string _apiBase;
    private Task<UpdateCheckSnapshot?>? _inFlight;
    private UpdateCheckSnapshot? _snapshot;
    private bool _isChecking;
    private bool _shellNoticeDismissed;

    /// <summary>结果或检查中状态变化（配置/检查完成/失败）；壳层与关于页订阅后刷新，并在 Unloaded 时退订。</summary>
    public event EventHandler? Changed;

    public UpdateCheckService()
    {
        _apiBase = ResolveApiBase(out var isLoopback);
        // GitHub 请求走系统默认代理；本地 stub（回环地址）禁用代理，避免系统代理截走。
        _http = new HttpClient(new HttpClientHandler { UseProxy = !isLoopback })
        {
            Timeout = TimeSpan.FromSeconds(10), // 兜底；每条线另有 8 秒 CancellationTokenSource
        };
    }

    /// <summary>最近一轮检查结果（进程内存；null = 尚未完成过一轮）。</summary>
    public UpdateCheckSnapshot? Snapshot
    {
        get { lock (_gate) return _snapshot; }
    }

    /// <summary>是否有一轮检查在进行（单飞期间为 true）。</summary>
    public bool IsChecking
    {
        get { lock (_gate) return _isChecking; }
    }

    /// <summary>本次会话是否已关闭壳层更新提示条（只在进程内存记住，D-UC-8）。</summary>
    public bool ShellNoticeDismissed
    {
        get { lock (_gate) return _shellNoticeDismissed; }
    }

    /// <summary>用户关闭壳层提示条：本次会话不再自动弹出（关于页不受影响）。</summary>
    public void DismissShellNotice()
    {
        lock (_gate) _shellNoticeDismissed = true;
    }

    /// <summary>检查更新：force=false 时 30 分钟内复用缓存（含上次失败结果）；进行中再调复用同一轮（单飞）；
    /// 失败静默（写诊断日志，不抛到界面）。</summary>
    public async Task<UpdateCheckSnapshot?> CheckAsync(bool force, CancellationToken ct = default)
    {
        Task<UpdateCheckSnapshot?> round;
        bool started = false;
        lock (_gate)
        {
            if (_inFlight != null)
            {
                round = _inFlight;
            }
            else if (!force && _snapshot != null && DateTimeOffset.UtcNow - _snapshot.CheckedAt < UpdateCheckCore.Freshness)
            {
                return _snapshot;
            }
            else
            {
                _isChecking = true;
                started = true;
                round = RunRoundAsync(ct);
                _inFlight = round;
            }
        }
        if (started) Changed?.Invoke(this, EventArgs.Empty);
        try
        {
            return await round;
        }
        finally
        {
            if (started)
            {
                lock (_gate)
                {
                    if (ReferenceEquals(_inFlight, round)) _inFlight = null;
                }
            }
        }
    }

    private async Task<UpdateCheckSnapshot?> RunRoundAsync(CancellationToken ct)
    {
        try
        {
            var clientTask = CheckClientLineAsync(ct);
            var engineTask = CheckEngineLineAsync(ct);
            await Task.WhenAll(clientTask, engineTask);
            var client = clientTask.Result;
            var engine = engineTask.Result;
            var snapshot = new UpdateCheckSnapshot(
                DateTimeOffset.UtcNow,
                client.Ok, client.Ok ? client.Version : null, client.Ok ? client.Tag : null, client.Ok ? client.Url : null,
                engine.Ok, engine.Ok ? engine.Version : null, engine.Ok ? engine.Tag : null,
                client.Ok ? client.AssetName : null, client.Ok ? client.AssetUrl : null);
            lock (_gate)
            {
                _snapshot = snapshot;
                _isChecking = false;
            }
            Changed?.Invoke(this, EventArgs.Empty);
            return snapshot;
        }
        catch (OperationCanceledException)
        {
            lock (_gate) _isChecking = false;
            Changed?.Invoke(this, EventArgs.Empty);
            throw;
        }
        catch (Exception e)
        {
            ServerHost.Log($"更新检查失败: 未预期异常 {e.GetType().Name}: {e.Message}");
            var snapshot = new UpdateCheckSnapshot(DateTimeOffset.UtcNow, false, null, null, null, false, null, null);
            lock (_gate)
            {
                _snapshot = snapshot;
                _isChecking = false;
            }
            Changed?.Invoke(this, EventArgs.Empty);
            return snapshot;
        }
    }

    private static string ResolveApiBase(out bool isLoopback)
    {
        var raw = Environment.GetEnvironmentVariable(UpdateCheckCore.ApiBaseEnvVar);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            var trimmed = raw.Trim().TrimEnd('/');
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                isLoopback = uri.IsLoopback;
                return trimmed;
            }
            ServerHost.Log($"更新检查环境变量 {UpdateCheckCore.ApiBaseEnvVar} 不是绝对 http/https URL，已回退默认地址");
        }
        isLoopback = Uri.TryCreate(UpdateCheckCore.DefaultApiBase, UriKind.Absolute, out var fallback) && fallback.IsLoopback;
        return UpdateCheckCore.DefaultApiBase;
    }

    // ---- 客户端线：GitHub Releases（只认 client-vX.Y.Z 正式版） ----

    private async Task<ClientLine> CheckClientLineAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(LineTimeout);
        var token = timeout.Token;
        try
        {
            var all = new List<ReleaseCandidate>();
            for (var page = 1; page <= MaxPages; page++)
            {
                var url = $"{_apiBase}/repos/{UpdateCheckCore.RepoOwner}/{UpdateCheckCore.RepoName}/releases?per_page={PageSize}&page={page}";
                var (status, body, hasNext) = await GetPageAsync(url, token);
                if (status < 200 || status >= 300)
                {
                    LogFailure("releases", $"HTTP {status}");
                    return ClientLine.Failed;
                }
                if (!UpdateCheckCore.TryParseReleasesJson(body, out var batch))
                {
                    LogFailure("releases", "bad-json");
                    return ClientLine.Failed;
                }
                all.AddRange(batch);
                if (!ShouldContinue(page, batch.Count, hasNext)) break;
            }
            var latest = UpdateCheckCore.SelectLatestClientRelease(all);
            if (latest == null) return new ClientLine(true, null, null, null, null, null);
            if (!UpdateCheckCore.TryParseClientTag(latest.TagName, out var version))
                return ClientLine.Failed;
            var asset = UpdateCheckCore.PickUpdateAsset(latest.Assets);
            return new ClientLine(true, version.ToString(), latest.TagName, UpdateCheckCore.PickReleaseUrl(latest), asset?.Name, asset?.Url);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            LogFailure("releases", "timeout");
            return ClientLine.Failed;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            LogFailure("releases", $"{e.GetType().Name}: {e.Message}");
            return ClientLine.Failed;
        }
    }

    // ---- 引擎线：GitHub Tags（只认 vX.Y.Z，不查 Release） ----

    private async Task<EngineLine> CheckEngineLineAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(LineTimeout);
        var token = timeout.Token;
        try
        {
            var all = new List<string>();
            for (var page = 1; page <= MaxPages; page++)
            {
                var url = $"{_apiBase}/repos/{UpdateCheckCore.RepoOwner}/{UpdateCheckCore.RepoName}/tags?per_page={PageSize}&page={page}";
                var (status, body, hasNext) = await GetPageAsync(url, token);
                if (status < 200 || status >= 300)
                {
                    LogFailure("tags", $"HTTP {status}");
                    return EngineLine.Failed;
                }
                if (!UpdateCheckCore.TryParseTagsJson(body, out var batch))
                {
                    LogFailure("tags", "bad-json");
                    return EngineLine.Failed;
                }
                all.AddRange(batch);
                if (!ShouldContinue(page, batch.Count, hasNext)) break;
            }
            var bestTag = UpdateCheckCore.SelectLatestEngineTag(all);
            if (bestTag == null) return new EngineLine(true, null, null);
            if (!UpdateCheckCore.TryParseEngineTag(bestTag, out var version))
                return EngineLine.Failed;
            return new EngineLine(true, version.ToString(), bestTag);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            LogFailure("tags", "timeout");
            return EngineLine.Failed;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            LogFailure("tags", $"{e.GetType().Name}: {e.Message}");
            return EngineLine.Failed;
        }
    }

    // ---- 单页请求（匿名头；GET 2xx 才读 Link / 正文；无 Authorization） ----

    private async Task<(int Status, string Body, bool? HasNext)> GetPageAsync(string url, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
        req.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
        req.Headers.TryAddWithoutValidation("User-Agent", $"engine-gui-winui/{UpdateCheckCore.CurrentClientVersion}");
        using var res = await _http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
        var status = (int)res.StatusCode;
        var body = await res.Content.ReadAsStringAsync(ct);
        if (status < 200 || status >= 300) return (status, body, null);
        bool? hasNext = null;
        if (res.Headers.TryGetValues("Link", out var links))
        {
            var joined = string.Join(",", links);
            hasNext = joined.Contains("rel=\"next\"", StringComparison.OrdinalIgnoreCase)
                   || joined.Contains("rel='next'", StringComparison.OrdinalIgnoreCase);
        }
        return (status, body, hasNext);
    }

    // 分页：有 Link 头按 rel="next" 决定；无 Link 时本页满 100 条才继续；最多 5 页（D-UC-3 第 1 条）。
    private static bool ShouldContinue(int page, int count, bool? hasNext)
    {
        if (page >= MaxPages) return false;
        if (hasNext.HasValue) return hasNext.Value;
        return count == PageSize;
    }

    private static void LogFailure(string line, string detail) =>
        ServerHost.Log($"更新检查失败: {line} {detail}");

    // ---- 应用内下载安装包（D-UC 增量 2026-12-21：手动触发，非静默安装；URL 白名单 + 文件名白名单） ----

    private static readonly HttpClient DownloadHttp = new(new HttpClientHandler { UseProxy = true })
    {
        Timeout = Timeout.InfiniteTimeSpan, // 安装包几十 MB：不设总超时，靠调用方的 CancellationToken
    };

    private static readonly Regex SafeAssetName = new(@"^[A-Za-z0-9][A-Za-z0-9._-]*\.(exe|zip)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>下载目录：%TEMP%/engine-gui-updates（同名文件覆盖）。</summary>
    public static string UpdateDownloadDirectory => Path.Combine(Path.GetTempPath(), "engine-gui-updates");

    /// <summary>下载客户端新版本资产到临时目录并返回完整路径。URL 须过 UpdateCheckCore.IsAllowedAssetUrl；
    /// 文件名须为安全的 .exe/.zip 基名（无路径分隔符）。失败抛异常，由调用方转成界面文案并记日志。</summary>
    public static async Task<string> DownloadUpdateAssetAsync(string url, string fileName, IProgress<(long Done, long Total)>? progress, CancellationToken ct)
    {
        if (!UpdateCheckCore.IsAllowedAssetUrl(url)) throw new InvalidOperationException("asset url not allowed");
        var name = Path.GetFileName(fileName ?? "");
        if (string.IsNullOrEmpty(name) || !string.Equals(name, fileName, StringComparison.Ordinal) || !SafeAssetName.IsMatch(name))
            throw new InvalidOperationException("asset name not allowed");
        Directory.CreateDirectory(UpdateDownloadDirectory);
        var target = Path.Combine(UpdateDownloadDirectory, name);
        var part = target + ".part";
        using (var res = await DownloadHttp.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            res.EnsureSuccessStatusCode();
            var total = res.Content.Headers.ContentLength ?? 0;
            await using var src = await res.Content.ReadAsStreamAsync(ct);
            await using var dst = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            var buffer = new byte[81920];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
            {
                await dst.WriteAsync(buffer.AsMemory(0, n), ct);
                done += n;
                progress?.Report((done, total));
            }
        }
        File.Move(part, target, overwrite: true);
        return target;
    }

    private readonly record struct ClientLine(bool Ok, string? Version, string? Tag, string? Url, string? AssetName, string? AssetUrl)
    {
        public static ClientLine Failed => new(false, null, null, null, null, null);
    }

    private readonly record struct EngineLine(bool Ok, string? Version, string? Tag)
    {
        public static EngineLine Failed => new(false, null, null);
    }
}
