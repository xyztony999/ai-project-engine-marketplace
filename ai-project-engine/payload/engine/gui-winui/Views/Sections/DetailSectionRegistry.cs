// 分区登记表 + 分区契约（第二期，11-design-p2.md §1.6 / §1.7；跨期契约名 D-WN-14）。
// 详情页是一条可滚的长页：页头 → 由本登记表生成的分区列。堆叠次序 = 登记次序；锚点胶囊 = 「进锚点导航」
// 的条目按次序生成，胶囊文字取「胶囊键」。
//
// 后续期登记新分区的随动清单（11-design-p2.md §1.6）：
//   1. 登记行的两个键都填。分区标题与胶囊文字不同的（P4 的领域）必须另填胶囊键——只留标题键，胶囊就显示成分区标题。
//   2. 胶囊键由登记的这一期入串表（缺键时取串原样返回键名，页头会直接露出键名）。
//      P4 的 PageDetail.NavDomains、P3 的 Docs.Title 各归各期入表；P2 没有渲染点的键不提前入表。
//   3. 分区控件实现 IProjectSection；在这里加一条登记 + 一个分区控件即可，不碰页头与彼此。
//   4. 在自己的冒烟里加「胶囊名称 = 串表值、点它后本分区标题滚入视口」的断言（D-WN-19.5 随动规则第 ② 件）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

/// <summary>详情页分区契约（IProjectSection.Signature 定稿于 11-design-p2.md §1.7）。分区是带统一契约的独立控件
/// （UserControl）：只拿总览行、不拿页面 VM 的引用；分区之间零引用、零共享可变状态；自己取数、自己管四态、
/// 自己发消息；写操作成功经宿主上抛（RequestRefresh）。</summary>
public interface IProjectSection
{
    /// <summary>= DetailSectionRegistry.Items[].Id</summary>
    string SectionId { get; }

    /// <summary>锚点滚动的目标：分区标题；无标题给根元素。</summary>
    FrameworkElement? AnchorTarget { get; }

    /// <summary>装配：宿主、项目 id、重建回放用的分区内状态（CaptureState 的返回值；首次进入为 null）。</summary>
    void Init(IDetailSectionHost host, string projectId, object? restoredState);

    /// <summary>页面每次拿到 / 重拉总览后下发。reason：一般写操作发 Overview；off 成功发 ActivationOff
    /// （只有激活分区对它有反应——重新取 profiles 并复位选择；其余分区忽略）。</summary>
    void SetRow(ProjectOverviewRow? row, ProjectChange reason);

    /// <summary>可用于重建本分区的状态；页面收进 ProjectNavState.Sections。</summary>
    object? CaptureState();
}

/// <summary>详情页实现、分区经它发消息与上抛。</summary>
public interface IDetailSectionHost
{
    /// <summary>发消息到页面消息条（成功类调用时 autoClose: true，4 秒自动收；错误类手动关）。</summary>
    void ShowMsg(InfoBarSeverity severity, string text, bool autoClose = false);

    /// <summary>分区做了写操作 → 页面重拉总览 → SetRow(row, reason) 下发给页头与全部分区。</summary>
    void RequestRefresh(ProjectChange reason);
}

/// <summary>分区登记行。</summary>
/// <param name="Id">分区 id（pipeline / ops / activate / history / domains / docs）。</param>
/// <param name="TitleKey">分区标题键；可空（流水线条无标题）。</param>
/// <param name="PillKey">锚点胶囊上的文字键；缺省（null）= 标题键。</param>
/// <param name="ControlType">分区控件类型（实现 IProjectSection，无参构造）。</param>
/// <param name="InAnchorNav">是否进锚点导航。</param>
/// <param name="Phase">所属期（文档用途）。</param>
public sealed record DetailSectionItem(
    string Id,
    string? TitleKey,
    string? PillKey,
    Type ControlType,
    bool InAnchorNav,
    string Phase)
{
    /// <summary>胶囊实际取用的键：胶囊键，缺省回退标题键。</summary>
    public string? EffectivePillKey => PillKey ?? TitleKey;
}

/// <summary>详情页分区登记表——堆叠次序与锚点胶囊的单一事实源。</summary>
public static class DetailSectionRegistry
{
    /// <summary>登记表：堆叠次序 = 登记次序。</summary>
    public static readonly IReadOnlyList<DetailSectionItem> Items = new DetailSectionItem[]
    {
        new("pipeline", TitleKey: null, PillKey: null, typeof(PipelineBarSection), InAnchorNav: false, "P2"),
        // modules：功能模块（engine-gui-project-modules 00-decisions D-PM-8）。标题键 Modules.Title；
        // 不进锚点导航（用户确认按默认，00-decisions §3 Q4）。
        new("modules", "Modules.Title", PillKey: null, typeof(ModulesSection), InAnchorNav: false, "PM"),
        // domains：P4 领域视图（13-design-p4.md §3.1，登记在流水线条之后）。标题键 Domains.Title、胶囊键
        // PageDetail.NavDomains——两个键都由 P4 入表（只填标题键，胶囊就会显示成「领域视图」）。
        new("domains", "Domains.Title", "PageDetail.NavDomains", typeof(DomainsSection), InAnchorNav: true, "P4"),
        new("ops", "Ops.Title", "Ops.Title", typeof(OpsSection), InAnchorNav: true, "P2"),
        new("activate", "Activate.Title", "Report.BadgeActive", typeof(ActivateSection), InAnchorNav: true, "P2"),
        new("history", "History.Title", PillKey: null, typeof(HistorySection), InAnchorNav: false, "P2"),
        // docs：P3 文档分区（12-design-p3.md D-P3-2 第 2 条）——标题键 = 胶囊键 = Docs.Title（由 P3 入表）。
        new("docs", "Docs.Title", "Docs.Title", typeof(DocsSection), InAnchorNav: true, "P3"),
    };

    /// <summary>进锚点导航的分区（锚点胶囊按此次序生成）。</summary>
    public static IEnumerable<DetailSectionItem> AnchorNav => Items.Where(i => i.InAnchorNav);

    public static DetailSectionItem? Find(string id) => Items.FirstOrDefault(i => i.Id == id);

    /// <summary>按登记行实例化分区控件。</summary>
    public static IProjectSection Create(DetailSectionItem item) =>
        (IProjectSection)(Activator.CreateInstance(item.ControlType)
            ?? throw new InvalidOperationException($"分区控件无法实例化：{item.ControlType.Name}")); // i18n-ignore: 诊断日志（异常由 ProjectDetailPage 装配失败支留痕，界面显示 Common.RequestFailed）
}
