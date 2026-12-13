// 文档分区的取数与状态（第三期，12-design-p3.md D-P3-2 / D-P3-3 / D-P3-9；DocsSection.vue 的状态面对应物）。
// VM 只产数据与结果（取数、过期丢弃、错误分流、404 出口、总览行快照比对、树分组纯逻辑、可回放状态），
// 界面装配归 Views/Sections/DocsSection.xaml.cs——沿 ProjectDetailViewModel「VM 取数 + 页面装配」的分法。
// 过期响应丢弃（D-WN-15.6）：取树 / 打开文档 / 编辑读取 / 搜索 / 反链各带一个请求序号，返回时序号不是当前值
// 就丢掉不落 UI；分区卸载时全部作废（Alive=false）。
// 错误分流（D-P3-3 第 4 条，三类，其余原样显示服务端短句）：503 → 主文本 PageList.EngineDown、副文本=服务端短句
// （FailureText.Panel）；非服务端错误 → 读侧 Common.RequestFailed、保存 Docs.SaveFailed（原始异常写日志）；
// 404 → NotFound 标记，分区调 host.RequestRefresh 交给页面（自己不显示任何东西，D-P3-2 影响面）。
// 可回放状态（D-P3-2 第 7 条）：DocsSectionState(ActivePath, RefsOpen)。编辑框内容、搜索词与结果、滚动位置不回放。
namespace EngineGuiWinUI;

/// <summary>文档分区的可回放状态：当前文档路径 + 引用面板开合（页面重建时经 Init 的 restoredState 还原）。</summary>
public sealed record DocsSectionState(string ActivePath, bool RefsOpen);

/// <summary>一次取数的结果：Ok=成功（Value 可用）；NotFound=项目已被移除（404，分区交给页面处理）；
/// 失败时 ErrorText/SubText 是按三类分流好的界面文案（已由 FailureText/VM 记日志）。</summary>
public sealed record DocOutcome<T>(bool Ok, T? Value, bool NotFound, string ErrorText, string SubText)
    // 消费约定：Ok=true 时 Value 必非空（Success 工厂只收非空值）；消费点以 res.Value! 断言。
{
    public static DocOutcome<T> Success(T value) => new(true, value, false, "", "");
    public static DocOutcome<T> Gone() => new(false, default, true, "", "");
    public static DocOutcome<T> Failed(string errorText, string subText = "") => new(false, default, false, errorText, subText);
}

public sealed class DocsSectionViewModel
{
    private IDetailSectionHost? _host;
    private string _projectId = "";
    private volatile bool _alive = true;
    private int _treeSeq;
    private int _docSeq;
    private int _editSeq;
    private int _searchSeq;
    private int _refsSeq;

    /// <summary>当前文档路径（树高亮、「引用」钮出现、保存目标的依据）。
    /// set 供分区在发起打开前先落值（随后的 UI 更新都要用）；打开流程本身经 OpenDocAsync。</summary>
    public string ActivePath { get; set; } = "";

    /// <summary>引用面板是否展开（分区内部状态，可回放）。</summary>
    public bool RefsOpen { get; set; }

    public void Init(IDetailSectionHost host, string projectId, DocsSectionState? restored)
    {
        _host = host;
        _projectId = projectId ?? "";
        ActivePath = restored?.ActivePath ?? "";
        RefsOpen = restored?.RefsOpen ?? false;
        if (ActivePath.Length == 0) RefsOpen = false; // 没有当前文档时引用面板无意义（Vue 同款：v-if="showRefs && activeFile"）
    }

    /// <summary>分区卸载：在途结果一律作废；重新挂载（页面重建后的新实例不经过这里）由新 VM 承接。</summary>
    public void Dispose()
    {
        _alive = false;
        _treeSeq++; _docSeq++; _editSeq++; _searchSeq++; _refsSeq++;
    }

    public void Revive() => _alive = true;

    // ---- 总览行快照比对（D-P3-2 第 8 条）：只比较 Active 与 Stacks，与上次取树时相同就不做任何事 ----

    private (string Active, string Stacks)? _treeSnapshot;
    private bool _treeAttempted;

    /// <summary>要不要（重）取树：第一次拿到非空行必取；之后仅当 Active / Stacks 变了才重取（reason 一律忽略）。
    /// 快照在「发起取树」时记下——失败的树不在每次总览刷新时重试（Vue 取一次，原生同口径）。</summary>
    public bool TreeNeedsReload(ProjectOverviewRow row)
    {
        var key = (row.Active ?? "", row.Stacks == null ? "" : string.Join(",", row.Stacks));
        return !_treeAttempted || key != _treeSnapshot;
    }

    public void MarkTreeAttempted(ProjectOverviewRow row)
    {
        _treeAttempted = true;
        _treeSnapshot = (row.Active ?? "", row.Stacks == null ? "" : string.Join(",", row.Stacks));
    }

    // ---- 树分组（纯逻辑平移 DocsSection.vue:33-42 groups()：目录 → 文件列表，首次出现顺序；根目录文件不显示组）----

    public static List<FileTreeRow> BuildTreeData(List<DocTreeSection> sections)
    {
        var rows = new List<FileTreeRow>();
        foreach (var section in sections)
        {
            rows.Add(new FileTreeRow(FileTreeRowKind.Section, section.Title, "", false));
            // 分组：目录路径 → 文件列表（保持首次出现顺序——JS Map 的对应物用 索引字典 + 有序列表）
            var groups = new List<(string Dir, List<string> Files)>();
            var index = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var f in section.Files)
            {
                var parts = f.Split('/');
                var g = parts.Length > 1 ? string.Join('/', parts.Take(parts.Length - 1)) : "·";
                if (!index.TryGetValue(g, out var gi))
                {
                    gi = groups.Count;
                    index[g] = gi;
                    groups.Add((g, new List<string>()));
                }
                groups[gi].Files.Add(f);
            }
            foreach (var (dir, files) in groups)
            {
                if (dir != "·") rows.Add(new FileTreeRow(FileTreeRowKind.Group, dir, "", false)); // 根目录文件不显示组
                foreach (var f in files)
                    rows.Add(new FileTreeRow(FileTreeRowKind.Item, FileNameOf(f), f, false)); // 文件项只显示文件名
            }
        }
        return rows;
    }

    private static string FileNameOf(string path)
    {
        var slash = path.LastIndexOf('/');
        return slash >= 0 ? path[(slash + 1)..] : path;
    }

    // ---- 五个端点（各带请求序号 + Alive 判定；过期/作废结果返回 null，调用方直接放弃）----

    /// <summary>取文档树。</summary>
    public async Task<DocOutcome<List<DocTreeSection>>?> LoadTreeAsync()
    {
        var seq = ++_treeSeq;
        try
        {
            var tree = await Services.Api.GetDocTreeAsync(_projectId);
            if (!_alive || seq != _treeSeq) return null;
            return DocOutcome<List<DocTreeSection>>.Success(tree.Sections ?? new List<DocTreeSection>());
        }
        catch (Exception e)
        {
            return DocFailure<List<DocTreeSection>>(e, seq, _treeSeq, "文档树取数失败"); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    /// <summary>打开文档（GET doc?raw=1）：带文档序号——快速连点两篇，最后留在屏上的一定是最后点的那篇。</summary>
    public async Task<DocOutcome<DocRaw>?> OpenDocAsync(string path)
    {
        ActivePath = path;
        var seq = ++_docSeq;
        try
        {
            var raw = await Services.Api.GetDocRawAsync(_projectId, path);
            if (!_alive || seq != _docSeq) return null;
            return DocOutcome<DocRaw>.Success(raw);
        }
        catch (Exception e)
        {
            return DocFailure<DocRaw>(e, seq, _docSeq, $"文档读取失败（{path}）"); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    /// <summary>编辑前的重取（拿磁盘上的最新内容，Vue 同款；独立序号，不与打开文档互相打断）。</summary>
    public async Task<DocOutcome<DocRaw>?> FetchRawAsync(string path)
    {
        var seq = ++_editSeq;
        try
        {
            var raw = await Services.Api.GetDocRawAsync(_projectId, path);
            if (!_alive || seq != _editSeq) return null;
            return DocOutcome<DocRaw>.Success(raw);
        }
        catch (Exception e)
        {
            return DocFailure<DocRaw>(e, seq, _editSeq, $"编辑原文读取失败（{path}）"); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    /// <summary>保存（D-P3-9：缺省编码器发纯 ASCII 体；失败两路都在编辑框上方错误条，留在编辑态内容不丢）。</summary>
    public async Task<DocOutcome<DocSaved>?> SaveDocAsync(string path, string content)
    {
        try
        {
            var saved = await Services.Api.SaveDocAsync(_projectId, path, content);
            if (!_alive) return null;
            return DocOutcome<DocSaved>.Success(saved);
        }
        catch (EngineApiException ae) when (ae.Local == false && ae.StatusCode == 404)
        {
            return DocOutcome<DocSaved>.Gone(); // 期间项目被移除：交给页面（保存是写操作，同样 404 出口）
        }
        catch (EngineApiException ae)
        {
            // 服务端短句原样（E-DOC 系 400 等）；留痕与 FailureText.Rejected 同口径
            ServerHost.Log($"文档保存失败（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
            return DocOutcome<DocSaved>.Failed(ae.Message);
        }
        catch (Exception e)
        {
            // 连接被断（请求体超 1<<20 时服务端直接断开）、超时等：界面给「保存失败——修改还在编辑框里」（D-P3-9 第 2 条）
            FailureText.LogUnexpected(e, $"文档保存失败（{path}）"); // i18n-ignore: 诊断日志（不上屏）
            return DocOutcome<DocSaved>.Failed(LocalizationService.GetString("Docs.SaveFailed"));
        }
    }

    /// <summary>全文搜索（<2 字符调用方不发请求——Vue 同款的静默，D-P3-7 第 2 条）。</summary>
    public async Task<DocOutcome<SearchResult>?> SearchDocsAsync(string query)
    {
        var seq = ++_searchSeq;
        try
        {
            var result = await Services.Api.SearchDocsAsync(_projectId, query);
            if (!_alive || seq != _searchSeq) return null;
            return DocOutcome<SearchResult>.Success(result);
        }
        catch (Exception e)
        {
            return DocFailure<SearchResult>(e, seq, _searchSeq, $"搜索失败（{query}）"); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    /// <summary>引用反链（注意服务端 10 秒进程内缓存——保存后最多 10 秒内可能是旧值，如实呈现不掩盖，R-6）。</summary>
    public async Task<DocOutcome<DocRefs>?> LoadRefsAsync(string path)
    {
        var seq = ++_refsSeq;
        try
        {
            var refs = await Services.Api.GetRefsAsync(_projectId, path);
            if (!_alive || seq != _refsSeq) return null;
            return DocOutcome<DocRefs>.Success(refs);
        }
        catch (Exception e)
        {
            return DocFailure<DocRefs>(e, seq, _refsSeq, $"引用反链取数失败（{path}）"); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    /// <summary>读侧错误分流（D-P3-3 第 4 条）：过期/作废 → null（调用方静默放弃）；404 → Gone（分区调
    /// RequestRefresh 交给页面）；其余按 FailureText.Panel（503 → 引擎不可用 + 短句；服务端短句原样；
    /// 非服务端错误 → Common.RequestFailed，原始异常已记日志）。</summary>
    private DocOutcome<T>? DocFailure<T>(Exception e, int seq, int currentSeq, string where)
    {
        if (!_alive || seq != currentSeq) return null; // 过期/作废：调用方静默放弃
        if (e is EngineApiException { Local: false, StatusCode: 404 }) return DocOutcome<T>.Gone();
        var (text, sub) = FailureText.Panel(e, where);
        return DocOutcome<T>.Failed(text, sub);
    }
}
