// MarkdownView 的渲染半边（第三期，12-design-p3.md D-P3-5）：Markdig AST → XAML 元素，UI 线程执行
// （解析在 Task.Run——MarkdownView.xaml.cs RenderAsync；D-WN-15.7）。
// 块级映射（§6 表）：标题 1–6（独立 RichTextBlock + HeadingLevel；一级加分隔线）/ 段落（连续段合成一个
// RichTextBlock 多 Paragraph，选择可跨段）/ 引用块（左 3px 强调描边 Border）/ 列表项（两列 Grid：符号 20 +
// 内容，嵌套递归每层缩进 16，任务项用勾选图标不可点）/ 围栏与缩进代码块、YAML front matter、HTML 块
// （次级卡片底等宽块，mermaid 同代码块）/ 管道表格（描边色网格底 + 实底单元格得 1px 网格线；列宽按列最长
// 纯文本 ≤12 字符 Auto MaxWidth=160、否则星号均分）/ 分隔线（1px）/ 图片（图标 + 替代文字，不加载）/
// 链接引用定义与空段落不渲染。
// 行内映射：文本 Run；行内代码等宽 Run；粗体 / 斜体 / 删除线（**、*、~~，Flags 传到叶级）；硬换行 LineBreak；
// 软换行按 D-P3-5 第 5 条（两侧都是中日韩文字或全角标点不插空格，否则插一个）；链接一律 Hyperlink 上抛
// LinkRequested，协议样式的非 http/https/mailto 目标按普通文字渲染（白名单同一份在 NativeLauncher）。
namespace EngineGuiWinUI;

using System.Text;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Extensions.Yaml;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Windows.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
// Markdig 的 Block / Inline 与 Xaml.Documents 同名（CS0104）——别名只在 Markdig 一侧使用
using MdBlock = Markdig.Syntax.Block;
using MdInline = Markdig.Syntax.Inlines.Inline;

public sealed partial class MarkdownView
{
    private static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas");

    private List<UIElement> _blocksOut = new(); // RenderSubBlocks 会整体换新，不能 readonly
    private RichTextBlock? _textGroup;   // 连续段落合成组（代码块 / 表格 / 标题等出现时冲掉）

    // ---- 入口：文档 → 元素列（UI 线程，MarkdownView.xaml.cs RenderAsync 调）----

    private void BuildBlocks(MarkdownDocument? doc)
    {
        _blocksOut.Clear();
        _textGroup = null;
        _anchorIndex.Clear();
        _anchorIndexLower.Clear();
        if (doc != null) AppendBlocks(doc);
        FlushTextGroup();
        // 整体换成新的一批元素（非虚拟化：块全部进 Children，没有「视口外不实体化」这回事）
        Blocks.Children.Clear();
        foreach (var el in _blocksOut) Blocks.Children.Add(el);
    }

    private void AppendBlocks(IEnumerable<MdBlock> blocks)
    {
        foreach (var b in blocks)
        {
            switch (b)
            {
                case YamlFrontMatterBlock y:
                        FlushTextGroup();
                        AddCodeElement(LinesText(y.Lines));
                    break;
                case HeadingBlock h:
                        FlushTextGroup();
                        AddHeading(h);
                    break;
                case ParagraphBlock p:
                    if (p.Inline == null || p.Inline.FirstChild == null) continue; // 空段落不渲染
                    AddTextParagraph(p.Inline);
                    break;
                case QuoteBlock q:
                        FlushTextGroup();
                        AddQuote(q);
                    break;
                case ListBlock list:
                        FlushTextGroup();
                        AddList(list);
                    break;
                case FencedCodeBlock f:
                        FlushTextGroup();
                        AddCodeElement(LinesText(f.Lines));
                    break;
                case CodeBlock c: // 缩进代码块（四空格）；与围栏同款
                        FlushTextGroup();
                        AddCodeElement(LinesText(c.Lines));
                    break;
                case HtmlBlock html: // HTML 块照字面（真实文档里几乎都是 <name> 类占位符）
                        FlushTextGroup();
                        AddCodeElement(LinesText(html.Lines));
                    break;
                case ThematicBreakBlock:
                        FlushTextGroup();
                        AddThematicBreak();
                    break;
                case Table t:
                        FlushTextGroup();
                        AddTable(t);
                    break;
                case LinkReferenceDefinitionGroup:
                    continue; // 链接引用定义不渲染
                default:
                    break; // 未识别的块（扩展未开时不会出现）忽略
            }
        }
    }

    // ---- 块级 ----

    private void AddTextParagraph(ContainerInline inline)
    {
        _textGroup ??= NewTextGroup();
        var p = new Paragraph { Margin = new Thickness(0, 0, 0, 10) }; // 段后 10
        AddInlineSequence(inline.ToList(), p.Inlines, bold: false, italic: false, strike: false);
        _textGroup.Blocks.Add(p);
    }

    private void FlushTextGroup()
    {
        if (_textGroup != null) _blocksOut.Add(_textGroup);
        _textGroup = null;
    }

    private void AddHeading(HeadingBlock h)
    {
        var rtb = new RichTextBlock { IsTextSelectionEnabled = true };
        var p = new Paragraph { Margin = new Thickness(0) };
        if (h.Inline != null) AddInlineSequence(h.Inline.ToList(), p.Inlines, false, false, false);
        rtb.Blocks.Add(p);
        var level = Math.Clamp(h.Level, 1, 6);
        rtb.Style = level switch
        {
            1 => (Style)Resources["MdH1Style"], // Subtitle 档（20 号半粗）——TextBlockStyle 字阶套不上 RichTextBlock
            3 => (Style)Resources["MdH34Style"],
            >= 4 => (Style)Resources["MdH46Style"],
            _ => (Style)Resources["MdH2Style"], // 2 级：16 号半粗（字阶没有的一档，写死）
        };
        AutomationProperties.SetHeadingLevel(rtb, (AutomationHeadingLevel)level); // 枚举值 1..6 与级次一致

        UIElement element = level == 1
            ? new StackPanel
            {
                Spacing = 6,
                Children = { rtb, new Border { Style = (Style)Resources["MdDividerStyle"] } },
            }
            : rtb;
        if (element is FrameworkElement fe)
            fe.Margin = level switch
            {
                1 => new Thickness(0, 18, 0, 10),
                2 => new Thickness(0, 16, 0, 8),
                3 => new Thickness(0, 12, 0, 6),
                _ => new Thickness(0, 8, 0, 4),
            };
        _blocksOut.Add(element);

        // 自动标题标识（GitHub 风格）→ 锚点索引：精确 + 大小写不敏感各一份（D-P3-5 第 6 条）
        var anchorId = h.TryGetAttributes()?.Id; // Markdig 1.6.0：TryGetAttributes 返回 HtmlAttributes（无则 null）
        if (!string.IsNullOrEmpty(anchorId))
        {
            var idx = _blocksOut.Count - 1;
            _anchorIndex[anchorId] = idx;
            _anchorIndexLower[anchorId] = idx;
        }
    }

    private void AddQuote(QuoteBlock quote)
    {
        var inner = RenderSubBlocks(quote);
        if (inner.Count == 0) return;
        var panel = new StackPanel();
        foreach (var el in inner) panel.Children.Add(el);
        _blocksOut.Add(new Border
        {
            Style = (Style)Resources["MdQuoteBorderStyle"], // 左 3px 强调描边、左内距 12、次级前景（文字样式在组内）
            Margin = new Thickness(0, 10, 0, 10),
            Child = panel,
        });
    }

    // 子块独立渲染（引用块、列表项的嵌套内容）：保存/恢复外部组装状态，返回这一层的元素
    private List<UIElement> RenderSubBlocks(IEnumerable<MdBlock> blocks)
    {
        var savedOut = _blocksOut;
        var savedGroup = _textGroup;
        _blocksOut = new List<UIElement>();
        _textGroup = null;
        try
        {
            AppendBlocks(blocks);
            FlushTextGroup();
            return _blocksOut;
        }
        finally
        {
            _blocksOut = savedOut;
            _textGroup = savedGroup;
        }
    }

    private void AddList(ListBlock list)
    {
        var spacing = list.IsLoose ? 6.0 : 2.0; // 松散列表项距 6、紧凑 2
        var ordered = list.IsOrdered;
        var number = 1;
        if (ordered && int.TryParse(list.OrderedStart?.ToString(), out var s) && s > 0) number = s; // 起始号照原文
        foreach (var item in list)
        {
            if (item is not ListItemBlock li) continue;
            var element = BuildListItem(li, ordered, ordered ? number : 0, spacing);
            if (element != null) _blocksOut.Add(element);
            if (ordered) number++;
        }
    }

    private UIElement? BuildListItem(ListItemBlock item, bool ordered, int number, double spacing)
    {
        var paragraphs = new List<ContainerInline>();
        var nested = new List<UIElement>();
        var isTask = false;
        var taskChecked = false;
        foreach (var child in item)
        {
            if (child is ListBlock nestedList)
            {
                nested.AddRange(RenderSubBlocks(new[] { nestedList }));
            }
            else if (child is ParagraphBlock pp && pp.Inline != null)
            {
                    if (pp.Inline.FirstChild is TaskList task) { isTask = true;
                    taskChecked = task.Checked;
                    }
                paragraphs.Add(pp.Inline);
            }
        }
        if (paragraphs.Count == 0 && nested.Count == 0) return null;

        var content = new StackPanel { Spacing = 2 };
        if (paragraphs.Count > 0)
        {
            var rtb = NewBodyGroup();
            foreach (var inline in paragraphs)
            {
                var p = new Paragraph { Margin = new Thickness(0) };
                AddInlineSequence(inline.ToList(), p.Inlines, false, false, false);
                rtb.Blocks.Add(p);
            }
            content.Children.Add(rtb);
        }
        foreach (var n in nested)
        {
            if (n is FrameworkElement fe) fe.Margin = new Thickness(16, 2, 0, 2); // 嵌套列表每层缩进 16
            content.Children.Add(n);
        }

        var grid = new Grid { Margin = new Thickness(0, 0, 0, spacing) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) }); // 符号列定宽 20
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        UIElement symbol;
        if (isTask)
        {
            // 任务项：勾选图标，只读呈现不回写文档（D-P3-5 第 3 条任务行）
            symbol = new FontIcon
            {
                FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                Glyph = taskChecked ? "\uE73A" : "\uE739", // CheckboxComposite / Checkbox
                FontSize = 14,
            };
        }
        else if (ordered)
        {
            symbol = new TextBlock { Text = $"{number}.", Margin = new Thickness(0, 3, 0, 0) };
        }
        else
        {
            symbol = new TextBlock { Text = "•", Margin = new Thickness(0, 3, 0, 0) };
        }
        grid.Children.Add(symbol);
        Grid.SetColumn(content, 1);
        grid.Children.Add(content);
        return grid;
    }

    private void AddCodeElement(string text)
    {
        if (text.Length == 0) return;
        // 末尾换行来自逐行拼接，去掉最后一行后的空行（不改变块内换行）
        var body = text.EndsWith('\n') ? text[..^1] : text;
        _blocksOut.Add(new Border
        {
            Style = (Style)Resources["MdCodeBorderStyle"],
            Child = new TextBlock
            {
                Style = (Style)Resources["MdCodeStyle"],
                Text = body,
                TextWrapping = TextWrapping.Wrap, // 自动换行，不提供横向滚动（README 纪律）
                IsTextSelectionEnabled = true,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            },
        });
    }

    private void AddThematicBreak() =>
        _blocksOut.Add(new Border { Style = (Style)Resources["MdDividerStyle"], Margin = new Thickness(0, 10, 0, 10) });

    private void AddTable(Table table)
    {
        var defs = table.ColumnDefinitions;
        var colCount = defs?.Count ?? 0;
        if (colCount <= 0) return;
        var rows = new List<TableRow>();
        foreach (var row in table)
            if (row is TableRow tr) rows.Add(tr);
        if (rows.Count == 0) return;

        // 列宽：按列最长纯文本长度（上限 80）定类——≤12 字符窄列固定 120，其余星号均分（D-P3-5 第 3 条）。
        // 窄列曾是 Auto + MaxWidth=160：Auto 列按内容度量、单元格换行高度又依赖列宽，滚动虚拟化反复重测时
        // 是「Layout cycle detected」（XAML 布局死循环 → Microsoft.UI.Xaml.dll failfast 0xc000027b 崩溃）的
        // 高发组合（2026-12-12 用户技术栈阅读器滚动实炸，/fix 轮改固定宽消除 Auto 反馈）。
        var colLen = new int[colCount];
        foreach (var tr in rows)
        {
            var col = 0;
            foreach (var cell in tr)
            {
                if (cell is not TableCell tc) continue;
                var idx = col; // Markdig 1.6.0：ColumnIndex 恒为 -1（其 HTML 渲染器才赋值）——按出现次序推列位
                if (idx >= 0 && idx < colCount) colLen[idx] = Math.Max(colLen[idx], PlainTextLength(tc));
                col += Math.Max(1, tc.ColumnSpan);
            }
        }
        var grid = new Grid
        {
            Style = (Style)Resources["MdTableGridStyle"], // 描边色底 + 1px Padding/行列间距 → 1px 网格线
            Margin = new Thickness(0, 10, 0, 10),
        };
        for (var c = 0; c < colCount; c++)
        {
            var def = new ColumnDefinition();
            if (colLen[c] <= 12)
            {
                def.Width = new GridLength(120); // 固定宽：不用 Auto（见上注）
            }
            else
            {
                def.Width = new GridLength(1, GridUnitType.Star);
            }
            grid.ColumnDefinitions.Add(def);
        }

        for (var r = 0; r < rows.Count; r++)
        {
            var tr = rows[r];
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) });
            var col = 0;
            foreach (var cell in tr)
            {
                if (cell is not TableCell tc) continue;
                var start = col; // 同上：按出现次序推列位（1.6.0 的 ColumnIndex 恒 -1，不能用作列位）
                if (start < 0 || start >= colCount) continue;
                var span = Math.Min(Math.Max(1, tc.ColumnSpan), colCount - start);

                var rtb = new RichTextBlock
                {
                    IsTextSelectionEnabled = true,
                    Style = (Style)Resources[tr.IsHeader ? "MdCellRtbHeadStyle" : "MdCellRtbStyle"],
                    TextAlignment = CellAlignment(table, start),
                };
                var p = new Paragraph { Margin = new Thickness(0) };
                foreach (var b in tc)
                    if (b is ParagraphBlock pp && pp.Inline != null)
                        AddInlineSequence(pp.Inline.ToList(), p.Inlines, false, false, false);
                rtb.Blocks.Add(p);

                var border = new Border
                {
                    Style = (Style)Resources[tr.IsHeader ? "MdCellHeadStyle" : "MdCellStyle"], // Border 版（XAML 既有键）
                    Child = rtb,
                };
                Grid.SetRow(border, r);
                Grid.SetColumn(border, start);
                if (span > 1) Grid.SetColumnSpan(border, span);
                grid.Children.Add(border);
                col = start + span;
            }
        }
        _blocksOut.Add(grid);
    }

    // ---- 行内 ----

    private void AddInlineSequence(List<MdInline> items, InlineCollection target, bool bold, bool italic, bool strike)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var inline = items[i];
            switch (inline)
            {
                case TaskList:
                    continue; // 任务标记在列表符号列已画（D-P3-5：只读呈现，不回写）
                case LineBreakInline lb:
                    if (lb.IsHard)
                    {
                        target.Add(new LineBreak());
                    }
                    else
                    {
                        // 软换行：两侧只要有一侧是 ASCII 插一个空格；两侧都是中日韩文字或全角标点不插
                        var prev = i > 0 ? NeighborChar(items[i - 1], last: true) : ' ';
                        var next = i + 1 < items.Count ? NeighborChar(items[i + 1], last: false) : ' ';
                        if (!(IsCjkOrFullwidth(prev) && IsCjkOrFullwidth(next)))
                            AddTextLeaf(target, new Run { Text = " " }, bold, italic);
                    }
                    break;
                case LiteralInline lit:
                {
                    var run = new Run { Text = lit.Content.ToString() };
                    if (strike) run.TextDecorations = TextDecorations.Strikethrough;
                    AddTextLeaf(target, run, bold, italic);
                    break;
                }
                case CodeInline code:
                {
                    var run = new Run
                    {
                        Text = code.Content,
                        FontFamily = MonoFont, // 行内代码等宽 Run，不加底色（RichTextBlock 行内无背景）
                        FontSize = 13,
                    };
                    if (strike) run.TextDecorations = TextDecorations.Strikethrough;
                    AddTextLeaf(target, run, bold, italic);
                    break;
                }
                case EmphasisInline em:
                {
                    var nBold = bold;
                    var nItalic = italic;
                    var nStrike = strike;
                    if (em.DelimiterChar == '~') nStrike = true;
                        else if (em.DelimiterCount >= 3) { nBold = true;
                        nItalic = true;
                        }
                    else if (em.DelimiterCount == 2) nBold = true;
                    else nItalic = true;
                    AddInlineSequence(em.ToList(), target, nBold, nItalic, nStrike);
                    break;
                }
                case LinkInline link when link.IsImage:
                    // 图片：图标 + 替代文字，不加载任何远程或本地图片、不是链接。图标用 Fluent Picture 字形的
                    // Run，不用 InlineUIContainer——链内图片（徽章语法 [![alt](img)](link)）时 target 是
                    // Hyperlink.Inlines，它只收文本元素，Add(InlineUIContainer) 抛 ArgumentException、整篇
                    // 渲染报废且正文静默空白（13 节验收问题一：仓库根 README 的三枚徽章必现，88 字节最小样例
                    // 同样空白）；Run 在 Paragraph.Inlines 与 Hyperlink.Inlines 两种目标里都能放。
                    target.Add(new Run
                    {
                        Text = "\uE8B9", // Picture
                        FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                        FontSize = 14,
                    });
                    var alt = PlainTextOf(link);
                    if (alt.Length > 0) AddTextLeaf(target, new Run { Text = alt }, bold, italic);
                    break;
                case LinkInline link:
                {
                    var href = link.Url ?? "";
                    if (NativeLauncher.IsSchemeStyleButDisallowed(href))
                    {
                        // 带协议样式的非白名单目标（javascript:/file:/vscode: 等）：渲染成普通文字、不给点击
                        // （D-P3-5 第 6 条 / §9 D8；独立验收 D8 修复——本分支原先无条件建 Hyperlink，点击后宿主
                        // 把 href 当相对路径解析、给出误导警告）。链接文字照常显示、粗斜删除线保留，只是不可点；
                        // 与 AutolinkInline 分支共用 NativeLauncher 的同一份白名单。
                        AddInlineSequence(link.ToList(), target, bold, italic, strike);
                        break;
                    }
                    var hl = new Hyperlink();
                    AddInlineSequence(link.ToList(), hl.Inlines, bold, italic, strike);
                    if (hl.Inlines.Count == 0) hl.Inlines.Add(new Run { Text = PlainTextOf(link) });
                    hl.Click += (_, _) => RaiseLinkRequested(href);
                    target.Add(hl);
                    break;
                }
                case AutolinkInline auto:
                {
                    var text = auto.Url;
                    var href = auto.IsEmail ? "mailto:" + text : text;
                    if (NativeLauncher.IsAllowedScheme(href))
                    {
                        var hl = new Hyperlink { Inlines = { new Run { Text = text } } };
                        hl.Click += (_, _) => RaiseLinkRequested(href);
                        target.Add(hl);
                    }
                    else
                    {
                        AddTextLeaf(target, new Run { Text = text }, bold, italic); // 非白名单协议照字面
                    }
                    break;
                }
                case HtmlEntityInline entity:
                {
                    // HTML 实体（&amp; 等）：优先转码后的字面（与 Vue 的整体转义观感一致）
                    var text = entity.Transcoded.Length > 0 ? entity.Transcoded.ToString() : entity.Original.ToString();
                    var run = new Run { Text = text };
                    if (strike) run.TextDecorations = TextDecorations.Strikethrough;
                    AddTextLeaf(target, run, bold, italic);
                    break;
                }
                case HtmlInline html:
                    // 行内 HTML 照字面（与整体转义口径一致，不解析不渲染任何 HTML）
                    AddTextLeaf(target, new Run { Text = html.Tag }, bold, italic);
                    break;
                case ContainerInline container:
                    AddInlineSequence(container.ToList(), target, bold, italic, strike); // 未知容器递归兜底
                    break;
                default:
                    break;
            }
        }
    }

    // 粗体/斜体以 XAML 文档元素包装（删除线已按标志在叶级 Run 上）
    private static void AddTextLeaf(InlineCollection target, Run run, bool bold, bool italic)
    {
        if (bold && italic) target.Add(new Bold { Inlines = { new Italic { Inlines = { run } } } });
        else if (bold) target.Add(new Bold { Inlines = { run } });
        else if (italic) target.Add(new Italic { Inlines = { run } });
        else target.Add(run);
    }

    // ---- 小工具 ----

    private static string LinesText(Markdig.Helpers.StringLineGroup lines)
    {
        var sb = new StringBuilder();
        var arr = lines.Lines; // StringLineGroup 只实现非泛型 IEnumerable，按 Lines 数组取（StringLine.Slice）
        for (var i = 0; i < arr.Length; i++) sb.Append(arr[i].Slice.ToString()).Append('\n');
        return sb.ToString();
    }

    private RichTextBlock NewTextGroup() => NewBodyGroup();

    // TextBlockStyle 字阶（Body/BodyStrong/Subtitle）TargetType=TextBlock，套不上 RichTextBlock（运行期实证）——
    // RichTextBlock 一律用本控件资源里的 RichTextBlock 版样式
    private RichTextBlock NewBodyGroup() => new()
    {
        Style = (Style)Resources["MdBodyStyle"],
        IsTextSelectionEnabled = true,
    };

    private static TextAlignment CellAlignment(Table table, int col)
    {
        try
        {
            var defs = table.ColumnDefinitions;
            var align = defs != null && col < defs.Count ? defs[col].Alignment : null;
            return align switch
            {
                TableColumnAlign.Center => TextAlignment.Center,
                TableColumnAlign.Right => TextAlignment.Right,
                _ => TextAlignment.Left,
            };
        }
        catch
        {
            return TextAlignment.Left;
        }
    }

    private static int PlainTextLength(TableCell cell)
    {
        int len = 0;
        foreach (var b in cell)
        {
            if (b is not ParagraphBlock pp || pp.Inline == null) continue;
            foreach (var i in pp.Inline.Descendants())
            {
                var add = i switch
                {
                    LiteralInline l => l.Content.Length,
                    CodeInline c => c.Content.Length,
                    _ => 0,
                };
                len += add;
            }
        }
        return Math.Min(len, 80);
    }

    private static string PlainTextOf(ContainerInline? container)
    {
        var sb = new StringBuilder();
        if (container == null) return "";
        foreach (var i in container.Descendants())
        {
            switch (i)
            {
                    case LiteralInline l: sb.Append(l.Content.ToString());
                    break;
                    case CodeInline c: sb.Append(c.Content);
                    break;
            }
        }
        return sb.ToString();
    }

    // 软换行的邻居字符：向前取末字符 / 向后取首字符（嵌套容器递归；取不到按 ASCII 处理）
    private static char NeighborChar(MdInline? inline, bool last)
    {
        switch (inline)
        {
            case LiteralInline l:
            {
                var s = l.Content.ToString();
                if (s.Length == 0) return ' ';
                return last ? s[^1] : s[0];
            }
            case CodeInline c:
                return c.Content.Length == 0 ? ' ' : last ? c.Content[^1] : c.Content[0];
            case HtmlInline h:
                return h.Tag.Length == 0 ? ' ' : last ? h.Tag[^1] : h.Tag[0];
            case HtmlEntityInline entity:
            {
                var t = entity.Transcoded.Length > 0 ? entity.Transcoded.ToString() : entity.Original.ToString();
                return t.Length == 0 ? ' ' : last ? t[^1] : t[0];
            }
            case ContainerInline c:
                if (last)
                {
                    MdInline? child = c.LastChild;
                    while (child is ContainerInline cc) child = cc.LastChild;
                    return NeighborChar(child, true);
                }
                else
                {
                    MdInline? child = c.FirstChild;
                    while (child is ContainerInline cc) child = cc.FirstChild;
                    return NeighborChar(child, false);
                }
            default:
                return ' ';
        }
    }

    private static bool IsCjkOrFullwidth(char c) =>
        (c >= 0x2E80 && c <= 0x9FFF) ||   // CJK 部首扩展～统一表意文字
        (c >= 0x3400 && c <= 0x4DBF) ||
        (c >= 0xF900 && c <= 0xFAFF) ||   // 兼容表意文字
        (c >= 0x3000 && c <= 0x303F) ||   // CJK 标点
        (c >= 0xFF00 && c <= 0xFFEF);     // 全角形式

    // ---- 锚点滚入视口 ----

    private void TryBringIntoView(int idx)
    {
        try
        {
            // 非虚拟化：块元素一直在树上，按序号直取。根还是虚拟化 ItemsRepeater 时这里有两级回退——未实体化的块
            // 按「已实体化块的平均高度」估算偏移滚宿主、再分几拍重试（估算与宿主视口偏移记账互相触发正是
            // 2026-12-13 那个布局环的温床，随去虚拟化一并作废）
            if (idx >= 0 && idx < Blocks.Children.Count && Blocks.Children[idx] is FrameworkElement fe)
                fe.StartBringIntoView(new BringIntoViewOptions { VerticalAlignmentRatio = 0, AnimationDesired = false });
        }
        catch (Exception e)
        {
            FailureText.LogUnexpected(e, $"Markdown 锚点滚动失败（idx={idx}）"); // i18n-ignore: 诊断日志（不上屏）
        }
    }
}
