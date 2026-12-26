// 本机服务客户端·技术栈域（第五期 D-WN-18.1 / 14-design-p5.md §3；engine-stack-market D-SM-11/§3.1 扩面）：
// 栈清单 / 栈详情 / 栈文件读写 / 删除 / 引擎目录 / 新建栈 / 孵化向导 / 技术栈广场九组端点与各自的 DTO。
// 强契约类型化 record；report / check 是弱契约（形态随命令变化）→ JsonElement + TryGetProperty 容错读
// （消费端见 StacksPage / StackDetailPage / StackMarketDetailPage / 两个向导）。
// EngineApi 为 partial——本文件只加方法与 DTO，EngineApi.cs / EngineApi.Project.cs / EngineApi.Docs.cs /
// EngineApi.Domains.cs 的既有成员签名不动（冻结规则 D-WN-16：后来者只加不改；新增字段一律带缺省值的尾参）。
// 统一口径同项目域（server.js sendJson）：成功 {ok:true,…}；失败 {ok:false,error} 带状态码——
// 引擎不可用时全部 503 同一句；栈详情/栈文件 404；广场无此栈 404；删除被引用 200 + result.status=refused；
// 下载/校验失败 502；只读编辑 403；E-STK / E-WIZ 系 400。
// 不消费：POST /api/stacks 响应顶层的完整 check 报告（界面只用 stack.check 的 verdict / summary.warn）。
namespace EngineGuiWinUI;

using System.Net.Http;
using System.Text.Json;

// ---- 第五期 / engine-stack-market DTO（camelCase 对齐 server.js 输出；字段照 §3.1；消费端按可空防御，
// System.Text.Json 缺省不强制非空注解——JSON null 会原样落进非空属性，同 EngineApi.Project.cs 的口径） ----

/// <summary>栈资产计数（server.js stackSummaries：profiles/&lt;name&gt;/{rules,skills,agents} 下
/// 直接子项个数，文件与目录都算 1；缺省 0 防御）。</summary>
public sealed record StackAssetCounts(int Rules = 0, int Skills = 0, int Agents = 0);

/// <summary>栈的一个使用方（已注册项目激活态并集的元素；Note 可为空串，显示名 = note 非空取 note 否则 root）。</summary>
public sealed record StackUsedBy(string Id, string Root, string? Note);

/// <summary>GET /api/stacks 的一条栈摘要。ParseError 正常时 null；parseOk=false 的目录当前服务端产生不出
/// （stackSummaries 直接跳过清单解析失败的目录，14-design-p5.md §3.2）——字段照契约保留。
/// engine-stack-market（D-SM-11.2 / §3.1 StackSummary）：追加 description / author / maintainers / version /
/// minEngine / minEngineVerdict / source（official|community|local|legacy）/ location（library|legacy）/
/// installedAt / editable；老字段不动（未提供时取缺省，老服务端响应仍可解析）。</summary>
public sealed record StackSummary(
    string Name,
    string? Title,
    string[]? Layers,
    string[]? RequiresEnv,
    StackAssetCounts? Assets,
    List<StackUsedBy>? UsedBy,
    bool ParseOk,
    string? ParseError,
    string? Description = null,
    string? Author = null,
    string[]? Maintainers = null,
    string? Version = null,
    string? MinEngine = null,
    string? MinEngineVerdict = null,
    string? Source = null,
    string? Location = null,
    string? InstalledAt = null,
    bool Editable = false);

/// <summary>GET /api/stacks 顶层 missing 的一项：缺失的技术栈名 + 引用它的注册项目列表。</summary>
public sealed record StackMissingProject(string Id, string Root, string? Note);

/// <summary>缺失技术栈聚合项（D-SM-12.2 / D-SM-14.1）。</summary>
public sealed record StackMissing(string Name, List<StackMissingProject>? Projects);

/// <summary>GET /api/stacks / GET /api/engine/catalog 的 engine 节。ProjectId 仅 /api/stacks 有——
/// 「根路径等于当前生效引擎根」的注册项 id，引擎目录未注册时 null（老字段保留可空，栈文件不再经它）；
/// StacksDir = 本地用户栈库目录（D-SM-11.2 新增）。</summary>
public sealed record StacksEngine(string? Version, string? Root, string? ProjectId, string? StacksDir = null);

/// <summary>GET /api/stacks 的载荷（Missing = 聚合各项目缺栈，D-SM-11.2 新增）。</summary>
public sealed record StacksList(StacksEngine? Engine, List<StackSummary>? Stacks, List<StackMissing>? Missing = null);

/// <summary>GET /api/stacks/{name} 的 stack 节。Manifest 是解析后的 profile.yaml 对象——弱契约
/// （不同栈键不同），目录存在但清单解析不了时 null；Files 是栈目录下递归收集的 .md/.yaml/.json
/// 逻辑路径（profiles/&lt;name&gt;/...，已排序）。engine-stack-market（D-SM-11.2）：追加 source / location /
/// author / maintainers / version / description / minEngine / minEngineVerdict / installedAt / editable / dir；
/// engineProjectId 保留恒 null（弃用，不再用于栈文件）。</summary>
public sealed record StackDetail(
    string Name,
    JsonElement? Manifest,
    List<string>? Files,
    List<StackUsedBy>? UsedBy,
    string? EngineProjectId,
    string? Description = null,
    string? Author = null,
    string[]? Maintainers = null,
    string? Version = null,
    string? Source = null,
    string? Location = null,
    string? MinEngine = null,
    string? MinEngineVerdict = null,
    string? InstalledAt = null,
    bool Editable = false,
    string? Dir = null);

/// <summary>GET /api/stacks/:name/file?path=…&amp;raw=1 的 result（D-SM-11.5）：kind=markdown 时 Raw 原文 +
/// Html 渲染（可编辑性看 Editable——只有本地自建栈的 .md 为 true）；kind=raw 时 Raw 原文、不渲染、只读。</summary>
public sealed record StackFileContent(
    string? Path,
    string? Title,
    string? Raw,
    string? Html,
    bool Editable,
    string? Kind);

/// <summary>PUT /api/stacks/:name/file 的 result。</summary>
public sealed record StackFileSaved(string? Path, int Bytes);

/// <summary>删除被引用拒绝结果里的一个阻止项目（D-SM-9.4）。Why：active|depends|mounts。</summary>
public sealed record StackRemoveProject(string Id, string Root, string? Note, string? Why = null);

/// <summary>删除结果的 warning（项目本地同名栈 / 项目不可读）。</summary>
public sealed record StackRemoveWarning(string? Id, string? Root, string? Note, string? Why = null);

/// <summary>POST /api/stacks/:name/remove 的 result（D-SM-9.4）：status=removed（name/source/reinstallable/warnings）
/// 或 status=refused（code=E-STK-13、error、stack、projects[]、warnings[]）。Error 仅给日志/诊断，不上屏。</summary>
public sealed record StackRemoveResult(
    string? Status,
    string? Code,
    string? Error,
    string? Name,
    string? Source,
    bool Reinstallable,
    List<StackRemoveProject>? Projects,
    List<StackRemoveWarning>? Warnings = null);

/// <summary>GET /api/engine/catalog 的一条（只收解析成功且 type=techstack 的；templates 恒空，不建模）。
/// engine-stack-market（D-SM-11.2 / F-6）：origin 与 /profiles 同值域 library|engine（legacy 投影为 engine）；
/// 追加 location（library|legacy）/ source / author / version 可空字段。</summary>
public sealed record CatalogStack(
    string Name,
    string? Title,
    string? Origin,
    string? Location = null,
    string? Source = null,
    string? Author = null,
    string? Version = null);

/// <summary>GET /api/engine/catalog 的载荷（Version/Root 取顶层 engine 节）。
/// GitUserName（D-OS-9）：本机 git 配置里的 user.name（读不到为 null），孵化向导的版权人默认值。</summary>
public sealed record EngineCatalog(string? Version, string? Root, List<CatalogStack>? Stacks, string? GitUserName = null);

/// <summary>孵化向导的开源载荷（D-OS-8 / D-OS-22）：Enabled=false 时请求体只有现有六字段；
/// Enabled=true 时追加 openSource:true 与 license / copyrightHolder / tagline 三字段。</summary>
public sealed record WizardOpenSource(bool Enabled, string License, string CopyrightHolder, string? Tagline);

/// <summary>POST /api/projects/wizard 的载荷。Report 弱契约：null = 零栈（未激活）；否则激活报告对象
/// （status=activated|refused 等，消费端只读 status）。</summary>
public sealed record WizardResult(ProjectEntry? Project, JsonElement? Report);

/// <summary>POST /api/stacks 的 stack 节。Check 弱契约（stack.check 的 {verdict, summary{pass,warn,fail}}）。
/// engine-stack-market（D-SM-11.2）：落本地栈库，追加 source（'local'）/ location（'library'）/ version /
/// author（可空）——老服务端缺字段按 null/空防御。</summary>
public sealed record CreateStackResult(
    string Name,
    string? Dir,
    List<string>? Files,
    JsonElement Check,
    string? Source = null,
    string? Location = null,
    string? Version = null,
    string? Author = null);

/// <summary>GET /api/stack-market 的 source 节（仓库与基址）。</summary>
public sealed record StackMarketSource(string? Repo, string? Base);

/// <summary>GET /api/stack-market 的一条广场条目（D-SM-11.3 / §3.1）：tier=official|community；
/// installed/installedVersion/updateAvailable/compatible 由服务端结合本地库与 min_engine 判定。</summary>
public sealed record StackMarketItem(
    string Name,
    string? Title,
    string? Description,
    string? Author,
    string[]? Maintainers,
    string? Version,
    string? Tier,
    string? MinEngine,
    string? MinEngineVerdict,
    string[]? Layers,
    string[]? RequiresEnv,
    bool Installed,
    string? InstalledVersion,
    bool UpdateAvailable,
    bool Compatible,
    bool MinEngineWarning = false);

/// <summary>GET /api/stack-market 的载荷（fetchedAt = 索引取回时间）。</summary>
public sealed record StackMarketList(StackMarketSource? Source, string? FetchedAt, List<StackMarketItem>? Stacks);

/// <summary>广场栈详情 files 的一项（相对栈目录的路径 + 字节数）。</summary>
public sealed record StackMarketFile(string Path, long Size);

/// <summary>GET /api/stack-market/:name 的 stack 节（D-SM-11.3 / §3.1）。repoUrl = 栈仓该栈目录链接。</summary>
public sealed record StackMarketDetail(
    string Name,
    string? Title,
    string? Description,
    string? Author,
    string[]? Maintainers,
    string? Version,
    string? Tier,
    string? MinEngine,
    string? MinEngineVerdict,
    string[]? Layers,
    string[]? RequiresEnv,
    string? Path,
    string? RepoUrl,
    List<StackMarketFile>? Files,
    bool Installed,
    string? InstalledVersion,
    bool UpdateAvailable,
    bool Compatible,
    bool MinEngineWarning = false);

/// <summary>GET /api/stack-market/:name/file?path=&lt;rel&gt; 的 result（只读预览：markdown 带 html，raw 只给原文）。</summary>
public sealed record StackMarketFileContent(string? Path, string? Raw, string? Html, string? Kind);

/// <summary>POST /api/stack-market/install 的 result（D-SM-8.6 / §3.1）：status=installed|updated|already-installed；
/// from = 更新前版本（updated 时）；usedBy = 更新后仍在用它的项目（有则提示需同步）。</summary>
public sealed record StackInstallResult(
    string? Status,
    string? Name,
    string? Version,
    string? From = null,
    List<StackUsedBy>? UsedBy = null,
    string? Note = null,
    List<JsonElement>? Warnings = null);

public sealed partial class EngineApi
{
    // ---- 第五期端点（14-design-p5.md §3.1 S1–S5；命名沿 P1 风格 XxxAsync(…, CancellationToken ct = default)）----

    /// <summary>GET /api/stacks —— 栈清单 + 引擎信息 + 缺栈聚合（S1）。引擎不可用 503 直抛服务端短句。</summary>
    public async Task<StacksList> GetStacksAsync(CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, "api/stacks", null, ct);
        var root = doc.RootElement;
        var missing = root.TryGetProperty("missing", out var m) && m.ValueKind == JsonValueKind.Array
            ? Deserialize<List<StackMissing>>(m)
            : null;
        return new StacksList(
            Required<StacksEngine>(root, "engine"),
            Required<List<StackSummary>>(root, "stacks"),
            missing);
    }

    /// <summary>GET /api/stacks/{name} —— 栈详情（S2）。目录不存在 404「技术栈不存在：{name}」直抛；
    /// 名字不合路由正则的 404「无此路由」同归 404 分支（调用方按 StatusCode 分流不存在态）。</summary>
    public async Task<StackDetail> GetStackAsync(string name, CancellationToken ct = default)
    {
        // name 进 URL 前不转义：路由只认 [a-z0-9-]（列表/向导来的名字都过客户端校验）
        using var doc = await SendAsync(HttpMethod.Get, $"api/stacks/{name}", null, ct);
        return Required<StackDetail>(doc.RootElement, "stack");
    }

    /// <summary>GET /api/stacks/{name}/file?path={转义}&amp;raw=1 —— 栈文件内容（D-SM-11.5）：.md 渲染、.yaml/.json 只读原文；
    /// 不支持扩展名 400 短句、只读/不存在 403/404 直抛服务端短句。</summary>
    public async Task<StackFileContent> GetStackFileAsync(string name, string path, CancellationToken ct = default)
    {
        var query = $"path={Uri.EscapeDataString(path)}&raw=1";
        using var doc = await SendAsync(HttpMethod.Get, $"api/stacks/{name}/file?{query}", null, ct);
        return Required<StackFileContent>(doc.RootElement, "result");
    }

    /// <summary>PUT /api/stacks/{name}/file —— 保存本地自建栈的 .md（D-SM-11.5）：官方/社区 403、非 .md 400、
    /// 超过 512KB 400 直抛服务端短句。</summary>
    public async Task<StackFileSaved> SaveStackFileAsync(string name, string path, string content, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Put, $"api/stacks/{name}/file", new { path, content }, ct);
        return Required<StackFileSaved>(doc.RootElement, "result");
    }

    /// <summary>POST /api/stacks/{name}/remove {yes:true} —— 本地栈库真删（D-SM-9 / §3.1）。
    /// 业务拒绝（仍被项目引用）也是 HTTP 200：result.status=refused + projects[]，调用方按 status 分流。
    /// 缺确认/legacy 400、不存在 404、引擎不可用 503 直抛服务端短句。</summary>
    public async Task<StackRemoveResult> RemoveStackAsync(string name, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, $"api/stacks/{name}/remove", new { yes = true }, ct);
        return Required<StackRemoveResult>(doc.RootElement, "result");
    }

    /// <summary>GET /api/engine/catalog —— 引擎目录（S3，孵化向导选栈；本地栈库 + legacy）。清单读不出来时服务端仍 200、
    /// stacks 是空数组；引擎不可用 503 直抛。</summary>
    public async Task<EngineCatalog> GetEngineCatalogAsync(CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, "api/engine/catalog", null, ct);
        var root = doc.RootElement;
        var engine = Required<StacksEngine>(root, "engine");
        var stacks = Required<List<CatalogStack>>(root, "stacks");
        // gitUserName 顶层字段（D-OS-9）：字符串或 null；老服务端缺键按 null 防御
        var gitUserName = root.TryGetProperty("gitUserName", out var gn) && gn.ValueKind == JsonValueKind.String
            ? gn.GetString()
            : null;
        return new EngineCatalog(engine.Version, engine.Root, stacks, gitUserName);
    }

    /// <summary>POST /api/stacks —— 新建技术栈（S4）：落本地用户栈库骨架 + 即刻 check，不激活、不碰任何项目仓。
    /// E-STK 系 400 直抛服务端短句（E-STK-1 走 srv.stackScaffold.nameTaken，中英随服务端语言——原样显示）。</summary>
    public async Task<CreateStackResult> CreateStackAsync(string name, string title, IReadOnlyList<string> layers, IReadOnlyList<string> requiresEnv, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, "api/stacks", new { name, title, layers, requiresEnv }, ct);
        return Required<CreateStackResult>(doc.RootElement, "stack");
    }

    // ---- 技术栈广场端点（engine-stack-market D-SM-11.3 / §3.1；前缀 /api/stack-market 避让 /api/stacks/:name）----

    /// <summary>GET /api/stack-market[?refresh=1] —— 广场列表（D-SM-12.3）。服务端进程内缓存 60s，refresh=1 强制刷新；
    /// 502 网络/坏索引、503 引擎不可用直抛服务端短句。</summary>
    public async Task<StackMarketList> GetStackMarketAsync(bool refresh = false, CancellationToken ct = default)
    {
        var url = refresh ? "api/stack-market?refresh=1" : "api/stack-market";
        using var doc = await SendAsync(HttpMethod.Get, url, null, ct);
        var root = doc.RootElement;
        StackMarketSource? source = root.TryGetProperty("source", out var src) && src.ValueKind == JsonValueKind.Object
            ? Deserialize<StackMarketSource>(src)
            : null;
        var fetchedAt = root.TryGetProperty("fetchedAt", out var fa) && fa.ValueKind == JsonValueKind.String
            ? fa.GetString()
            : null;
        return new StackMarketList(source, fetchedAt, Required<List<StackMarketItem>>(root, "stacks"));
    }

    /// <summary>GET /api/stack-market/{name} —— 广场栈详情（D-SM-12.4）。广场无此栈 404 直抛；502/503 直抛服务端短句。</summary>
    public async Task<StackMarketDetail> GetStackMarketDetailAsync(string name, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, $"api/stack-market/{name}", null, ct);
        return Required<StackMarketDetail>(doc.RootElement, "stack");
    }

    /// <summary>GET /api/stack-market/{name}/file?path=&lt;rel&gt; —— 广场文件只读预览（D-SM-11.5）：服务端按 index
    /// 校验 size+sha256；404 无此栈/不在清单、502 预览失败/校验不符直抛服务端短句。</summary>
    public async Task<StackMarketFileContent> GetStackMarketFileAsync(string name, string relPath, CancellationToken ct = default)
    {
        var query = $"path={Uri.EscapeDataString(relPath)}";
        using var doc = await SendAsync(HttpMethod.Get, $"api/stack-market/{name}/file?{query}", null, ct);
        return Required<StackMarketFileContent>(doc.RootElement, "result");
    }

    /// <summary>POST /api/stack-market/install {name} —— 从栈仓下载到本地栈库（安装/更新由服务端按已装状态决定，
    /// D-SM-12.3 操作流）：400 同名自建栈/最低引擎版本、404 广场无此栈、502 下载/校验失败、503 直抛服务端短句。</summary>
    public async Task<StackInstallResult> InstallStackAsync(string name, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, "api/stack-market/install", new { name }, ct);
        return Required<StackInstallResult>(doc.RootElement, "result");
    }

    /// <summary>POST /api/projects/wizard —— 孵化（S5）：校验→骨架→git→激活→注册→记史。
    /// 六个字段发送前全部裁剪首尾空白（WizardSteps.vue:109-113 同语义）。E-WIZ 系 400 直抛服务端短句；
    /// 注意 E-WIZ-4「激活失败」一路的落盘副作用：仓已建、git 已 init，但没注册（服务端现状，如实呈现）。</summary>
    public async Task<WizardResult> RunWizardAsync(string name, string title, string parentDir, string idea, string note, IReadOnlyList<string> stacks, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, "api/projects/wizard", new
        {
            name = name.Trim(),
            title = title.Trim(),
            parentDir = parentDir.Trim(),
            idea = idea.Trim(),
            note = note.Trim(),
            stacks,
        }, ct);
        var root = doc.RootElement;
        var project = Required<ProjectEntry>(root, "project");
        // Report 照 ActivateAsync 的写法（EngineApi.cs）：有且是对象才 Clone()，否则 null；
        // 局部显式标 JsonElement?（三元无目标类型时 JsonElement 与 null 推不出共同类型 → CS0173）
        JsonElement? report = root.TryGetProperty("report", out var rep) && rep.ValueKind == JsonValueKind.Object ? rep.Clone() : null;
        return new WizardResult(project, report);
    }

    /// <summary>POST /api/projects/wizard 带开源参数（D-OS-8 / D-OS-22）：openSource 未启用（null 或
    /// Enabled=false）时与七参重载完全同形；启用时在六字段后追加 openSource:true、license、
    /// copyrightHolder、tagline（字段值照现有口径裁剪首尾空白）。</summary>
    public async Task<WizardResult> RunWizardAsync(string name, string title, string parentDir, string idea, string note, IReadOnlyList<string> stacks, WizardOpenSource? openSource, CancellationToken ct = default)
    {
        if (openSource is not { Enabled: true })
            return await RunWizardAsync(name, title, parentDir, idea, note, stacks, ct);
        using var doc = await SendAsync(HttpMethod.Post, "api/projects/wizard", new
        {
            name = name.Trim(),
            title = title.Trim(),
            parentDir = parentDir.Trim(),
            idea = idea.Trim(),
            note = note.Trim(),
            stacks,
            openSource = true,
            license = openSource.License.Trim(),
            copyrightHolder = openSource.CopyrightHolder.Trim(),
            tagline = (openSource.Tagline ?? "").Trim(),
        }, ct);
        var root = doc.RootElement;
        var project = Required<ProjectEntry>(root, "project");
        JsonElement? report = root.TryGetProperty("report", out var rep) && rep.ValueKind == JsonValueKind.Object ? rep.Clone() : null;
        return new WizardResult(project, report);
    }
}
