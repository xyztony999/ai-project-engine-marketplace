// 本机服务客户端·项目域（第二期，D-WN-18.1 / 11-design-p2.md §3.4）：详情页消费的项目类端点与 DTO。
// EngineApi 为 partial——本文件只放第二期新增的端点方法与 DTO，EngineApi.cs 的既有方法签名不动
// （冻结规则 D-WN-16：后来者只加不改）。
// 契约口径（D-WN-18.2）：
//   · 强契约用类型化 record——只给形状稳定、每次由现行代码现算的两份（profiles / pipeline）；
//   · 报告类（doctor / check / activate / off / sync / fix 的 result）与历史条目形态多、字段随命令变化，
//     一律 JsonElement 弱契约，读取经 Infrastructure/JsonRead.cs 容错取值（TryGetProperty + ValueKind 判别，
//     缺键或类型不符按缺省值，不抛）。强类型化它们会让形状不符整体转成契约异常——第一期把计数对象建成
//     字符串，结果是「有项目即整页空白」（02-impl-pages.md §10.1）。
// 统一口径（server.js projectAction，:184-202）：项目未注册 → 404；成功 → 200 {ok:true,result}；
// 失败 → {ok:false,error} 带状态码（引擎不可用 503）。EngineApiException.Message 即服务端短句，界面原样显示。
namespace EngineGuiWinUI;

using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

// ---- 第二期 DTO（camelCase 对齐 server.js 输出；字段只增不删；签名逐字取自 11-design-p2.md §3.4） ----
// 注：System.Text.Json 缺省不强制非空注解（JSON null 会原样落进非空属性），所以消费端一律按可空防御
// （?.、?? ""、?? 空）；DTO 签名保持设计原文，不为防御改契约面。

/// <summary>GET .../profiles 的 result（core.js listProfiles，:553-585 实读）。
/// <para>界面取数口径（ActivateSection.vue:19-20）：业务 = parseOk &amp;&amp; type=="business"；
/// 栈 = parseOk &amp;&amp; type=="techstack" &amp;&amp; selectableAsStack。</para>
/// engine-stack-market（D-SM-11.2 / D-SM-14.1）：顶层新增 missingStacks:[{name,why[]}]（激活链引用的未安装
/// 技术栈；老服务端缺键时 null，消费端按空数组防御）。</summary>
public sealed record ProfilesResult(ProfilesActivation Activation, List<ProfileItem> Profiles, List<MissingStack>? MissingStacks = null);

/// <summary>激活链引用的一个缺失技术栈（D-SM-14.1）：name + why（active|depends|mounts）。</summary>
public sealed record MissingStack(string Name, string[]? Why = null);

/// <summary>当前激活态（以 settings 为准）：active 是业务名，未激活是空串。</summary>
public sealed record ProfilesActivation(string Active, string[] Stacks);

/// <summary>一枚档案。type 解析失败时为 null；origin（D-SM-6 / §2.1）：project=项目仓，library=本地用户栈库，
/// engine=旧引擎根只读回退（兼容旧客户端的投影；location 区分 library|legacy）。</summary>
public sealed record ProfileItem(
    string Name,
    string? Type,
    string? Title,
    string[] Depends,
    bool Active,
    bool InStack,
    bool ParseOk,
    string? ParseError,
    string Origin,
    bool SelectableAsStack);

/// <summary>GET .../pipeline 的 result（lib/pipeline.js parsePipeline，:87-108 实读）。
/// current：阶段 id ｜ "delivered" ｜ null（null = 无索引或不可解析）；无索引时 stages 是空数组。
/// modules / moduleSummary 是 D-PM-4 追加的两个可空字段（老服务端响应缺字段 → null，界面整区收起）。</summary>
public sealed record PipelineResult(
    string? Current,
    string? NextCommand,
    List<PipelineStage> Stages,
    string? Reason,
    List<ModuleState>? Modules = null,
    ModuleSummary? ModuleSummary = null);

/// <summary>流水线的一个阶段（固定五段：design / gate1 / backend / frontend / gate2）。标题是服务端文案。</summary>
public sealed record PipelineStage(string Id, string Title, string Status, string Command);

/// <summary>INDEX modules 节的一项（D-PM-4 接口契约）：name / domain 可为 null；status 取三值之一；
/// counted / done 是服务端算好的段完成数；stages 固定五项（id 与顶层 stages 同组同序）。</summary>
public sealed record ModuleState(string? Name, string? Domain, string Status, int Counted, int Done, List<ModuleStage> Stages);

/// <summary>模块的一个段：status 为 null = 未声明或不适用（不计）。</summary>
public sealed record ModuleStage(string Id, string? Status);

/// <summary>模块汇总四数（服务端算好下发；降级时四个都是 0）。</summary>
public sealed record ModuleSummary(int Total, int Complete, int InProgress, int Pending);

/// <summary>开源判定（D-OS-5 / D-OS-7）：总览行的 openSource 对象与识别端点的 openSource 载荷同形。
/// Source：manual / license-file / package-json / null（没信号）；Detail：文件名 / license 原值 / null。</summary>
public sealed record OpenSourceInfo(bool IsOpen, string? Source, string? Detail);

public sealed partial class EngineApi
{
    // ---- 第二期端点（11-design-p2.md §3.2 端点表） ----

    /// <summary>POST .../{doctor|check|off|sync} 的动作白名单——方法内校验，不拿自由文本拼 URL。</summary>
    private static readonly HashSet<string> ProjectActionKinds = new(StringComparer.Ordinal) { "doctor", "check", "off", "sync" };

    /// <summary>项目 id 路由正则是 [0-9a-f]+（server.js）——拼 URL 前校验，异常输入不外发。</summary>
    private static string ProjId(string id) =>
        Regex.IsMatch(id, "^[0-9a-f]+$") ? id : throw new EngineApiException("非法的项目 id", 400) { Local = true }; // i18n-ignore: 诊断日志（不上屏）

    /// <summary>PATCH /api/projects/{id} {note} —— 改备注（调用方先 trim；空串 = 清除）。</summary>
    public async Task<ProjectEntry> PatchProjectNoteAsync(string id, string note, CancellationToken ct = default) =>
        await PatchProjectAsync(id, new { note }, ct);

    /// <summary>PATCH /api/projects/{id} {root} —— 改绑路径（服务端 validateRoot 锚定；只换 root 指针，
    /// id / note / addedAt 不变；新路径被别的注册项占用 → 400 短句）。</summary>
    public async Task<ProjectEntry> PatchProjectRootAsync(string id, string root, CancellationToken ct = default) =>
        await PatchProjectAsync(id, new { root }, ct);

    /// <summary>PATCH /api/projects/{id} {openSource} —— 开源手动标注（D-OS-6）：true/false 写入手动值，
    /// null 清除手动标注回到自动识别。走既有的 PATCH 路由扩键。</summary>
    public async Task<ProjectEntry> PatchProjectOpenSourceAsync(string id, bool? value, CancellationToken ct = default) =>
        await PatchProjectAsync(id, new { openSource = value }, ct);

    /// <summary>GET /api/projects/detect-open-source?root=… —— 给未登记路径做开源识别（D-OS-7）：
    /// 只读、不要求路径是引擎仓；路径进查询串前转义。失败（缺 root 等）直抛服务端短句。</summary>
    public async Task<OpenSourceInfo> DetectOpenSourceAsync(string root, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get,
            "api/projects/detect-open-source?root=" + Uri.EscapeDataString(root ?? ""), null, ct);
        return Required<OpenSourceInfo>(doc.RootElement, "openSource");
    }

    private async Task<ProjectEntry> PatchProjectAsync(string id, object body, CancellationToken ct)
    {
        using var doc = await SendAsync(HttpMethod.Patch, $"api/projects/{ProjId(id)}", body, ct);
        return Deserialize<ProjectEntry>(doc.RootElement.GetProperty("project"))
               ?? throw new EngineApiException(L("Common.ApiMissingField", "project"), 500) { Local = true }; // 契约短句取串（P6 §4.5——旧值即该键代入 project 的展开形）
    }

    /// <summary>GET .../profiles —— 激活区数据源（强类型；D-WN-18.5）。</summary>
    public async Task<ProfilesResult> GetProfilesAsync(string id, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, $"api/projects/{ProjId(id)}/profiles", null, ct);
        return Required<ProfilesResult>(doc.RootElement, "result");
    }

    /// <summary>GET .../pipeline —— 流水线驾驶舱（强类型）。</summary>
    public async Task<PipelineResult> GetPipelineAsync(string id, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, $"api/projects/{ProjId(id)}/pipeline", null, ct);
        return Required<PipelineResult>(doc.RootElement, "result");
    }

    /// <summary>POST .../{action} —— doctor / check / off / sync（只读检查与写操作各半，报告多形态）。
    /// 返回 result 原样（弱契约）。既有 SyncAsync 丢弃结果，不改它——需要报告的调用方用本方法。</summary>
    public async Task<JsonElement> PostProjectActionAsync(string id, string action, CancellationToken ct = default)
    {
        if (!ProjectActionKinds.Contains(action))
            throw new EngineApiException($"非法的项目动作：{action}", 400) { Local = true }; // i18n-ignore: 诊断日志（不上屏）
        using var doc = await SendAsync(HttpMethod.Post, $"api/projects/{ProjId(id)}/{action}", null, ct);
        return doc.RootElement.TryGetProperty("result", out var el) ? el.Clone() : default;
    }

    /// <summary>POST .../fix {code, payload:{key, value}} —— 白名单修复，返回 {fixed:{code,note}, report}
    /// （report 是修完后对「当前业务或首个栈」的 check 报告，弱契约）。只认 E-07 一个码。</summary>
    public async Task<JsonElement> FixAsync(string id, string code, string key, string value, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, $"api/projects/{ProjId(id)}/fix",
            new { code, payload = new { key, value } }, ct);
        return doc.RootElement.TryGetProperty("result", out var el) ? el.Clone() : default;
    }

    /// <summary>GET .../history?limit=n —— 操作历史，倒序数组（弱契约：落盘的旧行可能是更早的格式）。
    /// limit 缺省或非法 → 服务端给 50，夹在 1 ~ 200。</summary>
    public async Task<List<JsonElement>> GetHistoryAsync(string id, int limit, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, $"api/projects/{ProjId(id)}/history?limit={limit}", null, ct);
        if (!doc.RootElement.TryGetProperty("result", out var el) || el.ValueKind != JsonValueKind.Array)
            return new List<JsonElement>();
        return el.EnumerateArray().Select(x => x.Clone()).ToList();
    }
}
