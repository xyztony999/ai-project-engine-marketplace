// 本机服务 HTTP 客户端（D-WN-3.1）：HttpClient + System.Net.Http.Json 直连 http://127.0.0.1:<port>/api/*。
// 桥已死（D-WN-1）：原生壳内直调，缺陷3 类跨进程消息面结构性消失。
// 错误口径：非 2xx 或载荷 {ok:false} → 抛 EngineApiException（携带服务端 error 中文短句——
// 服务端 i18n 是错误文案事实源，客户端不重造；UI 层直接呈现）。
// 第一期消费端点=roadmap §9（projects 清单/添加/删除、overview、settings GET/PUT、activate 幂等重放）。
// 第二期起按域分文件（D-WN-18.1）：项目域端点与 DTO 在 Infrastructure/EngineApi.Project.cs（partial），
// 本文件只留第一期方法与「统一发送与错误口径」；既有方法签名不动。
namespace EngineGuiWinUI;

using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

/// <summary>非 2xx、载荷 {ok:false}，或客户端自产的契约/参数错误（见 Local）。</summary>
public sealed class EngineApiException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    /// <summary>第二期新增（可选，既有调用方不受影响）：true = 这条错误是客户端自己产生的（响应非 JSON、
    /// 载荷与 DTO 不符、缺必填字段、参数非法），Message 不是服务端短句。详情页的错误呈现据此分流：
    /// 服务端短句原样显示；客户端自产的只把类型与原文记进日志，界面给通用句
    /// （11-design-p2.md §3.5「载荷契约异常 → 其它异常」）。缺省 false = 服务端短句。</summary>
    public bool Local { get; init; }
}

// ---- 服务端载荷 DTO（camelCase 对齐 server.js 输出；字段只增不删，历轮契约纪律） ----

/// <summary>GET/PUT /api/settings 的 settings 载荷（server.js engineInfo()，:80-100 实读形状）。
/// ok=false 表示引擎解析失败（error 为服务端短句）——HTTP 仍 200，UI 层按引擎不可用态处理。</summary>
public sealed record SettingsInfo(
    string? EngineRoot,
    string? DefaultParentDir,
    string? Theme,
    string? Lang,
    bool Onboarded,
    string? DefaultParentDirEffective,
    string? EffectiveRoot,
    string? EngineVersion,
    string? Source,
    bool Ok,
    string? Error,
    string? ModuleLayout = null)
{
    /// <summary>主题归一：dark（服务端默认）| light。</summary>
    public string ThemeOrDark => Theme == "light" ? "light" : "dark";
    /// <summary>语言归一：服务端三值缺省 auto。</summary>
    public string LangOrAuto => Lang is "zh-CN" or "en" ? Lang : "auto";
    /// <summary>功能模块显示形态归一：cards（服务端缺省）| list | board。</summary>
    public string ModuleLayoutOrCards => ModuleLayout is "list" or "board" ? ModuleLayout : "cards";
}

/// <summary>GET/POST /api/projects 的注册表条目（lib/registry.js：id=sha256(root)[:12]）。
/// OpenSource：开源手动标注（D-OS-3；true/false = 手动，null = 未标注走自动识别）。</summary>
public sealed record ProjectEntry(string Id, string Root, string Note, bool? OpenSource = null);

/// <summary>GET /api/overview 行（server.js :333-355：doctor 汇总 + 激活态 + 版本；不可读项目 error 短句）。
/// OpenSource（D-OS-5）：开源判定对象；错误行恒为 null，老服务端缺键时也是 null（消费端按可空防御）。
/// MissingStacks（engine-stack-market D-SM-11.2 / D-SM-14.1）：该行激活链引用的未安装技术栈名列表；
/// 不可读行/老服务端缺键时 null（消费端按空数组防御）。</summary>
public sealed record ProjectOverviewRow(
    string Id,
    string Root,
    string Note,
    string? EngineVersion,
    string? EngineVersionSource,
    string? Active,
    string[]? Stacks,
    DoctorSummary? Doctor,
    string? Error,
    OpenSourceInfo? OpenSource = null,
    string[]? MissingStacks = null)
{
    public bool IsError => Error != null;
}

/// <summary>doctor 判定行（core.doctor().summary 是计数对象 {pass,warn,fail}，不是字符串——
/// server.js :333-355 实读；2026-12-10 交付后真机实测曾因建成 string 致有项目即解析失败、列表全空白）。</summary>
public sealed record DoctorSummary(string Verdict, DoctorCounts? Summary);

/// <summary>doctor 汇总计数（pass/warn/fail 条数）。</summary>
public sealed record DoctorCounts(int Pass = 0, int Warn = 0, int Fail = 0);

public sealed partial class EngineApi
{
    private static readonly JsonSerializerOptions WebOpts = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public EngineApi()
    {
        // 本机回环服务不走任何代理：系统/环境变量代理（开发机上常见 http_proxy 等）不得介入 127.0.0.1 请求
        _http = new HttpClient(new HttpClientHandler { UseProxy = false })
        {
            BaseAddress = new Uri($"http://{ServerHost.Host}:{ServerHost.Port}/"),
            Timeout = TimeSpan.FromSeconds(30),
        };
    }

    // ---- 第一期端点（业务页面按需调用；骨架期 BootAsync 消费 GetSettingsAsync） ----

    /// <summary>GET /api/settings —— 引擎设置与当前生效引擎（source=auto|manual）。</summary>
    public async Task<SettingsInfo> GetSettingsAsync(CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, "api/settings", null, ct);
        return Required<SettingsInfo>(doc.RootElement, "settings");
    }

    /// <summary>PUT /api/settings —— 保留式写入（逐键提交：engineRoot/defaultParentDir/theme/onboarded/lang/moduleLayout）。</summary>
    public async Task<SettingsInfo> PutSettingsAsync(object patch, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Put, "api/settings", patch, ct);
        return Required<SettingsInfo>(doc.RootElement, "settings");
    }

    /// <summary>GET /api/projects —— 注册表清单。</summary>
    public async Task<List<ProjectEntry>> GetProjectsAsync(CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, "api/projects", null, ct);
        return Deserialize<List<ProjectEntry>>(doc.RootElement.GetProperty("projects")) ?? new List<ProjectEntry>();
    }

    /// <summary>POST /api/projects —— 添加已有项目（validateRoot 锚定；E-ROOT 系错误直抛服务端短句）。</summary>
    public async Task<ProjectEntry> AddProjectAsync(string root, string note = "", CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, "api/projects", new { root, note }, ct);
        return Deserialize<ProjectEntry>(doc.RootElement.GetProperty("project"))
               ?? throw new EngineApiException(L("Common.ApiMissingProject"), 500) { Local = true }; // 契约短句取串（P6 §4.5 #7）
    }

    /// <summary>POST /api/projects {root, note, openSource} —— 添加已有项目并带开源手动标注（D-OS-6）：
    /// openSource 为 true/false 存成手动标注，null = 不手动标注（走自动识别）。</summary>
    public async Task<ProjectEntry> AddProjectAsync(string root, string note, bool? openSource, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, "api/projects", new { root, note, openSource }, ct);
        return Deserialize<ProjectEntry>(doc.RootElement.GetProperty("project"))
               ?? throw new EngineApiException(L("Common.ApiMissingProject"), 500) { Local = true }; // 契约短句取串（P6 §4.5 #7）
    }

    /// <summary>DELETE /api/projects/{id} —— 从工作台移除（不影响项目文件夹本身）。</summary>
    public async Task<bool> RemoveProjectAsync(string id, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Delete, $"api/projects/{id}", null, ct);
        return doc.RootElement.TryGetProperty("removed", out var el) && el.ValueKind == JsonValueKind.True;
    }

    /// <summary>GET /api/overview —— 舰队总览（doctor+激活+版本；引擎不可用时服务端 5xx 直抛）。</summary>
    public async Task<List<ProjectOverviewRow>> GetOverviewAsync(CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, "api/overview", null, ct);
        return Deserialize<List<ProjectOverviewRow>>(doc.RootElement.GetProperty("projects")) ?? new List<ProjectOverviewRow>();
    }

    /// <summary>POST /api/projects/{id}/sync —— 重挂载副本（升级重放第一步；未激活项目 sync 失败属正常，
    /// 调用方静默——ListView.vue upgradeAll 同语义）。失败抛 EngineApiException 由调用方接。</summary>
    public async Task SyncAsync(string id, CancellationToken ct = default)
    {
        await SendAsync(HttpMethod.Post, $"api/projects/{id}/sync", null, ct);
    }

    /// <summary>POST /api/projects/{id}/activate —— 激活组合（幂等重放升级横幅用；business 可空 + 栈多选）。
    /// 返回 result 载荷（status=activated|refused；refused 时 reason 为门禁短句——server.js projectAction
    /// 包裹形状 {ok:true,result}，:184-197 实读）；无 result 字段返回 null。</summary>
    public async Task<JsonElement?> ActivateAsync(string id, object? business, IReadOnlyList<string>? stacks, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Post, $"api/projects/{id}/activate", new { business, stacks }, ct);
        return doc.RootElement.TryGetProperty("result", out var el) && el.ValueKind == JsonValueKind.Object ? el.Clone() : null;
    }

    // ---- 内部：统一发送与错误口径 ----

    private async Task<JsonDocument> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, path);
        if (body != null) req.Content = JsonContent.Create(body, options: WebOpts);
        using var res = await _http.SendAsync(req, ct);
        var text = await res.Content.ReadAsStringAsync(ct);
        using var doc = ParseOrThrow(text, (int)res.StatusCode);

        var root = doc.RootElement;
        var ok = root.TryGetProperty("ok", out var okEl) && okEl.ValueKind == JsonValueKind.True;
        if (!res.IsSuccessStatusCode || !ok)
        {
            var err = root.TryGetProperty("error", out var errEl) && errEl.ValueKind == JsonValueKind.String
                ? errEl.GetString()
                : null;
            // err 为空时这条「HTTP <码>」是客户端自产（服务端没给 error 串）——标 Local
            throw err == null
                ? new EngineApiException($"HTTP {(int)res.StatusCode}", (int)res.StatusCode) { Local = true }
                : new EngineApiException(err, (int)res.StatusCode);
        }
        // 所有权交给调用方：原文档在 using 中释放，深拷贝返回（JsonDocument.Clone 已自 .NET 7 移除）
        return JsonDocument.Parse(doc.RootElement.GetRawText());
    }

    private static JsonDocument ParseOrThrow(string text, int statusCode)
    {
        try { return JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text); }
        catch { throw new EngineApiException(L("Common.ApiNotJson", statusCode), statusCode) { Local = true }; } // 契约短句取串（P6 §4.5 #8）
    }

    private static T? Deserialize<T>(JsonElement el) where T : class
    {
        if (el.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array)) return null;
        try
        {
            return el.Deserialize<T>(WebOpts) ?? throw new EngineApiException(L("Common.ApiParseFailed", typeof(T).Name), 500) { Local = true }; // 契约短句取串（P6 §4.5 #9）
        }
        catch (JsonException je)
        {
            // 载荷形状与 DTO 不符：原始异常进日志留痕（含 JSON 路径定位），对外转成契约异常——
            // 不让 JsonException 的英文消息直达界面，也不让它被上层当成「未知异常」静默
            ServerHost.Log($"载荷解析失败 {typeof(T).Name}: {je.Message}");
            throw new EngineApiException(L("Common.ApiParseFailed", typeof(T).Name), 500) { Local = true }; // 契约短句取串（P6 §4.5 #9）
        }
    }

    /// <summary>必填载荷字段（成功响应内必有；缺失即契约异常）。</summary>
    private static T Required<T>(JsonElement root, string name) where T : class =>
        root.TryGetProperty(name, out var el)
            ? Deserialize<T>(el) ?? throw new EngineApiException(L("Common.ApiMissingField", name), 500) { Local = true }
            : throw new EngineApiException(L("Common.ApiMissingField", name), 500) { Local = true }; // 契约短句取串（P6 §4.5 #10）

    /// <summary>EngineApi 无页面基类的 S()：同一双语串表取值 + {n1}..{nN} 顺序替换（P6 D-P6-5 §4.5——
    /// 客户端自产契约短句不再硬编码中文；替换语义与 PageBase.S 一致）。</summary>
    private static string L(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
