// 报告面板（第二期跨期复用件，D-WN-16 / 11-design-p2.md §4.6）：components/ReportPanel.vue:18-101 逐函数平移。
// 契约：
//   IdPrefix                    宿主前缀（"OpsReport" / "ActivateReport"），XAML 里赋；全部 AutomationId = IdPrefix + "Report" + 角色
//   Title / ProjectId           标题；修复动作要用的项目 id
//   SetReport(JsonElement?)     设报告并整块重渲染（null = 收起，面板不在树上）
//   CloseRequested              关闭钮
//   Fixed(JsonElement)          修复成功：面板已换成修复返回的新报告，宿主据此 RequestRefresh（OpsSection.vue:34-37）
//   ShowMsg                     消息出口（宿主注入 IDetailSectionHost.ShowMsg）：修复成功 / 失败的消息由面板发
// 形态判定按 JS 语义（真值判定用 JsonRead.Truthy）：
//   1. r 不是对象（含数组、null）→ 兜底
//   2. r.checks 是数组，或 r.status == "refused" → 逐项检查
//   3. r.command == "list" → 清单：判定逻辑照搬，但 P2 不渲染表格、按兜底显示原始 JSON（无调用方，R-1）
//   4. r.command ∈ use / activate / off / sync → 写操作
//   5. 其余 → 兜底
namespace EngineGuiWinUI;

using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

public sealed partial class ReportPanel : UserControl
{
    public ReportPanel()
    {
        InitializeComponent();
        ApplyIds();
        CloseBtn.Content = S("Common.Close");
        RawExpander.Header = S("Report.RawJson");
        // 页面不缓存：面板随分区 Unloaded 后，在途请求的结果不再落到界面上
        Loaded += (_, _) => _alive = true;
        Unloaded += (_, _) => _alive = false;
    }

    private string _idPrefix = "";

    /// <summary>宿主前缀；全部 AutomationId = IdPrefix + "Report" + 角色（§4.13）。先赋它再设报告。</summary>
    public string IdPrefix
    {
        get => _idPrefix;
        set
        {
            _idPrefix = value ?? "";
            ApplyIds();
            if (_report != null) Render(); // 动态元素（判定芯片 / 计数 / 状态芯片 / 修复行）的 Id 跟着重拼
        }
    }

    private string _title = "";
    /// <summary>报告标题（调用方给，如「check · 路径」）。</summary>
    public string Title
    {
        get => _title;
        set { _title = value ?? ""; TitleText.Text = _title; }
    }

    /// <summary>修复动作（POST .../fix）要用的项目 id；为空时修复钮不动作。</summary>
    public string ProjectId { get; set; } = "";

    /// <summary>消息出口 = 宿主分区的 IDetailSectionHost.ShowMsg（severity, text, autoClose）。</summary>
    public Action<InfoBarSeverity, string, bool>? ShowMsg { get; set; }

    /// <summary>关闭钮被点。</summary>
    public event Action? CloseRequested;

    /// <summary>修复成功：参数是修复返回的新报告（面板已就地换成它）。</summary>
    public event Action<JsonElement>? Fixed;

    private JsonElement? _report;

    /// <summary>当前报告（弱契约）。</summary>
    public JsonElement? Report
    {
        get => _report;
        set => SetReport(value);
    }

    /// <summary>设报告并重渲染；null（或 JSON null / 缺失）= 收起。</summary>
    public void SetReport(JsonElement? report)
    {
        _report = report is { ValueKind: not (JsonValueKind.Undefined or JsonValueKind.Null) } v ? v : null;
        Render();
    }

    // ---- 形态模型（ReportPanel.vue model 的对应物） ----

    private enum ReportKind { Unknown, Checks, List, Action }

    private sealed record KvRow(string Key, string Value, bool Warn = false);
    private sealed record CheckRow(string Id, string Title, string Detail, string Status);
    private sealed record ReportBlock(string Title, string Body, bool Warn, bool Mono);

    private sealed record ReportModel(
        ReportKind Kind,
        string Verdict,
        bool HasSum,
        int Pass,
        int Warn,
        int Fail,
        List<KvRow> Meta,
        List<CheckRow> Checks,
        List<string> FixKeys,
        string Status,
        List<ReportBlock> Blocks,
        string Note);

    private static ReportModel BuildModel(JsonElement r)
    {
        // 1. 不是对象 → 兜底
        if (!JsonRead.IsObject(r)) return Raw(ReportKind.Unknown);

        // 2. 逐项检查（doctor / check / 被门禁拒绝的激活）
        var refused = JsonRead.Str(r, "status") == "refused";
        if (JsonRead.Get(r, "checks").ValueKind == JsonValueKind.Array || refused)
        {
            // sum = r.summary || r.checkSummary || null（真值判定；只认对象）
            var sumEl = JsonRead.Truthy(r, "summary") ? JsonRead.Get(r, "summary")
                : JsonRead.Truthy(r, "checkSummary") ? JsonRead.Get(r, "checkSummary")
                : default;
            var hasSum = sumEl.ValueKind == JsonValueKind.Object;
            // verdict = r.verdict || (refused ? 'REFUSED' : r.status || '?')
            var verdict = JsonRead.Str(r, "verdict");
            if (string.IsNullOrEmpty(verdict))
                verdict = refused ? "REFUSED" : (JsonRead.Str(r, "status") is { Length: > 0 } st ? st : "?");

            var meta = new List<KvRow>();
            var profile = JsonRead.Obj(r, "profile");
            if (profile != null)
            {
                var p = profile.Value;
                var chainArr = JsonRead.StrArr(p, "chain");
                var chain = chainArr.Length > 0 ? S("Report.ChainLine", string.Join(" → ", chainArr)) : "";
                var type = JsonRead.Str(p, "type");
                var typeText = type is { Length: > 0 } ? S("Common.Paren", type) : ""; // 括注取串（P6 §4.6-C）
                meta.Add(new KvRow("profile", JsonRead.Show(JsonRead.Get(p, "name")) + typeText + chain));
            }
            meta.AddRange(ComboAndChainRows(r));
            // 激活行（doctor 报告）：r.activation && (active || stacks.length)
            var act = JsonRead.Obj(r, "activation");
            if (act != null)
            {
                var a = act.Value;
                var active = JsonRead.Str(a, "active") ?? "";
                var st = JsonRead.StrArr(a, "stacks");
                if (active.Length > 0 || st.Length > 0)
                {
                    var v = active.Length > 0
                        ? active + (st.Length > 0 ? S("Report.StackJoin", string.Join(S("Common.ListSeparator"), st)) : "")
                        : S("Report.StacksOnlyList", string.Join(S("Common.ListSeparator"), st)); // 清单分隔符取串（P6 §4.6-C）
                    meta.Add(new KvRow(S("Report.Activation"), v));
                }
            }
            if (JsonRead.Truthy(r, "reason")) meta.Add(new KvRow(S("Report.Reason"), JsonRead.Show(JsonRead.Get(r, "reason"))));
            if (JsonRead.Truthy(r, "gate")) meta.Add(new KvRow(S("Report.Gate"), JsonRead.Show(JsonRead.Get(r, "gate"))));

            var checks = JsonRead.Arr(r, "checks")
                .Select(c => new CheckRow(
                    JsonRead.Str(c, "id") ?? "",
                    JsonRead.Str(c, "title") ?? "",
                    JsonRead.Str(c, "detail") ?? "",
                    JsonRead.Str(c, "status") ?? ""))
                .ToList();
            return new ReportModel(ReportKind.Checks, verdict!, hasSum,
                JsonRead.Int(sumEl, "pass"), JsonRead.Int(sumEl, "warn"), JsonRead.Int(sumEl, "fail"),
                meta, checks, FixKeys(checks), "", new List<ReportBlock>(), "");
        }

        // 3. 清单：识别得出，但 P2 不渲染表格（无调用方）——与兜底同显示
        var command = JsonRead.Str(r, "command") ?? "";
        if (command == "list") return Raw(ReportKind.List);

        // 4. 写操作（use / activate / off / sync）
        if (command is "use" or "activate" or "off" or "sync")
        {
            var rows = new List<KvRow>();
            if (JsonRead.Truthy(r, "reason")) rows.Add(new KvRow(S("Report.Reason"), JsonRead.Show(JsonRead.Get(r, "reason")), Warn: true));
            rows.AddRange(ComboAndChainRows(r));
            var prof = JsonRead.Obj(r, "profile");
            if (prof != null && JsonRead.Truthy(prof.Value, "name"))
                rows.Add(new KvRow("profile", JsonRead.Show(JsonRead.Get(prof.Value, "name"))));
            if (JsonRead.Has(r, "updated"))
            {
                var symlink = JsonRead.Truthy(r, "symlinkChecked") ? JsonRead.Num(r, "symlinkChecked").ToString(System.Globalization.CultureInfo.InvariantCulture) : "0";
                var relinked = JsonRead.Truthy(r, "relinked") ? JsonRead.Num(r, "relinked").ToString(System.Globalization.CultureInfo.InvariantCulture) : "0";
                rows.Add(new KvRow(S("Report.CopyUpdated"), S("Report.CopyUpdatedValue",
                    JsonRead.Show(JsonRead.Get(r, "updated")), JsonRead.Show(JsonRead.Get(r, "changed")), symlink, relinked)));
            }
            if (JsonRead.Truthy(r, "cleaned"))
                rows.Add(new KvRow(S("Report.Cleaned"), S("Report.CountItems", JsonRead.Show(JsonRead.Get(r, "cleaned")))));

            var blocks = new List<ReportBlock>();
            var mounts = JsonRead.Arr(r, "mounts");
            if (mounts.Count > 0)
                blocks.Add(new ReportBlock(S("Report.MountsBlock", mounts.Count), string.Join("\n", mounts.Select(JsonRead.Show)), Warn: false, Mono: true));
            var overrides = JsonRead.Arr(r, "overrides")
                .Select(o => $"{JsonRead.Show(JsonRead.Get(o, "dst"))}: {JsonRead.Show(JsonRead.Get(o, "from"))} → {JsonRead.Show(JsonRead.Get(o, "to"))}")
                .ToList();
            if (overrides.Count > 0)
                blocks.Add(new ReportBlock(S("Report.OverridesBlock", overrides.Count), string.Join("\n", overrides), Warn: false, Mono: true));
            var warns = JsonRead.Arr(r, "warns")
                .Select(w => $"[{JsonRead.Show(JsonRead.Get(w, "code"))}] {JsonRead.Show(JsonRead.Get(w, "msg"))}")
                .ToList();
            if (warns.Count > 0)
                blocks.Add(new ReportBlock(S("Report.WarnsBlock", warns.Count), string.Join("\n", warns), Warn: true, Mono: false));

            return new ReportModel(ReportKind.Action, "", false, 0, 0, 0, rows, new List<CheckRow>(), new List<string>(),
                JsonRead.Str(r, "status") ?? "", blocks, JsonRead.Str(r, "note") ?? "");
        }

        // 5. 其余 → 兜底
        return Raw(ReportKind.Unknown);
    }

    private static ReportModel Raw(ReportKind kind) =>
        new(kind, "", false, 0, 0, 0, new List<KvRow>(), new List<CheckRow>(), new List<string>(), "", new List<ReportBlock>(), "");

    /// <summary>组合行与链行（两种形态同式）：combo 存在 → 组合行；chain 存在且没有 combo → 链行。</summary>
    private static IEnumerable<KvRow> ComboAndChainRows(JsonElement r)
    {
        var hasCombo = JsonRead.Truthy(r, "combo");
        if (hasCombo)
        {
            var combo = JsonRead.Get(r, "combo");
            var business = JsonRead.Truthy(combo, "business") ? JsonRead.Str(combo, "business")! : S("Report.None");
            yield return new KvRow(S("Report.Combo"), S("Report.ComboValue", business, string.Join(S("Common.ListSeparator"), JsonRead.StrArr(combo, "stacks")))); // 清单分隔符取串（P6 §4.6-C）
        }
        if (JsonRead.Truthy(r, "chain") && !hasCombo)
            yield return new KvRow(S("Report.Chain"), string.Join(" → ", JsonRead.StrArr(r, "chain")));
    }

    // ---- E-07 修复键（ReportPanel.vue:77-82 的意图写法） ----
    // Vue 仓里那一行的正则字面量首尾是两个退格控制符（U+0008）而不是 \b，fixKeys 恒为空——Vue 详情页的修复行从不出现
    // （11-design-p2.md R-16）。原生按意图写法实现：\b[A-Z][A-Z0-9_]{2,}\b。
    // 注意 JS 的 \b 是 ASCII 词边界（\w = [A-Za-z0-9_]），.NET 的 \b 默认按 Unicode 字母算——中文紧贴变量名时
    // .NET 会判「没有边界」而取不到键。所以用环视把 ASCII 边界写死，与 JS 逐字等价。
    private static readonly Regex EnvKeyPattern = new(@"(?<![A-Za-z0-9_])[A-Z][A-Z0-9_]{2,}(?![A-Za-z0-9_])", RegexOptions.Compiled);

    /// <summary>从 C-08（非通过且说明含 E-07）的说明里取环境变量名，按首次出现的次序去重。</summary>
    public static List<string> ExtractFixKeys(string? c08Detail)
    {
        var detail = c08Detail ?? "";
        if (!detail.Contains("E-07", StringComparison.Ordinal)) return new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var keys = new List<string>();
        foreach (Match m in EnvKeyPattern.Matches(detail))
        {
            if (seen.Add(m.Value)) keys.Add(m.Value);
        }
        return keys;
    }

    private static List<string> FixKeys(List<CheckRow> checks)
    {
        var c08 = checks.FirstOrDefault(c => c.Id == "C-08" && c.Status != "pass" && c.Detail.Contains("E-07", StringComparison.Ordinal));
        return c08 == null ? new List<string>() : ExtractFixKeys(c08.Detail);
    }

    // ---- 渲染 ----

    private void Render()
    {
        SummaryRow.Children.Clear();
        MetaList.Children.Clear();
        ChecksList.Children.Clear();
        FixRows.Children.Clear();
        BlocksList.Children.Clear();
        _fixInputs.Clear();
        SummaryRow.Visibility = Visibility.Collapsed;
        MetaBorder.Visibility = Visibility.Collapsed;
        ChecksBorder.Visibility = Visibility.Collapsed;
        FixRows.Visibility = Visibility.Collapsed;
        UnknownBorder.Visibility = Visibility.Collapsed;
        BlocksList.Visibility = Visibility.Collapsed;
        NoteText.Visibility = Visibility.Collapsed;

        if (_report == null)
        {
            Root.Visibility = Visibility.Collapsed;
            return;
        }
        Root.Visibility = Visibility.Visible;
        var r = _report.Value;
        var model = BuildModel(r);
        switch (model.Kind)
        {
            case ReportKind.Checks:
                RenderChecks(model);
                break;
            case ReportKind.Action:
                RenderAction(model);
                break;
            default: // Unknown / List：原始 JSON
                UnknownBorder.Visibility = Visibility.Visible;
                UnknownText.Text = JsonRead.Pretty(r);
                break;
        }
        RawText.Text = JsonRead.Pretty(r);
    }

    private void RenderChecks(ReportModel m)
    {
        // 判定芯片（verdictClass：PASS 绿 / WARN 琥珀 / 其余红——REFUSED、? 都落红）
        var chip = new ChipVm(m.Verdict,
            m.Verdict switch { "PASS" => "ChipOkBorderStyle", "WARN" => "ChipWarnBorderStyle", _ => "ChipFailBorderStyle" },
            m.Verdict switch { "PASS" => "ChipOkStyle", "WARN" => "ChipWarnStyle", _ => "ChipFailStyle" });
        var verdictEl = ChipElement.Create(chip, new Thickness(0, 0, 8, 0));
        AutomationProperties.SetAutomationId((FrameworkElement)verdictEl.Child, IdPrefix + "ReportVerdict");
        SummaryRow.Children.Add(verdictEl);
        if (m.HasSum) SummaryRow.Children.Add(CountsChip(m.Pass, m.Warn, m.Fail));
        SummaryRow.Visibility = Visibility.Visible;

        RenderMeta(m.Meta);
        if (m.Checks.Count > 0)
        {
            RenderCheckRows(m.Checks);
            ChecksBorder.Visibility = Visibility.Visible;
        }
        if (m.FixKeys.Count > 0)
        {
            RenderFixRows(m.FixKeys);
            FixRows.Visibility = Visibility.Visible;
        }
    }

    /// <summary>计数芯片：对勾 + pass · 警告 + warn · 叉 + fail（三个「图标 + 数字」）。</summary>
    private Border CountsChip(int pass, int warn, int fail)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new FontIcon { Glyph = ((char)0xE73E).ToString(), Style = Res<Style>("IconPassStyle") });
        row.Children.Add(CountText(pass, "PassCount", "ChipOkStyle"));
        row.Children.Add(Separator());
        row.Children.Add(new FontIcon { Glyph = ((char)0xE7BA).ToString(), Style = Res<Style>("IconWarnStyle") });
        row.Children.Add(CountText(warn, "WarnCount", "ChipWarnStyle"));
        row.Children.Add(Separator());
        row.Children.Add(new FontIcon { Glyph = ((char)0xE711).ToString(), Style = Res<Style>("IconFailStyle") });
        row.Children.Add(CountText(fail, "FailCount", "ChipFailStyle"));
        return new Border { Style = Res<Style>("ChipBorderStyle"), VerticalAlignment = VerticalAlignment.Center, Child = row };
    }

    // 数字与同组图标同色（.rp-c-ok / .rp-c-warn / .rp-c-fail）；三组之间以「空格·空格」相连
    private TextBlock Separator() => new() { Text = " · ", Style = Res<Style>("ChipPlainStyle"), VerticalAlignment = VerticalAlignment.Center };

    private TextBlock CountText(int n, string role, string styleKey)
    {
        var t = new TextBlock { Text = n.ToString(System.Globalization.CultureInfo.InvariantCulture), Style = Res<Style>(styleKey), VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetAutomationId(t, IdPrefix + "Report" + role);
        return t;
    }

    private void RenderAction(ReportModel m)
    {
        // 状态芯片 = r.status 原词（actionStatusClass 只认 ok / fail；实际取值 activated / off / synced / noop 都落 plain）
        var statusChip = ChipElement.Create(new ChipVm(m.Status, "ChipBorderStyle", "ChipPlainStyle"), new Thickness(0, 0, 8, 0));
        AutomationProperties.SetAutomationId((FrameworkElement)statusChip.Child, IdPrefix + "ReportStatusChip");
        SummaryRow.Children.Add(statusChip);
        SummaryRow.Visibility = Visibility.Visible;

        RenderMeta(m.Meta);
        if (m.Blocks.Count > 0)
        {
            foreach (var b in m.Blocks) BlocksList.Children.Add(BlockElement(b));
            BlocksList.Visibility = Visibility.Visible;
        }
        if (m.Note.Length > 0)
        {
            NoteText.Text = m.Note;
            NoteText.Visibility = Visibility.Visible;
        }
    }

    /// <summary>键值行表（.rp-kv）：96px 键列 + 自适应值列，行间细线。</summary>
    private void RenderMeta(List<KvRow> rows)
    {
        if (rows.Count == 0) return;
        for (var i = 0; i < rows.Count; i++)
        {
            if (i > 0) MetaList.Children.Add(new Border { Style = Res<Style>("RowSeparatorStyle") });
            MetaList.Children.Add(KvRowElement(rows[i]));
        }
        MetaBorder.Visibility = Visibility.Visible;
    }

    /// <summary>一个键值行（.rp-kv-row：96px 键列 + 自适应值列，内距 5×12）。</summary>
    private Border KvRowElement(KvRow row)
    {
        var grid = new Grid { ColumnSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new TextBlock { Text = row.Key, Style = Res<Style>("KvKeyStyle") });
        var value = new TextBlock { Text = row.Value, Style = Res<Style>(row.Warn ? "KvValueWarnStyle" : "KvValueStyle") };
        Grid.SetColumn(value, 1);
        grid.Children.Add(value);
        return new Border { Padding = new Thickness(12, 5, 12, 5), Child = grid };
    }

    private void RenderCheckRows(List<CheckRow> checks)
    {
        for (var i = 0; i < checks.Count; i++)
        {
            if (i > 0) ChecksList.Children.Add(new Border { Style = Res<Style>("RowSeparatorStyle") });
            var row = CheckRowElement(checks[i]);
            RoundEnds(row, i, checks.Count); // 首末行的 warn / fail 底色跟着盒子圆角收角
            ChecksList.Children.Add(row);
        }
    }

    /// <summary>检查行（.rp-check）：图标跨两行 ｜ 编号（等宽、强调色）+ 说明（次级色）｜ 标题（加粗）。</summary>
    private Border CheckRowElement(CheckRow c)
    {
        var grid = new Grid { ColumnSpacing = 0 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var icon = new FontIcon
        {
            Glyph = (c.Status switch { "pass" => (char)0xE73E, "warn" => (char)0xE7BA, _ => (char)0xE711 }).ToString(),
            Style = Res<Style>(c.Status switch { "pass" => "IconPassStyle", "warn" => "IconWarnStyle", _ => "IconFailStyle" }),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 2, 0, 0),
        };
        Grid.SetRowSpan(icon, 2);
        grid.Children.Add(icon);

        var id = new TextBlock { Text = c.Id, Style = Res<Style>("CheckIdStyle"), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 0, 0) };
        Grid.SetColumn(id, 1);
        grid.Children.Add(id);

        var title = new TextBlock { Text = c.Title, Style = Res<Style>("CheckTitleStyle") };
        Grid.SetColumn(title, 2);
        grid.Children.Add(title);

        if (c.Detail.Length > 0)
        {
            var detail = new TextBlock { Text = c.Detail, Style = Res<Style>("DetailTextStyle"), Margin = new Thickness(0, 2, 0, 0) };
            Grid.SetRow(detail, 1);
            Grid.SetColumn(detail, 1);
            Grid.SetColumnSpan(detail, 2);
            grid.Children.Add(detail);
        }

        var row = new Border { Padding = new Thickness(12, 6, 12, 6), Child = grid };
        // warn 行琥珀底、fail 行红底（其余不设底色）
        var bg = c.Status switch { "warn" => "RowWarnStyle", "fail" => "RowFailStyle", _ => null };
        if (bg != null) row.Style = Res<Style>(bg);
        return row;
    }

    /// <summary>块（挂载 / 跨层覆盖 / 告警）：标题行 + 正文（可换行、可选中）。</summary>
    private Border BlockElement(ReportBlock b)
    {
        var body = new StackPanel();
        var head = new TextBlock { Text = b.Title, Style = Res<Style>(b.Warn ? "BlockWarnHeadStyle" : "BlockHeadStyle") };
        body.Children.Add(new Border { Style = Res<Style>("BlockHeadBorderStyle"), Child = head }); // 底色与内距在外层 Border（TextBlock 没有 Background）
        body.Children.Add(new TextBlock
        {
            Text = b.Body,
            Style = Res<Style>(b.Mono ? "BlockMonoBodyStyle" : b.Warn ? "BlockWarnBodyStyle" : "BlockBodyStyle"),
        });
        return new Border { Style = Res<Style>(b.Warn ? "BoxWarnBorderStyle" : "BoxBorderStyle"), Child = body };
    }

    /// <summary>描边盒里的行底色是矩形，首末行要把朝外的两个角跟着盒子圆角收进去
    /// （Border 不裁剪子元素，不收的话底色会从盒子的圆角里露出来）。</summary>
    private static void RoundEnds(Border row, int index, int count)
    {
        const double r = 8; // = BoxBorderStyle 的 CornerRadius
        if (index == 0) row.CornerRadius = new CornerRadius(r, 0, 0, 0);
        if (index == count - 1)
            row.CornerRadius = new CornerRadius(row.CornerRadius.TopLeft, 0, 0, r);
    }

    // ---- E-07 修复表单（ReportPanel.vue:77-101） ----

    private sealed record FixInput(string Key, TextBox Box, Button Btn);
    private readonly List<FixInput> _fixInputs = new();
    private bool _fixing;
    private bool _alive = true;

    private void RenderFixRows(List<string> keys)
    {
        for (var i = 0; i < keys.Count; i++)
        {
            var key = keys[i];
            var grid = new Grid { ColumnSpacing = 8 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 760 }); // README 布局约定：窄表单用列定义限宽
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var keyText = new TextBlock { Text = key, Style = Res<Style>("MonoCaptionStyle"), VerticalAlignment = VerticalAlignment.Center };
            grid.Children.Add(keyText);
            var eq = new TextBlock { Text = " = ", VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(eq, 1);
            grid.Children.Add(eq);

            var box = new TextBox
            {
                PlaceholderText = S("Report.EnvPlaceholder", key),
                MinWidth = 240,
                Tag = key,
                VerticalAlignment = VerticalAlignment.Center,
            };
            box.TextChanged += OnFixTextChanged;
            box.KeyDown += OnFixKeyDown;
            Grid.SetColumn(box, 2);
            grid.Children.Add(box);

            var btn = new Button { Content = S("Report.ApplyFix"), IsEnabled = false, Tag = key, VerticalAlignment = VerticalAlignment.Center };
            btn.Click += OnFixClick;
            Grid.SetColumn(btn, 3);
            grid.Children.Add(btn);

            // AutomationId 只给第一行（实际只会有 BACKEND_ROOT 一个键；多键时其余行靠可读名）
            if (i == 0)
            {
                AutomationProperties.SetAutomationId(box, IdPrefix + "ReportFixBox");
                AutomationProperties.SetAutomationId(btn, IdPrefix + "ReportFixBtn");
            }
            _fixInputs.Add(new FixInput(key, box, btn));
            FixRows.Children.Add(grid);
        }
    }

    // 输入 trim 后为空或写入中 → 按钮禁用；写入中文字变「写入中…」
    private void OnFixTextChanged(object sender, TextChangedEventArgs e) => UpdateFixButtons();

    private void UpdateFixButtons()
    {
        foreach (var f in _fixInputs)
        {
            f.Btn.IsEnabled = !_fixing && f.Box.Text.Trim().Length > 0;
            f.Btn.Content = _fixing ? S("Report.Writing") : S("Report.ApplyFix");
        }
    }

    private void OnFixKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        if (sender is TextBox { Tag: string key }) _ = ApplyFixAsync(key);
    }

    private void OnFixClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string key }) _ = ApplyFixAsync(key);
    }

    /// <summary>POST .../fix {code:"E-07", payload:{key, value}}；成功 → 成功消息 + 换成新报告 + 上抛；失败 → 错误消息。</summary>
    private async Task ApplyFixAsync(string key)
    {
        var box = _fixInputs.FirstOrDefault(f => f.Key == key)?.Box;
        var value = (box?.Text ?? "").Trim();
        if (value.Length == 0 || _fixing || ProjectId.Length == 0) return;
        _fixing = true;
        UpdateFixButtons();
        try
        {
            var result = await Services.Api.FixAsync(ProjectId, "E-07", key, value);
            if (!_alive) return; // 页面已离开：过期响应丢弃
            var note = JsonRead.Str(JsonRead.Get(result, "fixed"), "note") ?? "";
            ShowMsg?.Invoke(InfoBarSeverity.Success, S("Report.FixDone", note), true);
            var newReport = JsonRead.Get(result, "report");
            SetReport(newReport.ValueKind == JsonValueKind.Undefined ? null : newReport);
            if (newReport.ValueKind != JsonValueKind.Undefined) Fixed?.Invoke(newReport);
        }
        catch (Exception e)
        {
            if (!_alive) return;
            ShowMsg?.Invoke(InfoBarSeverity.Error, S("Report.FixFailed", FailureText.Short(e, "E-07 修复")), false); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            _fixing = false;
            UpdateFixButtons(); // SetReport 已重建修复行；仍在原报告上时恢复按钮
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();

    // ---- AutomationId 拼装（§4.13：{前缀}Report + 角色） ----

    private void ApplyIds()
    {
        var p = IdPrefix + "Report";
        // 面板根 Id 挂在根容器上：根是 AutomationContentControl（自带自动化对等项，Border 给不了；见
        // AutomationContainer.cs 头注）——报告关掉时根折叠，这个 Id 就从 UIA 树里消失；各列表容器是 AutomationStackPanel
        AutomationProperties.SetAutomationId(Root, p + "Panel");
        AutomationProperties.SetAutomationId(TitleText, p + "Title");
        AutomationProperties.SetAutomationId(CloseBtn, p + "CloseBtn");
        AutomationProperties.SetAutomationId(MetaList, p + "MetaList");
        AutomationProperties.SetAutomationId(ChecksList, p + "Checks");
        AutomationProperties.SetAutomationId(FixRows, p + "FixRows");
        AutomationProperties.SetAutomationId(BlocksList, p + "Blocks");
        AutomationProperties.SetAutomationId(RawExpander, p + "RawExpander");
        AutomationProperties.SetAutomationId(RawText, p + "RawText");
    }

    // 样式两处来：本控件自己的 Resources（ReportPanel.xaml：图标 / 行 / 键值表 / 块……）与 App.xaml 的应用级共享样式
    // （芯片 Chip*Style、MonoCaptionStyle）。元素 Resources 的索引器只查它自己这本字典（含其合并字典），
    // 不会回退到 Application.Resources——所以先查本控件，再查应用级。
    private T Res<T>(string key) =>
        Resources.TryGetValue(key, out var local) ? (T)local : (T)Application.Current.Resources[key];

    internal static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
