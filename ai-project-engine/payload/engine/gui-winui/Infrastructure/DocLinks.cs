// 文档相对链接解析（第三期跨期件，D-WN-16 纯逻辑平移清单 / 12-design-p3.md D-P3-5 第 7 条）：
// resolveDocHref 的逐行平移（DocsSection.vue:116-129）。静态纯函数，不依赖任何 UI 类型；
// 文档分区与 P5 的栈详情页共用这一份（「不抄第二份」）——返回项目根相对路径（与树 / doc?path= 同形），
// 越出项目根或解析为空返回 null（Vue 原样：越界 null、segs 为空也 null）。
namespace EngineGuiWinUI;

public static class DocLinks
{
    /// <summary>把 fromPath（当前文档的项目根相对路径）所在目录下的 href 解析成项目根相对路径。
    /// 先去掉 # 与 ? 之后的部分并做一次百分号解码（解码失败按原文）；「/」开头按项目根相对，
    /// 否则按当前文档所在目录；「..」越出项目根返回 null。</summary>
    public static string? Resolve(string fromPath, string href)
    {
        var p = href.Split('#')[0].Split('?')[0];
        try { p = Uri.UnescapeDataString(p); }
        catch { /* 非法转义按原文（JS try/catch 同语义） */ }
        if (p.Length == 0) return null;
        var segs = new List<string>();
        if (!p.StartsWith('/'))
        {
            var parts = fromPath.Split('/');
            for (var i = 0; i < parts.Length - 1; i++) segs.Add(parts[i]); // slice(0, -1)
        }
        foreach (var s in p.Split('/'))
        {
            if (s.Length == 0 || s == ".") continue;
            if (s == "..")
            {
                if (segs.Count == 0) return null; // 越出项目根
                segs.RemoveAt(segs.Count - 1);
            }
            else segs.Add(s);
        }
        return segs.Count > 0 ? string.Join("/", segs) : null;
    }
}
