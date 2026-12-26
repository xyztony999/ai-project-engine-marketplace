// 版本检查纯逻辑（engine-gui-update-check 00-decisions D-UC-2/D-UC-3/D-UC-4/D-UC-9）：
//   仓库与 API 基址常量、SemVer 解析/比较、GitHub REST 载荷 DTO（snake_case 显式 [JsonPropertyName]）与解析、
//   两线过滤与取最大、下载 URL 选择、状态判定纯函数。无 WinUI 依赖、无 IO/HTTP——主项目与冒烟驱动（链接编译）共用。
namespace EngineGuiWinUI;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

/// <summary>日期版本 A.YYMM.C.D 四段（兼容旧三段，缺省 D=0；数值比较；ToString 输出不带前缀，新版本四段、旧三段保持三段）。</summary>
public readonly record struct SemVer(int Major, int Minor, int Patch, int Fix, bool FourPart) : IComparable<SemVer>
{
    public SemVer(int major, int minor, int patch) : this(major, minor, patch, 0, false) { }

    public int CompareTo(SemVer other)
    {
        var c = Major.CompareTo(other.Major);
        if (c != 0) return c;
        c = Minor.CompareTo(other.Minor);
        if (c != 0) return c;
        c = Patch.CompareTo(other.Patch);
        if (c != 0) return c;
        return Fix.CompareTo(other.Fix);
    }

    public override string ToString() => FourPart ? $"{Major}.{Minor}.{Patch}.{Fix}" : $"{Major}.{Minor}.{Patch}";
}

/// <summary>GitHub Releases 条目（只读更新检查需要的字段；snake_case 显式映射，不用 Web 命名策略）。</summary>
public sealed class GitHubReleaseDto
{
    [JsonPropertyName("tag_name")]
    public string? TagName { get; set; }

    [JsonPropertyName("draft")]
    public bool Draft { get; set; }

    [JsonPropertyName("prerelease")]
    public bool Prerelease { get; set; }

    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }

    [JsonPropertyName("published_at")]
    public string? PublishedAt { get; set; }

    [JsonPropertyName("assets")]
    public List<GitHubAssetDto>? Assets { get; set; }
}

/// <summary>GitHub Release 资产条目（只取应用内下载需要的名称与下载地址，D-UC 增量 2026-12-21）。</summary>
public sealed class GitHubAssetDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("browser_download_url")]
    public string? BrowserDownloadUrl { get; set; }
}

/// <summary>Release 资产（解析后的内存形态：名称 + 下载 URL）。</summary>
public sealed record ReleaseAsset(string Name, string Url);

/// <summary>GitHub tags 条目（commit 等未知字段忽略、不强类型）。</summary>
public sealed class GitHubTagDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

/// <summary>单条 Release 候选（解析后的内存形态；Assets 可空——无资产的 Release 或老夹具）。</summary>
public sealed record ReleaseCandidate(string TagName, bool Draft, bool Prerelease, string? HtmlUrl, string? PublishedAt, IReadOnlyList<ReleaseAsset>? Assets = null);

/// <summary>一轮检查的内存结果快照（CheckedAt 为 UTC；Latest* 是不带前缀的版本号 X.Y.Z 或 X.Y.Z.W；Asset* 是应用内下载目标，可空）。</summary>
public sealed record UpdateCheckSnapshot(
    DateTimeOffset CheckedAt,
    bool ClientCheckOk,
    string? LatestClient,
    string? LatestClientTag,
    string? LatestClientUrl,
    bool EngineCheckOk,
    string? LatestEngine,
    string? LatestEngineTag,
    string? LatestClientAssetName = null,
    string? LatestClientAssetUrl = null);

public enum UpdateClientState
{
    Checking,
    Unavailable,
    UpToDate,
    UpdateAvailable,
    CurrentUnknown,
}

public enum UpdateEngineState
{
    Checking,
    Unavailable,
    UpToDate,
    Behind,
    CurrentUnknown,
}

/// <summary>客户端线状态判定结果（State + 要显示的最新版本，无则 null）。</summary>
public readonly record struct ClientUpdateEvaluation(UpdateClientState State, string? LatestVersion);

/// <summary>引擎线状态判定结果（State + 要显示的最新版本，无则 null）。</summary>
public readonly record struct EngineUpdateEvaluation(UpdateEngineState State, string? LatestVersion);

public static class UpdateCheckCore
{
    // ---- 仓库常量（单一事实源；D-UC-4） ----
    public const string RepoOwner = "xyztony999";
    public const string RepoName = "ai-project-engine";
    public const string RepoUrl = "https://github.com/xyztony999/ai-project-engine";
    public const string ReleasesUrl = RepoUrl + "/releases";
    public const string DefaultApiBase = "https://api.github.com";
    public const string ApiBaseEnvVar = "ENGINE_GUI_UPDATE_API_BASE";

    /// <summary>缓存有效期：30 分钟（进程内存结果，D-UC-5）。</summary>
    public static readonly TimeSpan Freshness = TimeSpan.FromMinutes(30);

    private static readonly Regex CurrentVersionRe = new(@"^v?([0-9]+)\.([0-9]+)\.([0-9]+)(?:\.([0-9]+))?$", RegexOptions.CultureInvariant);
    private static readonly Regex ClientTagRe = new(@"^client-v([0-9]+)\.([0-9]+)\.([0-9]+)(?:\.([0-9]+))?$", RegexOptions.CultureInvariant);
    private static readonly Regex EngineTagRe = new(@"^v([0-9]+)\.([0-9]+)\.([0-9]+)(?:\.([0-9]+))?$", RegexOptions.CultureInvariant);

    /// <summary>当前客户端版本：程序集版本格式化成 Major.Minor.Build.Revision（无 Revision 时为三段；关于页「客户端版本」与检查比较共用，D-UC-2）。</summary>
    public static string CurrentClientVersion => FormatVersion(typeof(UpdateCheckCore).Assembly.GetName().Version);

    /// <summary>程序集 Version → X.Y.Z.W（Revision 存在时）或 X.Y.Z；null → 占位破折号。</summary>
    public static string FormatVersion(Version? v) => v == null ? "—" : (v.Revision >= 0 ? $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}" : $"{v.Major}.{v.Minor}.{v.Build}");

    // ---- 版本与 tag 解析（D-UC-2） ----

    /// <summary>客户端 tag：^client-vX.Y.Z(.W)?$（draft/prerelease 由调用方另行过滤）。</summary>
    public static bool TryParseClientTag(string? tag, out SemVer version) =>
        TryParseSemVer(ClientTagRe, tag, out version);

    /// <summary>引擎 tag：^vX.Y.Z(.W)?$。</summary>
    public static bool TryParseEngineTag(string? tag, out SemVer version) =>
        TryParseSemVer(EngineTagRe, tag, out version);

    /// <summary>当前版本字符串：^v?X.Y.Z(.W)?$（容忍前导 v / 前导零，按数值解析）。</summary>
    public static bool TryParseCurrentVersion(string? version, out SemVer parsed) =>
        TryParseSemVer(CurrentVersionRe, version, out parsed);

    private static bool TryParseSemVer(Regex re, string? text, out SemVer version)
    {
        version = default;
        if (string.IsNullOrEmpty(text)) return false;
        var m = re.Match(text);
        if (!m.Success) return false;
        if (!int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var major)) return false;
        if (!int.TryParse(m.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var minor)) return false;
        if (!int.TryParse(m.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var patch)) return false;
        var fix = 0;
        var fourPart = m.Groups[4].Success;
        if (fourPart && !int.TryParse(m.Groups[4].Value, NumberStyles.None, CultureInfo.InvariantCulture, out fix)) return false;
        version = new SemVer(major, minor, patch, fix, fourPart);
        return true;
    }

    // ---- GitHub 载荷解析（D-UC-3 第 5 条：显式 [JsonPropertyName] + 默认选项） ----

    /// <summary>解析 GitHub releases 响应（根须为数组；数组里的 null 元素跳过）；坏 JSON / 根非数组 / 字段类型不符返回 false，不抛。</summary>
    public static bool TryParseReleasesJson(string json, out List<ReleaseCandidate> releases)
    {
        releases = new List<ReleaseCandidate>();
        if (json is null) return false;
        try
        {
            var dtos = JsonSerializer.Deserialize<List<GitHubReleaseDto>>(json);
            if (dtos == null) return false;
            var list = new List<ReleaseCandidate>(dtos.Count);
            foreach (var d in dtos)
            {
                if (d is null) continue;
                List<ReleaseAsset>? assets = null;
                if (d.Assets != null)
                {
                    foreach (var a in d.Assets)
                    {
                        if (a is null) continue;
                        (assets ??= new List<ReleaseAsset>()).Add(new ReleaseAsset(a.Name ?? "", a.BrowserDownloadUrl ?? ""));
                    }
                }
                list.Add(new ReleaseCandidate(d.TagName ?? "", d.Draft, d.Prerelease, d.HtmlUrl, d.PublishedAt, assets));
            }
            releases = list;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>解析 GitHub tags 响应（根须为数组；数组里的 null 元素跳过）；坏 JSON / 根非数组 / 字段类型不符返回 false，不抛。</summary>
    public static bool TryParseTagsJson(string json, out List<string> tags)
    {
        tags = new List<string>();
        if (json is null) return false;
        try
        {
            var dtos = JsonSerializer.Deserialize<List<GitHubTagDto>>(json);
            if (dtos == null) return false;
            var list = new List<string>(dtos.Count);
            foreach (var d in dtos)
            {
                if (d is null) continue;
                list.Add(d.Name ?? "");
            }
            tags = list;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    // ---- 过滤与取最大（D-UC-3） ----

    /// <summary>客户端线：排除 draft / prerelease / 非 client-vX.Y.Z(.W)，取 SemVer 最大；同版本取 published_at 较晚者
    /// （无法解析时保留先出现者）。无合法条目返回 null。</summary>
    public static ReleaseCandidate? SelectLatestClientRelease(IEnumerable<ReleaseCandidate> releases)
    {
        ReleaseCandidate? best = null;
        var bestVersion = default(SemVer);
        var bestAt = DateTimeOffset.MinValue;
        var bestAtValid = false;
        foreach (var r in releases)
        {
            if (r.Draft || r.Prerelease) continue;
            if (!TryParseClientTag(r.TagName, out var v)) continue;
            if (best == null)
            {
                best = r;
                bestVersion = v;
                bestAtValid = TryParsePublishedAt(r.PublishedAt, out bestAt);
                continue;
            }
            var cmp = v.CompareTo(bestVersion);
            if (cmp > 0)
            {
                best = r;
                bestVersion = v;
                bestAtValid = TryParsePublishedAt(r.PublishedAt, out bestAt);
            }
            else if (cmp == 0 && bestAtValid && TryParsePublishedAt(r.PublishedAt, out var at) && at > bestAt)
            {
                best = r;
                bestAt = at;
            }
        }
        return best;
    }

    /// <summary>引擎线：只认 vX.Y.Z(.W)，取 SemVer 最大者；无合法条目返回 null。</summary>
    public static string? SelectLatestEngineTag(IEnumerable<string> tags)
    {
        string? bestTag = null;
        var bestVersion = default(SemVer);
        foreach (var tag in tags)
        {
            if (!TryParseEngineTag(tag, out var v)) continue;
            if (bestTag == null || v.CompareTo(bestVersion) > 0)
            {
                bestTag = tag;
                bestVersion = v;
            }
        }
        return bestTag;
    }

    private static bool TryParsePublishedAt(string? text, out DateTimeOffset at)
    {
        at = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out at);
    }

    /// <summary>下载入口目标：html_url 是绝对 https URL 就用它，否则回退 ReleasesUrl（D-UC-4）。</summary>
    public static string PickReleaseUrl(ReleaseCandidate? release)
    {
        var url = release?.HtmlUrl?.Trim();
        if (!string.IsNullOrEmpty(url)
            && Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && uri.Host.Length > 0)
            return url;
        return ReleasesUrl;
    }

    // ---- 应用内下载安装包（D-UC 增量 2026-12-21：手动触发，非静默安装） ----

    /// <summary>资产 URL 白名单：只允许 GitHub 的 https 下载地址（github.com），防 API 载荷被换成任意 URL。</summary>
    public static bool IsAllowedAssetUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return false;
        return uri.Scheme == Uri.UriSchemeHttps
            && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>从 Release 资产里挑应用内下载的目标：优先 *-setup-win-x64.exe（安装包），回落 *-win-x64.zip（便携版）；
    /// URL 须过 IsAllowedAssetUrl。没有合格资产返回 null（界面退回浏览器下载入口）。</summary>
    public static ReleaseAsset? PickUpdateAsset(IEnumerable<ReleaseAsset>? assets)
    {
        if (assets == null) return null;
        ReleaseAsset? zip = null;
        foreach (var a in assets)
        {
            if (a == null) continue;
            var name = (a.Name ?? "").Trim();
            var url = (a.Url ?? "").Trim();
            if (name.Length == 0 || !IsAllowedAssetUrl(url)) continue;
            if (name.EndsWith("-setup-win-x64.exe", StringComparison.OrdinalIgnoreCase)) return new ReleaseAsset(name, url);
            if (zip == null && name.EndsWith("-win-x64.zip", StringComparison.OrdinalIgnoreCase)) zip = new ReleaseAsset(name, url);
        }
        return zip;
    }

    // ---- 状态判定纯函数（D-UC-9 / D-UC-6 状态表） ----

    /// <summary>客户端线判定：无快照→Checking；取数失败→Unavailable；当前版本解析失败→CurrentUnknown（界面归类到
    /// Unavailable）；成功且最新版本高于当前→UpdateAvailable，否则 UpToDate。</summary>
    public static ClientUpdateEvaluation EvaluateClient(UpdateCheckSnapshot? snapshot, string? currentVersion)
    {
        if (snapshot == null) return new(UpdateClientState.Checking, null);
        if (!snapshot.ClientCheckOk) return new(UpdateClientState.Unavailable, null);
        string? latestText = string.IsNullOrEmpty(snapshot.LatestClient) ? null : snapshot.LatestClient;
        SemVer? latest = null;
        if (latestText != null)
        {
            if (!TryParseCurrentVersion(latestText, out var parsed))
                return new(UpdateClientState.Unavailable, null);
            latest = parsed;
        }
        if (!TryParseCurrentVersion(currentVersion, out var current))
            return new(UpdateClientState.CurrentUnknown, latest?.ToString());
        if (latest == null) return new(UpdateClientState.UpToDate, null);
        return latest.Value.CompareTo(current) > 0
            ? new(UpdateClientState.UpdateAvailable, latest.Value.ToString())
            : new(UpdateClientState.UpToDate, latest.Value.ToString());
    }

    /// <summary>引擎线判定：无快照→Checking；引擎线取数失败→Unavailable；引擎线成功但内置引擎版本读不到→
    /// CurrentUnknown（最新值若有则保留显示）；最新大于内置→Behind，否则 UpToDate。</summary>
    public static EngineUpdateEvaluation EvaluateEngine(UpdateCheckSnapshot? snapshot, string? currentEngineVersion)
    {
        if (snapshot == null) return new(UpdateEngineState.Checking, null);
        if (!snapshot.EngineCheckOk) return new(UpdateEngineState.Unavailable, null);
        string? latestText = string.IsNullOrEmpty(snapshot.LatestEngine) ? null : snapshot.LatestEngine;
        SemVer? latest = null;
        if (latestText != null)
        {
            if (!TryParseCurrentVersion(latestText, out var parsed))
                return new(UpdateEngineState.Unavailable, null);
            latest = parsed;
        }
        if (!TryParseCurrentVersion(currentEngineVersion, out var current))
            return new(UpdateEngineState.CurrentUnknown, latest?.ToString());
        if (latest == null) return new(UpdateEngineState.UpToDate, null);
        return latest.Value.CompareTo(current) > 0
            ? new(UpdateEngineState.Behind, latest.Value.ToString())
            : new(UpdateEngineState.UpToDate, latest.Value.ToString());
    }
}
