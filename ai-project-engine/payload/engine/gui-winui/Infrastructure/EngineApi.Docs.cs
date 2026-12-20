// 本机服务客户端·文档域（第三期，D-WN-18.1 / 12-design-p3.md §3 D-P3-3 / §5）：文档树、单篇原文（raw=1）、
// 保存、全文搜索、引用反链五个端点与各自的 DTO（强契约类型化 record——文档族载荷形状稳定，§1.2 有实跑样例）。
// EngineApi 为 partial——本文件只加方法与 DTO，EngineApi.cs / EngineApi.Project.cs 的既有成员不动（冻结规则 D-WN-16）。
// 统一口径同项目域（server.js projectAction 包裹）：成功 {ok:true,result}；失败 {ok:false,error} 带状态码
// （引擎不可用 503、项目未注册 404、E-DOC 系 400；读侧「只收 .md / 文件过大 / 搜索词太短」是无错误码的普通错误，落 500）。
// EngineApiException.Message 即服务端按当前语言给的短句，界面原样显示。
// 不消费：GET .../doc 不带 raw=1 的形态（html）、GET .../index-board（总体设计 D-WN-18.5）、/dc/api/*。
namespace EngineGuiWinUI;

using System.Net.Http;

// ---- 第三期 DTO（camelCase 对齐 server.js / lib/docs.js 输出；字段照 12-design-p3.md §5；消费端按可空防御，
// System.Text.Json 缺省不强制非空注解——JSON null 会原样落进非空属性，同 EngineApi.Project.cs 的口径） ----

/// <summary>GET .../docs 的 result（lib/docs.js:73-92）：active 是业务名（未激活空串），sections 是按
/// 当前语言拼好的节（标题 + 项目根相对路径列表；每节最多 800 个文件，超出的服务端静默截断）。</summary>
public sealed record DocTree(string? Active, List<DocTreeSection>? Sections);

/// <summary>文档树的一节（Title 是服务端显示串，客户端不重造；四种形态：项目文档（根目录）/
/// 「引擎手册（engine/）」/ 链内 profile（业务·激活）/ 链内 profile（技术栈））。</summary>
public sealed record DocTreeSection(string Title, List<string> Files);

/// <summary>GET .../doc?path=&amp;raw=1 的 result（lib/docs.js:119）：raw 是 Markdown 原文；title 是去掉
/// .md 的文件名；editable 是保存白名单判定（workspace/ knowledge/ profiles/ engine/design/ 前缀或 CLAUDE.md，
/// 扩展名 .md/.yaml）。不消费不带 raw=1 的形态（返回 html）。</summary>
public sealed record DocRaw(string? Path, string? Title, string Raw, bool Editable);

/// <summary>PUT .../doc 的 result（lib/docs.js:143）：成功后服务端记史 doc-edit。</summary>
public sealed record DocSaved(string? Path, int Bytes);

/// <summary>GET .../search?q= 的 result（lib/docs.js:195-204）：每文件只取首个命中，最多 100 条；
/// truncated 照实建模但不上屏（截断不提示，Vue 同款）。Line 从 1 起。</summary>
public sealed record SearchResult(string? Query, List<SearchHit>? Hits, bool Truncated);

/// <summary>一条搜索命中（Snippet 是命中行去首尾空白后截到 160 字符）。</summary>
public sealed record SearchHit(string Path, int Line, string? Snippet);

/// <summary>GET .../refs?path= 的 result（lib/doccenter.js:327-336）：两个列表都是项目根相对路径，
/// 顺序照服务端；注意服务端有 10 秒进程内反链缓存（12-design-p3.md §1.2 第 1 条，客户端绕不开）。</summary>
public sealed record DocRefs(string? Path, List<string>? Refs, List<string>? RefedBy);

public sealed partial class EngineApi
{
    // ---- 第三期端点（12-design-p3.md §5）----

    /// <summary>GET .../docs —— 文档树。</summary>
    public async Task<DocTree> GetDocTreeAsync(string id, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Get, $"api/projects/{ProjId(id)}/docs", null, ct);
        return Required<DocTree>(doc.RootElement, "result");
    }

    /// <summary>GET .../doc?path={转义}&amp;raw=1 —— 单篇 Markdown 原文（路径参数一律百分号编码：
    /// 树里会出现带空格、#、+、中文的文件名，实跑确认编码后可正确读取）。</summary>
    public async Task<DocRaw> GetDocRawAsync(string id, string path, CancellationToken ct = default)
    {
        var query = $"path={Uri.EscapeDataString(path)}&raw=1";
        using var doc = await SendAsync(HttpMethod.Get, $"api/projects/{ProjId(id)}/doc?{query}", null, ct);
        return Required<DocRaw>(doc.RootElement, "result");
    }

    /// <summary>PUT .../doc —— 保存。请求体经 JsonContent.Create + WebOpts：.NET 缺省编码器把非 ASCII
    /// 字符转义成 \uXXXX，请求体是纯 ASCII——服务端逐块解码请求体的缺陷（12-design-p3.md §1.2 第 3 条）
    /// 对纯 ASCII 体不成立，保存后回读逐字相等（D-P3-9；不做发送前的体积预检，超限由服务端 E-DOC-2 拒）。</summary>
    public async Task<DocSaved> SaveDocAsync(string id, string path, string content, CancellationToken ct = default)
    {
        using var doc = await SendAsync(HttpMethod.Put, $"api/projects/{ProjId(id)}/doc", new { path, content }, ct);
        return Required<DocSaved>(doc.RootElement, "result");
    }

    /// <summary>GET .../search?q={转义} —— 全文搜索（服务端要求 ≥2 字符；客户端 <2 不发请求，Vue 同款）。</summary>
    public async Task<SearchResult> SearchDocsAsync(string id, string query, CancellationToken ct = default)
    {
        var url = $"api/projects/{ProjId(id)}/search?q={Uri.EscapeDataString(query)}";
        using var doc = await SendAsync(HttpMethod.Get, url, null, ct);
        return Required<SearchResult>(doc.RootElement, "result");
    }

    /// <summary>GET .../refs?path={转义} —— 引用反链（.md 项目根相对路径）。</summary>
    public async Task<DocRefs> GetRefsAsync(string id, string path, CancellationToken ct = default)
    {
        var url = $"api/projects/{ProjId(id)}/refs?path={Uri.EscapeDataString(path)}";
        using var doc = await SendAsync(HttpMethod.Get, url, null, ct);
        return Required<DocRefs>(doc.RootElement, "result");
    }
}
