// 项目详情页头 VM（第二期，11-design-p2.md §1.7 / §4.3）：页头投影（标题 / 副行 / 芯片 / 工具钮 / 内联面板状态）
// 与页头三个写操作（保存备注 / 应用改绑 / 重新激活）。本文件还放外壳与页面共用的两个类型：
// ProjectChange（分区上抛的原因）与 ProjectNavState（带参导航的状态对象，D-WN-13.2）。
// 投影与写法沿 ProjectListViewModel：[ObservableProperty] + [NotifyPropertyChangedFor] 的 Visibility / 样式投影，
// 页面 x:Bind OneWay；芯片与版本尾注直接用 ProjectRowProjection（与列表卡同一组函数，不抄第二份）。
namespace EngineGuiWinUI;

using CommunityToolkit.Mvvm.ComponentModel;
using System.Text.Json;
using Microsoft.UI.Xaml;

/// <summary>分区写操作后上抛的原因（IProjectSection.SetRow 的 reason）。一般写操作发 Overview；off 成功发 ActivationOff
/// ——只有激活分区对它有反应（重新取 profiles 并复位选择），其余分区忽略；StackInstalled（engine-stack-market
/// D-SM-14.2）= 页头「一键安装」缺栈成功后发——激活分区重取 /profiles 让新装栈出现在复选清单（不改 ActivationOff 语义）。</summary>
public enum ProjectChange { Overview, ActivationOff, StackInstalled }

/// <summary>项目详情页的导航状态（带参导航的不可变 record，D-WN-13.2）：至少含项目 id；Sections = 各分区的
/// CaptureState() 返回值（键 = 分区 id），无参重建（语言切换、向导完成后）时回放用。</summary>
public sealed record ProjectNavState(string ProjectId, IReadOnlyDictionary<string, object?>? Sections = null);

/// <summary>页头写操作的结果：OkMsg 与 ErrMsg 至多一个非空；Refresh = 需要页面重拉总览。</summary>
public sealed record HeadOutcome(bool Refresh = false, string? OkMsg = null, string? ErrMsg = null)
{
    public static readonly HeadOutcome None = new();
}

/// <summary>详情页头 VM。</summary>
public sealed partial class ProjectDetailViewModel : ObservableObject
{
    private ProjectOverviewRow? _row;

    // ---- 总览行投影（Apply 每次 页面拿到 / 重拉总览后调用） ----

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NormalVis))]
    [NotifyPropertyChangedFor(nameof(FailedVis))]
    public partial bool HasRow { get; set; }

    /// <summary>标题 = 备注为空用路径。</summary>
    [ObservableProperty]
    public partial string Title { get; set; } = "";

    /// <summary>副行 Run 1：路径。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SubTipOrNull))]
    public partial string Path { get; set; } = "";

    /// <summary>副行 Run 2 = 「 · {尾注}」；不可读行、或总览行没有 engineVersion 时为空串。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SubTipOrNull))]
    public partial string TailRun { get; set; } = "";

    /// <summary>版本尾注的悬停提示（来源语义；落后时是 PageList.FmtStaleDetail）。</summary>
    [ObservableProperty]
    public partial string VerTip { get; set; } = "";

    /// <summary>尾注是否落后（true 时用告警色；页面据此切 Run 的前景）。</summary>
    [ObservableProperty]
    public partial bool TailStale { get; set; }

    /// <summary>副行的悬停提示：有尾注给版本提示，否则给路径。空串给 null——空串会弹出一个空白提示框。</summary>
    public object? SubTipOrNull => (VerTip.Length > 0 ? VerTip : Path) is { Length: > 0 } tip ? tip : null;

    [ObservableProperty]
    public partial IReadOnlyList<ChipVm> Chips { get; set; } = Array.Empty<ChipVm>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorVis))]
    public partial string ErrorText { get; set; } = "";

    /// <summary>缺技术栈面板文本（engine-stack-market D-SM-14.2）：PageDetail.MissingStacks 代逗号连接的栈名；
    /// 空串 = 面板折叠。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MissingStacksVis))]
    public partial string MissingStacksText { get; set; } = "";

    /// <summary>当前行缺栈名列表（一键安装逐个调用的顺序源）。</summary>
    public IReadOnlyList<string> MissingStackNames { get; private set; } = Array.Empty<string>();

    public Visibility MissingStacksVis => MissingStacksText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>不可读行（总览行带 error）。</summary>
    [ObservableProperty]
    public partial bool IsError { get; set; }

    /// <summary>版本落后（判定与列表卡同：ProjectRowProjection.VersionTail）——「重新激活」钮出现。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReactivateVis))]
    public partial bool IsStale { get; set; }

    /// <summary>「重新激活」钮的悬停提示（DetailView.vue:138 的字面量 = PageDetail.StaleTip）。</summary>
    [ObservableProperty]
    public partial string StaleTip { get; set; } = "";

    // ---- 内联面板状态 ----

    /// <summary>备注编辑面板开着。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoteEditVis))]
    [NotifyPropertyChangedFor(nameof(NoteBtnText))]
    public partial bool NoteEditing { get; set; }

    /// <summary>改绑面板开着。与备注面板互相独立，可以同时展开（Vue 是两个独立的开关）。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RebindEditVis))]
    public partial bool RebindOpen { get; set; }

    /// <summary>开源标注面板开着（默认折叠；D-OS-23）。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OsEditVis))]
    public partial bool OsEditing { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToolsEnabled))]
    public partial bool NoteSaving { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToolsEnabled))]
    public partial bool RebindApplying { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToolsEnabled))]
    [NotifyPropertyChangedFor(nameof(ReactivateLabel))]
    public partial bool Reactivating { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToolsEnabled))]
    public partial bool OsSaving { get; set; }

    // ---- x:Bind 显示投影 ----

    public Visibility NormalVis => HasRow ? Visibility.Visible : Visibility.Collapsed;
    public Visibility FailedVis => HasRow ? Visibility.Collapsed : Visibility.Visible;
    public Visibility ErrorVis => IsError ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ReactivateVis => IsStale ? Visibility.Visible : Visibility.Collapsed;
    public Visibility NoteEditVis => NoteEditing ? Visibility.Visible : Visibility.Collapsed;
    public Visibility RebindEditVis => RebindOpen ? Visibility.Visible : Visibility.Collapsed;
    public Visibility OsEditVis => OsEditing ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>页头的四个写操作任一进行中时，页头的其余工具钮一并禁用（D-WN-15.5；D-OS-23 把 OsSaving
    /// 一并算进去）——含面板开关与取消钮：请求都很短，一并灰掉最不易出现「请求在途时面板被收起」的错位。</summary>
    public bool ToolsEnabled => !NoteSaving && !RebindApplying && !Reactivating && !OsSaving;

    /// <summary>备注钮文字：面板未开「备注」，已开「收起备注」。</summary>
    public string NoteBtnText => NoteEditing ? S("PageDetail.NoteCollapse") : S("PageDetail.NoteBtn");

    /// <summary>重新激活钮文字：进行中「重放中…」，否则「重新激活」。</summary>
    public string ReactivateLabel => Reactivating ? S("PageDetail.Replaying") : S("PageDetail.ReactivateBtn");

    /// <summary>开源标注钮文字（D-OS-23）：当前有手动标注时「开源标注 · 手动」，否则「开源标注」。</summary>
    public string OsBtnText => _row?.OpenSource is { Source: "manual" } ? S("PageDetail.OsBtnManual") : S("PageDetail.OsBtn");

    /// <summary>当前生效的手动标注：true/false = 手动标注，null = 未手动标注（走自动识别）。</summary>
    public bool? OsManualValue => _row?.OpenSource is { Source: "manual" } os ? os.IsOpen : null;

    /// <summary>标注面板的当前状态说明行（D-OS-23 表）：手动标注 → OsStateManual 代选项名；
    /// 自动识别开源 → OsStateAutoOpen 代依据值；其余（无信号 / 闭源声明）→ OsStateAutoNone。</summary>
    public string OsStateText
    {
        get
        {
            var os = _row?.OpenSource;
            if (os == null) return S("PageDetail.OsStateAutoNone");
            if (os.Source == "manual")
            {
                return S("PageDetail.OsStateManual", os.IsOpen ? S("PageDetail.OsOptOpen") : S("PageDetail.OsOptClosed"));
            }
            return os.IsOpen
                ? S("PageDetail.OsStateAutoOpen", os.Detail ?? "")
                : S("PageDetail.OsStateAutoNone");
        }
    }

    /// <summary>当前备注（预填备注输入框用）。</summary>
    public string Note => _row?.Note ?? "";

    // ---- 套用总览行 ----

    /// <summary>把总览行投影到页头。engineVer = 当前引擎版本（决定版本尾注是否落后）。</summary>
    public void Apply(ProjectOverviewRow row, string? engineVer)
    {
        _row = row;
        Path = row.Root ?? "";
        Title = string.IsNullOrEmpty(row.Note) ? Path : row.Note!;

        // 副行：不可读行、或没有 engineVersion 时不出现尾注（DetailView.vue:118、format.js:10）
        var tail = row.IsError
            ? new VersionTail(false, false, "", "")
            : ProjectRowProjection.VersionTail(row, engineVer);
        TailRun = tail.HasTail ? " · " + tail.Text : "";
        TailStale = tail.IsStale;
        VerTip = tail.Tip;
        IsStale = tail.IsStale;
        StaleTip = S("PageDetail.StaleTip", row.EngineVersion ?? "", engineVer ?? "");

        IsError = row.IsError;
        ErrorText = row.Error ?? "";
        var missing = row.IsError ? Array.Empty<string>() : (row.MissingStacks ?? Array.Empty<string>());
        MissingStackNames = missing;
        MissingStacksText = missing.Length > 0 ? S("PageDetail.MissingStacks", string.Join(", ", missing)) : "";
        // 详情页头的 doctor 芯片没有悬停提示（对齐 Vue 详情，V-13；列表卡才有）
        Chips = ProjectRowProjection.BuildChips(row, doctorTip: false);
        OnPropertyChanged(nameof(OsBtnText));
        OnPropertyChanged(nameof(OsStateText));
        OnPropertyChanged(nameof(OsManualValue));
        HasRow = true;
    }

    /// <summary>语言相关的投影重新通知（页面 ApplyStrings 后调；页面重建粒度下通常已是新语言）。</summary>
    public void ReapplyTexts()
    {
        OnPropertyChanged(nameof(NoteBtnText));
        OnPropertyChanged(nameof(ReactivateLabel));
        OnPropertyChanged(nameof(OsBtnText));
        OnPropertyChanged(nameof(OsStateText));
        OnPropertyChanged(nameof(SubTipOrNull));
        MissingStacksText = MissingStackNames.Count > 0
            ? S("PageDetail.MissingStacks", string.Join(", ", MissingStackNames))
            : "";
    }

    // ---- 页头三个写操作（DetailView.vue:44-99）----

    /// <summary>保存备注：请求体 {note: 输入.trim()}（空串 = 清除）。成功 → 需要重拉；失败 → 错误消息（面板保持展开）。</summary>
    public async Task<HeadOutcome> SaveNoteAsync(string? input)
    {
        if (_row == null || !ToolsEnabled) return HeadOutcome.None;
        NoteSaving = true;
        try
        {
            // 服务端不 trim 备注发 "   " 存的就是三个空格——客户端先 trim（Vue 同款，DetailView.vue:71）
            await Services.Api.PatchProjectNoteAsync(_row.Id, (input ?? "").Trim());
            return new HeadOutcome(Refresh: true, OkMsg: S("PageDetail.NoteSaved"));
        }
        catch (Exception e)
        {
            return new HeadOutcome(ErrMsg: S("PageDetail.NoteFailed", FailureText.Short(e, "备注保存失败"))); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            NoteSaving = false;
        }
    }

    /// <summary>应用改绑：请求体 {root}。输入 trim 后与当前路径相同由调用方直接收起、不发请求。</summary>
    public async Task<HeadOutcome> ApplyRebindAsync(string root)
    {
        if (_row == null || !ToolsEnabled) return HeadOutcome.None;
        RebindApplying = true;
        try
        {
            await Services.Api.PatchProjectRootAsync(_row.Id, root);
            return new HeadOutcome(Refresh: true, OkMsg: S("PageDetail.RebindSaved"));
        }
        catch (Exception e)
        {
            return new HeadOutcome(ErrMsg: S("PageDetail.RebindFailed", FailureText.Short(e, "改绑失败"))); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            RebindApplying = false;
        }
    }

    /// <summary>保存开源手动标注（D-OS-23）：value=true/false 写入手动标注，null 清除回到自动识别。
    /// 成功 → 需要重拉；失败 → 错误消息（面板保持展开）。</summary>
    public async Task<HeadOutcome> SaveOpenSourceAsync(bool? value)
    {
        if (_row == null || !ToolsEnabled) return HeadOutcome.None;
        OsSaving = true;
        try
        {
            await Services.Api.PatchProjectOpenSourceAsync(_row.Id, value);
            return new HeadOutcome(Refresh: true, OkMsg: S("PageDetail.OsSaved"));
        }
        catch (Exception e)
        {
            return new HeadOutcome(ErrMsg: S("PageDetail.OsFailed", FailureText.Short(e, "开源标注更新失败"))); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            OsSaving = false;
        }
    }

    /// <summary>重新激活 = 原组合幂等重放：{business: active || null, stacks}。一次 activate，不先 sync、不弹报告面板
    /// （与列表页升级横幅的「sync → activate」是两条路径）。</summary>
    public async Task<HeadOutcome> ReactivateAsync()
    {
        if (_row == null || !ToolsEnabled) return HeadOutcome.None;
        Reactivating = true;
        try
        {
            var business = string.IsNullOrEmpty(_row.Active) ? null : _row.Active;
            var stacks = _row.Stacks ?? Array.Empty<string>();
            var result = await Services.Api.ActivateAsync(_row.Id, business, stacks);
            // 被门禁拒绝是 200 + status:"refused"：按真实结果显示失败与原因（Vue 这里仍报成功，V-1）
            if (result.HasValue && JsonRead.Str(result.Value, "status") == "refused")
            {
                var reason = JsonRead.Str(result.Value, "reason") ?? "";
                return new HeadOutcome(ErrMsg: S("PageDetail.ReactivateFailed", reason));
            }
            return new HeadOutcome(Refresh: true, OkMsg: S("PageDetail.ReactivatedToast"));
        }
        catch (Exception e)
        {
            return new HeadOutcome(ErrMsg: S("PageDetail.ReactivateFailed", FailureText.Short(e, "重新激活失败"))); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            Reactivating = false;
        }
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
