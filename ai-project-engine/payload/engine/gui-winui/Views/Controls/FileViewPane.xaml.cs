// 文件查看面（第三期跨期复用件，12-design-p3.md D-P3-6）：左树 + 右正文 + 工具条（编辑/保存/取消 +
// 未保存放弃确认）。只管界面与确认对话框，不调任何接口——取树、读原文、保存三个动作由宿主注入，
// 经事件上抛（FileClick / EditClick / SaveClick / CancelClick）；面板自己不调接口、不发消息：
// 保存由宿主执行，成功与失败的反馈也由宿主发（D-WN-16 契约；宿主=文档分区 DocsSection，P5=栈详情页）。
// 公开面（P5 只能加可选成员，D-WN-16 冻结规则；与设计表的出入见 22-impl-p3.md「与设计的出入」）：
//   IdPrefix        全部 AutomationId 的前缀（文档分区传 Docs；P5 传 StackDetailFile）
//   TreeItems       平铺节点列表（FileTreeRow：节标题 / 组标题 / 文件项——显示名、完整路径、是否当前）
//   树四态          ShowTreeLoading / ShowTreeEmpty(空文案宿主给) / ShowTreeFailed(文本副文本宿主给) / 就绪=TreeItems
//   ActivePath      当前文档（树高亮与「编辑」钮的依据；高亮最终以本属性为准）
//   CanEdit         读成功且 editable 才置真——读失败不置真就没有「编辑」钮（P5 要求）
//   IsEditing / IsSaving / EditText / ShowEditError
//   Content         宿主给的阅读视图（MarkdownView）；滚动由面板给（MarkdownView 自身不滚动）
//   ToolLeading / ExtraPanels   两个插槽：工具条最前 / 工具条与两栏之间
//   TreeWidth / ViewMaxHeight   左栏宽度与两栏限高（缺省 300 / 560，即文档分区的值）
//   ConfirmDiscard + DiscardDialogTexts   丢弃未保存修改前的确认（标题/正文/确认钮文案宿主给）
//   EnterEdit(raw) / ExitEdit() / ShowEditError(text) / ApplyButtonTexts(...)
//   ConfirmLoseEditsAsync()   宿主侧切换文档（搜索命中、反链条目）前的同一确认；true=可切
//   ScrollContentToTop()      正文滚回顶部（第五期可选成员，P5 用；文档分区未用）
// 未保存修改的保护（对 Vue 的三处改进，D-P3-6 第 6 条）：「取消」改过才确认（保存失败过也照样确认——
// Vue 在有保存错误时跳过确认直接丢弃，是个会丢修改的缺口，不照搬）；编辑态下点树先确认，取消则不切换；
// 离开页面不拦截（与 Vue 一致，R-8）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

/// <summary>树节点类型（节标题 / 组标题 / 文件项）。</summary>
public enum FileTreeRowKind { Section, Group, Item }

/// <summary>树的一个平铺节点：Section 行 Text=节标题；Group 行 Text=组路径；Item 行 Text=显示名、Path=完整路径。
/// IsCurrent 是宿主给的当前态；面板渲染时与 ActivePath 任一命中即高亮。
/// 注：普通类而非 record——公开属性出现在 UserControl 上会被 XamlTypeInfo 生成器纳入并赋值，
/// record 的 init-only 访问器会编译失败（CS8852，本轮实证）。</summary>
public sealed class FileTreeRow
{
    public FileTreeRow(FileTreeRowKind kind, string text, string path, bool isCurrent)
    {
        Kind = kind;
        Text = text ?? "";
        Path = path ?? "";
        IsCurrent = isCurrent;
    }

    public FileTreeRowKind Kind { get; set; }
    public string Text { get; set; }
    public string Path { get; set; }
    public bool IsCurrent { get; set; }
}

/// <summary>树的显示行（面板内部：Id 带前缀、样式已解析、三种可见性互斥）。</summary>
public sealed class TreeRowVm
{
    public FileTreeRowKind Kind { get; init; }
    public string SectionTitle { get; init; } = "";
    public string GroupPath { get; init; } = "";
    public string FileName { get; init; } = "";
    public string FullPath { get; init; } = "";
    public string SectionId { get; init; } = "";
    public string GroupId { get; init; } = "";
    public string ItemId { get; init; } = "";
    public Style ItemStyle { get; init; } = QuietStyle();

    private static Style QuietStyle() => (Style)Application.Current.Resources["QuietButtonStyle"];

    public Visibility SectionVis => Kind == FileTreeRowKind.Section ? Visibility.Visible : Visibility.Collapsed;
    public Visibility GroupVis => Kind == FileTreeRowKind.Group ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ItemVis => Kind == FileTreeRowKind.Item ? Visibility.Visible : Visibility.Collapsed;
}

public sealed partial class FileViewPane : UserControl
{
    private List<FileTreeRow>? _treeItems;
    private string _activePath = "";
    private bool _canEdit;
    private bool _isEditing;
    private bool _isSaving;
    private string _enterText = "";     // 进入编辑时的原文——「取消」与切文档的「改过没有」判据（保存失败过也照样确认）
    private bool _crlfSource;           // 进入编辑时原文是否 CRLF 风格（含 \r\n）——保存时按原风格还原行尾
    private string _discardTitle = "";
    private string _discardMsg = "";
    private string _discardConfirmText = "";
    private string _editTip = "";
    private double _treeWidth = 300;
    private double _viewMaxHeight = 560;
    private bool _confirmDiscard = true;
    private string _editText = "";
    private string _saveText = "";
    private string _savingText = "";
    private string _cancelText = "";

    // 正文区四态（编辑态单独叠加）
    private enum ContentMode { Empty, Loading, Reading, Failed }
    private ContentMode _content = ContentMode.Empty;
    private string _contentText = "";
    private string _contentSub = "";

    private Style TreeItemActiveStyle => (Style)Resources["TreeItemActiveStyle"];

    public FileViewPane()
    {
        InitializeComponent();
        WirePaneInfoBar(EditBar);
        AssignIds();
    }

    // ---- InfoBar（PageBase 三件套是 Page 的 protected，面板自持一份同语义实现）----

    private static void WirePaneInfoBar(InfoBar bar)
    {
        bar.Visibility = Visibility.Collapsed;
        bar.Closed += (_, _) => bar.Visibility = Visibility.Collapsed;
    }

    private static void ClosePaneInfoBar(InfoBar bar)
    {
        bar.IsOpen = false;
        bar.Visibility = Visibility.Collapsed;
    }

    // ---- AutomationId（全部跟 IdPrefix 走）----

    private string _idPrefix = "";
    public string IdPrefix
    {
        get => _idPrefix;
        set { _idPrefix = value ?? ""; AssignIds(); RebuildTreeList(); }
    }

    private void AssignIds()
    {
        var p = _idPrefix;
        AutomationProperties.SetAutomationId(Toolbar, p + "Toolbar");
        AutomationProperties.SetAutomationId(TreeBox, p + "Tree");
        AutomationProperties.SetAutomationId(TreeList, p + "TreeList");
        TreeState.Prefix = p + "Tree";
        AutomationProperties.SetAutomationId(ContentBox, p + "Content");
        // 正文状态面板：Prefix 直接用 p——面板 Id = {p}State、文本 Id = {p}StateText（设计 §7 声明的 DocsState /
        // DocsStateText；此前写成 p + "State" 拼出 DocsStateState/DocsStateStateText，元素级冒烟 P3-24 抓到，22-impl-p3.md §11）
        ContentState.Prefix = p;
        AutomationProperties.SetAutomationId(Editor, p + "Editor");
        AutomationProperties.SetAutomationId(EditBar, p + "EditBar");
        AutomationProperties.SetAutomationId(EditBtn, p + "EditBtn");
        AutomationProperties.SetAutomationId(SaveBtn, p + "SaveBtn");
        AutomationProperties.SetAutomationId(CancelBtn, p + "CancelBtn");
    }

    // ---- 布局参数与插槽 ----

    /// <summary>左栏宽度（缺省 300，文档分区的值）。</summary>
    public double TreeWidth
    {
        get => _treeWidth;
        set { _treeWidth = value <= 0 ? 300 : value; TreeColumn.Width = new GridLength(_treeWidth); }
    }

    /// <summary>两栏限高（缺省 560；设计表叫 MaxHeight——与 FrameworkElement.MaxHeight 撞名，改名 ViewMaxHeight）。</summary>
    public double ViewMaxHeight
    {
        get => _viewMaxHeight;
        set
        {
            _viewMaxHeight = value <= 0 ? 560 : value;
            TreeScroll.MaxHeight = _viewMaxHeight;
            ContentScroll.MaxHeight = _viewMaxHeight;
        }
    }

    /// <summary>工具条最前的插槽（搜索框、搜索钮、引用钮都是宿主放的）。</summary>
    public UIElement? ToolLeading
    {
        get => ToolLeadingHost.Content as UIElement;
        set => ToolLeadingHost.Content = value;
    }

    /// <summary>工具条与两栏之间的插槽（引用面板、搜索结果）。</summary>
    public UIElement? ExtraPanels
    {
        get => ExtraHost.Content as UIElement;
        set
        {
            ExtraHost.Content = value;
            ExtraHost.Visibility = value == null ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    /// <summary>宿主给的阅读视图（MarkdownView 或状态面板）；面板把它放进右侧滚动盒。
    /// 有意隐藏 UserControl.Content（本控件的 XAML 内容是自身布局；宿主给的阅读视图进右侧滚动盒）。</summary>
    public new UIElement? Content
    {
        get => ContentScroll.Content as UIElement;
        set => ContentScroll.Content = value;
    }

    // ---- 确认对话框 ----

    /// <summary>是否在丢弃未保存修改前确认。</summary>
    public bool ConfirmDiscard
    {
        get => _confirmDiscard;
        set => _confirmDiscard = value;
    }

    /// <summary>确认对话框三文案（宿主给：标题 / 正文 / 确认钮）。</summary>
    public (string Title, string Message, string ConfirmText) DiscardDialogTexts
    {
        get => (_discardTitle, _discardMsg, _discardConfirmText);
        set { (_discardTitle, _discardMsg, _discardConfirmText) = value; }
    }

    /// <summary>「编辑」钮的悬停提示（宿主给；tooltip 不经 UIA 暴露，只给真机肉眼）。</summary>
    public string EditTip
    {
        get => _editTip;
        set { _editTip = value ?? ""; ToolTipService.SetToolTip(EditBtn, _editTip); }
    }

    // ---- 树 ----

    /// <summary>平铺节点列表（非空赋值即「树就绪」：状态面板收起、列表上屏）。</summary>
    public List<FileTreeRow>? TreeItems
    {
        get => _treeItems;
        set { _treeItems = value; RebuildTreeList(); }
    }

    public void ShowTreeLoading()
    {
        _treeItems = null;
        TreeState.Load();
        TreeScroll.Visibility = Visibility.Collapsed;
    }

    public void ShowTreeEmpty(string text)
    {
        _treeItems = null;
        TreeState.Empty(text);
        TreeScroll.Visibility = Visibility.Collapsed;
    }

    public void ShowTreeFailed(string text, string subText = "")
    {
        _treeItems = null;
        TreeState.Fail(text, subText);
        TreeScroll.Visibility = Visibility.Collapsed;
    }

    /// <summary>当前文档（树高亮与「编辑」钮的依据）。变了就重建行（行轻量，重建比逐行改样式可靠）。</summary>
    public string ActivePath
    {
        get => _activePath;
        set { _activePath = value ?? ""; RebuildTreeList(); UpdateButtons(); }
    }

    private void RebuildTreeList()
    {
        if (_treeItems == null || _treeItems.Count == 0) return;
        TreeList.ItemsSource = _treeItems.Select(MapRow).ToList();
        TreeState.State = PanelState.None;
        TreeScroll.Visibility = Visibility.Visible;
    }

    private TreeRowVm MapRow(FileTreeRow r)
    {
        var isCurrent = r.Kind == FileTreeRowKind.Item && (r.Path == _activePath || r.IsCurrent);
        return new TreeRowVm
        {
            Kind = r.Kind,
            SectionTitle = r.Kind == FileTreeRowKind.Section ? r.Text : "",
            GroupPath = r.Kind == FileTreeRowKind.Group ? r.Text : "",
            FileName = r.Kind == FileTreeRowKind.Item ? r.Text : "",
            FullPath = r.Kind == FileTreeRowKind.Item ? r.Path : "",
            SectionId = _idPrefix + "TreeSection",
            GroupId = _idPrefix + "TreeGroup",
            ItemId = _idPrefix + "TreeItem",
            ItemStyle = isCurrent ? TreeItemActiveStyle : (Style)Application.Current.Resources["QuietButtonStyle"],
        };
    }

    // 树行点击：编辑态且有未保存修改 → 先弹同一确认，取消则不切换（D-P3-6 第 6 条）
    private async void OnTreeItemClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is not Button { Tag: string path } || path.Length == 0) return;
            if (!await ConfirmLoseEditsAsync()) return;
            FileClick?.Invoke(path);
        }
        catch (Exception ex) { FailureText.LogUnexpected(ex, "树行点击失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    // ---- 正文区四态 ----

    public void ShowContentPick(string text) => SetContent(ContentMode.Empty, text, "");

    public void ShowContentLoading() => SetContent(ContentMode.Loading, "", "");

    public void ShowContentFailed(string text, string subText = "") => SetContent(ContentMode.Failed, text, subText);

    /// <summary>正文就绪（宿主在 Markdown 渲染完成后调）：阅读视图上屏。</summary>
    public void ShowReading() => SetContent(ContentMode.Reading, "", "");

    /// <summary>正文滚回顶部（第五期加的可选成员，D-WN-16 冻结规则允许加可选成员/重载：栈详情页打开
    /// 文件后要把正文滚回顶部——14-design-p5.md §4.2「正文里的链接」表；文档分区未用，缺省行为不变）。
    /// 编辑态不动（编辑框有自己的滚动）。新 ScrollView 没有 ChangeView，用 ScrollTo（MarkdownView 同款）。</summary>
    public void ScrollContentToTop()
    {
        if (_isEditing) return;
        ContentScroll.ScrollTo(0, 0);
    }

    private void SetContent(ContentMode mode, string text, string sub)
    {
        _content = mode;
        _contentText = text;
        _contentSub = sub;
        UpdateContentArea();
    }

    private void UpdateContentArea()
    {
        if (_isEditing)
        {
            ContentState.State = PanelState.None;
            ContentScroll.Visibility = Visibility.Collapsed;
            EditHost.Visibility = Visibility.Visible;
            return;
        }
        EditHost.Visibility = Visibility.Collapsed;
        if (_content == ContentMode.Reading)
        {
            ContentState.State = PanelState.None;
            ContentScroll.Visibility = Visibility.Visible;
            return;
        }
        ContentScroll.Visibility = Visibility.Collapsed;
        switch (_content)
        {
            case ContentMode.Empty:
                ContentState.Empty(_contentText);
                break;
            case ContentMode.Loading:
                ContentState.Load();
                break;
            case ContentMode.Failed:
                ContentState.Fail(_contentText, _contentSub);
                break;
        }
    }

    // ---- 编辑态 ----

    public bool CanEdit
    {
        get => _canEdit;
        set { _canEdit = value; UpdateButtons(); }
    }

    public bool IsEditing
    {
        get => _isEditing;
        private set { _isEditing = value; UpdateButtons(); UpdateContentArea(); }
    }

    public bool IsSaving
    {
        get => _isSaving;
        set { _isSaving = value; UpdateButtons(); }
    }

    // ---- 行尾补偿（WinUI TextBox 把 \n 与 \r\n 归一为 \r，读写两个方向都要补偿——独立验收 a/b 的同一根因）----

    private static string NormalizeLf(string s) => s.Replace("\r\n", "\n").Replace('\r', '\n');

    private string RestoreEndings(string s) => _crlfSource ? s.Replace("\n", "\r\n") : s;

    /// <summary>编辑框内容（保存时宿主从这里取）。读侧把 TextBox 的行尾归一补偿回去：TextBox 内部把
    /// \n（与 \r\n）归一为 \r，原样发送会把用户没碰的行改写成孤立 CR（独立验收 b）——先归一为 \n，
    /// 再按进入编辑时的文件行尾风格还原（LF 文件保持 LF、CRLF 文件保持 CRLF、混合行尾按 CRLF）。</summary>
    public string EditText
    {
        get => RestoreEndings(NormalizeLf(Editor.Text));
        set => Editor.Text = value ?? "";
    }

    /// <summary>有没有未保存的修改：两侧都行尾归一后逐字比较——TextBox 把 \n 归一为 \r，直接比较会让
    /// 未改动的多行文档也判「改过」、点取消误弹放弃确认（独立验收 a）。保存失败过也照样算「改过」——
    /// Vue 跳过确认是缺口，不照搬。</summary>
    public bool IsDirty => _isEditing && !string.Equals(NormalizeLf(Editor.Text), NormalizeLf(_enterText), StringComparison.Ordinal);

    /// <summary>宿主驱动：进入编辑态（拿磁盘最新原文后调）。记下进入时的原文与行尾风格，作「改过没有」
    /// 的判据与保存还原的依据。</summary>
    public void EnterEdit(string raw)
    {
        _enterText = raw ?? "";
        _crlfSource = _enterText.Contains("\r\n");
        EditText = _enterText;
        ClosePaneInfoBar(EditBar);
        IsEditing = true;
        Editor.Focus(FocusState.Programmatic);
    }

    /// <summary>宿主驱动：退出编辑态（确认放弃 / 打开别的文档 / 保存成功后）。回阅读视图（内容不重取）。</summary>
    public void ExitEdit()
    {
        ClosePaneInfoBar(EditBar);
        IsEditing = false;
        IsSaving = false;
    }

    /// <summary>宿主驱动：保存 / 编辑读取失败的错误条（原样显示服务端短句；留在编辑态，内容不丢）。</summary>
    public void ShowEditError(string text)
    {
        EditBar.Severity = InfoBarSeverity.Error;
        EditBar.Message = text;
        EditBar.Visibility = Visibility.Visible;
        EditBar.IsOpen = true;
    }

    /// <summary>宿主侧切换文档（搜索命中、反链条目）前的同一确认：无未保存修改或宿主未开确认 → true；
    /// 改过 → 弹「放弃修改」，确认 true、取消 false（确认后不在此处退编辑态——宿主随后的打开流程会 ExitEdit）。</summary>
    public async Task<bool> ConfirmLoseEditsAsync()
    {
        if (!_isEditing || !_confirmDiscard) return true;
        if (!IsDirty) return true;
        return await ShowDiscardDialogAsync();
    }

    private async Task<bool> ShowDiscardDialogAsync()
    {
        var root = XamlRoot;
        if (root == null)
        {
            ServerHost.Log("放弃修改确认：XamlRoot 不可用（按取消处理）");
            return false;
        }
        try
        {
            return await ConfirmDialog.ConfirmAsync(root, _discardTitle, _discardMsg, _discardConfirmText);
        }
        catch (Exception e)
        {
            FailureText.LogUnexpected(e, "放弃修改确认失败（按取消处理）"); // i18n-ignore: 诊断日志（不上屏）
            return false;
        }
    }

    // ---- 事件上抛 ----

    private void OnEditClick(object sender, RoutedEventArgs e) => EditClick?.Invoke();

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (_isSaving) return;
        SaveClick?.Invoke();
    }

    private async void OnCancelClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_isSaving) return;
            // 改过才确认；没改过直接退出不打扰（D-P3-6 第 6 条）。确认=false 时留在编辑态
            if (IsDirty && _confirmDiscard && !await ShowDiscardDialogAsync()) return;
            CancelClick?.Invoke();
        }
        catch (Exception ex) { FailureText.LogUnexpected(ex, "取消编辑失败"); } // i18n-ignore: 诊断日志（不上屏）
    }

    /// <summary>宿主侧事件：点树里的文件（面板已做过未保存确认）。</summary>
    public event Action<string>? FileClick;

    /// <summary>宿主侧事件：点「编辑」（宿主重新取一次原文，成功后 EnterEdit）。</summary>
    public event Action? EditClick;

    /// <summary>宿主侧事件：点「保存」（宿主以 EditText 执行保存，成功失败反馈都由宿主发）。</summary>
    public event Action? SaveClick;

    /// <summary>宿主侧事件：点「取消」（面板已做过未保存确认；宿主退编辑态回阅读视图）。</summary>
    public event Action? CancelClick;

    // ---- 按钮文字与可见性 ----

    /// <summary>按钮文案注入（Common.Edit / Common.Save / Common.Saving / Common.Cancel）。</summary>
    public void ApplyButtonTexts(string edit, string save, string saving, string cancel)
    {
        _editText = edit;
        _saveText = save;
        _savingText = saving;
        _cancelText = cancel;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var showEdit = _canEdit && _activePath.Length > 0 && !_isEditing;
        EditBtn.Visibility = showEdit ? Visibility.Visible : Visibility.Collapsed;
        SaveBtn.Visibility = _isEditing ? Visibility.Visible : Visibility.Collapsed;
        CancelBtn.Visibility = _isEditing ? Visibility.Visible : Visibility.Collapsed;
        EditBtn.Content = _editText;
        SaveBtn.Content = _isSaving && _savingText.Length > 0 ? _savingText : _saveText;
        SaveBtn.IsEnabled = !_isSaving;
        CancelBtn.Content = _cancelText;
        CancelBtn.IsEnabled = !_isSaving;
    }
}
