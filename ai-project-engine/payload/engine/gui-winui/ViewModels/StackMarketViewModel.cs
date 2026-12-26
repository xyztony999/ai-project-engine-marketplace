// 技术栈广场详情页的纯投影（engine-stack-market D-SM-12.4）：操作钮状态机、信息区拼接、文件树路径映射。
// 页面编排（加载/失败/404/文件预览/操作）在 StackMarketDetailPage code-behind——形态同 StackDetailPage。
namespace EngineGuiWinUI;

/// <summary>广场详情操作钮状态（D-SM-12.3 状态机）：Text 可见文案 / Enabled 可点 / Tip 悬停提示（null = 无）。</summary>
public sealed record MarketActionState(string Text, bool Enabled, string? Tip);

/// <summary>广场详情页纯投影。</summary>
public static class StackMarketProjection
{
    /// <summary>详情/卡片共用的操作钮状态：Busy → 安装中/更新中（禁用）；!Compatible → 状态文案 + 禁用 +
    /// StackMarket.Incompatible 提示；已装且最新 → PageStacks.InstalledChip 禁用；否则 Install/Update 可点。</summary>
    public static MarketActionState Action(bool installed, bool updateAvailable, bool compatible, bool busy, string? minEngine, string? engineVersion)
    {
        var text = busy
            ? (installed ? S("PageStacks.Updating") : S("PageStacks.Installing"))
            : !installed ? S("PageStacks.InstallBtn")
            : updateAvailable ? S("PageStacks.UpdateBtn")
            : S("PageStacks.InstalledChip");
        var tip = compatible ? null : S("StackMarket.Incompatible", minEngine ?? "", engineVersion ?? "");
        var enabled = !busy && compatible && (!installed || updateAvailable);
        return new MarketActionState(text, enabled, tip);
    }

    /// <summary>维护者行文本（非空才显示；「作者 · 维护者 N」的维护者列表用逗号连接）。</summary>
    public static string MaintainersText(IEnumerable<string>? maintainers) =>
        string.Join(", ", (maintainers ?? Array.Empty<string>()).Where(m => !string.IsNullOrWhiteSpace(m)));

    /// <summary>广场详情 files（相对栈目录路径）→ FileViewPane 树用的逻辑路径（profiles/&lt;name&gt;/&lt;rel&gt;），
    /// 复用 StackDetail 的 StackFileProjection（分组规则同源）。</summary>
    public static List<string> LogicalFiles(string name, IEnumerable<StackMarketFile>? files) =>
        (files ?? Array.Empty<StackMarketFile>())
            .Select(f => f.Path ?? "")
            .Where(p => p.Length > 0)
            .Select(p => "profiles/" + name + "/" + p.TrimStart('/'))
            .ToList();

    /// <summary>逻辑路径 → 广场文件端点要的相对路径（剥掉 profiles/&lt;name&gt;/ 前缀）。</summary>
    public static string RelPath(string name, string logicalPath)
    {
        var prefix = "profiles/" + name + "/";
        return logicalPath.StartsWith(prefix, StringComparison.Ordinal) ? logicalPath[prefix.Length..] : logicalPath;
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
