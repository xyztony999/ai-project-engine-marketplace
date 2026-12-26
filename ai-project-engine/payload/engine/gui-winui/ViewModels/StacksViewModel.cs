// 技术栈列表页 VM（第五期 14-design-p5.md §4.1；engine-stack-market D-SM-12）：已安装段卡片集合 + 缺栈面板行
// + 广场段卡片集合与本地筛选纯函数 + 引擎版本尾注。
// 行级小 VM 与页面 VM 同文件（D-WN-20.1）：StackCardVm（已安装卡投影）/ MissingStackVm（缺栈行）/ UsedByVm /
// MarketCardVm（广场卡投影）。芯片文本在 VM 构造时用 S() 生成（P1 既例 ProjectListViewModel.cs）；
// 芯片样式复用 App.xaml 的 ChipBorderStyle / ChipPlainStyle——与项目卡同一套芯片观感，不新增样式键。
// 使用方行用「数据条目 + 模板」（标签行 + 链接行两种形态互斥可见）而不是 UIElement 直挂——
// UIElement 条目 + NonVirtualizing 布局的 ItemsRepeater 重赋 ItemsSource 会 AccessViolation
//（23-impl-p4.md §5.2），数据条目 + 模板的重赋不受影响（README 布局约定）。
// Visibility 与页面侧同属 Microsoft.UI.Xaml——本文件缺 using 曾致整工程编译失败（23-impl-p4.md §5.5）
using Microsoft.UI.Xaml;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EngineGuiWinUI;

// ---- 带参导航状态对象（D-P5-1，D-WN-13.2 同族；P2 的 ProjectNavState 放法一致）----

/// <summary>栈详情页的导航状态：栈名。语言切换等无参重建时经 PageBase.CaptureState 回放。
/// public 与 ProjectNavState 一致——外壳的公开导航方法以它为参数（internal 会 CS0051）。</summary>
public sealed record StackNavState(string Name);

/// <summary>技术栈页的导航状态（D-SM-12.1 / §3.3）：Market=true 直接落「技术栈广场」段
/// （项目详情「去技术栈广场」与广场详情返回链接都经它；默认 false = 已安装段）。
/// 语言切换等无参重建时经 CaptureState 回放当前段。</summary>
public sealed record StacksNavState(bool Market = false);

/// <summary>广场详情页的导航状态（D-SM-12.4 / §3.3）：栈名。</summary>
public sealed record StackMarketNavState(string Name);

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

    // 芯片（D-SM-12.2 固定顺序）：分层（按 layers 原序）→ env N → 资产计数 → 作者（author 非空才加）→
    // 版本 → 来源（官方/社区/本地自建/旧版内置）。栈卡与栈详情页头共用同一投影（D-WN-16「不抄第二份」——
    // 两处芯片文本逐字相同；P5-C4 按该精确序列断言）。
    public static IReadOnlyList<ChipVm> BuildChips(StackSummary s)
    {
        var chips = new List<ChipVm>();
        foreach (var layer in s.Layers ?? Array.Empty<string>())
            chips.Add(new ChipVm(layer, "ChipBorderStyle", "ChipPlainStyle"));
        chips.Add(new ChipVm(S("PageStacks.EnvChip", (s.RequiresEnv ?? Array.Empty<string>()).Length), "ChipBorderStyle", "ChipPlainStyle"));
        var a = s.Assets ?? new StackAssetCounts();
        chips.Add(new ChipVm(S("PageStacks.AssetCounts", a.Rules, a.Skills, a.Agents), "ChipBorderStyle", "ChipPlainStyle", S("PageStacks.AssetCountTip")));
        if (!string.IsNullOrEmpty(s.Author))
            chips.Add(new ChipVm(S("PageStacks.AuthorChip", s.Author), "ChipBorderStyle", "ChipPlainStyle"));
        if (!string.IsNullOrEmpty(s.Version))
            chips.Add(new ChipVm(S("PageStacks.VersionChip", s.Version), "ChipBorderStyle", "ChipPlainStyle"));
        var source = SourceText(s.Source);
        if (source.Length > 0)
            chips.Add(new ChipVm(source, "ChipBorderStyle", "ChipPlainStyle"));
        return chips;
    }

    /// <summary>来源芯片文本（D-SM-12.2 / §2.1）：official/community/local/legacy 四个取值，未知为空串（不加芯片）。</summary>
    public static string SourceText(string? source) => source switch
    {
        "official" => S("PageStacks.SourceOfficial"),
        "community" => S("PageStacks.SourceCommunity"),
        "local" => S("PageStacks.SourceLocal"),
        "legacy" => S("PageStacks.SourceLegacy"),
        _ => "",
    };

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

/// <summary>技术栈页已安装段「未安装的技术栈」面板的一行（D-SM-12.2 / D-SM-14.2）：文本 + 一键安装钮。</summary>
public sealed class MissingStackVm
{
    public string Name { get; }
    public string Text { get; }
    public string InstallText { get; }

    public MissingStackVm(StackMissing m)
    {
        Name = m.Name ?? "";
        Text = S("PageStacks.MissingRow", Name, m.Projects?.Count ?? 0);
        InstallText = S("PageStacks.MissingInstallBtn");
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}

/// <summary>技术栈广场卡投影（D-SM-12.3）：名称/标题/描述/芯片行（来源+层+版本+作者）+ 操作按钮状态。
/// 操作按钮文案随服务端字段（installed/updateAvailable/compatible）与本地 Busy 状态变化——
/// 安装/更新进行中禁用并显示「安装中…/更新中…」防重入（D-SM-12.3 状态机）。</summary>
public sealed partial class MarketCardVm : ObservableObject
{
    public string Name { get; }
    public string Title { get; }
    public string Description { get; }
    public string[] Layers { get; }
    /// <summary>本地筛选用的合并小写文本（name/title/description/author）。</summary>
    public string SearchText { get; }
    public IReadOnlyList<ChipVm> Chips { get; }
    /// <summary>整卡悬停提示（PageStacks.OpenDetail）。</summary>
    public string OpenDetailTip { get; }
    public bool Installed { get; }
    public bool UpdateAvailable { get; }
    public bool Compatible { get; }
    /// <summary>incompatible 时的提示文本（StackMarket.Incompatible 代最低引擎版本与当前版本）；否则空串。</summary>
    public string IncompatibleTip { get; }

    public MarketCardVm(StackMarketItem m, string? engineVersion)
    {
        Name = m.Name ?? "";
        Title = m.Title ?? "";
        Description = m.Description ?? "";
        Layers = m.Layers ?? Array.Empty<string>();
        Installed = m.Installed;
        UpdateAvailable = m.UpdateAvailable;
        Compatible = m.Compatible;
        SearchText = $"{Name}\n{Title}\n{Description}\n{m.Author ?? ""}";
        Chips = BuildChips(m);
        OpenDetailTip = S("PageStacks.OpenDetail");
        IncompatibleTip = Compatible ? "" : S("StackMarket.Incompatible", m.MinEngine ?? "", engineVersion ?? "");
    }

    public Visibility TitleVis => Title.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility DescVis => Description.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public object? ActionTipOrNull => IncompatibleTip.Length > 0 ? IncompatibleTip : null;

    /// <summary>安装/更新请求在途（按钮禁用 + 进行中文案，防重入）。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActionText))]
    [NotifyPropertyChangedFor(nameof(ActionEnabled))]
    public partial bool Busy { get; set; }

    public string ActionText => Busy
        ? (Installed ? S("PageStacks.Updating") : S("PageStacks.Installing"))
        : !Installed ? S("PageStacks.InstallBtn")
        : UpdateAvailable ? S("PageStacks.UpdateBtn")
        : S("PageStacks.InstalledChip");

    public bool ActionEnabled => !Busy && Compatible && (!Installed || UpdateAvailable);

    // 广场卡芯片（D-SM-12.3）：来源（官方/社区）+ 层 + 版本 vX + 作者（作者空不加）
    private static IReadOnlyList<ChipVm> BuildChips(StackMarketItem m)
    {
        var chips = new List<ChipVm>
        {
            new(m.Tier == "official" ? S("PageStacks.SourceOfficial") : S("PageStacks.SourceCommunity"), "ChipBorderStyle", "ChipPlainStyle"),
        };
        foreach (var layer in m.Layers ?? Array.Empty<string>())
            chips.Add(new ChipVm(layer, "ChipBorderStyle", "ChipPlainStyle"));
        if (!string.IsNullOrEmpty(m.Version))
            chips.Add(new ChipVm(S("PageStacks.VersionChip", m.Version), "ChipBorderStyle", "ChipPlainStyle"));
        if (!string.IsNullOrEmpty(m.Author))
            chips.Add(new ChipVm(S("PageStacks.AuthorChip", m.Author), "ChipBorderStyle", "ChipPlainStyle"));
        return chips;
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}

/// <summary>技术栈列表页 VM：数据投影只有已安装卡片集合、缺栈行、引擎版本尾注；加载 / 空 / 失败三态由页面驱动
/// StatePanel。页面无缓存、每次进入新实例自取（D-WN-15.1）。广场段的筛选是纯函数（D-SM-12.3）。</summary>
public sealed class StacksViewModel
{
    /// <summary>已安装卡投影集合（清单到达后一次性赋给 ItemsRepeater）。</summary>
    public List<StackCardVm> Cards { get; private set; } = new();

    /// <summary>缺栈面板行（GET /api/stacks 顶层 missing；非空才显示面板）。</summary>
    public List<MissingStackVm> MissingRows { get; private set; } = new();

    /// <summary>「· 引擎 {n1}」尾注；版本拿不到时为空串（Vue engine ? … : ''）。</summary>
    public string EngineVersionText { get; private set; } = "";

    /// <summary>原始引擎版本号（广场卡 min_engine 提示代入当前版本用）。</summary>
    public string EngineVersionRaw { get; private set; } = "";

    /// <summary>已安装段的空态文案（PageStacks.Empty，D-SM-15）。</summary>
    public string EmptyText => S("PageStacks.Empty");

    /// <summary>清单行的投影（页头尾注 / 缺栈行同步）。空清单 = 空数组（空态由页面按 Count 判）。</summary>
    public void Fill(StacksList list)
    {
        var stacks = list.Stacks ?? new List<StackSummary>();
        Cards = stacks.Select(s => new StackCardVm(s)).ToList();
        var missing = list.Missing ?? new List<StackMissing>();
        MissingRows = missing.Where(m => !string.IsNullOrEmpty(m.Name)).Select(m => new MissingStackVm(m)).ToList();
        EngineVersionRaw = list.Engine?.Version ?? "";
        EngineVersionText = string.IsNullOrEmpty(EngineVersionRaw) ? "" : S("PageStacks.EngineVersion", EngineVersionRaw);
    }

    /// <summary>清单里名为 name 的摘要（栈详情页头部复用同一投影来源；不存在 null）。</summary>
    public static StackSummary? Find(StacksList list, string name) =>
        (list.Stacks ?? new List<StackSummary>()).FirstOrDefault(s => s.Name == name);

    /// <summary>广场列表 → 卡片投影（页面每次拿到 GET /api/stack-market 后调）。</summary>
    public static List<MarketCardVm> BuildMarket(StackMarketList list, string? engineVersion) =>
        (list.Stacks ?? new List<StackMarketItem>()).Select(s => new MarketCardVm(s, engineVersion)).ToList();

    /// <summary>广场本地筛选纯函数（D-SM-12.3）：name/title/description/author 子串大小写不敏感匹配 +
    /// 层匹配（layer=null 表示全部层；任一层命中即可）。</summary>
    public static List<MarketCardVm> FilterMarket(IEnumerable<MarketCardVm> all, string? query, string? layer)
    {
        var q = (query ?? "").Trim();
        return all.Where(c =>
            (layer == null || c.Layers.Contains(layer, StringComparer.Ordinal))
            && (q.Length == 0 || c.SearchText.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    /// <summary>广场条目筛选用的层取值（D-SM-12.3：PageStacks.MarketLayerAll + backend/frontend 两个实际层值）。</summary>
    public static readonly string[] MarketLayers = { "backend", "frontend" };

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
