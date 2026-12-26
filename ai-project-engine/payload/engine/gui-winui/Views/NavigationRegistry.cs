// 导航注册（骨架期交付面之一）：单一事实源登记页面——MainWindow 据此生成 NavigationView 页签与
// Frame 导航。加页=一条注册 + 一个 PageBase 子类；第五期「技术栈」页签、第二期详情页（非页签）零结构并入。
// 第二期（D-WN-13.1）：NavItem 增 OwnerTag（页签页填自己的 tag，非页签页填归属页签的 tag）——页签高亮
// 随「当前页的归属页签」同步；二级页带参导航（MainWindow.NavigateToProject(ProjectNavState)）。
namespace EngineGuiWinUI;

internal sealed record NavItem(string Tag, string TitleKey, Type PageType, bool IsTab, string OwnerTag, bool InPaneFooter = false)
{
    /// <summary>页签显示文案（串表当前语言）。非页签页不显示（BuildNavItems 只遍历 Tabs）。</summary>
    public string Title => LocalizationService.GetString(TitleKey);
}

internal static class NavigationRegistry
{
    public const string ProjectsTag = "projects";
    public const string SettingsTag = "settings";
    public const string AboutTag = "about";
    public const string AddTag = "add";
    /// <summary>项目详情页（非页签，归属「项目」页签；第二期已登记，列表卡点击即带 id 导航）。</summary>
    public const string ProjectTag = "project";
    /// <summary>技术栈页签与栈详情页（第五期，D-P5-1）：stacks 是第二个页签（插在「项目」之后），
    /// stack-detail 是它的二级页（不进页签栏，Frame 进入带参导航 NavigateToStack）。</summary>
    public const string StacksTag = "stacks";
    public const string StackDetailTag = "stack-detail";
    /// <summary>技术栈广场详情页（非页签，归属「技术栈」页签；engine-stack-market D-SM-12.4 / §3.3）。</summary>
    public const string StackMarketDetailTag = "stack-market-detail";

    /// <summary>导航注册表。「项目」必须保持第一条（Default => Items[0]）。
    /// 非页签页的 TitleKey 不显示，填归属页签的标题键即可。第五期把 stacks（页签）与 stack-detail（非页签）
    /// 登记进来：stacks 插在「项目」之后（D-P5-1 登记表）。
    /// 左侧窗格壳（2026-12-13，用户拍板方案 B）：设置/关于 InPaneFooter=true——进 NavigationView
    /// FooterMenuItems（Windows 应用的设置归宿），其余页签仍在主菜单区。</summary>
    public static readonly IReadOnlyList<NavItem> Items = new NavItem[]
    {
        new(ProjectsTag, "Shell.NavProjects", typeof(ProjectListPage), IsTab: true, OwnerTag: ProjectsTag),
        new(StacksTag,   "Shell.NavStacks",   typeof(StacksPage),      IsTab: true, OwnerTag: StacksTag),
        new(SettingsTag, "Shell.NavSettings", typeof(SettingsPage), IsTab: true, OwnerTag: SettingsTag, InPaneFooter: true),
        new(AboutTag,    "Shell.NavAbout",    typeof(AboutPage),    IsTab: true, OwnerTag: AboutTag, InPaneFooter: true),
        // 非页签页（归属「项目」页签）：添加项目（P1）、项目详情（P2）
        new(AddTag,      "PageAdd.Title",     typeof(AddProjectPage), IsTab: false, OwnerTag: ProjectsTag),
        new(ProjectTag,  "Shell.NavProjects", typeof(ProjectDetailPage), IsTab: false, OwnerTag: ProjectsTag),
        // 非页签页（归属「技术栈」页签）：栈详情（P5）、技术栈广场详情（engine-stack-market，末条）
        new(StackDetailTag, "Shell.NavStacks", typeof(StackDetailPage), IsTab: false, OwnerTag: StacksTag),
        new(StackMarketDetailTag, "Shell.NavStacks", typeof(StackMarketDetailPage), IsTab: false, OwnerTag: StacksTag),
    };

    public static NavItem? Find(string tag) => Items.FirstOrDefault(i => i.Tag == tag);

    /// <summary>页签页（MainWindow 据此生成 NavigationView 项）。</summary>
    public static IEnumerable<NavItem> Tabs => Items.Where(i => i.IsTab);

    /// <summary>默认页（项目列表）。</summary>
    public static NavItem Default => Items[0];

    /// <summary>某页面的归属页签 tag（页签页 = 自己）；未登记的页面返回 null（页签高亮不动）。</summary>
    public static string? OwnerTagOf(Type? pageType) =>
        pageType == null ? null : Items.FirstOrDefault(i => i.PageType == pageType)?.OwnerTag;
}
