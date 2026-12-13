// 弱契约 JSON 读取（第二期，D-WN-18.2 / 11-design-p2.md §3.4）：报告类载荷（doctor / check / activate /
// off / sync / fix 的 result）与历史条目不做强类型，一律 JsonElement + 容错读取。
// 统一口径：TryGetProperty + ValueKind 判别，缺键或类型不符按缺省值——对象 → 无、数组 → 空、
// 字符串 → null、数字 → 0——不抛。第一期的教训是强类型化多形态载荷：形状不符整体转成契约异常，
// 界面「有数据即空白」（02-impl-pages.md §10.1）；这里反过来，坏一个字段只坏那一处的显示。
// 真值判定按 JS 语义（ReportPanel.vue 的 `r.combo` / `r.updated !== undefined` 等）——Truthy。
namespace EngineGuiWinUI;

using System.Globalization;
using System.Text.Json;

internal static class JsonRead
{
    /// <summary>取对象属性；el 不是对象或没有这个键 → ValueKind.Undefined 的默认实例（不抛）。</summary>
    public static JsonElement Get(JsonElement el, string name) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(name, out var v) ? v : default;

    /// <summary>属性存在（任意类型，含 null）。对应 JS 的 `r.updated !== undefined`。</summary>
    public static bool Has(JsonElement el, string name) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(name, out _);

    /// <summary>字符串属性；缺失、null 或不是字符串 → null。对应 JS 读到 undefined / 非串。</summary>
    public static string? Str(JsonElement el, string name)
    {
        var v = Get(el, name);
        return v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    }

    /// <summary>字符串属性，缺失给 fallback。</summary>
    public static string StrOr(JsonElement el, string name, string fallback = "") => Str(el, name) ?? fallback;

    /// <summary>数值属性；缺失或不是数字 → 0。</summary>
    public static double Num(JsonElement el, string name)
    {
        var v = Get(el, name);
        return v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d) ? d : 0;
    }

    /// <summary>整数属性；缺失或不是数字 → 0。</summary>
    public static int Int(JsonElement el, string name) => (int)Num(el, name);

    /// <summary>布尔属性；缺失或不是布尔 → false。</summary>
    public static bool Bool(JsonElement el, string name) => Get(el, name).ValueKind == JsonValueKind.True;

    /// <summary>JS 真值：false、0、空串、null、缺失、NaN 为假，其余为真（JS 里空数组与空对象为真）。</summary>
    public static bool Truthy(JsonElement v) => v.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.Number => v.TryGetDouble(out var d) && d != 0 && !double.IsNaN(d),
        JsonValueKind.String => v.GetString() switch { null => false, var s => s.Length > 0 },
        JsonValueKind.Object or JsonValueKind.Array => true,
        _ => false, // False / Null / Undefined
    };

    /// <summary>属性的 JS 真值。</summary>
    public static bool Truthy(JsonElement el, string name) => Truthy(Get(el, name));

    /// <summary>数组属性的元素清单；缺失或不是数组 → 空表。</summary>
    public static List<JsonElement> Arr(JsonElement el, string name)
    {
        var v = Get(el, name);
        return v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().ToList() : new List<JsonElement>();
    }

    /// <summary>字符串数组属性；元素不是字符串的丢掉，缺失 → 空数组。</summary>
    public static string[] StrArr(JsonElement el, string name) =>
        Arr(el, name).Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "").ToArray();

    /// <summary>对象属性；缺失或不是对象 → null。</summary>
    public static JsonElement? Obj(JsonElement el, string name)
    {
        var v = Get(el, name);
        return v.ValueKind == JsonValueKind.Object ? v : null;
    }

    /// <summary>元素是不是 JSON 对象（非数组、非 null）——ReportPanel 形态判定第 1 步「r 不是对象」用。</summary>
    public static bool IsObject(JsonElement el) => el.ValueKind == JsonValueKind.Object;

    /// <summary>JS 模板串里拼一个标量的结果（`${r.updated}`、`${x}`）：字符串原文、数字按 JS 的样子、
    /// 布尔 true/false；null / 缺失 / 数组 / 对象给空串（调用处只拼标量）。</summary>
    public static string Show(JsonElement v)
    {
        switch (v.ValueKind)
        {
            case JsonValueKind.String: return v.GetString() ?? "";
            case JsonValueKind.Number:
                return v.TryGetInt32(out var i) ? i.ToString(CultureInfo.InvariantCulture)
                    : v.GetDouble().ToString("R", CultureInfo.InvariantCulture);
            case JsonValueKind.True: return "true";
            case JsonValueKind.False: return "false";
            default: return "";
        }
    }

    /// <summary>两格缩进的 JSON 文本，中文不转义成 \uXXXX（对齐 JS 的 JSON.stringify(x, null, 2)）。
    /// 缺省编码器会把非 ASCII 全部转义，所以必须显式 UnsafeRelaxedJsonEscaping；此处只用于显示。</summary>
    public static string Pretty(JsonElement v)
    {
        try
        {
            return JsonSerializer.Serialize(v, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        }
        catch (Exception e)
        {
            // 序列化显示文本失败不阻断页面：留痕并退回原文
            ServerHost.Log($"JSON 序列化失败（显示用）: [{e.GetType().Name}] {e.Message}");
            return v.ValueKind == JsonValueKind.Undefined ? "" : v.GetRawText();
        }
    }
}
