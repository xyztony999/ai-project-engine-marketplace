// 技术栈列表页 VM（第五期，14-design-p5.md §4.1）：卡片集合 + 引擎版本尾注 + 态位数据投影。
// 行级小 VM 与页面 VM 同文件（D-WN-20.1）：StackCardVm（卡投影）与 UsedByVm（使用方行）。
// 芯片文本在 VM 构造时用 S() 生成（P1 既例 ProjectListViewModel.cs）；芯片样式复用 App.xaml 的
// ChipBorderStyle / ChipPlainStyle——与项目卡同一套芯片观感，不新增样式键。
// 使用方行用「数据条目 + 模板」（标签行 + 链接行两种形态互斥可见）而不是 UIElement 直挂——
// UIElement 条目 + NonVirtualizing 布局的 ItemsRepeater 重赋 ItemsSource 会 AccessViolation
//（23-impl-p4.md §5.2），数据条目 + 模板的重赋不受影响（README 布局约定）。
// Visibility（ParseErrorVis）与页面侧同属 Microsoft.UI.Xaml——本文件缺 using 曾致整工程编译失败（23-impl-p4.md §5.5）
using Microsoft.UI.Xaml;

namespace EngineGuiWinUI;

// ---- 带参导航状态对象（D-P5-1，D-WN-13.2 同族；P2 的 ProjectNavState 放法一致）----

/// <summary>栈详情页的导航状态：栈名。语言切换等无参重建时经 PageBase.CaptureState 回放。
/// public 与 ProjectNavState 一致——外壳的公开导航方法以它为参数（internal 会 CS0051）。</summary>
public sealed record StackNavState(string Name);

/// <summary>使用方行的一项：IsLabel=true 是首项文本（「使用：」/「暂无项目使用」），
/// 否则是进项目详情的链接（显示 = note 非空取 note 否则 root；提示 = root）。</summary>
public sealed class UsedByVm
{
    public bool IsLabel { get; }
    public string Text { get; }
    public string Root { get; }
    public string Id { get; }

    private UsedByVm(bool isLabel, string text, string root, string id)
    {
        IsLabel = isLabel;
        Text = text;
        Root = root;
        Id = id;
    }

    public static UsedByVm Label(string text) => new(true, text, "", "");
    public static UsedByVm Link(StackUsedBy u) =>
        new(false, string.IsNullOrEmpty(u.Note) ? u.Root : u.Note, u.Root ?? "", u.Id ?? "");

    /// <summary>卡上有没有可点的链接行（决定卡内这一行要不要渲染链接形态）。</summary>
    public bool IsLink => !IsLabel;

    /// <summary>模板投影：标签行可见 / 链接行可见（互斥）。</summary>
    public Visibility LabelVis => IsLabel ? Visibility.Visible : Visibility.Collapsed;
    public Visibility LinkVis => IsLink ? Visibility.Visible : Visibility.Collapsed;
}

/// <summary>技术栈卡投影：栈名 / 显示名 / 芯片行 / 使用方行 / 解析失败行。</summary>
public sealed class StackCardVm
{
    public string Name { get; }
    /// <summary>栈的显示名（清单 title；解析失败时为空串）。</summary>
    public string Title { get; }
    public IReadOnlyList<ChipVm> Chips { get; }
    public IReadOnlyList<UsedByVm> UsedByItems { get; }
    /// <summary>parseOk=false 时的错误行文本；正常为空串（该行折叠）。</summary>
    public string ParseErrorText { get; }

    public StackCardVm(StackSummary s)
    {
        Name = s.Name ?? "";
        Title = s.Title ?? "";
        Chips = BuildChips(s);
        var usedBy = s.UsedBy ?? new List<StackUsedBy>();
        UsedByItems = usedBy.Count > 0
            ? Prepend(UsedByVm.Label(S("PageStacks.UsedBy")), usedBy.Select(UsedByVm.Link))
            : new[] { UsedByVm.Label(S("PageStacks.NoUsedBy")) };
        ParseErrorText = s.ParseOk ? "" : S("PageStacks.ParseFailedPrefix") + (s.ParseError ?? "");
        OpenDetailTip = S("PageStacks.OpenDetail");
    }

    /// <summary>整卡悬停提示（PageStacks.OpenDetail「进入技术栈详情」）。</summary>
    public string OpenDetailTip { get; }

    public Visibility ParseErrorVis => ParseErrorText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>显示名为空（解析失败的目录）不渲染弱化副行。</summary>
    public Visibility TitleVis => Title.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    // 芯片：各分层 + env N（悬停提示=资产计数说明是给计数芯片的；分层/env 无提示）。
    // 栈卡与栈详情页头共用同一投影（D-WN-16「不抄第二份」——两处芯片文本逐字相同）
    public static IReadOnlyList<ChipVm> BuildChips(StackSummary s)
    {
        var chips = new List<ChipVm>();
        foreach (var layer in s.Layers ?? Array.Empty<string>())
            chips.Add(new ChipVm(layer, "ChipBorderStyle", "ChipPlainStyle"));
        chips.Add(new ChipVm(S("PageStacks.EnvChip", (s.RequiresEnv ?? Array.Empty<string>()).Length), "ChipBorderStyle", "ChipPlainStyle"));
        var a = s.Assets ?? new StackAssetCounts();
        chips.Add(new ChipVm(S("PageStacks.AssetCounts", a.Rules, a.Skills, a.Agents), "ChipBorderStyle", "ChipPlainStyle", S("PageStacks.AssetCountTip")));
        return chips;
    }

    private static IReadOnlyList<T> Prepend<T>(T head, IEnumerable<T> tail)
    {
        var list = new List<T> { head };
        list.AddRange(tail);
        return list;
    }

    // 取串（同文件 StacksViewModel 里的同名私有方法对兄弟类不可见——工程惯例是每个类型自带一份：
    // StatePanel.cs / FailureText.cs / PageBase.cs / DomainsSectionViewModel.cs 同款）
    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}

/// <summary>技术栈列表页 VM：数据投影只有卡片集合与引擎版本尾注两样；加载 / 空 / 失败三态由页面驱动
/// StatePanel（设计 §4.9）。页面无缓存、每次进入新实例自取（D-WN-15.1），不设刷新命令。</summary>
public sealed class StacksViewModel
{
    /// <summary>卡投影集合（清单到达后一次性赋给 ItemsRepeater）。</summary>
    public List<StackCardVm> Cards { get; private set; } = new();

    /// <summary>「· 引擎 {n1}」尾注；版本拿不到时为空串（Vue engine ? … : ''）。</summary>
    public string EngineVersionText { get; private set; } = "";

    /// <summary>清单行的卡投影（页头尾注同步）。空清单 = 空数组（空态由页面按 Count 判）。</summary>
    public void Fill(StacksList list)
    {
        var stacks = list.Stacks ?? new List<StackSummary>();
        Cards = stacks.Select(s => new StackCardVm(s)).ToList();
        EngineVersionText = string.IsNullOrEmpty(list.Engine?.Version) ? "" : S("PageStacks.EngineVersion", list.Engine!.Version);
    }

    /// <summary>清单里名为 name 的摘要（栈详情页头部复用同一投影来源；不存在 null）。</summary>
    public static StackSummary? Find(StacksList list, string name) =>
        (list.Stacks ?? new List<StackSummary>()).FirstOrDefault(s => s.Name == name);

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
