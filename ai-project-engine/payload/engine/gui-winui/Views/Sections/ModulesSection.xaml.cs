// 功能模块分区（engine-gui-project-modules 00-decisions D-PM-8）：一个分区三种显示形态。
// 共用部分只写一次：取数 GET .../pipeline（D-PM-4 追加的 modules / moduleSummary）、四态（加载 / 空 / 读不到 / 出错）、
// 排序（进行中 → 未开始 → 已完成，稳定）、折叠（>10 个只显示前 10 个 + 展开全部）、汇总、随总览刷新重取、
// 老服务端（result.modules 不是数组 / 缺字段）整区收起、标题行右侧三态切换条。
// 三种形态：进度卡片（缺省，AdaptiveGridLayout 网格）｜ 清单表（系统 Expander 行，同一时刻只开一行）｜
// 状态看板（三列，列头真实计数，空列句 / 折叠句三选一，窄窗折成一列）。
// 形态切换只重排已有数据、不重取；形态事实源在 ShellViewModel.CurrentModuleLayout（设置页与标题行两处同步）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

/// <summary>模块卡上的一个进度格投影：悬停提示 + 四态样式之一（样式来自分区页内资源）。</summary>
public sealed class ModuleCellVm
{
    public string Tip { get; init; } = "";
    public Style Style { get; init; } = null!;
}

/// <summary>看板条目里的一个小点投影（不计的段 Collapsed，样式与字形由分区按状态选）。</summary>
public sealed class ModuleDotVm
{
    public Visibility Vis { get; init; }
    public Style Style { get; init; } = null!;
    public string Glyph { get; init; } = "";
}

/// <summary>形态 B 进度卡片的行投影（只读）。Index = 在当前可见清单里的行号。</summary>
public sealed class ModuleCardVm
{
    public int Index { get; init; }
    public string Name { get; init; } = "";
    public string? NameTip { get; init; }
    public string Domain { get; init; } = "";
    public Visibility DomainVis { get; init; }
    public ChipVm Status { get; init; } = new("", "ChipBorderStyle", "ChipPlainStyle");
    public ModuleCellVm[] Cells { get; init; } = Array.Empty<ModuleCellVm>();
    public string TrackName { get; init; } = "";
    public string SegCount { get; init; } = "";
    public Visibility SegCountVis { get; init; }
    public string Skipped { get; init; } = "";
    public Visibility SkippedVis { get; init; }
    public string AccessibleName { get; init; } = "";
}

/// <summary>形态 A 清单表的行投影（只读）。IsOpen = 该行是否展开（Index == 分区字段 _openIndex）。</summary>
public sealed class ModuleRowVm
{
    public int Index { get; init; }
    public bool IsOpen { get; init; }
    public string Name { get; init; } = "";
    public string? NameTip { get; init; }
    public string Domain { get; init; } = "";
    public Visibility DomainVis { get; init; }
    public ChipVm Status { get; init; } = new("", "ChipBorderStyle", "ChipPlainStyle");
    public string SegCount { get; init; } = "";
    public Visibility SegCountVis { get; init; }
    public string DetailLine { get; init; } = "";
    public string AccessibleName { get; init; } = "";
}

/// <summary>形态 C 看板的条目投影（只读）。不含域、不含不计入句（D-PM-9 取舍）。</summary>
public sealed class ModuleTileVm
{
    public int Index { get; init; }
    public string Name { get; init; } = "";
    public string? NameTip { get; init; }
    public ModuleDotVm[] Dots { get; init; } = Array.Empty<ModuleDotVm>();
    public string TrackName { get; init; } = "";
    public string SegCount { get; init; } = "";
    public Visibility SegCountVis { get; init; }
    public string AccessibleName { get; init; } = "";
}

public sealed partial class ModulesSection : UserControl, IProjectSection
{
    public string SectionId => "modules";
    public FrameworkElement? AnchorTarget => Box.TitleElement;

    private const int FoldLimit = 10;
    private const double BoardWideMinWidth = 720;
    private const string GlyphComplete = "\uE930";
    private const string GlyphProgress = "\uEA3B";
    private const string GlyphPending = "\uEA3A";

    private static readonly string[] CanonicalStageIds = { "design", "gate1", "backend", "frontend", "gate2" };

    private IDetailSectionHost? _host;
    private string _projectId = "";
    private PipelineResult? _pipe;          // 最近一次成功且 Modules != null 的 PipelineResult
    private List<ModuleState> _sorted = new();
    private bool _showAll;
    private bool _hasContent;
    private int _loadSeq;
    private bool _alive = true;
    private int _openIndex = -1;            // 清单表展开着的行号，-1 = 没有
    private bool _viewHooked;
    private bool _windowResizeHooked;
    private bool _boardWide = true;         // 缺省 true，与 XAML 的宽态一致
    private bool _boardApplyQueued;

    private readonly List<Button> _viewButtons = new();
    private TextBlock _summaryText = null!;

    public ModulesSection()
    {
        InitializeComponent();
        Box.Title = S("Modules.Title");
        State.Prefix = "Modules";
        BuildTools();
        ColInProgressTitle.Text = S("Modules.StatusInProgress");
        ColPendingTitle.Text = S("Modules.StatusPending");
        ColCompleteTitle.Text = S("Modules.StatusComplete");
        Board.SizeChanged += (_, _) => QueueBoardLayout();
        Loaded += OnSectionLoaded;
        Unloaded += OnSectionUnloaded;
    }

    public void Init(IDetailSectionHost host, string projectId, object? restoredState)
    {
        _host = host;
        _projectId = projectId ?? "";
    }

    // 每次拿到 / 重拉总览后都重取（不可读行也取——目录没了服务端返回 no-index）
    public void SetRow(ProjectOverviewRow? row, ProjectChange reason)
    {
        if (row == null) return;
        _ = LoadAsync();
    }

    public object? CaptureState() => null; // 没有需要回放的状态；重进分区回到折叠

    // ---- 生命周期：壳事件（形态联动）与窗口尺寸（看板窄窗折行）成对订阅 ----

    private void OnSectionLoaded(object sender, RoutedEventArgs e)
    {
        _alive = true;
        if (!_viewHooked)
        {
            Services.Shell.ModuleLayoutChanged += OnModuleLayoutChanged;
            _viewHooked = true;
        }
        if (!_windowResizeHooked && Services.Window != null)
        {
            Services.Window.SizeChanged += OnWindowSizeChanged;
            _windowResizeHooked = true;
            QueueBoardLayout();
        }
    }

    private void OnSectionUnloaded(object sender, RoutedEventArgs e)
    {
        _alive = false;
        _loadSeq++;
        if (_viewHooked)
        {
            Services.Shell.ModuleLayoutChanged -= OnModuleLayoutChanged;
            _viewHooked = false;
        }
        if (_windowResizeHooked && Services.Window != null)
        {
            Services.Window.SizeChanged -= OnWindowSizeChanged;
            _windowResizeHooked = false;
        }
    }

    // ---- 取数与四态 ----

    private async Task LoadAsync()
    {
        var seq = ++_loadSeq;
        _openIndex = -1;
        if (!_hasContent)
        {
            State.Load();
            ShowOnlyState();
        }
        try
        {
            var pipe = await Services.Api.GetPipelineAsync(_projectId);
            if (!_alive || seq != _loadSeq) return;
            Render(pipe);
        }
        catch (Exception e)
        {
            if (!_alive || seq != _loadSeq) return;
            if (_hasContent)
            {
                // 重取失败且已有内容：内容不动，只发错误消息条
                _host?.ShowMsg(InfoBarSeverity.Error, S("Modules.LoadFailed", FailureText.Short(e, "功能模块取数失败"))); // i18n-ignore: 诊断日志（不上屏）
            }
            else
            {
                // 首次失败：就地失败态，不发消息条（非服务端异常已由 FailureText 记日志）
                var (text, sub) = FailureText.Panel(e, "功能模块取数失败"); // i18n-ignore: 诊断日志（不上屏）
                ShowOnlyState();
                State.Fail(text, sub);
            }
        }
    }

    private void Render(PipelineResult pipe)
    {
        if (pipe.Modules == null)
        {
            // 老服务端（响应里没有 modules 字段 / 不是数组）：整区收起
            Visibility = Visibility.Collapsed;
            _pipe = null;
            _sorted = new List<ModuleState>();
            _hasContent = false;
            return;
        }
        Visibility = Visibility.Visible;
        _pipe = pipe;
        _sorted = pipe.Modules
            .Where(m => m != null)
            .OrderBy(ModuleOrder)
            .ToList();
        if (_sorted.Count == 0)
        {
            State.Empty(EmptyText(pipe.Reason));
            ShowOnlyState();
            _hasContent = false;
            return;
        }
        _hasContent = true;
        ApplyLayout();
    }

    private static int ModuleOrder(ModuleState m) => m.Status switch
    {
        "in_progress" => 0,
        "pending" => 1,
        "complete" => 2,
        _ => 3,
    };

    /// <summary>空态 / 读不到态的一句话（D-PM-3 / 8.1）：bad-yaml → 读不到（坏 YAML）；null / no-modules → 空；其余 → 读不到（无索引）。</summary>
    private static string EmptyText(string? reason) => reason switch
    {
        "bad-yaml" => S("Modules.Unreadable", S("Pipeline.BadYaml")),
        null or "no-modules" => S("Modules.Empty"),
        _ => S("Modules.Unreadable", S("Pipeline.NoIndex")),
    };

    /// <summary>只显示状态面板：三种形态容器、汇总、展开全部钮全部收起（标题行与切换条仍在）。</summary>
    private void ShowOnlyState()
    {
        Cards.Visibility = Visibility.Collapsed;
        List.Visibility = Visibility.Collapsed;
        Board.Visibility = Visibility.Collapsed;
        _summaryText.Visibility = Visibility.Collapsed;
        ShowAllBtn.Visibility = Visibility.Collapsed;
    }

    // ---- 三种形态共用的唯一出口 ----

    private void ApplyLayout()
    {
        if (_pipe == null) return;
        var layout = Services.Shell.CurrentModuleLayout;
        var showCards = layout == "cards";
        var showList = layout == "list";
        var showBoard = layout == "board";
        Cards.Visibility = showCards ? Visibility.Visible : Visibility.Collapsed;
        List.Visibility = showList ? Visibility.Visible : Visibility.Collapsed;
        Board.Visibility = showBoard ? Visibility.Visible : Visibility.Collapsed;

        var visible = _showAll ? _sorted.ToList() : _sorted.Take(FoldLimit).ToList();
        var slots = StageSlots(_pipe);
        if (showCards) Cards.ItemsSource = BuildCardVms(visible, slots);
        if (showList) List.ItemsSource = BuildRowVms(visible, slots);
        if (showBoard) ApplyBoard(visible, slots);

        var summary = _pipe.ModuleSummary;
        var total = summary?.Total ?? _sorted.Count;
        var complete = summary?.Complete ?? _sorted.Count(m => m.Status == "complete");
        var inProgress = summary?.InProgress ?? _sorted.Count(m => m.Status == "in_progress");
        var pending = summary?.Pending ?? _sorted.Count(m => m.Status == "pending");
        _summaryText.Text = S("Modules.Summary", total, complete, inProgress, pending);
        _summaryText.Visibility = Visibility.Visible;

        ShowAllBtn.Content = S("Modules.ShowAll", _sorted.Count);
        ShowAllBtn.Visibility = _sorted.Count > visible.Count ? Visibility.Visible : Visibility.Collapsed;
        State.State = PanelState.None;
    }

    // ---- 标题行切换条（汇总行 + 三个形态钮）----

    private Style ViewOnStyle => (Style)Resources["ModuleViewOnStyle"];
    private static Style QuietStyle => (Style)Application.Current.Resources["QuietButtonStyle"];

    private void BuildTools()
    {
        var panel = new AutomationStackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetAutomationId(panel, "ModulesViewSwitch");

        _summaryText = new TextBlock
        {
            Style = (Style)Application.Current.Resources["HintTextBlockStyle"],
            TextWrapping = TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetAutomationId(_summaryText, "ModulesSummary");
        panel.Children.Add(_summaryText);

        var quiet = QuietStyle;
        AddViewButton(panel, "cards", "Modules.LayoutCards", "ModulesViewCardsBtn", quiet);
        AddViewButton(panel, "list", "Modules.LayoutList", "ModulesViewListBtn", quiet);
        AddViewButton(panel, "board", "Modules.LayoutBoard", "ModulesViewBoardBtn", quiet);

        Box.Tools = panel;
        UpdateViewButtons();
    }

    private void AddViewButton(AutomationStackPanel panel, string layout, string labelKey, string id, Style quiet)
    {
        var btn = new Button
        {
            Style = quiet,
            Padding = new Thickness(8, 3, 8, 3),
            FontSize = 12,
            Content = S(labelKey),
            Tag = layout,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetAutomationId(btn, id);
        btn.Click += OnViewClick;
        _viewButtons.Add(btn);
        panel.Children.Add(btn);
    }

    private void UpdateViewButtons()
    {
        var current = Services.Shell.CurrentModuleLayout;
        foreach (var btn in _viewButtons)
        {
            var on = btn.Tag is string tag && tag == current;
            btn.Style = on ? ViewOnStyle : QuietStyle;
            AutomationProperties.SetItemStatus(btn, on ? "on" : "off");
        }
    }

    private void OnModuleLayoutChanged(object? sender, string layout)
    {
        UpdateViewButtons();
        // 不重取：_pipe、_showAll、_openIndex 原样复用（切回清单表时按 _openIndex 把原先那行重新翻开）
        if (_hasContent) ApplyLayout();
    }

    private void OnViewClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string view }) _ = SwitchViewAsync(view);
    }

    private async Task SwitchViewAsync(string view)
    {
        if (view == Services.Shell.CurrentModuleLayout) return;
        try
        {
            await Services.Shell.SetModuleLayoutAsync(view);
        }
        catch (Exception e)
        {
            // 失败时形态不变、两处选中态都不变，给一条错误消息
            _host?.ShowMsg(InfoBarSeverity.Error, S("Modules.LayoutSaveFailed", FailureText.Short(e, "功能模块形态保存失败"))); // i18n-ignore: 诊断日志（不上屏）
        }
    }

    private void OnShowAllClick(object sender, RoutedEventArgs e)
    {
        _showAll = true;
        ApplyLayout();
    }

    // ---- 清单表：同一时刻只有一行展开 ----

    // 行号取自 Expander 的 Tag（x:Bind Index）：带 x:DataType 的模板根没有 DataContext，不能按 DataContext 认行
    private void OnRowExpanding(object sender, ExpanderExpandingEventArgs e)
    {
        if (sender is not Expander { Tag: int index }) return;
        var previous = _openIndex;
        _openIndex = index;
        if (previous < 0 || previous == index) return;
        if (List.TryGetElement(previous) is Expander old && old.IsExpanded) // 未实现（不在视口里）时返回 null
        {
            try { old.IsExpanded = false; }
            catch (Exception ex) { ServerHost.Log($"功能模块行收起失败: [{ex.GetType().Name}] {ex.Message}"); }
        }
    }

    private void OnRowCollapsed(object sender, ExpanderCollapsedEventArgs e)
    {
        if (sender is not Expander { Tag: int index }) return;
        if (index == _openIndex) _openIndex = -1;
    }

    // ---- 看板：三列装配 ----

    private void ApplyBoard(List<ModuleState> visible, (string Id, string Title)[] slots)
    {
        var indexed = visible.Select((m, i) => (Module: m, Index: i)).ToList();
        ApplyColumn("in_progress", indexed, slots, ColInProgressCount, ColInProgressList, ColInProgressEmpty, ColInProgressFolded, "Modules.ColEmptyInProgress");
        ApplyColumn("pending", indexed, slots, ColPendingCount, ColPendingList, ColPendingEmpty, ColPendingFolded, "Modules.ColEmptyPending");
        ApplyColumn("complete", indexed, slots, ColCompleteCount, ColCompleteList, ColCompleteEmpty, ColCompleteFolded, "Modules.ColEmptyComplete");
    }

    private void ApplyColumn(
        string status,
        List<(ModuleState Module, int Index)> indexedVisible,
        (string Id, string Title)[] slots,
        TextBlock countText,
        ItemsRepeater list,
        TextBlock emptyText,
        TextBlock foldedText,
        string emptyKey)
    {
        var total = _sorted.Count(m => m.Status == status);
        countText.Text = total.ToString(); // 列头计数永远是该状态的真实数，与是否折叠无关
        var items = indexedVisible
            .Where(x => x.Module.Status == status)
            .Select(x => BuildTileVm(x.Module, x.Index, slots))
            .ToList();
        list.ItemsSource = items;
        if (items.Count > 0)
        {
            list.Visibility = Visibility.Visible;
            emptyText.Visibility = Visibility.Collapsed;
            foldedText.Visibility = Visibility.Collapsed;
            return;
        }
        list.Visibility = Visibility.Collapsed;
        if (total > 0)
        {
            // 被折叠截空：不是没有，是被折叠了——N = 该状态的真实个数（与列头计数同一个数）
            foldedText.Text = S("Modules.ColFolded", total);
            foldedText.Visibility = Visibility.Visible;
            emptyText.Visibility = Visibility.Collapsed;
        }
        else
        {
            // 真的是空列：说明「这里是没有，不是坏了」
            emptyText.Text = S(emptyKey);
            emptyText.Visibility = Visibility.Visible;
            foldedText.Visibility = Visibility.Collapsed;
        }
    }

    // ---- 看板窄窗折行（按看板自身宽度，变更推迟一拍）----

    private void OnWindowSizeChanged(object sender, WindowSizeChangedEventArgs args) => QueueBoardLayout();

    private void QueueBoardLayout()
    {
        if (_boardApplyQueued) return;
        _boardApplyQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            _boardApplyQueued = false;
            ApplyBoardLayout();
        });
    }

    private void ApplyBoardLayout()
    {
        var width = Board.ActualWidth;
        if (width <= 0) return; // 首次布局未完成
        var wide = width >= BoardWideMinWidth;
        if (wide == _boardWide) return;
        Border[] cols = { ColInProgress, ColPending, ColComplete };
        for (var i = 0; i < cols.Length; i++)
        {
            Grid.SetColumn(cols[i], wide ? i : 0);
            Grid.SetColumnSpan(cols[i], wide ? 1 : 3);
            Grid.SetRow(cols[i], wide ? 0 : i);
        }
        // 宽态三块都在第 0 行，空着的第 1、2 行不该再占行距
        Board.RowSpacing = wide ? 0 : 12;
        _boardWide = wide;
    }

    // ---- 投影构建 ----

    /// <summary>五段槽位（固定五项：id 与顶层 stages 同组同序；标题从同一次响应的顶层 stages 取，客户端不重造）。</summary>
    private static (string Id, string Title)[] StageSlots(PipelineResult pipe)
    {
        var top = pipe.Stages ?? new List<PipelineStage>();
        var slots = new (string Id, string Title)[CanonicalStageIds.Length];
        for (var i = 0; i < CanonicalStageIds.Length; i++)
        {
            var id = CanonicalStageIds[i];
            var stage = top.FirstOrDefault(s => s != null && s.Id == id);
            var title = stage?.Title;
            if (string.IsNullOrEmpty(title)) title = id;
            slots[i] = (id, title);
        }
        return slots;
    }

    private static string? StageStatus(ModuleState m, string id)
    {
        var stages = m.Stages;
        if (stages == null) return null;
        foreach (var stage in stages)
        {
            if (stage != null && stage.Id == id) return stage.Status;
        }
        return null;
    }

    private static bool IsCounted(string? status) => status is "complete" or "in_progress" or "pending";

    private static string StageWord(string? status) => status switch
    {
        "complete" => S("Modules.StatusComplete"),
        "in_progress" => S("Modules.StatusInProgress"),
        "pending" => S("Modules.StatusPending"),
        _ => S("Modules.StageNotCounted"),
    };

    private static (string Name, string? NameTip) NameOf(ModuleState m)
    {
        if (string.IsNullOrEmpty(m.Name)) return (S("Modules.Unnamed"), null);
        return (m.Name, m.Name);
    }

    private static (string Label, ChipVm Chip) StatusOf(string status)
    {
        var (label, borderKey, textKey) = status switch
        {
            "complete" => (S("Modules.StatusComplete"), "ChipOkBorderStyle", "ChipOkStyle"),
            "in_progress" => (S("Modules.StatusInProgress"), "ChipAttentionBorderStyle", "ChipAttentionStyle"),
            _ => (S("Modules.StatusPending"), "ChipBorderStyle", "ChipPlainStyle"),
        };
        return (label, new ChipVm(label, borderKey, textKey));
    }

    private static string JoinParts(params string[] parts) =>
        string.Join(" ", parts.Where(p => p.Length > 0));

    private static int SkippedCount(ModuleState m, (string Id, string Title)[] slots)
    {
        var n = 0;
        foreach (var slot in slots)
        {
            if (StageStatus(m, slot.Id) == null) n++;
        }
        return n;
    }

    private static (string[] Tips, string TrackName) StageTips(ModuleState m, (string Id, string Title)[] slots)
    {
        var tips = new string[slots.Length];
        for (var i = 0; i < slots.Length; i++)
            tips[i] = S("Pipeline.StageTip", slots[i].Title, StageWord(StageStatus(m, slots[i].Id)));
        return (tips, string.Join(" · ", tips));
    }

    private static string BuildDetailLine(ModuleState m, (string Id, string Title)[] slots)
    {
        var parts = new string[slots.Length];
        for (var i = 0; i < slots.Length; i++)
            parts[i] = slots[i].Title + " " + StageWord(StageStatus(m, slots[i].Id));
        return string.Join(" · ", parts);
    }

    private Style CellStyle(string? status) => (Style)Resources[status switch
    {
        "complete" => "ModuleCellCompleteStyle",
        "in_progress" => "ModuleCellProgressStyle",
        "pending" => "ModuleCellPendingStyle",
        _ => "ModuleCellNotCountedStyle",
    }];

    private List<ModuleCardVm> BuildCardVms(List<ModuleState> visible, (string Id, string Title)[] slots)
    {
        var list = new List<ModuleCardVm>(visible.Count);
        for (var i = 0; i < visible.Count; i++)
        {
            var m = visible[i];
            var (name, nameTip) = NameOf(m);
            var (statusLabel, chip) = StatusOf(m.Status);
            var domain = m.Domain ?? "";
            var segCount = S("Modules.SegCount", m.Done, m.Counted);
            var segVis = m.Counted > 0;
            var skippedN = SkippedCount(m, slots);
            var skipped = S("Modules.SegSkipped", skippedN);
            var (tips, trackName) = StageTips(m, slots);
            var cells = new ModuleCellVm[slots.Length];
            for (var k = 0; k < slots.Length; k++)
                cells[k] = new ModuleCellVm { Tip = tips[k], Style = CellStyle(StageStatus(m, slots[k].Id)) };
            list.Add(new ModuleCardVm
            {
                Index = i,
                Name = name,
                NameTip = nameTip,
                Domain = domain,
                DomainVis = domain.Length > 0 ? Visibility.Visible : Visibility.Collapsed,
                Status = chip,
                Cells = cells,
                TrackName = trackName,
                SegCount = segCount,
                SegCountVis = segVis ? Visibility.Visible : Visibility.Collapsed,
                Skipped = skipped,
                SkippedVis = skippedN > 0 ? Visibility.Visible : Visibility.Collapsed,
                AccessibleName = JoinParts(name, statusLabel, domain, segVis ? segCount : "", skippedN > 0 ? skipped : ""),
            });
        }
        return list;
    }

    private List<ModuleRowVm> BuildRowVms(List<ModuleState> visible, (string Id, string Title)[] slots)
    {
        var list = new List<ModuleRowVm>(visible.Count);
        for (var i = 0; i < visible.Count; i++)
        {
            var m = visible[i];
            var (name, nameTip) = NameOf(m);
            var (statusLabel, chip) = StatusOf(m.Status);
            var domain = m.Domain ?? "";
            var segCount = S("Modules.SegCount", m.Done, m.Counted);
            var segVis = m.Counted > 0;
            list.Add(new ModuleRowVm
            {
                Index = i,
                IsOpen = i == _openIndex,
                Name = name,
                NameTip = nameTip,
                Domain = domain,
                DomainVis = domain.Length > 0 ? Visibility.Visible : Visibility.Collapsed,
                Status = chip,
                SegCount = segCount,
                SegCountVis = segVis ? Visibility.Visible : Visibility.Collapsed,
                DetailLine = BuildDetailLine(m, slots),
                AccessibleName = JoinParts(name, statusLabel, domain, segVis ? segCount : ""),
            });
        }
        return list;
    }

    private ModuleTileVm BuildTileVm(ModuleState m, int index, (string Id, string Title)[] slots)
    {
        var (name, nameTip) = NameOf(m);
        var (statusLabel, _) = StatusOf(m.Status);
        var (_, trackName) = StageTips(m, slots);
        var segCount = S("Modules.SegCount", m.Done, m.Counted);
        var segVis = m.Counted > 0;
        return new ModuleTileVm
        {
            Index = index,
            Name = name,
            NameTip = nameTip,
            Dots = BuildDots(m, slots),
            TrackName = trackName,
            SegCount = segCount,
            SegCountVis = segVis ? Visibility.Visible : Visibility.Collapsed,
            AccessibleName = JoinParts(name, statusLabel, segVis ? segCount : ""),
        };
    }

    private ModuleDotVm[] BuildDots(ModuleState m, (string Id, string Title)[] slots)
    {
        var dots = new ModuleDotVm[slots.Length];
        for (var i = 0; i < slots.Length; i++)
        {
            var status = StageStatus(m, slots[i].Id);
            if (!IsCounted(status))
            {
                dots[i] = new ModuleDotVm
                {
                    Vis = Visibility.Collapsed,
                    Style = (Style)Resources["ModuleDotPendingStyle"],
                    Glyph = GlyphPending,
                };
                continue;
            }
            var (styleKey, glyph) = status switch
            {
                "complete" => ("ModuleDotCompleteStyle", GlyphComplete),
                "in_progress" => ("ModuleDotProgressStyle", GlyphProgress),
                _ => ("ModuleDotPendingStyle", GlyphPending),
            };
            dots[i] = new ModuleDotVm
            {
                Vis = Visibility.Visible,
                Style = (Style)Resources[styleKey],
                Glyph = glyph,
            };
        }
        return dots;
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
