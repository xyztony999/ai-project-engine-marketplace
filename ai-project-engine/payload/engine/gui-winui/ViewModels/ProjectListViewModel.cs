// 项目列表页 VM（D-WN-6.1）：汇总带 + 卡片集合 + 升级横幅 + 刷新/移除/一键升级数据逻辑。
// IA 对齐 ListView.vue：汇总带=「N 个项目 · M 活跃 · 引擎 ver」；卡=note||root / root+版本尾注 /
// doctor chip / 激活 chip / 栈 chips / 错误卡形态；升级横幅=created_with 落后清单 + 幂等重放 sync→activate
// （sync 失败静默、refused 记门禁短句——ListView.vue:31-58 行为逐语义平移）。
// 整卡点击进详情：经 MainWindow.NavigateToProject（详情页登记进导航注册表后生效）。
// VM 暴露 Visibility/Style 计算属性供 x:Bind（主题画刷仍以 ThemeResource 存于 Style/控件模板内——
// 明暗切换时 XAML 侧自动重估，VM 只做键名路由）。
namespace EngineGuiWinUI;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Text.Json;
using Microsoft.UI.Xaml;

/// <summary>卡片芯片行的一项（doctor 判定 / 激活状态 / 栈）：文本 + 底色样式键 + 字色样式键 + 提示。
/// 样式经属性解析成 Style 对象供 x:Bind（画刷仍以 ThemeResource 存于 Style 内——明暗切换时 XAML 侧自动重估）。</summary>
public sealed class ChipVm
{
    public string Text { get; }
    public string Tip { get; }
    /// <summary>提示为空串时给 null——空串会弹出一个空白提示框。</summary>
    public object? TipOrNull => Tip.Length == 0 ? null : Tip;
    private string BorderStyleKey { get; }
    private string TextStyleKey { get; }
    public Style BorderStyle => Res(BorderStyleKey);
    public Style TextStyle => Res(TextStyleKey);

    public ChipVm(string text, string borderStyleKey, string textStyleKey, string tip = "")
    {
        Text = text;
        BorderStyleKey = borderStyleKey;
        TextStyleKey = textStyleKey;
        Tip = tip;
    }

    private static Style Res(string key) => (Style)Microsoft.UI.Xaml.Application.Current.Resources[key];
}

/// <summary>版本尾注投影：总览行 + 当前引擎版本 → 「有没有尾注 / 是否落后 / 尾注文本 / 悬停提示」。
/// format.js:9-29 engineVersionLabel 的平移；cls 的三态（ver-state 落后 / ver-local 正常 / 无）对应
/// IsStale / HasTail。列表卡与项目详情页头共用（D-WN-16：不抄第二份）。</summary>
public sealed record VersionTail(bool HasTail, bool IsStale, string Text, string Tip);

/// <summary>总览行的页头投影——列表卡（ProjectCardVm）与项目详情页头（ProjectDetailPage）共用，
/// 2026-12-11 第二期等价重构：自 ProjectCardVm 构造器原样提炼（11-design-p2.md §4.12），
/// 所以两处的版本尾注、芯片文本与样式逐字相同。函数是纯投影：只读总览行，不持 UI 引用。</summary>
public static class ProjectRowProjection
{
    /// <summary>版本尾注：无 engineVersion → HasTail=false；仅 created_with 且与当前引擎不一致 → IsStale
    /// （唯一有行动价值的信号：建议重新激活）；来源细节收进提示。</summary>
    public static VersionTail VersionTail(ProjectOverviewRow row, string? engineVer)
    {
        if (string.IsNullOrEmpty(row.EngineVersion)) return new VersionTail(false, false, "", "");
        var version = row.EngineVersion!;
        var stale = row.EngineVersionSource == "created_with"
            && !string.IsNullOrEmpty(engineVer)
            && version != engineVer;
        if (stale)
            return new VersionTail(true, true, S("PageList.FmtStaleTitle", version), S("PageList.FmtStaleDetail", version, engineVer));
        var tip = row.EngineVersionSource switch
        {
            "created_with" => S("PageList.FmtCreatedWithTitle", version),
            "manifest" => S("PageList.FmtManifestVersionTitle"),
            _ => S("PageList.FmtCliVersionTitle"),
        };
        return new VersionTail(true, false, $"engine-cli {version}", tip);
    }

    /// <summary>芯片行：不可读行 = 一枚「不可读」；正常行 = doctor 判定（按判定选 ok / warn / fail 样式）
    /// → 激活态（已激活「激活: 业务名」/ 仅技术栈 / 未激活）→ 有栈时一枚栈芯片 → 开源标签（D-OS-23：
    /// row.OpenSource 的 IsOpen 为真时追加；悬停说明按依据来源取 PageList.OsTip*；其余不显示）。
    /// doctorTip：doctor 芯片要不要悬停提示（列表卡要；详情页头不要——对齐 Vue 详情，V-13）。</summary>
    public static IReadOnlyList<ChipVm> BuildChips(ProjectOverviewRow row, bool doctorTip)
    {
        if (row.IsError)
            return new[] { new ChipVm(S("PageList.Unreadable"), "ChipFailBorderStyle", "ChipFailStyle") };

        var chips = new List<ChipVm>(4);
        var verdict = row.Doctor?.Verdict ?? "";
        if (verdict.Length > 0)
        {
            chips.Add(new ChipVm(
                $"doctor {verdict}",
                verdict switch
                {
                    "PASS" => "ChipOkBorderStyle",
                    "WARN" => "ChipWarnBorderStyle",
                    "FAIL" => "ChipFailBorderStyle",
                    _ => "ChipBorderStyle",
                },
                verdict switch
                {
                    "PASS" => "ChipOkStyle",
                    "WARN" => "ChipWarnStyle",
                    "FAIL" => "ChipFailStyle",
                    _ => "ChipPlainStyle",
                },
                doctorTip ? S("PageList.DoctorTip") : ""));
        }
        var isActive = !string.IsNullOrEmpty(row.Active);
        var activeText = isActive
            ? $"{S("PageList.ActiveLabel")} {row.Active}"
            : row.Stacks is { Length: > 0 } ? S("PageList.StacksOnly") : S("PageList.Inactive");
        chips.Add(new ChipVm(activeText, "ChipBorderStyle", isActive ? "ChipStrongStyle" : "ChipPlainStyle"));
        if (row.Stacks is { Length: > 0 })
        {
            chips.Add(new ChipVm(S("PageList.StacksChips", string.Join(", ", row.Stacks)), "ChipBorderStyle", "ChipPlainStyle", S("PageList.StacksTip")));
        }
        if (row.OpenSource is { IsOpen: true } os)
        {
            var tip = os.Source switch
            {
                "license-file" => S("PageList.OsTipFile", os.Detail ?? ""),
                "package-json" => S("PageList.OsTipPkg", os.Detail ?? ""),
                "manual" => S("PageList.OsTipManual"),
                _ => "",
            };
            chips.Add(new ChipVm(S("PageList.OsChip"), "ChipBorderStyle", "ChipPlainStyle", tip));
        }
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

/// <summary>列表卡行 VM（overview 行投影；错误行 IsError=true 走错误卡形态）。</summary>
public sealed partial class ProjectCardVm : ObservableObject
{
    public string Id { get; }
    public bool IsError { get; }
    public string Root { get; }
    public string Title { get; }
    public string Sub { get; } = "";            // root + 「 · engine-cli X」尾注（stale 文本警示）
    public string VerTip { get; } = "";         // 版本尾注 tooltip（来源语义，gui.fmt.* 键）
    public string DoctorVerdict { get; } = "";  // PASS|WARN|FAIL（错误行为空）
    public string ErrorText { get; } = "";
    /// <summary>缺技术栈警示行文本（engine-stack-market D-SM-14.2：PageList.MissingStacksChip 代个数；
    /// 无缺栈为空串=隐藏；不出现按钮——点进详情处理）。</summary>
    public string MissingText { get; } = "";
    public Visibility MissingVis => MissingText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    /// <summary>卡片按钮的 AutomationId（ProjectCard_&lt;项目 id&gt;）：备注可重复，冒烟按它定位到确定的一张卡。</summary>
    public string AutomationId => "ProjectCard_" + Id;
    /// <summary>卡片芯片行（ListView.vue .chips flex-wrap 对应物：ItemsRepeater + FlowLayout 逐项换行）。</summary>
    public IReadOnlyList<ChipVm> Chips { get; } = Array.Empty<ChipVm>();

    /// <summary>升级重放用的原始激活组合（active=业务名或 null；stacks=栈数组）。</summary>
    public string? RawActive { get; }
    public string[]? RawStacks { get; }

    /// <summary>stale（created_with 落后当前引擎）——升级重放选行口径。</summary>
    public bool IsStale { get; }

    // ---- x:Bind 显示投影 ----
    public Visibility NormalVis => IsError ? Visibility.Collapsed : Visibility.Visible;
    public Visibility ErrorVis => IsError ? Visibility.Visible : Visibility.Collapsed;
    public string RemoveLabel => S("PageList.RemoveBtn");
    public string RemoveTip => S("PageList.RemoveTip");

    /// <summary>悬停卡片或键盘聚焦卡内「移除」钮时显现「移除」钮（ListView.vue .card-remove 的 hover/focus-visible 语义）。
    /// 用透明度而非 Collapsed：折叠的按钮不可 Tab 到达，键盘用户就没了移除入口。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemoveOpacity))]
    public partial bool Hovered { get; set; }

    public double RemoveOpacity => Hovered ? 1 : 0;

    public ProjectCardVm(ProjectOverviewRow row, string? engineVer)
    {
        Id = row.Id;
        Root = row.Root ?? "";
        if (row.IsError)
        {
            IsError = true;
            Title = Root;
            ErrorText = row.Error ?? "";
            Chips = ProjectRowProjection.BuildChips(row, doctorTip: true);
            return;
        }
        Title = string.IsNullOrEmpty(row.Note) ? Root : row.Note!;
        // 版本尾注与芯片行：与项目详情页头共用同一组投影函数（ProjectRowProjection，第二期等价重构）
        var tail = ProjectRowProjection.VersionTail(row, engineVer);
        IsStale = tail.IsStale;
        VerTip = tail.Tip;
        Sub = tail.HasTail ? $"{Root} · {tail.Text}" : Root;
        DoctorVerdict = row.Doctor?.Verdict ?? "";
        Chips = ProjectRowProjection.BuildChips(row, doctorTip: true);
        var missingCount = (row.MissingStacks ?? Array.Empty<string>()).Length;
        MissingText = missingCount > 0 ? S("PageList.MissingStacksChip", missingCount) : "";

        RawActive = string.IsNullOrEmpty(row.Active) ? null : row.Active;
        RawStacks = row.Stacks;
    }

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}

/// <summary>列表页 VM：刷新（settings+overview）/ 移除 / 一键升级幂等重放。</summary>
public partial class ProjectListViewModel : ObservableObject
{
    public System.Collections.ObjectModel.ObservableCollection<ProjectCardVm> Cards { get; } = new();

    /// <summary>汇总带文本（「N 个项目 · M 活跃 · 引擎 ver」；引擎版本缺失时省略第三段）。</summary>
    [ObservableProperty]
    public partial string SummaryText { get; set; }

    /// <summary>升级横幅文本（无 stale 项目时空串=隐藏）。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BannerVis))]
    public partial string BannerText { get; set; }

    /// <summary>空态可见（注册表为空且引擎可用时）。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmptyVis))]
    public partial bool ShowEmpty { get; set; }

    /// <summary>引擎不可用横幅文本（空=隐藏；overview/settings 503 时引导到设置）。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EngineDownVis))]
    [NotifyPropertyChangedFor(nameof(EngineDownOpen))] // InfoBar.IsOpen 的绑定源——漏通知则出错时横幅永不亮
    public partial string EngineDownText { get; set; }

    /// <summary>刷新中（刷新钮禁用）。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NotRefreshing))]
    public partial bool Refreshing { get; set; }

    /// <summary>升级中（升级钮禁用 + 文案切换）。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NotUpgrading))]
    [NotifyPropertyChangedFor(nameof(UpgradeLabel))]
    public partial bool Upgrading { get; set; }

    public string? EngineVersion { get; private set; }

    /// <summary>stale 项目数（升级按钮文案用）。</summary>
    public int StaleCount { get; private set; }

    public ProjectListViewModel()
    {
        SummaryText = "";
        BannerText = "";
        EngineDownText = "";
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        UpgradeAllCommand = new AsyncRelayCommand(UpgradeAllAsync, () => !Upgrading);
    }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IAsyncRelayCommand UpgradeAllCommand { get; }

    // ---- x:Bind 显示投影 ----
    public Visibility BannerVis => BannerText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EmptyVis => ShowEmpty ? Visibility.Visible : Visibility.Collapsed;
    public bool EngineDownOpen => EngineDownText.Length > 0;
    public Visibility EngineDownVis => EngineDownText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public bool NotRefreshing => !Refreshing;
    public bool NotUpgrading => !Upgrading;
    public string UpgradeLabel => Upgrading ? S("PageList.Upgrading") : S("PageList.UpgradeAll", StaleCount);
    public bool EngineDown => EngineDownText.Length > 0;

    /// <summary>拉取 settings + overview 重建列表（引擎不可用时落引擎不可用横幅）。</summary>
    public async Task RefreshAsync()
    {
        if (Refreshing) return;
        Refreshing = true;
        try
        {
            string? engineVer = null;
            var settings = await Services.Api.GetSettingsAsync();
            Services.Shell.NoteSettings(settings); // 导航条引擎信息随刷新更新
            if (settings.Ok) engineVer = settings.EngineVersion;
            EngineVersion = engineVer;

            var rows = await Services.Api.GetOverviewAsync();
            Cards.Clear();
            foreach (var r in rows) Cards.Add(new ProjectCardVm(r, engineVer));

            var activeCount = rows.Count(p => !p.IsError && !string.IsNullOrEmpty(p.Active));
            var summary = $"{S("PageList.CountLabel", rows.Count)} · {S("PageList.ActiveCount", activeCount)}";
            if (!string.IsNullOrEmpty(engineVer)) summary += $" · {S("PageList.EngineLabel", engineVer)}";
            SummaryText = summary;
            ShowEmpty = rows.Count == 0;

            // 升级横幅（ListView.vue staleList 同口径：created_with 且落后当前引擎）——判定与卡片尾注、
            // 详情页头共用 ProjectRowProjection.VersionTail（三处一个事实源）
            var stale = rows.Where(p => ProjectRowProjection.VersionTail(p, engineVer).IsStale).ToList();
            StaleCount = stale.Count;
            // StaleCount 是普通属性（非 ObservableProperty），落账后必须手动通知——UpgradeLabel 只在 Upgrading
            // 变更时被通知，漏了这行则刷新后按钮文字停在旧数（横幅已是新数：冒烟 I-8b 抓获「全部升级（0）」
            // 配「…1 个项目…」，21-impl-p2.md §11.5-B）
            OnPropertyChanged(nameof(UpgradeLabel));
            BannerText = stale.Count == 0 || string.IsNullOrEmpty(engineVer) ? "" : S(
                "PageList.UpgradeBanner",
                engineVer,
                stale.Count,
                string.Join(" / ", stale.Select(p => p.EngineVersion).Distinct()));

            EngineDownText = "";
        }
        catch (EngineApiException e)
        {
            // 引擎不可用（overview/settings 503）或其它服务端错误：横幅引导到设置页
            ServerHost.Log($"列表刷新失败（服务端）: [{e.StatusCode}] {e.Message}");
            EngineDownText = e.StatusCode == 503 ? S("PageList.EngineDown") : e.Message;
            if (Cards.Count == 0) SummaryText = "";
        }
        catch (Exception e)
        {
            // 非服务端错误（载荷解析、网络等）：原始异常必须进日志留痕，界面只给人话——不得静默
            // （2026-12-10 真机实测：此处曾只赋值不记日志，DTO 形状错误表现为「列表一片空白、无任何痕迹」）
            ServerHost.Log($"列表刷新失败: [{e.GetType().Name}] {e.Message}");
            EngineDownText = S("PageList.LoadFailed");
            if (Cards.Count == 0) SummaryText = "";
        }
        finally
        {
            Refreshing = false;
            UpgradeAllCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>移除项目（工作台注册表；不影响项目文件夹本身）→ 重拉。失败返回服务端短句包装。</summary>
    public async Task<string?> RemoveAsync(string id)
    {
        try
        {
            await Services.Api.RemoveProjectAsync(id);
            await RefreshAsync();
            return null;
        }
        catch (EngineApiException e)
        {
            return S("PageList.RemoveFailed", e.Message);
        }
    }

    /// <summary>一键升级幂等重放（ListView.vue upgradeAll 行为）：sync（静默失败）→ activate（原组合）；
    /// refused 记「门禁拒绝」+ reason 截 80 字。返回 (ok 文案, fail 文案)——均空串=无消息。</summary>
    public async Task<(string OkMsg, string FailMsg)> UpgradeAllAsync()
    {
        var list = Cards.Where(c => c.IsStale).ToList();
        if (Upgrading || list.Count == 0) return ("", "");
        Upgrading = true;
        try
        {
            var okList = new List<string>();
            var failList = new List<string>();
            foreach (var c in list)
            {
                try
                {
                    try { await Services.Api.SyncAsync(c.Id); }
                    catch { /* 静默（未激活项目 sync 失败属正常，ListView.vue:42 同语义） */ }
                    var result = await Services.Api.ActivateAsync(c.Id, c.RawActive, c.RawStacks);
                    var status = result?.TryGetProperty("status", out var st) == true && st.ValueKind == JsonValueKind.String
                        ? st.GetString() : null;
                    if (status == "refused")
                    {
                        var why = result?.TryGetProperty("reason", out var rs) == true && rs.ValueKind == JsonValueKind.String
                            ? rs.GetString() : null;
                        var shortWhy = string.IsNullOrEmpty(why) ? S("PageList.GateRefused") : why!;
                        if (shortWhy.Length > 80) shortWhy = shortWhy[..80];
                        failList.Add(c.Title + S("Common.Paren", shortWhy)); // 括注取串（P6 §4.5 #2）
                    }
                    else okList.Add(c.Title);
                }
                catch (EngineApiException e)
                {
                    failList.Add(c.Title + S("Common.Paren", e.Message)); // 括注取串（P6 §4.5 #3）
                }
            }
            var okMsg = okList.Count > 0 ? S("PageList.UpgradedOk", okList.Count, EngineVersion) : "";
            var failMsg = failList.Count > 0 ? S("PageList.UpgradeFailed", string.Join(S("Common.SemicolonSeparator"), failList)) : ""; // 分隔符取串（P6 §4.5 #4）
            await RefreshAsync();
            return (okMsg, failMsg);
        }
        finally
        {
            Upgrading = false;
            UpgradeAllCommand.NotifyCanExecuteChanged();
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
