// 领域视图分区（第四期，13-design-p4.md §3 / §6；DomainsSection.vue 对应物）：详情页内分区（流水线条之后、
// 状态与操作之前，DetailSectionRegistry 的 domains 行）。
// 界面装配与编排在本类；状态机、取数、投影在 DomainsSectionViewModel；两个布局函数在 DomainsGraphLayout（纯函数）。
// 生命周期（§3.3）：
//   SetRow    只吃总览行。不可读行 → Domains.Unreadable 失败态、不发请求、刷新钮禁用、在途作废；可读行 →
//             签名（Active + Stacks）变了才重取：无内容 = 加载态重取，有内容 = 静默重取（加载态不覆盖已有内容）。
//   刷新钮    手动重取；已有内容时失败 → 内容不动、短句经 host.ShowMsg 发页面消息条（错误级）；无内容 → 失败态。
//   404       服务端短句原样显示（项目不在注册表中）——那是详情页页面级的态，分区不另做分支（§5.4）。
//   CaptureState  DomainsSectionState(DomainKey, ExpandedEntityName)；回放经 Init 的 restoredState。
// 图形（§6.4 / §6.6）：布局计算放 Task.Run（D-P4-16，带请求序号），算完回 UI 线程把元素建好再一次加入 Canvas；
// 两张画布恒为 3 个矢量元素（实线 Path、虚线 Path、箭头 Path——对象图无虚线，2 个）；宽度变化去抖 150ms 重排；
// 主题切换（ActualThemeChanged）重算调色板并整体重画（§6.9）。
namespace EngineGuiWinUI;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
public sealed partial class DomainsSection : UserControl, IProjectSection{
    public string SectionId => "domains";
    public FrameworkElement? AnchorTarget => Box.TitleElement;
    private readonly DomainsSectionViewModel _vm = new();
    private IDetailSectionHost? _host;
    private DomainsPalette _palette = new(Light: false);
    private ProjectOverviewRow? _lastRow;
    private int _depSeq;
          // 依赖图布局序号（宽度变化/重入丢弃过期结果）
              private int _objSeq;
// 对象图布局序号（切域丢弃迟到结果）    
private DispatcherTimer? _resizeTimer;
    private Button? _refreshBtn;
    // 主干节点定位用：对象名 → 第一张同名实体卡（DomainsSection.vue 的 objects.find 同口径）    
private readonly Dictionary<string, Button> _entButtons = new(StringComparer.Ordinal);
    private static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas");
    public DomainsSection()    {
        InitializeComponent();
        StatePanel.Prefix = "Dom";
        Box.Title = S("Domains.Title");
        SetStaticStrings();
        BuildRefreshButton();
        // 图例条目静态化：鱼骨（4 项）与对象图（3 项）图例的色值明暗同值、文案固定（§6.9 / §6.6 / §6.7），        // 构造器里装配一次；依赖图图例随层数据变化（RenderL1 里重建）。
            FillRepeater(FishLegendHost, "DomFishboneLegendBar", BuildFishboneLegend());
            FillRepeater(ObjLegendHost, "DomObjectLegendBar", BuildObjectLegend());
            Loaded += OnSectionLoaded;
            Unloaded += OnSectionUnloaded;
            }    private void SetStaticStrings()    {        // 面包屑容器的可访问名（DomainsSection.xaml 注释里登记的意图；P6 R8 补接线——键由 P4 入表但从未被引用）
        AutomationProperties.SetName(CrumbBarL1, S("Domains.CrumbLabel"));
            AutomationProperties.SetName(CrumbBarL2, S("Domains.CrumbLabel"));
            CrumbCurrentL1.Text = S("Domains.Overview");
            OverviewInfoText.Text = S("Domains.OverviewInfo");
            DepGraphTitleText.Text = S("Domains.DepGraphTitle");
            DepHintText.Text = S("Domains.DepHint");
            CrumbOverviewLink.Content = S("Domains.Overview");
            BackBtn.Content = S("Domains.BackToOverview");
            PageNavLabel.Text = S("Domains.PageNav");
            NavObjectsBtn.Content = S("Domains.ObjectsTitle");
            NavFishboneBtn.Content = S("Domains.FishboneTitle");
            NavEntsBtn.Content = S("Domains.EntsTitle");
            NavObjectsBtn.Tag = "objects";
            NavFishboneBtn.Tag = "fishbone";
            NavEntsBtn.Tag = "ents";
            ObjectsTitleText.Text = S("Domains.ObjectsTitle");
            FishboneTitleText.Text = S("Domains.FishboneTitle");
            FishboneSubText.Text = S("Domains.FishboneSub");
            RelLabelText.Text = S("Domains.Relation");
            ObjectNoteText.Text = S("Domains.NoRelations");
            }    private void BuildRefreshButton()    {        var btn = new Button        {            Style = (Style)Application.Current.Resources["QuietButtonStyle"],            Padding = new Thickness(8, 3, 8, 3),            FontSize = 12,
}
;
        AutomationProperties.SetAutomationId(btn, "DomRefreshBtn");
        ToolTipService.SetToolTip(btn, S("Domains.RefreshTip"));
        btn.Click += OnRefreshClick;
        _refreshBtn = btn;
        Box.Tools = btn;
    }
    // ---- IProjectSection ----    
public void Init(IDetailSectionHost host, string projectId, object? restoredState)    {
        _host = host;
        _vm.Init(projectId, restoredState as DomainsSectionState);
    }
    public object? CaptureState() => _vm.CaptureState();
    // ---- 总览行下发 ----    
public void SetRow(ProjectOverviewRow? row, ProjectChange reason)    {
        if (row == null) return;
        _lastRow = row;
        if (row.IsError)        {
            _vm.NoteUnreadable();
            RenderCurrent();
            return;
        }
        var mode = _vm.NeedsReload(row);
        if (mode == DomainsSectionViewModel.RowAction.None) return;
        _ = LoadAsync(row, mode == DomainsSectionViewModel.RowAction.Initial);
    }
    private async Task LoadAsync(ProjectOverviewRow row, bool initial)    {
        try        {
            _vm.MarkAttempted(row);
            if (initial || !_vm.HasContent)            {
                _vm.NoteLoading();
                RenderCurrent();
            }
            var task = _vm.FetchAsync();
            SetRefreshUi();
 // Refreshing 在首个 await 前同步置位            
var outcome = await task;
            SetRefreshUi();
            if (outcome == null) return;
            // 迟到/作废：静默放弃
            if (!outcome.Ok)
            {
                // 已有内容：内容不动，消息条报错（§3.3 第 5 条）。§5.4：消息条上是服务端短句原样——503 的
                // 主文本「引擎不可用」只用于失败态面板（副文本才是短句），所以有短句（SubText）先发短句。
                // 元素级冒烟 S21 抓到的实现与设计出入（23-impl-p4.md §11.4）：原先发的是 ErrorText，503 时
                // =「引擎不可用」，与 S21「取 error 原文当期望」不符。
                
if (_vm.HasContent) _host?.ShowMsg(InfoBarSeverity.Error, outcome.SubText.Length > 0 ? outcome.SubText : outcome.ErrorText);
                else                {
                    _vm.NoteFailed(outcome.ErrorText, outcome.SubText);
                    RenderCurrent();
                }
                return;
            }
            _vm.ApplyView(outcome.Value!);
            RenderCurrent();
        }
        catch (Exception e)        {
            // 后台链（_ =）没人接异常：留痕不打穿应用
                FailureText.LogUnexpected(e, "领域分区加载"); // i18n-ignore: 诊断日志（不上屏）
// i18n-ignore: 诊断日志（不上屏）        
}
    }
    private async Task RefreshAsync()    {
        if (_vm.Refreshing || _lastRow == null || _vm.State == DomainsViewState.Unreadable) return;
        await LoadAsync(_lastRow, initial: false);
    }
    private void OnRefreshClick(object sender, RoutedEventArgs e) => _ = RefreshAsync();
    private void SetRefreshUi()    {
        if (_refreshBtn == null) return;
        var refreshing = _vm.Refreshing;
        _refreshBtn.IsEnabled = !refreshing && _vm.State != DomainsViewState.Unreadable;
        _refreshBtn.Content = refreshing ? S("Domains.Refreshing") : S("Domains.Refresh");
    }
    // ---- 状态渲染 ----    
private void RenderCurrent()    {
        SetRefreshUi();
        (string Text, string Sub)? panel = _vm.State switch        {
            DomainsViewState.Unreadable => (Text: S("Domains.Unreadable"), Sub: ""),            DomainsViewState.Loading => ("", ""),            DomainsViewState.Failed => (_vm.FailedText, _vm.FailedSub),            DomainsViewState.Empty => (S(_vm.EmptyStateKey), ""),            _ => null,        }
;
        if (panel != null)        {
            StatePanel.Visibility = Visibility.Visible;
            L1Root.Visibility = Visibility.Collapsed;
            L2Root.Visibility = Visibility.Collapsed;
            switch (_vm.State)            {
                case DomainsViewState.Unreadable:                    StatePanel.Fail(panel.Value.Text, panel.Value.Sub);
                    break;
                case DomainsViewState.Loading:                    StatePanel.Load();
                    break;
                case DomainsViewState.Failed:                    StatePanel.Fail(panel.Value.Text, panel.Value.Sub);
                    break;
                case DomainsViewState.Empty:
                    StatePanel.Empty(panel.Value.Text);
                    
break;
            }
            return;
        }
        StatePanel.State = PanelState.None;
        if (_vm.State == DomainsViewState.Overview)        {
            L1Root.Visibility = Visibility.Visible;
            L2Root.Visibility = Visibility.Collapsed;
            RenderL1();
        }
        else        {
            L1Root.Visibility = Visibility.Collapsed;
            L2Root.Visibility = Visibility.Visible;
            RenderL2();
        }
    }
    // ---- L1 领域全景（§6.3） ----    
private void RenderL1()    {
        OverviewTitleText.Text = _vm.OverviewTitleText;
        var items = new List<UIElement>();
        for (var i = 0; i < _vm.Layers.Count; i++)        {
            if (i > 0) items.Add(BuildConnector());
            items.Add(BuildLayerItem(_vm.Layers[i], i));
        }
        FillRepeater(LayerHost, "DomLayerList", items, new StackLayout());
        // 依赖图块：有边才显示（§6.3）        
var hasEdges = _vm.Edges.Count > 0;
        DepBlock.Visibility = hasEdges ? Visibility.Visible : Visibility.Collapsed;
        if (hasEdges) _ = DrawDepGraphAsync();
        FillRepeater(DepLegendHost, "DomLegendBar", BuildDepLegend());
        // 图例随层数据重建（宿主重建模式）
    }

    /// <summary>层间连接符：竖线 + 下指三角 + 「依赖」标签（居中竖排，TextFillColorSecondaryBrush）。</summary>
    
private UIElement BuildConnector()    {
        var sp = new StackPanel        {
            Orientation = Orientation.Vertical,            HorizontalAlignment = HorizontalAlignment.Center,            Spacing = 2,            Margin = new Thickness(0, 2, 0, 2),        }
;
        var fill = ThemeBrush("TextFillColorSecondaryBrush");
        sp.Children.Add(new Rectangle {
 Width = 2, Height = 16, RadiusX = 1, RadiusY = 1, Fill = fill, HorizontalAlignment = HorizontalAlignment.Center }
);
        sp.Children.Add(new Polygon {
 Points = MakePoints((0, 0), (12, 0), (6, 8)), Fill = fill, HorizontalAlignment = HorizontalAlignment.Center }
);
        sp.Children.Add(new TextBlock        {
            Text = S("Domains.DepLabel"),            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,            Foreground = ThemeBrush("TextFillColorSecondaryBrush"),            Margin = new Thickness(0, 3, 0, 0),        }
);
        return sp;
    }
    /// <summary>层框条目（DomLayerSection）：层框（DomLayerBox）= 层头（DomLayerHead + DomLayerCountText）+ 域卡行（DomDomainList）。</summary>    
private UIElement BuildLayerItem(LayerVm layer, int index)    {
        var root = new AutomationStackPanel();
        AutomationProperties.SetAutomationId(root, "DomLayerSection");
        AutomationProperties.SetName(root, layer.Name);
        var box = new Border        {
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(2),
            Padding = new Thickness(16, 12, 16, 0),
            // 下内距由域卡的下方外边距承担（§6.3）。Background/BorderBrush 曾与本注释同行、整段被 // 吞掉
            // （独立验收修复 1：层框无底色无 2px 层色描边）——恢复为独立代码行。
            Background = HexBrush(_palette.LayerBoxFill(layer.Hue)),
            BorderBrush = HexBrush(_palette.LayerBoxStroke(layer.Hue)),
}
;
        AutomationProperties.SetAutomationId(box, "DomLayerBox");
        var head = new Border        {
            CornerRadius = new CornerRadius(6),            Padding = new Thickness(12, 3, 12, 3),            Margin = new Thickness(0, 0, 0, 12),            Background = HexBrush(_palette.LayerHeadFill(layer.Hue)),            HorizontalAlignment = HorizontalAlignment.Left,            VerticalAlignment = VerticalAlignment.Top,        }
;
        AutomationProperties.SetAutomationId(head, "DomLayerHead");
        var headSp = new StackPanel {
 Orientation = Orientation.Horizontal, Spacing = 8 }
;
        headSp.Children.Add(WhiteCaption((index + 1).ToString(CultureInfo.InvariantCulture)));
        headSp.Children.Add(WhiteCaption(layer.Name));
        if (layer.CountText.Length > 0)        {
            var count = WhiteCaption(layer.CountText);
            count.FontSize = 11;
            // dom-layer-count 11px（styles.css）
            count.Opacity = 0.85;
            AutomationProperties.SetAutomationId(count, "DomLayerCountText");
            headSp.Children.Add(count);
        
}
        head.Child = headSp;
        var list = new ItemsRepeater();
        AutomationProperties.SetAutomationId(list, "DomDomainList");
        AutomationProperties.SetAccessibilityView(list, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Control);
        list.Layout = new WrapLayout();
        list.ItemsSource = layer.Items.Select(BuildDomainCard).ToList();
 // 层条目每次重建层框时新建（各条目元素不复用）        
var inner = new StackPanel {
 Spacing = 0 }
;
        inner.Children.Add(head);
        inner.Children.Add(list);
        box.Child = inner;
        root.Children.Add(box);
        return root;
    }
    private static TextBlock WhiteCaption(string text) => new()    {
        Text = text,        FontSize = 12,        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,        Foreground = HexBrush(DomainsPalette.OnColorText),        VerticalAlignment = VerticalAlignment.Center,    }
;
    /// <summary>L1 域卡（DomDomainBtn）：整卡一个 Button，底 = 域色相的卡底色，白字两行居中；    /// 上一次进入过的域卡描边 2 宽白色（styles.css .dom-node.active）。</summary>    
private Button BuildDomainCard(DomainVm d)    {
        var btn = new Button        {
            Style = (Style)Resources["DomDomainBtnStyle"],
            Margin = new Thickness(0, 14, 14, 0),
            // 域卡行项外边距（下内距由它承担）。Background 曾与本注释同行、整段被 // 吞掉（独立验收修复 1：
            // 域卡只剩裸文字、无任何色块）——恢复为独立代码行。
            Background = HexBrush(_palette.DomainCardFill(d.Hue)),
}
;
        AutomationProperties.SetAutomationId(btn, "DomDomainBtn");
        AutomationProperties.SetName(btn, d.Name);
        btn.Tag = d.Id;
        btn.Click += OnDomainCardClick;
        ToolTipService.SetToolTip(btn, d.Tip);
        if (_vm.LastSelId == d.Id)        {
            btn.BorderBrush = HexBrush(_palette.SelectionStroke);
            btn.BorderThickness = new Thickness(2);
        }
        var sp = new StackPanel {
 Spacing = 3 }
;
        sp.Children.Add(new TextBlock        {
            Text = d.Name,            FontSize = 14,            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,            Foreground = HexBrush(DomainsPalette.OnColorText),            TextWrapping = TextWrapping.Wrap,            MaxLines = 2,            TextTrimming = TextTrimming.CharacterEllipsis,            TextAlignment = TextAlignment.Center,        }
);
        sp.Children.Add(new TextBlock        {
            Text = d.SubLabel,            FontSize = 12,            Foreground = WhiteAlpha(0.78),            TextTrimming = TextTrimming.CharacterEllipsis,            TextAlignment = TextAlignment.Center,        }
);
        btn.Content = sp;
        return btn;
    }
    /// <summary>L1 图例：首项「层间依赖」示意（竖线 + 右下小三角），其后每层一个色点与层名。</summary>    
private List<UIElement> BuildDepLegend()    {
        var items = new List<UIElement>();
        var glyph = new Grid {
 Width = 10, Height = 14, VerticalAlignment = VerticalAlignment.Center }
;
        var fill = ThemeBrush("TextFillColorSecondaryBrush");
        glyph.Children.Add(new Rectangle {
 Width = 2, Height = 14, HorizontalAlignment = HorizontalAlignment.Left, Fill = fill }
);
        glyph.Children.Add(new Polygon {
 Points = MakePoints((0, 0), (0, 5), (6, 2.5)), Fill = fill, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom }
);
        items.Add(LegendItem(glyph, S("Domains.LayerDepLegend"), 20));
        foreach (var l in _vm.Layers)        {
            var dot = new Rectangle {
 Width = 12, Height = 12, RadiusX = 3, RadiusY = 3, Fill = HexBrush(_palette.LayerLegendDot(l.Hue)) }
;
            items.Add(LegendItem(dot, l.Name, 20));
        }
        return items;
    }
    private StackPanel LegendItem(FrameworkElement visual, string text, double leftMargin)    {
        var sp = new StackPanel {
 Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(leftMargin, 0, 8, 0) }
;
        sp.Children.Add(visual);
        sp.Children.Add(new TextBlock        {
            Text = text,            Style = (Style)Resources["DomLegendTextStyle"],            VerticalAlignment = VerticalAlignment.Center,        }
);
        return sp;
    }
    // ---- 域间依赖图（§6.4：层框、连线、节点三层；3 个矢量元素） ----    
private async Task DrawDepGraphAsync()    {
        try        {
            var inner = DepGraphFrame.ActualWidth - DepGraphFrame.Padding.Left - DepGraphFrame.Padding.Right;
            if (inner <= 0 || _vm.Edges.Count == 0) return;
 // 首帧宽 0 不画，等 SizeChanged（§6.13 第 4 条）            
var seq = ++_depSeq;
            var layers = _vm.Layers.Select(l => (IReadOnlyList<int>)l.Items.Select(d => d.Index).ToList()).ToList();
            var edges = _vm.Edges.ToList();
            var width = inner;
            var result = await Task.Run(() => DepGraphLayout.Layout(layers, edges, width));
            if (seq != _depSeq || _vm.State != DomainsViewState.Overview) return;
            DepCanvas.Children.Clear();
            DepCanvas.Width = result.Width;
            DepCanvas.Height = result.Height;
            var children = new List<UIElement>();
            // 层框 + 层头徽标（只写层名，§6.4 第 11 步）            
foreach (var lb in result.Layers)            {
                var hue = _vm.Layers[lb.LayerIndex].Hue;
                children.Add(Positioned(new Border                {
                    Width = lb.Width,                    Height = lb.Height,                    CornerRadius = new CornerRadius(10),                    BorderThickness = new Thickness(2),                    Background = HexBrush(_palette.LayerBoxFill(hue)),                    BorderBrush = HexBrush(_palette.LayerBoxStroke(hue)),                }
, lb.X, lb.Y));
                var head = new Border                {
                    Width = lb.HeadWidth,                    Height = lb.HeadHeight,                    CornerRadius = new CornerRadius(6),                    Background = HexBrush(_palette.LayerHeadFill(hue)),                    Padding = new Thickness(12, 3, 12, 3),                }
;
                head.Child = new TextBlock                {
                    Text = _vm.Layers[lb.LayerIndex].Name,                    FontSize = 12,                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,                    Foreground = HexBrush(DomainsPalette.OnColorText),                    TextTrimming = TextTrimming.CharacterEllipsis,                    VerticalAlignment = VerticalAlignment.Center,                }
;
                children.Add(Positioned(head, lb.HeadX, lb.HeadY));
            }
            // 连线：实线一组、虚线一组、箭头一组（各 1 个 Path）            
var stroke = ThemeBrush("TextFillColorSecondaryBrush");
            var solidGeo = new PathGeometry();
            var dashedGeo = new PathGeometry();
            var arrowGeo = new PathGeometry();
            foreach (var e in result.Edges)            {
                var geo = e.Edge.Dashed ? dashedGeo : solidGeo;
                var fig = new PathFigure {
 StartPoint = new Point(e.Points[0].X, e.Points[0].Y), IsClosed = false, IsFilled = false }
;
                fig.Segments.Add(new PolyLineSegment {
 Points = MakePointCollection(e.Points) }
);
                geo.Figures.Add(fig);
                // 箭头在目标端口：进左端口朝右、进右端口朝左；尖抵节点边缘、底 10 高 8（§6.4 第 10 步）。
                // PathFigure 缺省 StartPoint=(0,0)：IsClosed 把填充区闭回画布原点，每条边多出一条
                // 「画布左上角→目标」的幻影扇形薄片、穿节点与层名（独立验收修复 3）——StartPoint 指到首顶点。
                var dir = e.ArrowRight ? 1 : -1;
                var afig = new PathFigure
                {
                    StartPoint = new Point(e.ArrowX - dir * DepGraphLayout.ArrowDepth, e.ArrowY - DepGraphLayout.ArrowBase / 2),
                    IsClosed = true,
                    IsFilled = true,
                };
                afig.Segments.Add(new PolyLineSegment                {
                    Points = MakePoints(                        (e.ArrowX - dir * DepGraphLayout.ArrowDepth, e.ArrowY - DepGraphLayout.ArrowBase / 2),                        (e.ArrowX - dir * DepGraphLayout.ArrowDepth, e.ArrowY + DepGraphLayout.ArrowBase / 2),                        (e.ArrowX, e.ArrowY)),                }
);
                arrowGeo.Figures.Add(afig);
            }
            children.Add(new Path {
 Data = solidGeo, Stroke = stroke, StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat }
);
            children.Add(new Path            {
                Data = dashedGeo,                Stroke = stroke,                StrokeThickness = 1.5,                StrokeLineJoin = PenLineJoin.Round,                StrokeDashArray = new DoubleCollection {
 4, 3 }
,                StrokeStartLineCap = PenLineCap.Flat,                StrokeEndLineCap = PenLineCap.Flat,            }
);
            children.Add(new Path {
 Data = arrowGeo, Fill = stroke }
);
            // 节点（画在连线之上；不响应点击，D-P4-12）            
foreach (var n in result.Nodes)            {
                var d = _vm.Domains[n.Index];
                var node = new Border                {
                    Width = n.Width,                    Height = n.Height,                    CornerRadius = new CornerRadius(8),                    Background = HexBrush(_palette.DomainCardFill(d.Hue)),                    Padding = new Thickness(8, 4, 8, 4),                }
;
                var sp = new StackPanel {
 Spacing = 2, VerticalAlignment = VerticalAlignment.Center }
;
                var title = new TextBlock                {
                    Text = DomainsSectionViewModel.StripParens(d.Name),                    FontSize = 12,                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,                    Foreground = HexBrush(DomainsPalette.OnColorText),                    TextTrimming = TextTrimming.CharacterEllipsis,                    TextAlignment = TextAlignment.Center,                }
;
                AutomationProperties.SetAutomationId(title, "DomNodeText");
                AutomationProperties.SetName(title, DomainsSectionViewModel.StripParens(d.Name));
                sp.Children.Add(title);
                sp.Children.Add(new TextBlock                {
                    Text = d.SubLabel,                    FontSize = 11,                    Foreground = WhiteAlpha(0.78),                    TextTrimming = TextTrimming.CharacterEllipsis,                    TextAlignment = TextAlignment.Center,                }
);
                node.Child = sp;
                children.Add(Positioned(node, n.X, n.Y));
            }
            foreach (var c in children) DepCanvas.Children.Add(c);
        }
        catch (Exception e)        {
            FailureText.LogUnexpected(e, "域间依赖图绘制"); // i18n-ignore: 诊断日志（不上屏）
     }    }    // ---- L2 域详情（§6.5–§6.8） ----
private void RenderL2()    {
        var d = _vm.SelectedDomain;
        if (d == null)        {
            _vm.Back();
            // 防御：选中域已不存在则回 L1
            L2Root.Visibility = Visibility.Collapsed;
            L1Root.Visibility = Visibility.Visible;
            RenderL1();
            
return;
        }
        CrumbCurrentL2.Text = d.Name;
        RenderSwitchBar();
        RenderDomainRegion(d);
    }
    private void RenderSwitchBar()    {
        var items = new List<UIElement>();
        foreach (var d in _vm.Domains)        {
            var current = d.Id == _vm.SelectedId;
            var btn = new Button {
 Style = (Style)Resources["DomSwitchBtnStyle"], Margin = new Thickness(0, 6, 6, 0) }
;
            AutomationProperties.SetAutomationId(btn, "DomSwitchBtn");
            AutomationProperties.SetName(btn, d.Name);
            btn.Tag = d.Id;
            btn.Click += OnSwitchClick;
            ToolTipService.SetToolTip(btn, S("Domains.SwitchTo", d.Name));
            if (current) btn.Background = HexBrush(_palette.DomainCardFill(d.Hue));
            var grid = new Grid {
 VerticalAlignment = VerticalAlignment.Center }
;
            grid.Children.Add(new Rectangle            {
                Width = 3,                HorizontalAlignment = HorizontalAlignment.Left,                Fill = HexBrush(current ? _palette.SelectionStroke : _palette.DomainAccent(d.Hue)),            }
);
            grid.Children.Add(new TextBlock            {
                Text = d.Name,                FontSize = 12,                Margin = new Thickness(10, 3, 10, 3),                Foreground = current ? HexBrush(DomainsPalette.OnColorText) : ThemeBrush("TextFillColorPrimaryBrush"),                TextTrimming = TextTrimming.CharacterEllipsis,                MaxWidth = 200,            }
);
            btn.Content = grid;
            items.Add(btn);
        }
        FillRepeater(SwitchHost, "DomSwitchBar", items);
    }
    private void RenderDomainRegion(DomainVm d)    {
        CtxRegion.Visibility = Visibility.Visible;
        CtxRegion.BorderBrush = HexBrush(_palette.DomainAccent(d.Hue));
        CtxNameText.Text = d.Name;
        CtxNameText.Foreground = HexBrush(_palette.DomainAccent(d.Hue));
        CtxLayerText.Text = d.Layer;
        var duty = d.Detail?.Description ?? "";
        CtxDutyText.Text = duty;
        CtxDutyText.Visibility = duty.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        RenderObjectsPanel(d);
        RenderFishbone(d);
        RenderEnts(d);
        RenderRelRow(d);
        UpdatePageNav(d);
    }
    // ---- 面板 A：领域对象清单与对象关系图（§6.6） ----    
private void RenderObjectsPanel(DomainVm d)    {
        var objects = d.Detail?.Objects;
        var show = objects is {
 Count: > 0 }
;
        ObjectsBox.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show) return;
        ObjectsSubText.Text = DomainsSectionViewModel.DetailSub(d);
        ObjectNoteText.Visibility = Visibility.Collapsed;
        ObjLegendHost.Visibility = Visibility.Collapsed;
 // 图例随对象图有边与否显隐（条目已在构造器装配）
     _ = DrawObjGraphAsync(d);
}
    private async Task DrawObjGraphAsync(DomainVm d)    {
        try        {
            var objects = d.Detail!.Objects;
 // RenderObjectsPanel 保证非空            
var seq = ++_objSeq;
            var result = await Task.Run(() => ObjGraphLayout.Layout(objects));
            if (seq != _objSeq || !ReferenceEquals(_vm.SelectedDomain, d)) return;
            ObjCanvas.Children.Clear();
            ObjCanvas.Width = result.Width;
            ObjCanvas.Height = result.Height;
            var children = new List<UIElement>();
            // 连线（实线 1 个 Path）+ 箭头（1 个 Path，尖抵目标左缘朝右）+ 标签（带图框底色的小块，盖住穿过的连线）            
var stroke = ThemeBrush("TextFillColorSecondaryBrush");
            var lineGeo = new PathGeometry();
            var arrowGeo = new PathGeometry();
            foreach (var e in result.Edges)            {
                var fig = new PathFigure {
 StartPoint = new Point(e.FromPt.X, e.FromPt.Y), IsClosed = false, IsFilled = false }
;
                fig.Segments.Add(new LineSegment {
 Point = new Point(e.ToPt.X, e.ToPt.Y) }
);
                lineGeo.Figures.Add(fig);
                // 同依赖图箭头：StartPoint 缺省 (0,0) 会让每条边多出一条左上角出发的幻影扇形薄片
                // （独立验收修复 3，对象图 55 对象时尤其明显）——StartPoint 指到首顶点。
                var afig = new PathFigure
                {
                    StartPoint = new Point(e.ToPt.X - ObjGraphLayout.ArrowDepth, e.ToPt.Y - ObjGraphLayout.ArrowHalf),
                    IsClosed = true,
                    IsFilled = true,
                };
                afig.Segments.Add(new PolyLineSegment                {
                    Points = MakePoints(                        (e.ToPt.X - ObjGraphLayout.ArrowDepth, e.ToPt.Y - ObjGraphLayout.ArrowHalf),                        (e.ToPt.X - ObjGraphLayout.ArrowDepth, e.ToPt.Y + ObjGraphLayout.ArrowHalf),                        (e.ToPt.X, e.ToPt.Y)),                }
);
                arrowGeo.Figures.Add(afig);
            }
            children.Add(new Path {
 Data = lineGeo, Stroke = stroke, StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round }
);
            children.Add(new Path {
 Data = arrowGeo, Fill = stroke }
);
            var frameBg = ThemeBrush("CardBackgroundFillColorDefaultBrush");
            foreach (var e in result.Edges)            {
                var label = new TextBlock                {
                    Text = e.Label,                    Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],                    Foreground = ThemeBrush("TextFillColorSecondaryBrush"),                    MaxWidth = ObjGraphLayout.LabelMaxWidth,                    TextTrimming = TextTrimming.CharacterEllipsis,                    TextAlignment = TextAlignment.Center,                }
;
                label.Measure(new Size(ObjGraphLayout.LabelMaxWidth, double.PositiveInfinity));
                var host = new Border {
 Background = frameBg, Padding = new Thickness(2, 1, 2, 1), Child = label }
;
                children.Add(Positioned(host, e.LabelRight - label.DesiredSize.Width - 2, e.LabelCenterY - ObjGraphLayout.LabelH / 2));
            }
            // 节点：三色按 type（§6.6 表；圆角 6、首行对象名 [条件]、第二行表名 / 聚合根）            
foreach (var n in result.Nodes)            {
                children.Add(Positioned(BuildObjNode(n), n.X, n.Y));
            }
            foreach (var c in children) ObjCanvas.Children.Add(c);
            var hasEdges = result.Edges.Count > 0;
            ObjLegendHost.Visibility = hasEdges ? Visibility.Visible : Visibility.Collapsed;
            // 图例条目已在构造器装配
            ObjectNoteText.Visibility = hasEdges ? Visibility.Collapsed : Visibility.Visible;
        
}
        catch (Exception e)        {
            FailureText.LogUnexpected(e, "对象关系图绘制"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
}
    }
    private FrameworkElement BuildObjNode(ObjNodeDraw n)    {
        var o = n.Obj;
        var agg = o.Type == "aggregate";
        var child = o.Type == "child";
        Border border;
        TextBlock line1;
        var nameText = ObjGraphLayout.MmText(o.Name);
        var cond = !agg && o.Condition.Length > 0 ? $" [{ObjGraphLayout.MmText(o.Condition)}]" : "";
        if (agg)        {
            border = new Border            {
                Width = n.Width,                Height = n.Height,                CornerRadius = new CornerRadius(6),                Background = HexBrush(_palette.ObjAggFill),                BorderBrush = HexBrush(_palette.ObjAggStroke),                BorderThickness = new Thickness(3),                Padding = new Thickness(6, ObjGraphLayout.PadV, 6, ObjGraphLayout.PadV),            }
;
            line1 = new TextBlock            {
                Text = nameText + cond,                FontFamily = MonoFont,                FontSize = 13,                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,                Foreground = HexBrush(DomainsPalette.OnColorText),                TextTrimming = TextTrimming.CharacterEllipsis,                TextAlignment = TextAlignment.Center,            }
;
        }
        else        {
            border = new Border            {
                Width = n.Width,                Height = n.Height,                CornerRadius = new CornerRadius(6),                Background = HexBrush(child ? _palette.ObjChildFill : _palette.ObjEntityFill),                BorderBrush = HexBrush(child ? DomainsPalette.ObjChildStroke : DomainsPalette.ObjEntityStroke),                BorderThickness = new Thickness(child ? 1 : 2),                Padding = new Thickness(6, ObjGraphLayout.PadV, 6, ObjGraphLayout.PadV),            }
;
            line1 = new TextBlock            {
                Text = nameText + cond,                FontFamily = MonoFont,                FontSize = 13,                Foreground = HexBrush(child ? _palette.ObjChildText : _palette.ObjEntityText),                TextTrimming = TextTrimming.CharacterEllipsis,                TextAlignment = TextAlignment.Center,            }
;
        }
        AutomationProperties.SetAutomationId(line1, "DomNodeText");
        AutomationProperties.SetName(line1, o.Name);
        var sp = new StackPanel {
 Spacing = 2, VerticalAlignment = VerticalAlignment.Center }
;
        sp.Children.Add(line1);
        if (n.SecondLine)        {
            var line2Text = agg                ? (o.Table.Length > 0 ? ObjGraphLayout.MmText(o.Table) + " · " : "") + S("Domains.Aggregate")                : ObjGraphLayout.MmText(o.Table);
            sp.Children.Add(new TextBlock            {
                Text = line2Text,                FontFamily = MonoFont,                FontSize = 11,                Foreground = agg ? WhiteAlpha(0.85) : HexBrush(child ? _palette.ObjChildText : _palette.ObjEntityText),                TextTrimming = TextTrimming.CharacterEllipsis,                TextAlignment = TextAlignment.Center,            }
);
        }
        border.Child = sp;
        return border;
    }
    private List<UIElement> BuildObjectLegend()    {
        var items = new List<UIElement>();
        void Add(string hex, string text)        {
            var dot = new Rectangle {
 Width = 12, Height = 12, RadiusX = 3, RadiusY = 3, Fill = HexBrush(hex) }
;
            items.Add(LegendItem(dot, text, 18));
        }
        Add(_palette.ObjAggFill, S("Domains.Aggregate"));
        Add(DomainsPalette.ObjEntityStroke, S("Domains.Entity"));
        Add(DomainsPalette.ObjChildStroke, S("Domains.Child"));
        return items;
    }
    // ---- 面板 B：流程与模块引用（鱼骨，§6.7：一行放不下分带，不内滚） ----    
private void RenderFishbone(DomainVm d)    {
        var spine = d.Fishbone.Spine;
        var show = spine.Count > 0;
        FishboneBox.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show) return;
        FishboneBandsHost.Children.Clear();
        var (upper, lower) = DomainsSectionViewModel.FishboneCols(d);
        var n = spine.Count;
        var avail = FishboneBox.ActualWidth - FishboneBox.Padding.Left - FishboneBox.Padding.Right - 24;
        if (avail <= 0) avail = 900;
        // 首帧未量宽：按典型宽度分带，SizeChanged 后重排
            int colsPerBand;
            double colW;
            if (n * 150 + (n - 1) * 40 <= avail - 24)        {            colsPerBand = n;
            colW = Math.Min(260, (avail - 24 - (n - 1) * 40) / n);
}
        else        {
            colW = 150;
            colsPerBand = Math.Max(1, (int)Math.Floor((avail - 24 + 40) / 190));
        }
        for (var start = 0; start < n; start += colsPerBand)        {
            var count = Math.Min(colsPerBand, n - start);
            FishboneBandsHost.Children.Add(BuildFishboneBand(d, spine, upper, lower, start, count, colW));
        }
        // 图例固定四项且配色明暗同值（§6.9）——构造器里赋一次，重分带不再动 ItemsSource        
//（UIElement 条目 + NonVirtualizing 布局的 ItemsRepeater 反复重赋 ItemsSource 在 WinAppSDK 1.8 会        // AccessViolation（隔离实例实证，OnResizeTick 重分带路径），条目集合静态化后只走面板 Children 重建）    
}
    private Grid BuildFishboneBand(        DomainVm d,        IReadOnlyList<SpineStage> spine,        IReadOnlyList<IReadOnlyList<Rib>> upper,        IReadOnlyList<IReadOnlyList<Rib>> lower,        int start,        int count,        double colW)    {
        var grid = new Grid();
        AutomationProperties.SetAutomationId(grid, "DomFishboneGrid");
        for (var j = 0; j < count; j++)        {
            grid.ColumnDefinitions.Add(new ColumnDefinition {
 Width = new GridLength(colW) }
);
            if (j < count - 1) grid.ColumnDefinitions.Add(new ColumnDefinition {
 Width = new GridLength(40) }
);
        }
        for (var r = 0; r < 5; r++) grid.RowDefinitions.Add(new RowDefinition {
 Height = GridLength.Auto }
);
 // R0 上标签 R1 上肋 R2 主干 R3 下肋 R4 下标签        
var spineFill = ThemeBrush("ControlStrokeColorDefaultBrush");
        var arrowFill = ThemeBrush("TextFillColorSecondaryBrush");
        for (var j = 0; j < count; j++)        {
            var i = start + j;
            var col = j * 2;
            // 脊柱线：宽 2、R1–R3 拉伸、水平居中、最先声明（在卡片之下，主干卡上下外边距 16 的间隙里可见）            
var spineLine = new Rectangle            {
                Width = 2,                Fill = spineFill,                VerticalAlignment = VerticalAlignment.Stretch,                HorizontalAlignment = HorizontalAlignment.Center,            }
;
            grid.Children.Add(spineLine);
            Grid.SetColumn(spineLine, col);
            Grid.SetRow(spineLine, 1);
            Grid.SetRowSpan(spineLine, 3);
            // R0 上排标签（该列有上排才放）            
if (upper[i].Count > 0) grid.Children.Add(BandLabel(S("Domains.Subprocess"), col, 0));
            // R1 上排肋卡堆（底对齐）            
if (upper[i].Count > 0)            {
                var stack = new StackPanel {
 Spacing = 6, Padding = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Bottom }
;
                foreach (var r in upper[i]) stack.Children.Add(BuildRibCard(r, DomainsPalette.RibUpperFill));
                grid.Children.Add(stack);
                Grid.SetColumn(stack, col);
                Grid.SetRow(stack, 1);
            }
            // R2 主干卡（左右外边距 10）            
var stage = spine[i];
            var hasEnt = DomainsSectionViewModel.EntIndexOf(d, stage.Name) >= 0;
            var stageBtn = new Button            {
                Style = (Style)Resources["DomStageBtnStyle"],
                Margin = new Thickness(10, 16, 10, 16),
                // 上下外边距 16：脊柱线在间隙里可见（styles.css .fb-col-spacer）。Background 曾与本注释同行、
                // 整段被 // 吞掉（独立验收修复 2：主干卡没有 #2563eb→#1d4ed8 渐变卡）——恢复为独立代码行。
                Background = StageGradient(),
}
;
            AutomationProperties.SetAutomationId(stageBtn, "DomStageBtn");
            AutomationProperties.SetName(stageBtn, stage.Name);
            stageBtn.Tag = stage.Name;
            stageBtn.Click += OnStageClick;
            ToolTipService.SetToolTip(stageBtn, hasEnt ? S("Domains.LocateEnt", stage.Name) : stage.Name);
            var stageSp = new StackPanel {
 Spacing = 2 }
;
            stageSp.Children.Add(new TextBlock            {
                Text = stage.Code,                FontSize = 11,                Foreground = WhiteAlpha(0.72),                TextTrimming = TextTrimming.CharacterEllipsis,                TextAlignment = TextAlignment.Center,            }
);
            stageSp.Children.Add(new TextBlock            {
                Text = stage.Name,                FontSize = 13,                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,                Foreground = HexBrush(DomainsPalette.OnColorText),                TextTrimming = TextTrimming.CharacterEllipsis,                TextAlignment = TextAlignment.Center,            }
);
            if (stage.Desc.Length > 0)                stageSp.Children.Add(new TextBlock                {
                    Text = stage.Desc,                    FontSize = 11,                    Foreground = WhiteAlpha(0.8),                    TextWrapping = TextWrapping.Wrap,                    MaxLines = 3,                    TextTrimming = TextTrimming.CharacterEllipsis,                    TextAlignment = TextAlignment.Center,                }
);
            stageBtn.Content = stageSp;
            grid.Children.Add(stageBtn);
            Grid.SetColumn(stageBtn, col);
            Grid.SetRow(stageBtn, 2);
            // R3 下排肋卡堆（顶对齐）            
if (lower[i].Count > 0)            {
                var stack = new StackPanel {
 Spacing = 6, Padding = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Top }
;
                foreach (var r in lower[i]) stack.Children.Add(BuildRibCard(r, DomainsPalette.RibLowerFill(r.Cat)));
                grid.Children.Add(stack);
                Grid.SetColumn(stack, col);
                Grid.SetRow(stack, 3);
            }
            // R4 下排标签（该列有下排才放）            
if (lower[i].Count > 0) grid.Children.Add(BandLabel(S("Domains.Support"), col, 4));
            // 箭头格（R2 内垂直居中：水平线 26×4 + 右指三角，底 14 高 12）            
if (j < count - 1)            {
                var arrow = new StackPanel                {
                    Orientation = Orientation.Horizontal,                    HorizontalAlignment = HorizontalAlignment.Center,                    VerticalAlignment = VerticalAlignment.Center,                    Spacing = 0,                }
;
                arrow.Children.Add(new Rectangle {
 Width = 26, Height = 4, Fill = arrowFill, VerticalAlignment = VerticalAlignment.Center }
);
                arrow.Children.Add(new Polygon {
 Points = MakePoints((0, 0), (0, 14), (12, 7)), Fill = arrowFill, VerticalAlignment = VerticalAlignment.Center }
);
                grid.Children.Add(arrow);
                Grid.SetColumn(arrow, col + 1);
                Grid.SetRow(arrow, 2);
            }
        }
        return grid;
    }
    /// <summary>带内段标签（子流程 / 支撑）：CardBackgroundFillColorSecondaryBrush 底、圆角 3、内边距 8,1、居中。</summary>    
private Border BandLabel(string text, int col, int row)    {
        var border = new Border        {
            Background = ThemeBrush("CardBackgroundFillColorSecondaryBrush"),            CornerRadius = new CornerRadius(3),            Padding = new Thickness(8, 1, 8, 1),            HorizontalAlignment = HorizontalAlignment.Center,            Child = new TextBlock            {
                Text = text,                Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,                Foreground = ThemeBrush("TextFillColorSecondaryBrush"),            }
,        }
;
        Grid.SetColumn(border, col);
        Grid.SetRow(border, row);
        return border;
    }
    /// <summary>肋卡（DomRibBox）：首行「编码  名称」（单行省略、显式可读名）、第二行说明；白字；提示 RibTip / RibTipNoDesc。</summary>    
private Border BuildRibCard(Rib r, string fillHex)    {
        var border = new Border        {
            CornerRadius = new CornerRadius(6),            Padding = new Thickness(10, 5, 10, 5),            Background = HexBrush(fillHex),        }
;
        AutomationProperties.SetAutomationId(border, "DomRibBox");
        AutomationProperties.SetName(border, r.Name);
        ToolTipService.SetToolTip(border, r.Desc.Length > 0 ? S("Domains.RibTip", r.Name, r.Desc, r.Code) : S("Domains.RibTipNoDesc", r.Name, r.Code));
        var sp = new StackPanel {
 Spacing = 2 }
;
        var line1 = new TextBlock        {
            TextTrimming = TextTrimming.CharacterEllipsis,            FontFamily = MonoFont,        }
;
        line1.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run        {
            Text = r.Code + "  ",            FontSize = 11,            Foreground = WhiteAlpha(0.72),        }
);
        line1.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run        {
            Text = r.Name,            FontSize = 11,            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,            Foreground = HexBrush(DomainsPalette.OnColorText),        }
);
        AutomationProperties.SetName(line1, r.Name);
 // 不设的话可访问名是「编码 名称」拼接，按名找不到（§6.7）
     sp.Children.Add(line1);
if (r.Desc.Length > 0)            sp.Children.Add(new TextBlock            {
                Text = r.Desc,                FontSize = 11,                Foreground = WhiteAlpha(0.8),                TextWrapping = TextWrapping.Wrap,            }
);
        border.Child = sp;
        return border;
    }
    private List<UIElement> BuildFishboneLegend()    {
        var items = new List<UIElement>();
        void Add(string hex, string text)        {
            var dot = new Rectangle {
 Width = 10, Height = 10, RadiusX = 2, RadiusY = 2, Fill = HexBrush(hex) }
;
            items.Add(LegendItem(dot, text, 16));
        }
        Add(DomainsPalette.RibUpperFill, S("Domains.Subprocess"));
        Add(DomainsPalette.RibSupportFill, S("Domains.Support"));
        Add(DomainsPalette.RibPlatformFill, S("Domains.Relation"));
        Add(DomainsPalette.RibBaseFill, S("Domains.BaseData"));
        return items;
    }
    // ---- 聚合根实体卡（§6.8） ----    
private void RenderEnts(DomainVm d)    {
        var cards = DomainsSectionViewModel.EntCards(d);
        _entButtons.Clear();
        if (cards.Count == 0)        {
            EntsRoot.Visibility = Visibility.Collapsed;
            EntHost.Children.Clear();
            return;
        }
        EntsRoot.Visibility = Visibility.Visible;
        EntCountText.Text = S("Domains.AggregateCount", cards.Count);
        var items = new List<UIElement>();
        foreach (var o in cards)        {
            var btn = BuildEntCard(d, o, expanded: _vm.ExpandedEnt == o.Name);
            if (!_entButtons.ContainsKey(o.Name)) _entButtons[o.Name] = btn;
 // 按名找宿主取第一个同名对象（对齐 objects.find）
     items.Add(btn);
}
        FillRepeater(EntHost, "DomEntList", items, new AdaptiveGridLayout {
 MinItemWidth = 280, ColumnSpacing = 8, RowSpacing = 8 }
);
    }
    private Button BuildEntCard(DomainVm d, DomainObject o, bool expanded)    {
        var children = DomainsSectionViewModel.ChildrenOf(d, o);
        var expandable = DomainsSectionViewModel.HasDetail(o, children);
        var btn = new Button {
 Style = (Style)Application.Current.Resources["ProjectCardButtonStyle"] }
;
        AutomationProperties.SetAutomationId(btn, "DomEntBtn");
        AutomationProperties.SetName(btn, o.Name);
        btn.Tag = o.Name;
        btn.Click += OnEntCardClick;
 // 不可展开的卡：点击处理里直接返回（无箭头、无动作，§6.8）        
var sp = new StackPanel {
 Spacing = 6 }
;
        var head = new StackPanel {
 Orientation = Orientation.Horizontal, Spacing = 6 }
;
        head.Children.Add(new TextBlock        {
            Text = ObjGraphLayout.MmText(o.Name),            Style = (Style)Resources["DomEntNameStyle"],            VerticalAlignment = VerticalAlignment.Center,        }
);
        if (expandable)            head.Children.Add(new FontIcon            {
                Glyph = expanded ? "\uE70E" : "\uE70D",                FontSize = 12,                Foreground = ThemeBrush("TextFillColorSecondaryBrush"),                VerticalAlignment = VerticalAlignment.Center,            }
);
        sp.Children.Add(head);
        if (o.Table.Length > 0)        {
            var chip = new Border            {
                Style = (Style)Application.Current.Resources["ChipBorderStyle"],                HorizontalAlignment = HorizontalAlignment.Left,                Child = new TextBlock {
 Style = (Style)Application.Current.Resources["MonoCaptionStyle"], Text = ObjGraphLayout.MmText(o.Table) }
,            }
;
            ToolTipService.SetToolTip(chip, o.Table);
            sp.Children.Add(chip);
        }
        if (expanded && expandable)        {
            var detail = new StackPanel {
 Spacing = 6 }
;
            AutomationProperties.SetAutomationId(detail, "DomEntDetailBox");
            // 虚线分隔（§6.8）：Stretch=Fill 让几何随元素宽度缩放——量宽后回填 X2 的做法会形成            // 「X2 → 期望宽 → 容器宽 → X2」的布局环（Layout cycle detected，隔离实例实证）            
var sep = new Line            {
                X1 = 0,                Y1 = 0,                X2 = 100,                Y2 = 0,                Stretch = Stretch.Fill,                Height = 1,                Stroke = ThemeBrush("CardStrokeColorDefaultBrush"),                StrokeThickness = 1,                StrokeDashArray = new DoubleCollection {
 4, 3 }
,                HorizontalAlignment = HorizontalAlignment.Stretch,                Margin = new Thickness(0, 0, 0, 2),            }
;
            detail.Children.Add(sep);
            if (o.Relation.Length > 0) detail.Children.Add(EntRow(S("Domains.RelLabel"), PlainText(o.Relation)));
            foreach (var c in children)            {
                var typeKey = c.Type == "child" ? "Domains.Child" : c.Type == "aggregate" ? "Domains.Aggregate" : "Domains.Entity";
                var value = new TextBlock                {
                    Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],                    Foreground = ThemeBrush("TextFillColorPrimaryBrush"),                    TextWrapping = TextWrapping.Wrap,                }
;
                value.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run {
 Text = ObjGraphLayout.MmText(c.Name) }
);
                value.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run                {
                    Text = S("Common.Paren", S(typeKey)),
                    // 括注统一取 Common.Paren（P6 表 B-9；Domains.ChildTypeParens 键已删）。Foreground 曾与本
                    // 注释同行、整段被 // 吞掉（独立验收修复 5：类型括注用默认前景、不是次要灰字）——恢复为独立代码行。
                    Foreground = ThemeBrush("TextFillColorSecondaryBrush"),
}
);
                if (c.Relation.Length > 0)                    value.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run {
 Text = S("Domains.ChildRelation", c.Relation) }
);
                detail.Children.Add(EntRow(S("Domains.ChildrenLabel"), value));
            }
            if (o.Condition.Length > 0) detail.Children.Add(EntRow(S("Domains.CondLabel"), PlainText(o.Condition)));
            sp.Children.Add(detail);
        }
        btn.Content = sp;
        return btn;
    }
    /// <summary>展开区一行：标签（DomEntLabelText）+ 值（换行）。标签在前、右外边距 6（§6.8）。</summary>    
private Grid EntRow(string label, FrameworkElement value)    {
        var grid = new Grid {
 ColumnSpacing = 6 }
;
        grid.ColumnDefinitions.Add(new ColumnDefinition {
 Width = GridLength.Auto }
);
        grid.ColumnDefinitions.Add(new ColumnDefinition {
 Width = new GridLength(1, GridUnitType.Star) }
);
        var labelTb = new TextBlock        {
            Text = label,            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],            Foreground = ThemeBrush("TextFillColorSecondaryBrush"),            VerticalAlignment = VerticalAlignment.Top,        }
;
        AutomationProperties.SetAutomationId(labelTb, "DomEntLabelText");
        Grid.SetColumn(labelTb, 0);
        Grid.SetColumn(value, 1);
        grid.Children.Add(labelTb);
        grid.Children.Add(value);
        return grid;
    }
    private TextBlock PlainText(string text) => new()    {
        Text = text,        Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],        Foreground = ThemeBrush("TextFillColorPrimaryBrush"),        TextWrapping = TextWrapping.Wrap,    }
;
    // ---- 关联行（related 拆段芯片；占位段照拆照显，§9.2 #13） ----    
private void RenderRelRow(DomainVm d)    {
        var segs = DomainsSectionViewModel.RelatedList(d.Related);
        RelRow.Visibility = segs.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (segs.Count == 0) return;
        var items = new List<UIElement>();
        foreach (var s in segs)        {
            items.Add(new Border            {
                Style = (Style)Application.Current.Resources["ChipBorderStyle"],                Margin = new Thickness(0, 4, 4, 0),                Child = new TextBlock {
 Style = (Style)Application.Current.Resources["ChipPlainStyle"], Text = s }
,            }
);
        }
        FillRepeater(RelHost, "DomRelBar", items);
    }
    // ---- 页面导航条（§6.5：没有任何面板项时整条隐藏；无「当前项」高亮） ----    
private void UpdatePageNav(DomainVm d)    {
        var hasObjects = (d.Detail?.Objects.Count ?? 0) > 0;
        var hasFishbone = d.Fishbone.Spine.Count > 0;
        var hasEnts = DomainsSectionViewModel.EntCards(d).Count > 0;
        NavObjectsBtn.Visibility = hasObjects ? Visibility.Visible : Visibility.Collapsed;
        NavFishboneBtn.Visibility = hasFishbone ? Visibility.Visible : Visibility.Collapsed;
        NavEntsBtn.Visibility = hasEnts ? Visibility.Visible : Visibility.Collapsed;
        PageNavBar.Visibility = hasObjects || hasFishbone || hasEnts ? Visibility.Visible : Visibility.Collapsed;
    }
    // ---- 事件：钻取 / 返回 / 切域 / 主干定位 / 页面导航 / 实体卡展开 ----    
private void OnDomainCardClick(object sender, RoutedEventArgs e)    {
        // 钻取会整体重建层列表（点中的域卡就在旧条目里）——推迟到下一拍执行，        // 不在 Click 处理器栈里摘元素（自身事件栈里动可视树在 WinAppSDK 1.8 会 AccessViolation）        
if (sender is not Button {
 Tag: string id }
) return;
        DispatcherQueue.TryEnqueue(() =>        {
            try            {
                _vm.Enter(id);                RenderCurrent();                Box.StartBringIntoView(); // 进入 L2 时把分区滚入视口（§3.3 第 6 条，Vue scrollIntoView nearest 同语义）            
}
            catch (Exception ex) {
 FailureText.LogUnexpected(ex, $"领域分区钻取失败（{id}）"); } // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
}
);
    }
    private void OnSwitchClick(object sender, RoutedEventArgs e)    {
        if (sender is not Button {
 Tag: string id }
) return;
        DispatcherQueue.TryEnqueue(() =>        {
            try            {
                _vm.Enter(id);                RenderCurrent();                Box.StartBringIntoView();            }
            catch (Exception ex) {
 FailureText.LogUnexpected(ex, $"领域分区切域失败（{id}）"); } // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
}
);
    }
    private void OnBackClick(object sender, RoutedEventArgs e)    {
        _vm.Back();
        RenderCurrent();
    }
    private void OnStageClick(object sender, RoutedEventArgs e)    {
        if (sender is not Button {
 Tag: string name }
) return;
        if (_entButtons.TryGetValue(name, out var card))            card.StartBringIntoView(new BringIntoViewOptions {
 VerticalAlignmentRatio = 0.5, AnimationDesired = true }
);
        // 找不到同名实体卡 → 无动作（对齐 DomainsSection.vue:439）    
}
    private void OnEntCardClick(object sender, RoutedEventArgs e)    {
        if (sender is not Button {
 Tag: string name }
) return;
        var domain = _vm.SelectedDomain;
        if (domain == null) return;
        // 展开/收起会整体重建实体卡列表（点中的卡就在旧条目里）——同 OnDomainCardClick，推迟到下一拍
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                if (_vm.ExpandedEnt != name)
                {
                    var card = DomainsSectionViewModel.EntCards(domain).FirstOrDefault(c => c.Name == name);
                    if (card == null || !DomainsSectionViewModel.HasDetail(card, DomainsSectionViewModel.ChildrenOf(domain, card))) return;
                }
                _vm.ToggleExpand(name);
                RenderEnts(domain);
            }
            catch (Exception ex)            {
                FailureText.LogUnexpected(ex, $"实体卡展开切换失败（{name}）"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
            }
        });
    }
    private void OnPageNavClick(object sender, RoutedEventArgs e)    {
        if (sender is not Button {
 Tag: string target }
) return;
        FrameworkElement? el = target switch        {
            "objects" => ObjectsBox,            "fishbone" => FishboneBox,            "ents" => EntsRoot,            _ => null,        }
;
        try {
 el?.StartBringIntoView(new BringIntoViewOptions {
 AnimationDesired = true }
);
 }
        catch (Exception ex) {
 FailureText.LogUnexpected(ex, $"领域分区页面导航滚动失败（{target}）"); // i18n-ignore: 诊断日志（不上屏）
 // i18n-ignore: 诊断日志（不上屏）
        }
    }

    // ---- 生命周期：主题切换重画（§6.9）、宽度变化去抖重排（§6.13 第 4 条）、卸载退订与作废 ----
    
private void OnSectionLoaded(object sender, RoutedEventArgs e)    {
        _vm.Revive();
        ActualThemeChanged -= OnThemeChanged;
        ActualThemeChanged += OnThemeChanged;
        SizeChanged -= OnSectionSizeChanged;
        SizeChanged += OnSectionSizeChanged;
        if (_resizeTimer == null)        {
            _resizeTimer = new DispatcherTimer {
 Interval = TimeSpan.FromMilliseconds(150) }
;
            _resizeTimer.Tick += OnResizeTick;
        }
    }
    private void OnSectionUnloaded(object sender, RoutedEventArgs e)    {
        _vm.Dispose();
 // 在途结果作废（§3.3 第 7 条）
     _resizeTimer?.Stop();
     ActualThemeChanged -= OnThemeChanged;
     SizeChanged -= OnSectionSizeChanged;
}
    private void OnThemeChanged(FrameworkElement sender, object args)    {
        _palette = new DomainsPalette(Light: ActualTheme == ElementTheme.Light);
        RenderCurrent();
 // 整体重画：调色板、两张图、层框、域卡、肋卡、实体卡全部随主题（A33）    
}
    private void OnSectionSizeChanged(object sender, SizeChangedEventArgs e) => ScheduleRearrange();
    private void ScheduleRearrange()    {
        if (_resizeTimer == null) return;
        _resizeTimer.Stop();
        _resizeTimer.Start();
 // 150ms 内只重排一次（§6.13 第 4 条）    
}
    private void OnResizeTick(object? sender, object e)    {
        _resizeTimer?.Stop();
        try        {
            if (_vm.State == DomainsViewState.Overview)            {
                if (_vm.Edges.Count > 0) _ = DrawDepGraphAsync();
            }
            else if (_vm.State == DomainsViewState.Domain)            {
                var d = _vm.SelectedDomain;
                if (d != null) RenderFishbone(d);
 // 鱼骨按新宽度重新分带；对象图列宽固定不重排            
}
        }
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "领域分区宽度重排"); // i18n-ignore: 诊断日志（不上屏）
     }    }    // ---- 小工具 ----
/// <summary>宿主重建模式：清空宿主面板、新建 ItemsRepeater（AutomationId 随新实例走、AutomationView=Control）    /// 并对它只做一次条目赋值。为什么不用「反复重赋 ItemsSource」：UIElement 条目 + NonVirtualizing 布局的    /
// ItemsRepeater 在 WinAppSDK 1.8 上重赋即 AccessViolation（进程级崩溃；隔离实例在重分带与实体卡展开两条
// 路径上实证，null 先行也拦不住）——条目即元素的模式下改为整体换 Repeater，旧实例随宿主清空一起出树    /// （面板 Children 操作是全工程既有的安全路径）。设计给的容器 Id（DomLayerList / DomSwitchBar / DomEntList /    
/// DomLegendBar / DomRelBar 等）挂在当前实例上，UIA 树里同一时刻只有一个。</summary>    
private static void FillRepeater(Panel host, string id, List<UIElement> items, Layout? layout = null)    {
        host.Children.Clear();
        var repeater = new ItemsRepeater();
        AutomationProperties.SetAutomationId(repeater, id);
        AutomationProperties.SetAccessibilityView(repeater, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Control);
        repeater.Layout = layout ?? new WrapLayout();
        repeater.ItemsSource = items;
 // 每实例恰好一次赋值
     host.Children.Add(repeater);
}
    private static UIElement Positioned(FrameworkElement el, double x, double y)    {
        Canvas.SetLeft(el, x);
        Canvas.SetTop(el, y);
        return el;
    }
    private static PointCollection MakePointCollection(IReadOnlyList<(double X, double Y)> pts)    {
        var pc = new PointCollection();
        foreach (var p in pts) pc.Add(new Point(p.X, p.Y));
        return pc;
    }
    private static PointCollection MakePoints(params (double X, double Y)[] pts) => MakePointCollection(pts);
    private static SolidColorBrush HexBrush(string hex)    {
        var v = Convert.ToUInt32(hex.TrimStart('#'), 16);
        return new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, (byte)(v >> 16 & 0xFF), (byte)(v >> 8 & 0xFF), (byte)(v & 0xFF)));
    }
    private static SolidColorBrush WhiteAlpha(double opacity)    {
        var a = (byte)Math.Round(opacity * 255);
        return new SolidColorBrush(Windows.UI.Color.FromArgb(a, 0xFF, 0xFF, 0xFF));
    }
    private static LinearGradientBrush StageGradient()    {
        var brush = new LinearGradientBrush {
 StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) }
;
        brush.GradientStops.Add(new GradientStop {
 Color = ColorFromHex(DomainsPalette.StageGradFrom), Offset = 0 }
);
        brush.GradientStops.Add(new GradientStop {
 Color = ColorFromHex(DomainsPalette.StageGradTo), Offset = 1 }
);
        return brush;
    }
    private static Windows.UI.Color ColorFromHex(string hex)    {
        var v = Convert.ToUInt32(hex.TrimStart('#'), 16);
        return Windows.UI.Color.FromArgb(0xFF, (byte)(v >> 16 & 0xFF), (byte)(v >> 8 & 0xFF), (byte)(v & 0xFF));
    }
    // 主题画刷（独立验收修复 4）：Application 级资源索引解析的是应用级主题，不跟随 MainWindow RootGrid 的
    // 元素级 RequestedTheme 覆盖——覆盖为 Light 后索引仍回深色画刷（独立验收实测切域条白字白底不可见；
    // DictProbe 复证覆盖前后索引同值）。改为按本元素 ActualTheme 显式取分区自身 Resources.ThemeDictionaries
    // 里对应主题字典（画刷在 DomainsSection.xaml 声明，ThemeResource 色引用按读取时的生效主题求值——
    // DictProbe v4 实证：Default/Light 两字典读出的都是当时生效主题的值，切回即回、可重复）。
    private static readonly IReadOnlyDictionary<string, string> ThemeKeyMap = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["TextFillColorSecondaryBrush"] = "DomTextSecondaryBrush",
        ["TextFillColorPrimaryBrush"] = "DomTextPrimaryBrush",
        ["CardBackgroundFillColorDefaultBrush"] = "DomCardBgBrush",
        ["CardStrokeColorDefaultBrush"] = "DomCardStrokeBrush",
        ["CardBackgroundFillColorSecondaryBrush"] = "DomCardBgAltBrush",
        ["ControlStrokeColorDefaultBrush"] = "DomControlStrokeBrush",
    };
    private Brush ThemeBrush(string key)
    {
        if (!ThemeKeyMap.TryGetValue(key, out var domKey))
        {
            // 未登记的键走不到主题字典——如实留痕并给灰色兜底，不静默
            ServerHost.Log($"领域分区主题画刷键未登记（{key}），返回灰色兜底");
            return new SolidColorBrush(Microsoft.UI.Colors.Gray);
        }
        try
        {
            var themeKey = ActualTheme == ElementTheme.Light ? "Light" : "Default";
            var themed = (ResourceDictionary)Resources.ThemeDictionaries[themeKey];
            return (Brush)themed[domKey];
        }
        catch (Exception e)
        {
            ServerHost.Log($"领域分区取主题画刷失败（{key}）: {e.Message}");
            return new SolidColorBrush(Microsoft.UI.Colors.Gray);
        }
    }
    private static string S(string key) => LocalizationService.GetString(key);
    private static string S(string key, params object?[] args)    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
