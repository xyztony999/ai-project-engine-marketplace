// 本机服务客户端·领域域（第四期，D-WN-18.1 / 13-design-p4.md §5）：唯一端点 GET /api/projects/{id}/funcview。
// 老契约 {domains, domainDetails}（lib/doccenter.js）——手编 doc-center.json 原样透传、无 schema 校验（弱契约），
// 所以按 D-P4-2 禁止 Deserialize<T> 强类型整个载荷：SendAsync 拿 result 的 JsonElement 深拷贝，
// FuncViewParser（纯函数）按 §5.3 的容错规则解析成全可缺省 DTO——任何形状不符都降级为缺省值并记日志，
// 绝不抛异常（Vue 对同样的数据只是显示退化，原生保持「不崩」）。
// 不消费：GET .../domains（快照契约，全客户端零消费，roadmap §5 与现状不符处已按 D-WN-18.5 对齐 funcview）。
namespace EngineGuiWinUI;
using System.Net.Http;
using System.Text.Json;
// ---- 第四期 DTO（§5.5：全部 record、全部字段有缺省值；键序即域序 → Domains 是有序列表） ----
/// <summary>funcview 解析结果（§5.2）。Domains 为空 = 空契约（未激活 / 孵化后未设计 / 形状垃圾）。</summary>
public sealed record FuncView(List<DomainNode> Domains, int ShapeWarnings){
    public static FuncView Empty {
 get;
 }
 = new(new List<DomainNode>(), 0);
}
/// <summary>一个域。Key 是 domains 对象里的键（回放状态的 DomainKey 用它）；Name 缺省用键。
/// Layer 已是缺省补齐后的层名（空白由分区 VM 用 Domains.DefaultLayer 补——串表取串不做在解析器里）。</summary>
public sealed record DomainNode(    string Key,    string Name,    string Layer,    string Related,    Fishbone Fishbone,    DomainDetail? Detail);
/// <summary>鱼骨契约：spine 主线卡 / upperRibs 上排子功能 / lowerRibs 下排支撑（生成器恒产出空 lowerRibs）。</summary>
public sealed record Fishbone(List<SpineStage> Spine, List<Rib> UpperRibs, List<Rib> LowerRibs){
    public static Fishbone Empty {
 get;
 }
 = new(new List<SpineStage>(), new List<Rib>(), new List<Rib>());
}
/// <summary>主线卡（code/name/desc 三个字段都按字符串读，缺省 ""）。</summary>
public sealed record SpineStage(string Code, string Name, string Desc);
/// <summary>肋卡。Col 原样保存（负数/越界由投影按列数收拢）；Cat 缺省 ""（base / platform / 其余）。</summary>
public sealed record Rib(string Code, string Name, string Desc, int Col, string Cat);
/// <summary>domainDetails[k]（可缺省——域无详情时 null）。AggregateRoot 原生不消费，不建模。</summary>
public sealed record DomainDetail(string Description, string TablePrefix, int TableCount, List<DomainObject> Objects){
    public static DomainDetail Empty {
 get;
 }
 = new("", "", 0, new List<DomainObject>());
}
/// <summary>领域对象。Type 归一为 aggregate/child/entity（非法值按 entity，§5.3）；Parent 缺省 null；
/// Parent 等于自身名、指向不存在名、成环等在图布局侧处理（DomainsGraphLayout / DomainsSectionViewModel）。</summary>
public sealed record DomainObject(string Name, string Table, string Type, string Relation, string? Parent, string Condition);
public sealed partial class EngineApi{
    // ---- 第四期端点（13-design-p4.md §5.1：只此一个） ----    
/// <summary>GET /api/projects/{id}/funcview —— 领域视图载荷（解析永不抛异常：形状垃圾降级为缺省值 + 日志）。    /
// 写副作用：首次访问可能由服务端在项目仓合成写回 profiles/&lt;激活&gt;/doc-center.json（lib/doccenter.js:591，    /
// 与 Vue 行为一致，13-design-p4.md §5.1 / A36）——如实呈现，不做任何客户端侧规避。</summary>    
public async Task<FuncView> GetFuncViewAsync(string id, CancellationToken ct = default)    {
        using var doc = await SendAsync(HttpMethod.Get, $"api/projects/{ProjId(id)}/funcview", null, ct);
        if (!doc.RootElement.TryGetProperty("result", out var result)) return FuncView.Empty;
        return FuncViewParser.Parse(result.Clone());
    }
}
/// <summary>funcview 弱契约容错解析（13-design-p4.md §5.3，纯函数——不依赖任何 UI 类型）。规则逐条：
/// result 非对象 → 空契约；domains/domainDetails 非对象 → {}；域值非对象 → 跳过；fishbone/spine/ribs 非数组 → 空；
/// 数组里非对象项跳过；type 非三合法值 → entity；数字字段接受数字字符串，解析失败按 0；
/// 只认 camelCase（服务端对手编文件原样透传不改键名）。每类形状问题合并记一条日志（类别 + 次数 + 首个 JSON 路径），
/// 绝不抛异常、绝不让整个分区进失败态。</summary>
public static class FuncViewParser{
    private sealed class Warn    {
        public int Count;
        public string? FirstPath;
    }
    private sealed class Warnings    {
        public readonly Dictionary<string, Warn> ByKind = new(StringComparer.Ordinal);
        public void Add(string kind, string path)        {
            if (!ByKind.TryGetValue(kind, out var w)) ByKind[kind] = w = new Warn();
            w.Count++;
            w.FirstPath ??= path;
        }
        public int Total => ByKind.Values.Sum(w => w.Count);
        public void Log(string where)        {
            if (ByKind.Count == 0) return;
            var detail = string.Join("；", ByKind.Select(kv => $"{kv.Key}×{kv.Value.Count}（首处 {kv.Value.FirstPath}）")); // i18n-ignore: 诊断日志（不上屏）
 ServerHost.Log($"{where}：载荷形状告警 {Total} 处——{detail}");
}
    }
    public static FuncView Parse(JsonElement result)    {
        var warn = new Warnings();
        if (result.ValueKind != JsonValueKind.Object)        {
            // result 不是对象（手编文件把 module-docs 写成字符串/数组等的实测形态）→ 空契约
            warn.Add("result 非对象", "$.result");  // i18n-ignore: 数据解析（不上屏）
warn.Log("领域视图 funcview");
return FuncView.Empty;
        }
        var domains = new List<DomainNode>();
        if (TryGet(result, "domains", out var ds) && ds.ValueKind == JsonValueKind.Object)        {
            DomainDetailsMap(result, warn, out var details);
            foreach (var d in ds.EnumerateObject())            {
                if (d.Value.ValueKind != JsonValueKind.Object)                {
                    warn.Add("域条目非对象（跳过）", $"$.domains.{d.Name}"); // i18n-ignore: 数据解析（不上屏）
continue;
                }
                domains.Add(ParseDomain(d.Name, d.Value, details, warn));
            }
        }
        else if (ds.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null))        {
            warn.Add("domains 非对象", "$.domains"); // i18n-ignore: 数据解析（不上屏）
}
        var view = new FuncView(domains, warn.Total);
        warn.Log("领域视图 funcview");
        return view;
    }
    // domainDetails：不是对象或缺值 → 该域无详情（§5.3）    
private static void DomainDetailsMap(JsonElement result, Warnings warn, out Dictionary<string, JsonElement> details)    {
        details = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (!TryGet(result, "domainDetails", out var dd)) return;
        if (dd.ValueKind != JsonValueKind.Object)        {
            if (dd.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined))                warn.Add("domainDetails 非对象", "$.domainDetails"); // i18n-ignore: 数据解析（不上屏）
return;
        }
        foreach (var p in dd.EnumerateObject())        {
            if (p.Value.ValueKind == JsonValueKind.Object) details[p.Name] = p.Value.Clone();
            else warn.Add("域详情条目非对象", $"$.domainDetails.{p.Name}"); // i18n-ignore: 数据解析（不上屏）
}
    }
    private static DomainNode ParseDomain(string key, JsonElement d, Dictionary<string, JsonElement> details, Warnings warn)    {
        var path = $"$.domains.{key}";
        var name = Str(d, "name") ?? "";
        var layer = Str(d, "layer") ?? "";
        var related = Str(d, "related") ?? "";
        var fishbone = Fishbone.Empty;
        if (TryGet(d, "fishbone", out var fb))        {
            if (fb.ValueKind == JsonValueKind.Object)                fishbone = new Fishbone(ParseStages(fb, "spine", path, warn), ParseRibs(fb, "upperRibs", path, warn), ParseRibs(fb, "lowerRibs", path, warn));
            else if (fb.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined))                warn.Add("fishbone 非对象", $"{path}.fishbone"); // i18n-ignore: 数据解析（不上屏）
}
        DomainDetail? detail = null;
        if (details.TryGetValue(key, out var dv)) detail = ParseDetail(dv, $"$.domainDetails.{key}", warn);
        return new DomainNode(key, name.Length > 0 ? name : key, layer, related, fishbone, detail);
    }
    private static List<SpineStage> ParseStages(JsonElement fb, string prop, string path, Warnings warn)    {
        var list = new List<SpineStage>();
        if (!TryGet(fb, prop, out var arr)) return list;
        if (arr.ValueKind != JsonValueKind.Array)        {
            warn.Add($"{prop} 非数组", $"{path}.{prop}"); // i18n-ignore: 数据解析（不上屏）
return list;
        }
        foreach (var item in arr.EnumerateArray())        {
            if (item.ValueKind != JsonValueKind.Object)            {
                warn.Add($"{prop} 项非对象（跳过）", $"{path}.{prop}[]"); // i18n-ignore: 数据解析（不上屏）
continue;
            }
            list.Add(new SpineStage(Str(item, "code") ?? "", Str(item, "name") ?? "", Str(item, "desc") ?? ""));
        }
        return list;
    }
    private static List<Rib> ParseRibs(JsonElement fb, string prop, string path, Warnings warn)    {
        var list = new List<Rib>();
        if (!TryGet(fb, prop, out var arr)) return list;
        if (arr.ValueKind != JsonValueKind.Array)        {
            warn.Add($"{prop} 非数组", $"{path}.{prop}"); // i18n-ignore: 数据解析（不上屏）
return list;
        }
        foreach (var item in arr.EnumerateArray())        {
            if (item.ValueKind != JsonValueKind.Object)            {
                warn.Add($"{prop} 项非对象（跳过）", $"{path}.{prop}[]"); // i18n-ignore: 数据解析（不上屏）
                continue;
            }
            // col：非数字 → 0；数字字符串接受（"12"）；负数按 0（越界收拢到末列由投影按列数做，§5.3）
            var col = Num(item, "col", warn, $"{path}.{prop}[]");
            list.Add(new Rib(Str(item, "code") ?? "", Str(item, "name") ?? "", Str(item, "desc") ?? "", Math.Max(0, col), Str(item, "cat") ?? ""));
        }
        return list;
    }
    private static DomainDetail ParseDetail(JsonElement dv, string path, Warnings warn)    {
        var objects = new List<DomainObject>();
        if (TryGet(dv, "objects", out var arr) && arr.ValueKind == JsonValueKind.Array)        {
            foreach (var item in arr.EnumerateArray())            {
                if (item.ValueKind != JsonValueKind.Object)                {
                    warn.Add("objects 项非对象（跳过）", $"{path}.objects[]"); // i18n-ignore: 数据解析（不上屏）
continue;
                }
                var type = (Str(item, "type") ?? "").Trim();
                if (type is not ("aggregate" or "child" or "entity"))                {
                    if (type.Length > 0) warn.Add("对象 type 非法值（按 entity）", $"{path}.objects[].type"); // i18n-ignore: 数据解析（不上屏）
 type = "entity";
}
                var parent = Str(item, "parent");
                if (parent is not null && parent.Length == 0) parent = null; // 空串等同缺省 null
                // 恢复期行界修复（26-impl-p6.md「冒烟与反向验证」§修复：objects.Add 曾被行注释吞掉 →
                // 全部域的 detail.Objects 为空 → 副标恒「0 对象」、对象清单/聚合根/实体卡全缺，S07/S09/S10-S12 等恰好红）
                objects.Add(new DomainObject(
                    Str(item, "name") ?? "",
                    Str(item, "table") ?? "",
                    type,
                    Str(item, "relation") ?? "",
                    parent,
                    Str(item, "condition") ?? ""));
            }
        }
        else if (TryGet(dv, "objects", out var bad) && bad.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined))        {
            warn.Add("objects 非数组", $"{path}.objects"); // i18n-ignore: 数据解析（不上屏）
}
        return new DomainDetail(            Str(dv, "description") ?? "",            Str(dv, "tablePrefix") ?? "",            Math.Max(0, Num(dv, "tableCount", warn, path)),            objects);
    }
    private static bool TryGet(JsonElement el, string name, out JsonElement value)    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(name, out value)) return true;
        value = default;
        return false;
    }
    // 字符串字段：非字符串 → null（调用方补缺省）；顶层只认 camelCase（TryGetProperty 大小写敏感即此语义）    
private static string? Str(JsonElement el, string name) =>        TryGet(el, name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    // 数字字段：数字直接取；数字字符串接受（"12"）；其它 → 0 + 告警    
private static int Num(JsonElement el, string name, Warnings warn, string path)    {
        if (!TryGet(el, name, out var v)) return 0;
        switch (v.ValueKind)        {
            case JsonValueKind.Number:                if (v.TryGetInt32(out var n)) return n;
                warn.Add($"{name} 非整数", path); // i18n-ignore: 数据解析（不上屏）
return 0;
            case JsonValueKind.String:                var s = v.GetString();
                if (int.TryParse(s, out var parsed)) return parsed;
                if (double.TryParse(s, out _)) warn.Add($"{name} 数字字符串不可解析为整数（按 0）", path); // i18n-ignore: 数据解析（不上屏）
 else warn.Add($"{name} 数字字符串非法（按 0）", path); // i18n-ignore: 数据解析（不上屏）
return 0;
            case JsonValueKind.Null or JsonValueKind.Undefined:                return 0;
            default:                warn.Add($"{name} 非数字", path); // i18n-ignore: 数据解析（不上屏）
return 0;
        }
    }
}
