// 激活（第二期，11-design-p2.md §4.7；ActivateSection.vue 逐函数平移）：业务单选（可不选）⊕ 栈多选 → 组合激活。
// 选择与链推演（ActivateSection.vue:19-28；「本地链预演为展示用途，权威以 core 返回为准」）：
//   · 初值来自 /profiles：业务 = activation.active（没有则不选）；勾选 = activation.stacks 的全部；
//   · 最终栈 = 业务的 depends 在前 ⊕ 勾选增量，保序去重；链 = 最终栈 + （业务，若选了）；
//   · 「链内」芯片：选了业务、且该栈在业务的 depends 里；
//   · 边界（与 Vue 一致）：activation 里有、但不在可选清单里的名字（业务解析失败、栈不可选）——界面上
//     没有对应的单选 / 复选项，但它仍在选择集合里，预览与应用请求都带着它。
// 界面取数口径（ActivateSection.vue:19-20）：业务 = parseOk && type=="business"；
//   栈 = parseOk && type=="techstack" && selectableAsStack。
// 写后上抛：应用激活 / 报告面板修复 → RequestRefresh(Overview)；off → RequestRefresh(ActivationOff)。
// 收到 SetRow(row, ActivationOff)（本区 off 与状态与操作区 off 两种来源都算）→ 清掉报告面板、重取 /profiles、
//   选择复位为服务端现状（Vue 只有本区自己的 off 会复位，V-7）。
// 与 Vue 的差异 V-5：取数失败 = 就地失败态 + 同文错误消息（Vue 只发消息、分区停在「加载中…」）。
namespace EngineGuiWinUI;

using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

/// <summary>激活分区的可回放状态：当前选择、开着的报告、已取到的 /profiles（重建时免重取）。</summary>
public sealed record ActivateSectionState(string Business, string[] Checked, JsonElement? Report, ProfilesResult? Profiles);

public sealed partial class ActivateSection : UserControl, IProjectSection
{
    public string SectionId => "activate";
    public FrameworkElement? AnchorTarget => Box.TitleElement;

    private IDetailSectionHost? _host;
    private string _projectId = "";
    private string _root = "";
    private bool _alive = true;
    private bool _hasRow;
    private bool _rowUnreadable;

    private ProfilesResult? _profiles; // null = 未取到（加载中 / 失败 / 未开始）
    private bool _everFetched;         // 取过数（成功或失败）——之后只有 ActivationOff 才重取
    private int _loadSeq;              // 过期响应丢弃（D-WN-15.6）

    private string _business = "";     // '' = 不选业务（仅技术栈）
    private readonly List<string> _checked = new();
    private bool _applying;
    private bool _offing;
    private bool _syncing;             // 程序化改选中项期间不理会 Checked / Unchecked
    private bool _installingMissing;   // 缺栈一键安装在途（防重入）

    private readonly Dictionary<string, RadioButton> _bizRadios = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CheckBox> _stackChecks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Border> _chainChips = new(StringComparer.Ordinal);

    public ActivateSection()
    {
        InitializeComponent();
        Box.Title = S("Activate.Title");
        State.Prefix = "Activate";                 // 普通属性，代码侧赋
        Report.IdPrefix = "Activate";
        UnreadableText.Text = S("Activate.Unreadable");
        BizTitle.Text = S("Activate.BusinessTitle");
        BizNone.Content = S("Activate.NoBusiness");
        StackTitle.Text = S("Activate.StacksTitle");
        OffBtn.Content = "off"; // 命令名字面量（ActivateSection.vue:111；不是文案）
        Report.CloseRequested += () => Report.SetReport(null);
        Report.Fixed += _ => _host?.RequestRefresh(ProjectChange.Overview); // 修复落盘：换成新报告 + 重拉总览
        Unloaded += (_, _) => { _alive = false; _loadSeq++; };
        Loaded += (_, _) => _alive = true;
        UpdateFoot();
    }

    public void Init(IDetailSectionHost host, string projectId, object? restoredState)
    {
        _host = host;
        _projectId = projectId ?? "";
        Report.ProjectId = _projectId;
        Report.ShowMsg = host.ShowMsg;
        if (restoredState is ActivateSectionState state)
        {
            _business = state.Business ?? "";
            _checked.Clear();
            _checked.AddRange(state.Checked ?? Array.Empty<string>());
            if (state.Profiles != null)
            {
                _profiles = state.Profiles;
                _everFetched = true;
                RebuildLists();
                UpdateChain();
                UpdateFoot();
            }
            Report.SetReport(state.Report); // 标题里的路径等 SetRow 带来总览行后再补
        }
    }

    public void SetRow(ProjectOverviewRow? row, ProjectChange reason)
    {
        if (row == null) return;
        _root = row.Root ?? "";
        _hasRow = true;
        _rowUnreadable = row.IsError;

        if (reason == ProjectChange.ActivationOff)
        {
            // 任何一处 off 之后：清掉本区报告面板，重新取 /profiles，选择复位为服务端现状
            Report.SetReport(null);
            _ = LoadAsync();
        }
        else if (reason == ProjectChange.StackInstalled)
        {
            // 页头一键安装缺栈成功（D-SM-14.2）：重取 /profiles，新装的栈出现在复选清单
            _ = LoadAsync();
        }
        else if (!_everFetched && !_rowUnreadable)
        {
            // 第一次拿到行时取数；或还没取过数而此刻行已可读（例如改绑成功之后）——Vue 不会在此时重取
            _ = LoadAsync();
        }

        // Overview 刷新不动选择与报告面板（用户正在选的组合不被刷新冲掉），只更新不可读态与报告标题里的路径
        if (Report.Report != null) Report.Title = S("Activate.ReportTitle", _root);
        ShowState();
    }

    public object? CaptureState() => new ActivateSectionState(_business, _checked.ToArray(), Report.Report, _profiles);

    // ---- 取数（ActivateSection.vue load） ----

    private async Task LoadAsync()
    {
        _everFetched = true;
        _profiles = null;
        var seq = ++_loadSeq;
        if (_rowUnreadable)
        {
            ShowState(); // 不可读：不取数，只显示提示
            return;
        }
        State.Load();
        ShowState();
        try
        {
            var list = await Services.Api.GetProfilesAsync(_projectId);
            if (!_alive || seq != _loadSeq) return;
            _profiles = list;
            _business = list.Activation?.Active ?? "";
            _checked.Clear();
            _checked.AddRange(list.Activation?.Stacks ?? Array.Empty<string>());
            RebuildLists();
            UpdateChain();
            UpdateFoot();
            ShowState();
        }
        catch (Exception e)
        {
            if (!_alive || seq != _loadSeq) return;
            // 就地失败态 + 同文错误消息条。n1：服务端短句 ｜ 引擎不可用（503）｜ 通用句（非服务端异常，原文已进日志）
            var why = FailureText.IsEngineDown(e) ? S("PageList.EngineDown") : FailureText.Short(e, "读取 profiles 失败"); // i18n-ignore: 诊断日志（不上屏）
            var text = S("Activate.LoadFailed", why);
            State.Fail(text);
            _host?.ShowMsg(InfoBarSeverity.Error, text);
            ShowState();
        }
    }

    // 当前该显示哪一块：未拿到行 → 全收起；不可读 → 提示行；未取到 profiles → 状态面板；否则 → 已加载面板
    private void ShowState()
    {
        UnreadableText.Visibility = _hasRow && _rowUnreadable ? Visibility.Visible : Visibility.Collapsed;
        State.Visibility = _hasRow && !_rowUnreadable && _profiles == null ? Visibility.Visible : Visibility.Collapsed;
        LoadedPanel.Visibility = _hasRow && !_rowUnreadable && _profiles != null ? Visibility.Visible : Visibility.Collapsed;
        UpdateMissingRow();
    }

    // 缺技术栈行（D-SM-14.2）：/profiles 的 missingStacks 非空才显示；文本 = Activate.MissingStacks 代名字
    private void UpdateMissingRow()
    {
        var missing = _profiles?.MissingStacks ?? new List<MissingStack>();
        var visible = _hasRow && !_rowUnreadable && _profiles != null && missing.Count > 0;
        MissingRow.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        MissingText.Text = visible ? S("Activate.MissingStacks", string.Join(", ", missing.Select(m => m.Name ?? ""))) : "";
        MissingInstallBtn.Content = S("Activate.MissingInstallBtn");
        MissingInstallBtn.IsEnabled = !_installingMissing;
    }

    // 一键安装（D-SM-14.2）：按 missingStacks 顺序逐个 POST /api/stack-market/install；首个失败即停并显示服务端短句；
    // 有成功即重取 /profiles（LoadAsync），新装的栈出现在复选清单、缺栈行随新数据消失
    private async void OnMissingInstallClick(object sender, RoutedEventArgs e)
    {
        if (_installingMissing || _host == null) return;
        var missing = _profiles?.MissingStacks;
        if (missing == null || missing.Count == 0) return;
        _installingMissing = true;
        UpdateMissingRow();
        var okMsgs = new List<string>();
        string? failMsg = null;
        try
        {
            foreach (var m in missing)
            {
                var name = m.Name ?? "";
                if (name.Length == 0) continue;
                try
                {
                    var r = await Services.Api.InstallStackAsync(name);
                    okMsgs.Add(S("PageStacks.InstalledToast", name, r.Version ?? ""));
                }
                catch (Exception ex)
                {
                    if (!_alive) return;
                    if (ex is EngineApiException { Local: false } ae)
                    {
                        ServerHost.Log($"一键安装缺失技术栈（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
                        failMsg = ae.Message;
                    }
                    else
                    {
                        FailureText.LogUnexpected(ex, "一键安装缺失技术栈"); // i18n-ignore: 诊断日志（不上屏）
                        failMsg = PageStacksActionFailed();
                    }
                    break; // 首个失败即停，其余不继续
                }
            }
        }
        finally
        {
            _installingMissing = false;
        }
        if (!_alive) return;
        if (okMsgs.Count > 0) await LoadAsync();
        else UpdateMissingRow();
        if (failMsg != null) _host?.ShowMsg(InfoBarSeverity.Error, failMsg);
        else if (okMsgs.Count > 0)
            _host?.ShowMsg(InfoBarSeverity.Success, string.Join(S("Common.SemicolonSeparator"), okMsgs), autoClose: true);
    }

    private static string PageStacksActionFailed() => S("PageStacks.ActionFailed");

    // ---- 选择界面（按 /profiles 生成） ----

    private IEnumerable<ProfileItem> AllProfiles => _profiles?.Profiles ?? new List<ProfileItem>();
    private IEnumerable<ProfileItem> Businesses => AllProfiles.Where(x => x.ParseOk && x.Type == "business");
    private IEnumerable<ProfileItem> Stacks => AllProfiles.Where(x => x.ParseOk && x.Type == "techstack" && x.SelectableAsStack);

    /// <summary>某档案的 depends（在全部档案里找，不限可选清单）。</summary>
    private string[] DependsOf(string name) =>
        AllProfiles.FirstOrDefault(x => x.Name == name)?.Depends ?? Array.Empty<string>();

    /// <summary>可见文字的后半段：名称与来源间的间隔符（Common.WideSpace，zh=全角空格/en=半角空格，P6 表 B-3）
    /// + 来源（engine=旧版内置 / library=本地栈库 / 其它=项目仓本仓，D-SM-14.2 F-2 三分支）+ 「 · 类型」+
    /// 可选的「 · 当前激活」。</summary>
    private TextBlock MutedPart(ProfileItem item, string typeWord, bool currentlyActive)
    {
        var origin = item.Origin == "engine" ? S("Activate.OriginEngine")
            : item.Origin == "library" ? S("Activate.OriginLibrary")
            : S("Activate.OriginLocal");
        return new TextBlock
        {
            Text = S("Common.WideSpace") + origin + " · " + typeWord + (currentlyActive ? S("Activate.CurrentlyActive") : ""),
            Style = (Style)Resources["ItemMutedStyle"], // 样式在本分区的 Resources 里（ActivateSection.xaml）
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private void RebuildLists()
    {
        _syncing = true; // 程序化改选中项：下面的 Checked / Unchecked 不当作用户操作
        try
        {
            foreach (var radio in _bizRadios.Values) BizList.Children.Remove(radio);
            foreach (var box in _stackChecks.Values) StackList.Children.Remove(box);
            _bizRadios.Clear();
            _stackChecks.Clear();
            _chainChips.Clear();

            foreach (var b in Businesses)
            {
                var name = b.Name;
                var radio = new RadioButton
                {
                    GroupName = "ActivateBusiness",
                    MinWidth = 0,
                    Padding = new Thickness(6, 3, 0, 3),
                    Tag = name,
                    IsChecked = _business == name,
                    Content = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Children =
                        {
                            new TextBlock { Text = name, Style = (Style)Resources["ItemNameStyle"], VerticalAlignment = VerticalAlignment.Center },
                            MutedPart(b, "business", b.Active),
                        },
                    },
                };
                AutomationProperties.SetName(radio, name); // 可读名 = 档案名
                radio.Checked += (_, _) =>
                {
                    if (_syncing) return;
                    _business = name;
                    OnSelectionChanged();
                };
                _bizRadios[name] = radio;
                BizList.Children.Add(radio);
            }
            // activation.active 不在可选清单里（业务解析失败）时：没有任何单选被选中，但它在选择集合里
            BizNone.IsChecked = _business.Length == 0;

            foreach (var s in Stacks)
            {
                var name = s.Name;
                var chip = ChipElement.Create(new ChipVm(S("Activate.InChain"), "ChipBorderStyle", "ChipPlainStyle"), new Thickness(8, 0, 0, 0));
                chip.VerticalAlignment = VerticalAlignment.Center;
                chip.Visibility = Visibility.Collapsed; // 命中「链内」才出（UpdateChain）
                var box = new CheckBox
                {
                    MinWidth = 0,
                    Padding = new Thickness(6, 3, 0, 3),
                    Tag = name,
                    IsChecked = _checked.Contains(name),
                    Content = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Children =
                        {
                            new TextBlock { Text = name, Style = (Style)Resources["ItemNameStyle"], VerticalAlignment = VerticalAlignment.Center },
                            MutedPart(s, "techstack", currentlyActive: false),
                            chip,
                        },
                    },
                };
                AutomationProperties.SetName(box, name); // 可读名 = 档案名
                box.Checked += (_, _) =>
                {
                    if (_syncing) return;
                    if (!_checked.Contains(name)) _checked.Add(name);
                    OnSelectionChanged();
                };
                box.Unchecked += (_, _) =>
                {
                    if (_syncing) return;
                    _checked.RemoveAll(x => x == name);
                    OnSelectionChanged();
                };
                _stackChecks[name] = box;
                _chainChips[name] = chip;
                StackList.Children.Add(box);
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private void OnBizNoneChecked(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;
        _business = "";
        OnSelectionChanged();
    }

    private void OnSelectionChanged()
    {
        UpdateChain();
        UpdateFoot();
    }

    // 「链内」芯片：选了业务、且该栈在业务的 depends 里
    private void UpdateChain()
    {
        var depends = _business.Length > 0 ? DependsOf(_business) : Array.Empty<string>();
        foreach (var (name, chip) in _chainChips)
            chip.Visibility = depends.Contains(name) ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>最终栈 = 业务的 depends 在前 ⊕ 勾选增量，保序去重。</summary>
    private List<string> FinalStacks()
    {
        var list = new List<string>();
        foreach (var s in _business.Length > 0 ? DependsOf(_business) : Array.Empty<string>())
            if (!list.Contains(s)) list.Add(s);
        foreach (var s in _checked)
            if (!list.Contains(s)) list.Add(s);
        return list;
    }

    private bool EmptyCombo => _business.Length == 0 && _checked.Count == 0;

    // 底部行：链预演 + 应用钮（空组合或进行中禁用）+ off 钮
    private void UpdateFoot()
    {
        var chain = FinalStacks();
        if (_business.Length > 0) chain.Add(_business);
        PreviewText.Text = EmptyCombo
            ? S("Activate.EmptyCombo")
            : S("Activate.ChainPreview", string.Join(" → ", chain)); // 链的连接符：空格、箭头、空格
        ApplyBtn.IsEnabled = !EmptyCombo && !_applying && !_offing;
        ApplyBtn.Content = _applying ? S("Activate.Applying") : S("Activate.ApplyBtn");
        ToolTipService.SetToolTip(ApplyBtn, EmptyCombo ? S("Activate.EmptyComboTitle") : null);
        OffBtn.IsEnabled = !_applying && !_offing; // 两个写操作互斥进行（D-WN-15.5）
    }

    // ---- 应用激活（ActivateSection.vue apply） ----

    private async void OnApplyClick(object sender, RoutedEventArgs e)
    {
        if (EmptyCombo || _applying || _offing || _host == null) return; // 空组合等价 off——清空走 off 钮，不发请求
        _applying = true;
        UpdateFoot();
        try
        {
            var business = _business.Length > 0 ? _business : null;
            var stacks = _checked.ToArray();
            var result = await Services.Api.ActivateAsync(_projectId, business, stacks);
            if (!_alive) return;
            Report.ProjectId = _projectId;
            Report.Title = S("Activate.ReportTitle", _root);
            Report.SetReport(result);
            var refused = result.HasValue && JsonRead.Str(result.Value, "status") == "refused";
            if (refused) _host.ShowMsg(InfoBarSeverity.Error, S("Activate.RefusedToast"));
            else _host.ShowMsg(InfoBarSeverity.Success, S("Activate.DoneToast"), autoClose: true);
            _host.RequestRefresh(ProjectChange.Overview);
        }
        catch (Exception ex)
        {
            if (!_alive) return;
            _host.ShowMsg(InfoBarSeverity.Error, S("Activate.FailedToast", FailureText.Short(ex, "激活失败"))); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            _applying = false;
            if (_alive) UpdateFoot();
        }
    }

    // ---- off（ActivateSection.vue off）：确认 → 请求 → 成功消息 → 上抛 ActivationOff；不弹报告面板 ----

    private async void OnOffClick(object sender, RoutedEventArgs e)
    {
        if (_applying || _offing || _host == null) return;
        // 确认对话框用状态与操作区的三键（ActivateSection.vue:66）；取消 / Esc / 弹出失败都 → 什么也不做
        var confirmed = await ConfirmDialog.ConfirmAsync(XamlRoot, S("Ops.OffConfirmTitle"), S("Ops.OffConfirmMsg", _root), S("Ops.OffConfirmBtn"));
        if (!confirmed || !_alive || _host == null) return;
        _offing = true;
        UpdateFoot();
        try
        {
            await Services.Api.PostProjectActionAsync(_projectId, "off");
            if (!_alive) return;
            _host.ShowMsg(InfoBarSeverity.Success, S("Activate.OffToast"), autoClose: true);
            // 页面重拉总览后 SetRow(row, ActivationOff) 回到本区：清报告、重取 /profiles、选择复位
            _host.RequestRefresh(ProjectChange.ActivationOff);
        }
        catch (Exception ex)
        {
            if (!_alive) return;
            _host.ShowMsg(InfoBarSeverity.Error, S("Activate.OffFailed", FailureText.Short(ex, "off 失败"))); // i18n-ignore: 诊断日志（不上屏）
        }
        finally
        {
            _offing = false;
            if (_alive) UpdateFoot();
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
