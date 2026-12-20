// 本机服务客户端·技术栈域（第五期，D-WN-18.1 / 14-design-p5.md §3）：栈清单 / 栈详情 / 引擎目录 /
// 新建栈 / 孵化向导五个端点与各自的 DTO。强契约类型化 record；report / check 是弱契约（形态随命令变化）
// → JsonElement + TryGetProperty 容错读（消费端见 StacksPage / StackDetailPage / 两个向导）。
// EngineApi 为 partial——本文件只加方法与 DTO，EngineApi.cs / EngineApi.Project.cs / EngineApi.Docs.cs /
// EngineApi.Domains.cs 的既有成员不动（冻结规则 D-WN-16）。
// 统一口径同项目域（server.js sendJson）：成功 {ok:true,…}；失败 {ok:false,error} 带状态码——
// 五端点在引擎不可用时全部 503 同一句；栈详情 404 = 技术栈不存在；E-STK / E-WIZ 系 400。
// 不消费：POST /api/stacks 响应顶层的完整 check 报告（界面只用 stack.check 的 verdict / summary.warn）。
namespace EngineGuiWinUI;

using System.Net.Http;
using System.Text.Json;

// ---- 第五期 DTO（camelCase 对齐 server.js 输出；字段照 14-design-p5.md §3.9；消费端按可空防御，
// System.Text.Json 缺省不强制非空注解——JSON null 会原样落进非空属性，同 EngineApi.Project.cs 的口径） ----

/// <summary>栈资产计数（server.js stackSummaries :221-233：profiles/&lt;name&gt;/{rules,skills,agents} 下
/// 直接子项个数，文件与目录都算 1；缺省 0 防御）。</summary>
public sealed record StackAssetCounts(int Rules = 0, int Skills = 0, int Agents = 0);

/// <summary>栈的一个使用方（已注册项目激活态并集的元素；Note 可为空串，显示名 = note 非空取 note 否则 root）。</summary>
public sealed record StackUsedBy(string Id, string Root, string? Note);

/// <summary>GET /api/stacks 的一条栈摘要。ParseError 正常时 null；parseOk=false 的目录当前服务端产生不出
/// （stackSummaries 直接跳过清单解析失败的目录，14-design-p5.md §3.2）——字段照契约保留。</summary>
public sealed record StackSummary(
    string Name,
    string? Title,
    string[]? Layers,
    string[]? RequiresEnv,
    StackAssetCounts? Assets,
    List<StackUsedBy>? UsedBy,
    bool ParseOk,
    string? ParseError);

/// <summary>GET /api/stacks / GET /api/engine/catalog 的 engine 节。ProjectId 仅 /api/stacks 有——
/// 「根路径等于当前生效引擎根」的注册项 id，引擎目录未注册时 null（server.js :254-259）。</summary>
public sealed record StacksEngine(string? Version, string? Root, string? ProjectId);

/// <summary>GET /api/stacks 的载荷。</summary>
public sealed record StacksList(StacksEngine? Engine, List<StackSummary>? Stacks);

/// <summary>GET /api/stacks/{name} 的 stack 节。Manifest 是解析后的 profile.yaml 对象——弱契约
/// （不同栈键不同），目录存在但清单解析不了时 null；Files 是栈目录下递归收集的 .md/.yaml/.json
/// 相对引擎根的 '/' 分隔路径（已排序）。</summary>
public sealed record StackDetail(string Name, JsonElement? Manifest, List<string>? Files, List<StackUsedBy>? UsedBy, string? EngineProjectId);

/// <summary>GET /api/engine/catalog 的一条（只收解析成功且 type=techstack 的；templates 恒空，不建模）。</summary>
public sealed record CatalogStack(string Name, string? Title, string? Origin);

/// <summary>GET /api/engine/catalog 的载荷（Version/Root 取顶层 engine 节）。
/// GitUserName（D-OS-9）：本机 git 配置里的 user.name（读不到为 null），孵化向导的版权人默认值。</summary>
public sealed record EngineCatalog(string? Version, string? Root, List<CatalogStack>? Stacks, string? GitUserName = null);

/// <summary>孵化向导的开源载荷（D-OS-8 / D-OS-22）：Enabled=false 时请求体只有现有六字段；
/// Enabled=true 时追加 openSource:true 与 license / copyrightHolder / tagline 三字段。</summary>
public sealed record WizardOpenSource(bool Enabled, string License, string CopyrightHolder, string? Tagline);

/// <summary>POST /api/projects/wizard 的载荷。Report 弱契约：null = 零栈（未激活）；否则激活报告对象
/// （status=activated|refused 等，消费端只读 status）。</summary>
public sealed record WizardResult(ProjectEntry? Project, JsonElement? Report);

/// <summary>POST /api/stacks 的 stack 节。Check 弱契约（stack.check 的 {verdict, summary{pass,warn,fail}}）。</summary>
public sealed record CreateStackResult(string Name, string? Dir, List<string>? Files, JsonElement Check);

public sealed partial class EngineApi
{
    // ---- 第五期端点（14-design-p5.md §3.1 S1–S5；命名沿 P1 风格 XxxAsync(…, CancellationToken ct = default)）----

    /// <summary>GET /api/stacks —— 栈清单 + 引擎信息（S1）。引擎不可用 503 直抛服务端短句。</summary>
    public async Task<StacksList> GetStacksAsync(CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, "api/stacks", null, ct);
        var root = doc.RootElement;
        return new StacksList(
            Required<StacksEngine>(root, "engine"),
            Required<List<StackSummary>>(root, "stacks"));
    }

    /// <summary>GET /api/stacks/{name} —— 栈详情（S2）。目录不存在 404「技术栈不存在：{name}」直抛；
    /// 名字不合路由正则的 404「无此路由」同归 404 分支（调用方按 StatusCode 分流不存在态）。</summary>
    public async Task<StackDetail> GetStackAsync(string name, CancellationToken ct = default)
    {
        // name 进 URL 前不转义：路由只认 [a-z0-9-]（列表/向导来的名字都过客户端校验）
        using var doc = await SendAsync(HttpMethod.Get, $"api/stacks/{name}", null, ct);
        return Required<StackDetail>(doc.RootElement, "stack");
    }

    /// <summary>GET /api/engine/catalog —— 引擎目录（S3，孵化向导选栈）。清单读不出来时服务端仍 200、
    /// stacks 是空数组（server.js :489-496）；引擎不可用 503 直抛。</summary>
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

    /// <summary>POST /api/stacks —— 新建技术栈（S4）：只落骨架 + 即刻 check，不激活、不碰任何项目仓。
    /// E-STK 系 400 直抛服务端短句（E-STK-1 是服务端硬编码中文，未走 i18n——原样显示）。</summary>
    public async Task<CreateStackResult> CreateStackAsync(string name, string title, IReadOnlyList<string> layers, IReadOnlyList<string> requiresEnv, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, "api/stacks", new { name, title, layers, requiresEnv }, ct);
        return Required<CreateStackResult>(doc.RootElement, "stack");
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
        // Report 照 ActivateAsync 的写法（EngineApi.cs）：有且是对象才 Clone()，否则 null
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
