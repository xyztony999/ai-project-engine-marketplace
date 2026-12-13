// 领域分区的状态机与取数（第四期，13-design-p4.md §3.3 / §5 / §6.10；DomainsSection.vue 的状态面对应物）。
// VM 只产数据与结果（状态机、取数与过期丢弃、错误分流、激活签名比对、域/层/边投影、L2 纯逻辑），
// 界面装配归 Views/Sections/DomainsSection.xaml.cs——沿 P2/P3「VM 取数 + 页面装配」的分法。
// 状态机（§3.3）：Unloaded/Loading/Unreadable/Failed/Empty/Overview(L1)/Domain(L2)，只由四类事件驱动
// （宿主下发总览行、刷新钮、取数完成、用户钻取）；激活签名 = Active + Stacks 逗号拼接，签名变化静默重取
// （加载态不覆盖已有内容）；迟到响应丢弃（请求序号 + Alive，D-WN-15.6）；分区卸载取消在途请求并作废结果。
// 可回放状态（§3.4）：DomainsSectionState(DomainKey, ExpandedEntityName)——页面重建经 Init 的 restoredState 还原。
namespace EngineGuiWinUI;
using System.Text.RegularExpressions;
/// <summary>领域分区的可回放状态：DomainKey=null 表示 L1，否则是 domains 对象里的键；ExpandedEntityName 是当前展开的实体卡对象名。</summary>
public sealed record DomainsSectionState(string? DomainKey, string? ExpandedEntityName);
/// <summary>分区内状态（§3.3 的表）。</summary>
public enum DomainsViewState {
 Unloaded, Loading, Unreadable, Failed, Empty, Overview, Domain }
/// <summary>一个域的显示投影（§6.10 域清单/域卡副标/色相）：SubLabel/Tip 已本地化，Hue 供调色板取色。</summary>
public sealed record DomainVm(    int Index,    string Id,    string Name,    string Layer,    string Related,    string SubLabel,    string Tip,    int Hue,    Fishbone Fishbone,    DomainDetail? Detail);
/// <summary>一层（按域首次出现序归组）：CountText 层内域数 &gt; 1 才有（§6.3）。</summary>
public sealed record LayerVm(int Index, string Name, int Hue, IReadOnlyList<DomainVm> Items, string CountText);
/// <summary>一次取数的结果：Ok=成功（Value 可用）；失败时 ErrorText/SubText 已按 §5.4 分流好（503 → Domains.EngineDown +
/// 服务端短句；其余服务端拒绝 → 短句原样；其它异常 → Domains.LoadFailed，原始信息已记日志）。</summary>
public sealed record DomainsOutcome(bool Ok, FuncView? Value, string ErrorText, string SubText){
    public static DomainsOutcome Success(FuncView view) => new(true, view, "", "");
}
public sealed class DomainsSectionViewModel{
    /// <summary>SetRow 的处置（§3.3 第 2 条）：Initial=显示加载态重取；Silent=静默重取（内容不覆盖）；None=不动。</summary>    
public enum RowAction {
 None, Initial, Silent }
    private string _projectId = "";
    private volatile bool _alive = true;
    private int _seq;
    private CancellationTokenSource? _cts;
    private (string Active, string Stacks)? _signature;
    private string _rowActive = "";
    private string[] _rowStacks = Array.Empty<string>();
    private string? _restoredSel;
    private string? _restoredEnt;
    public DomainsViewState State {
 get;
 private set;
 }
 = DomainsViewState.Unloaded;
    /// <summary>L2 当前域（domains 键）；null = L1。</summary>    
public string? SelectedId {
 get;
 private set;
 }
    /// <summary>上次进入过的域（返回 L1 后选中描边，DomainsSection.vue 的 lastKey）。</summary>    
public string? LastSelId {
 get;
 private set;
 }
    /// <summary>当前展开的实体卡对象名（同一时刻一张，Vue entOpen 同语义）。</summary>    
public string? ExpandedEnt {
 get;
 private set;
 }
    /// <summary>刷新进行中（刷新钮禁用 + 「刷新中…」）。</summary>    
public bool Refreshing {
 get;
 private set;
 }
    /// <summary>取数成功过（Overview/Domain/Empty 三个状态都算——已有内容时刷新失败只发消息条，§3.3 第 5 条）。</summary>    
public bool HasContent {
 get;
 private set;
 }
    /// <summary>失败态文案（§5.4 分流结果）。</summary>    
public string FailedText {
 get;
 private set;
 }
 = "";
    public string FailedSub {
 get;
 private set;
 }
 = "";
    public IReadOnlyList<DomainVm> Domains {
 get;
 private set;
 }
 = Array.Empty<DomainVm>();
    public IReadOnlyList<LayerVm> Layers {
 get;
 private set;
 }
 = Array.Empty<LayerVm>();
    public IReadOnlyList<DepEdgeInput> Edges {
 get;
 private set;
 }
 = Array.Empty<DepEdgeInput>();
    /// <summary>空态键（§5.3：Active 非空或 Stacks 非空 → NoDocsActive，否则 NoDocsInactive；取自最近一次下发的总览行）。</summary>    
public string EmptyStateKey => _rowActive.Length > 0 || _rowStacks.Length > 0 ? "Domains.NoDocsActive" : "Domains.NoDocsInactive";
    public void Init(string projectId, DomainsSectionState? restored)    {
        _projectId = projectId ?? "";
        _restoredSel = restored?.DomainKey;
        _restoredEnt = restored?.ExpandedEntityName;
    }
    /// <summary>分区卸载：取消在途请求并作废结果；重新挂载由 Revive 恢复（页面重建后的新实例不经过这里）。</summary>    
public void Dispose()    {
        _alive = false;
        _seq++;
        Refreshing = false;
        try {
 _cts?.Cancel();
 }
 catch {
 /* 已释放的 CTS */
 }
    }
    public void Revive() => _alive = true;
    public DomainsSectionState CaptureState() => new(SelectedId, ExpandedEnt);
    // ---- 总览行：签名比对（§3.3 第 2 条） ----    
private static (string, string) SignatureOf(ProjectOverviewRow row) =>        (row.Active ?? "", row.Stacks == null ? "" : string.Join(",", row.Stacks));
    public RowAction NeedsReload(ProjectOverviewRow row)    {
        if (row.Id != _projectId)        {
            // 项目 id 变了：清空数据回到加载态重取（§3.3 第 2 条）
                ResetData();
                _projectId = row.Id;
return RowAction.Initial;
        }
        if (_signature == null) return RowAction.Initial;
 // 第一条总览行（或不可读恢复后）：加载态重取        
return SignatureOf(row) != _signature ? RowAction.Silent : RowAction.None;
    }
    /// <summary>发起取数时记快照（签名 + 空态判定的 Active/Stacks）。</summary>    
public void MarkAttempted(ProjectOverviewRow row)    {
        _signature = SignatureOf(row);
        _rowActive = row.Active ?? "";
        _rowStacks = row.Stacks ?? Array.Empty<string>();
    }
    /// <summary>不可读行（§3.3）：不发请求、在途作废、数据清空、刷新钮禁用（分区只显示 Domains.Unreadable）。</summary>    
public void NoteUnreadable()    {
        _seq++;
        try {
 _cts?.Cancel();
 }
        catch {
 /* 已释放的 CTS */
 }
        Refreshing = false;
        _signature = null;
        ResetData();
 // 恢复可读后要重取
     State = DomainsViewState.Unreadable;
     }    /// <summary>发起取数且尚无内容 → 显示加载态（已有内容不覆盖——静默重取的口径，§3.3 第 2 条）。</summary>    
public void NoteLoading()    {
        if (!HasContent) State = DomainsViewState.Loading;
    }
    /// <summary>无内容时取数失败 → 失败态（§3.3 的 Failed 行；失败短句已按 §5.4 分流好）。</summary>    
public void NoteFailed(string text, string sub)    {
        FailedText = text;
        FailedSub = sub;
        State = DomainsViewState.Failed;
    }
    private void ResetData()    {
        HasContent = false;
        SelectedId = null;
        LastSelId = null;
        ExpandedEnt = null;
        Domains = Array.Empty<DomainVm>();
        Layers = Array.Empty<LayerVm>();
        Edges = Array.Empty<DepEdgeInput>();
    }
    // ---- 取数（请求序号 + Alive 过期丢弃；卸载取消） ----    
public async Task<DomainsOutcome?> FetchAsync()    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var seq = ++_seq;
        var ct = _cts.Token;
        Refreshing = true;
        try        {
            var view = await Services.Api.GetFuncViewAsync(_projectId, ct);
            if (seq != _seq || !_alive) return null;
 // 迟到响应/已卸载：丢弃（D-WN-15.6）            
return DomainsOutcome.Success(view);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)        {
            return null;
        }
        catch (Exception e)        {
            if (seq != _seq || !_alive) return null;
            return FailOutcome(e);
        }
        finally        {
            if (seq == _seq) Refreshing = false;
        }
    }
    /// <summary>错误分流（§5.4）：503 → Domains.EngineDown + 服务端短句；其余服务端拒绝 → 短句原样；其它 → Domains.LoadFailed。</summary>        
private static DomainsOutcome FailOutcome(Exception e) =>
        e switch
        {
            EngineApiException { Local: false } ae when ae.StatusCode == 503
                => ServerLog("服务端拒绝（引擎不可用）", ae), // i18n-ignore: 诊断日志（不上屏）
            // 短句里有具体原因（如「缺少 engine-manifest.json…」），503 的主文本只进失败态面板、副文本是短句。
            // 第二臂（非 503 的服务端拒绝 → 短句原样，§5.4）曾被行内 // 注释整段吞掉（独立验收修复 6，与
            // L1 域卡/主干卡无色同根因）：404 等落到兜底臂、界面显示「加载失败」而非服务端短句——恢复为独立代码行。
            EngineApiException { Local: false } ae
                => ServerLog("服务端拒绝", ae), // i18n-ignore: 诊断日志（不上屏）
            EngineApiException { Local: true } le
                => ClientLog(le),
            _ => OtherLog(e),
        };
    private static DomainsOutcome ServerLog(string kind, EngineApiException ae)    {
        ServerHost.Log($"领域视图取数（{kind}）: [{ae.StatusCode}] {ae.Message}");
        return ae.StatusCode == 503            ? new DomainsOutcome(false, null, S("Domains.EngineDown"), ae.Message)            : new DomainsOutcome(false, null, ae.Message, "");
    }
    private static DomainsOutcome ClientLog(EngineApiException e)    {
        var stack = string.Join(" <- ", (e.StackTrace ?? "").Split('\n').Take(3).Select(l => l.Trim()));
        ServerHost.Log($"领域视图取数失败（客户端契约/参数）: [{e.GetType().FullName}] {e.Message} @ {stack}");
        return new DomainsOutcome(false, null, S("Domains.LoadFailed"), "");
    }
    private static DomainsOutcome OtherLog(Exception e)    {
        var stack = string.Join(" <- ", (e.StackTrace ?? "").Split('\n').Take(3).Select(l => l.Trim()));
        ServerHost.Log($"领域视图取数失败（异常）: [{e.GetType().FullName}] {e.Message} @ {stack}");
        return new DomainsOutcome(false, null, S("Domains.LoadFailed"), "");
    }
    // ---- 取数成功：数据投影 + 状态推进（§3.3 / §3.4） ----    
public void ApplyView(FuncView view)    {
        HasContent = true;
        if (view.Domains.Count == 0)        {
            State = DomainsViewState.Empty;
            SelectedId = null;
            ExpandedEnt = null;
            Domains = Array.Empty<DomainVm>();
            Layers = Array.Empty<LayerVm>();
            Edges = Array.Empty<DepEdgeInput>();
            return;
        }
        var restoredSel = _restoredSel;
        var restoredEnt = _restoredEnt;
        _restoredSel = null;
        _restoredEnt = null;
        Domains = BuildDomains(view);
        Layers = BuildLayers(Domains);
        Edges = BuildEdges(Domains);
        // 选择保持/回放：回放优先（DomainKey 仍存在 → 直接进 L2，不滚动、不当作用户点击），其次保留仍存在的当前选中，否则 L1
        string? sel = null;
if (restoredSel != null && Domains.Any(d => d.Id == restoredSel)) sel = restoredSel;
        else if (SelectedId != null && Domains.Any(d => d.Id == SelectedId)) sel = SelectedId;
        SelectedId = sel;
        if (sel != null)        {
            if (restoredSel != null) LastSelId = sel;
            if (restoredSel != null) LastSelId = sel; // 回放 = 刚在看这个域（选中描边）；刷新保持不动 lastSel（Vue 同语义）
            var detail = Domains.First(d => d.Id == sel).Detail;
            ExpandedEnt = restoredEnt != null && detail != null && detail.Objects.Any(o => o.Name == restoredEnt) ? restoredEnt : null;
            State = DomainsViewState.Domain;
        }
        else        {
            ExpandedEnt = null;
            State = DomainsViewState.Overview;
        }
    }
    // ---- 用户钻取（§3.2） ----    
public void Enter(string id)    {
        SelectedId = id;
        LastSelId = id;
        ExpandedEnt = null;
        State = DomainsViewState.Domain;
    }
    public void Back()    {
        SelectedId = null;
        ExpandedEnt = null;
        State = DomainsViewState.Overview;
    }
    /// <summary>展开/收起实体卡（同一时刻一张；可展开判定由分区做）。</summary>    
public void ToggleExpand(string name) => ExpandedEnt = ExpandedEnt == name ? null : name;
    public DomainVm? SelectedDomain => SelectedId == null ? null : Domains.FirstOrDefault(d => d.Id == SelectedId);
    /// <summary>L1 全景标题文本（n1=域数，n2=层数）。</summary>    
public string OverviewTitleText => S("Domains.OverviewTitle", Domains.Count, Layers.Count);
    // ---- 纯逻辑投影（§6.10，以 Vue 源为规范逐函数平移） ----    
/// <summary>域清单投影（DomainsSection.vue:68-79）：键序即域序；name 缺省用键；layer 空白归「业务域」；    /// 鱼骨缺失补空；详情挂接；每域色相 (210 + i×137.5) mod 360。</summary>    
private static List<DomainVm> BuildDomains(FuncView view)    {
        var list = new List<DomainVm>();
        foreach (var d in view.Domains)        {
            var i = list.Count;
            var sub = CardSub(d);
            // layer 空白归「业务域」（DomainsSection.vue:73：String(d.layer||'').trim() || 默认层；注释一直这么写、            // 代码漏了这一步——元素级冒烟 S14 抓到：极简域的 L2 层名与 L1 层框名都是空串，23-impl-p4.md §11.4）            
var layer = d.Layer.Trim();
            if (layer.Length == 0) layer = S("Domains.DefaultLayer");
            list.Add(new DomainVm(                i,                d.Key,                d.Name,                layer,                d.Related,                sub,                S("Domains.NodeTip", d.Name, sub),                DomainsPalette.HueOf(i),                d.Fishbone,                d.Detail));
        }
        return list;
    }
    /// <summary>域卡副标（:81-85）：有详情按对象数（可以是 0）；否则上排有卡按子功能数；否则主线卡数。</summary>    
private static string CardSub(DomainNode d)    {
        if (d.Detail != null) return S("Domains.NObjects", d.Detail.Objects.Count);
        var fb = d.Fishbone;
        return fb.UpperRibs.Count > 0 ? S("Domains.NSubfuncs", fb.UpperRibs.Count) : S("Domains.NSpine", fb.Spine.Count);
    }
    /// <summary>层分组（:88-98）：按域首次出现序归组；层色相按层名关键字。</summary>    
private static List<LayerVm> BuildLayers(IReadOnlyList<DomainVm> domains)    {
        var groups = new List<LayerVm>();
        var index = new Dictionary<string, LayerVm>(StringComparer.Ordinal);
        foreach (var d in domains)        {
            if (!index.TryGetValue(d.Layer, out var g))            {
                g = new LayerVm(groups.Count, d.Layer, DomainsPalette.LayerHueOf(d.Layer), new List<DomainVm>(), "");
                index[d.Layer] = g;
                groups.Add(g);
            }
            ((List<DomainVm>)g.Items).Add(d);
        }
        for (var i = 0; i < groups.Count; i++)        {
            var g = groups[i];
            groups[i] = g with {
 CountText = g.Items.Count > 1 ? S("Domains.NDomainsInLayer", g.Items.Count) : "" }
;
        }
        return groups;
    }
    /// <summary>关联拆段（:105）：按 、，, 拆、去空白、去空段。</summary>    
public static List<string> RelatedList(string related) =>        (related ?? "").Split(new[] { '、', '，', ',' }).Select(x => x.Trim()).Where(x => x.Length > 0).ToList(); // i18n-ignore: 数据解析（不上屏）

    /// <summary>去掉全角括号注记（含内容）。</summary>
    
public static string StripParens(string s) => Regex.Replace(s ?? "", "（[^）]*）", ""); // i18n-ignore: 数据解析（不上屏）
 // i18n-ignore: 数据解析（不上屏） /// <summary>域间边解析（:107-133；正则逐字平移）：注记含「被引用/被调用/被下发/被提供」四个词之一才是被动（反向虚线）——    /
// 别的「被 X」不算（如「被下单」是正向实线）；「全部」开头展开为其余各域；域名模糊匹配；去重键 = 起点、终点、线型。</summary>    
public static List<DepEdgeInput> BuildEdges(IReadOnlyList<DomainVm> domains)    {
        var edges = new List<DepEdgeInput>();
        if (domains.Count < 2) return edges;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        // Vue 以「域名」为去重键与端点，渲染时按名映射到首个同名域（idOf = findIndex）——这里先按名收边、再映射下标        
var nameEdges = new List<(string From, string To, bool Dashed)>();
        void Push(string from, string to, bool dashed)        {
            var key = $"{from}=>{to}:{(dashed ? 'd' : 's')}";
            if (from != to && seen.Add(key)) nameEdges.Add((from, to, dashed));
        }
        int IndexOfName(string name) => domains.FirstOrDefault(d => d.Name == name)?.Index ?? -1;
        DomainVm? Match(string t) => domains.FirstOrDefault(d =>            d.Name == t || d.Name.Contains(t, StringComparison.Ordinal) || t.Contains(StripParens(d.Name), StringComparison.Ordinal));
        foreach (var d in domains)        {
            foreach (var seg in RelatedList(d.Related))            {
                var note = Regex.Match(seg, "（([^）]*)）") is { Success: true } m ? m.Groups[1].Value : ""; // i18n-ignore: 数据解析（不上屏）
 // i18n-ignore: 数据解析（不上屏）                
var target = StripParens(seg).Trim();
                if (target.Length == 0) continue;
                var passive = note.Contains("被引用") || note.Contains("被调用") || note.Contains("被下发") || note.Contains("被提供"); // i18n-ignore: 数据解析（不上屏）
     if (target.StartsWith("全部", StringComparison.Ordinal)) // i18n-ignore: 数据解析（不上屏）
    {                    foreach (var other in domains)                    {                        if (other.Name != d.Name)                        {                            if (passive) Push(other.Name, d.Name, true);
    else Push(d.Name, other.Name, false);
}
                    }
                    continue;
                }
                var t = Match(target);
                if (t == null) continue;
                if (passive) Push(t.Name, d.Name, true);
                else Push(d.Name, t.Name, false);
            }
        }
        foreach (var (from, to, dashed) in nameEdges)        {
            var fi = IndexOfName(from);
            var ti = IndexOfName(to);
            if (fi >= 0 && ti >= 0 && fi != ti) edges.Add(new DepEdgeInput(fi, ti, dashed));
        }
        return edges;
    }
    /// <summary>面板 A 副标（:247-251）：职责（空则域名）· 表前缀（空则省略）· N 张表（0 省略），空段不出悬空的「 · 」。</summary>    
public static string DetailSub(DomainVm d)    {
        var det = d.Detail;
        if (det == null) return "";
        var parts = new List<string> {
 det.Description.Length > 0 ? det.Description : d.Name }
;
        if (det.TablePrefix.Length > 0) parts.Add(det.TablePrefix);
        if (det.TableCount > 0) parts.Add(S("Domains.NTables", det.TableCount));
        return string.Join(" · ", parts);
    }
    /// <summary>鱼骨按列归组（:256-269）：col 负数按 0（解析器已收）、≥ n 收拢到末列；spine 为空不该调用（分区先行判断）。</summary>    
public static (IReadOnlyList<IReadOnlyList<Rib>> Upper, IReadOnlyList<IReadOnlyList<Rib>> Lower) FishboneCols(DomainVm d)    {
        var n = Math.Max(1, d.Fishbone.Spine.Count);
        var upper = MakeCols(n);
        var lower = MakeCols(n);
        foreach (var r in d.Fishbone.UpperRibs) upper[Math.Min(r.Col, n - 1)].Add(r);
        foreach (var r in d.Fishbone.LowerRibs) lower[Math.Min(r.Col, n - 1)].Add(r);
        return (upper, lower);
    }
    private static List<Rib>[] MakeCols(int n)    {
        var cols = new List<Rib>[n];
        for (var i = 0; i < n; i++) cols[i] = new List<Rib>();
        return cols;
    }
    /// <summary>实体卡集合（:274-279）：type=aggregate 的全部对象；一个都没有则只取首对象。</summary>    
public static List<DomainObject> EntCards(DomainVm d)    {
        var objects = d.Detail?.Objects ?? new List<DomainObject>();
        if (objects.Count == 0) return new List<DomainObject>();
        var aggs = objects.Where(o => o.Type == "aggregate").ToList();
        return aggs.Count > 0 ? aggs : new List<DomainObject> {
 objects[0] }
;
    }
    /// <summary>下属对象（:282）：parent 等于本卡对象名且不是它自己。</summary>    
public static List<DomainObject> ChildrenOf(DomainVm d, DomainObject ent) =>        (d.Detail?.Objects ?? new List<DomainObject>()).Where(o => o.Parent == ent.Name && o.Name != ent.Name).ToList();
    /// <summary>可展开判定（:283）：有「关系 / 条件」之一，或有下属对象。</summary>    
public static bool HasDetail(DomainObject ent, IReadOnlyList<DomainObject> children) =>        ent.Relation.Length > 0 || ent.Condition.Length > 0 || children.Count > 0;
    /// <summary>主干名 → 实体卡下标（:289-293；按名找第一张同名卡，找不到 -1）。</summary>    
public static int EntIndexOf(DomainVm d, string name)    {
        var cards = EntCards(d);
        for (var i = 0; i < cards.Count; i++)            if (cards[i].Name == name) return i;
        return -1;
    }
    // 取串（VM 不继承 PageBase，本地实现同样的 {n1}..{n3} 顺序替换）    
private static string S(string key) => LocalizationService.GetString(key);
    private static string S(string key, params object?[] args)    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
