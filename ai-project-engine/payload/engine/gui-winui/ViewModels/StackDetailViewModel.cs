// 技术栈详情页 VM（第五期，14-design-p5.md §4.2）：栈资产文件分组 / 树数据 / 引导直达入口三个纯投影。
// 页面编排（双请求并行、注册、读写文件、链接策略）在本页 code-behind——形态同文档分区 DocsSection
//（界面装配在分区类、取数状态在 VM 的分工；栈详情页请求面小，编排就近）。
namespace EngineGuiWinUI;

/// <summary>栈资产文件的一个分组：组名 + 组内文件（保持 files 原序）。</summary>
public sealed record StackFileGroup(string Name, IReadOnlyList<string> Files);

/// <summary>资产文件分组 / 树 / 引导的纯函数（StackDetailView.vue:37-47、:112-118 逐函数平移）。
/// 组顺序 = 排序后的 files 里首次出现的顺序（服务端已排序；不保证 profile.yaml 靠前——agents 排在它前面）。</summary>
public static class StackFileProjection
{
    /// <summary>分组（StackDetailView.vue:38-47）：rel = 路径按 '/' 切开去掉前两段（profiles/&lt;name&gt;/）；
    /// rel 含 '/' → 组名是第一段，否则组名是字面量 profile。</summary>
    public static IReadOnlyList<StackFileGroup> Groups(IReadOnlyList<string> files)
    {
        var order = new List<string>();
        var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var f in files)
        {
            var segs = f.Split('/');
            var rel = segs.Length > 2 ? string.Join('/', segs[2..]) : "";
            var group = rel.Contains('/') ? rel.Split('/')[0] : "profile";
            if (!map.TryGetValue(group, out var list))
            {
                list = new List<string>();
                map[group] = list;
                order.Add(group);
            }
            list.Add(f);
        }
        return order.Select(g => new StackFileGroup(g, map[g])).ToList();
    }

    /// <summary>FileViewPane 的树数据（平铺节点）：组标题行 + 文件项行；文件项显示名 = 文件名（最后一段）、
    /// 完整路径 = files 里的整条相对路径。栈资产没有「节」这一层，不传节标题。</summary>
    public static List<FileTreeRow> TreeData(IReadOnlyList<string> files)
    {
        var rows = new List<FileTreeRow>();
        foreach (var group in Groups(files))
        {
            rows.Add(new FileTreeRow(FileTreeRowKind.Group, group.Name, "", false));
            foreach (var full in group.Files)
                rows.Add(new FileTreeRow(FileTreeRowKind.Item, FileName(full), full, false));
        }
        return rows;
    }

    /// <summary>引导面板直达入口（StackDetailView.vue:112-118）：每组取第一个文件，标签 = 文件名
    ///（最后一段），最多 6 个。</summary>
    public static IReadOnlyList<(string Full, string Label)> GuideEntries(IReadOnlyList<string> files) =>
        Groups(files)
            .Where(g => g.Files.Count > 0)
            .Select(g => (g.Files[0], FileName(g.Files[0])))
            .Take(6)
            .ToList();

    /// <summary>文件名（'/' 分隔路径的最后一段）。</summary>
    public static string FileName(string path)
    {
        var segs = path.Split('/');
        return segs.Length > 0 ? segs[^1] : path;
    }
}
