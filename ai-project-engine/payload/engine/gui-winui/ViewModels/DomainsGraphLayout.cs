// 领域视图两张图的布局（第四期，13-design-p4.md §6.4 / §6.6 / §6.9）：纯静态函数 + 调色板，无任何 UI 依赖
// （D-P4-4：连线由纯布局公式一次算出；签名只有 double / int / record，不出现 UIElement——§6.15 的 Win2D
// 升级因此不用重写它们）。
//// 域间依赖图（§6.4）：层为行、域为节点的分层网格；侧端口正交路由（走廊干线 + 行间通道子车道）。
// 对象关系图（§6.6）：按深度分列的星形（聚合根在左），每条边只跨相邻两列（宿主深度 = 自身深度 − 1）。
// 不变量（§6.4 表 I1–I7，实施期按 §12.4 夹具自查）：折线只有水平/垂直段；线段不进节点矩形；
// 折点不落在节点内；同走廊同车道 y 开区间互不相交；同通道同子车道走廊区间开区间互不相交；
// 画布宽 ≤ 宿主宽；竖直段不穿层头徽标（徽标只在列 x 区间内、走廊在列间/列外——构造性成立）。
namespace EngineGuiWinUI;
using System.Text.RegularExpressions;
// ---- 调色板（§6.9 图表类别色豁免登记表：域色相/层色相按 HSL 换算，其余按登记的固定 hex；明暗两套） ----
/// <summary>图表类别色（明暗一套各一）。除登记的类别色外一律主题画刷（豁免登记先例：品牌色，02-impl-pages.md §7.4）。</summary>
public sealed record DomainsPalette(bool Light){
    /// <summary>hsl → #rrggbb（逐函数平移 DomainsSection.vue:19-27 的 hslHex；mermaid 需具体色值，原生画刷同理）。</summary>    
public static string HslHex(double h, double s, double l)    {
        var a = s / 100 * Math.Min(l / 100, 1 - l / 100);
        static string F(double h, double a, double l, double k)        {
            var x = (k + h / 30) % 12;
            var c = l / 100 - a * Math.Max(-1, Math.Min(Math.Min(x - 3, 9 - x), 1));
            var v = (int)Math.Round(255 * c, MidpointRounding.AwayFromZero);
            return Math.Clamp(v, 0, 255).ToString("x2");
        }
        return "#" + F(h, a, l, 0) + F(h, a, l, 8) + F(h, a, l, 4);
    }
    /// <summary>域色相轮转（每域一色）：(210 + i×137.5) mod 360 四舍五入（DomainsSection.vue:64；AwayFromZero 对齐 JS Math.round）。</summary>    
public static int HueOf(int i) => (int)Math.Round((210 + i * 137.5) % 360, MidpointRounding.AwayFromZero);
    /// <summary>层色相（按层名关键字）：核心 217 / 支撑 262 / 基础数据 175 / 通用 35 / 其余 215（DomainsSection.vue:88）。</summary>    
public static int LayerHueOf(string layer) =>        layer.Contains("核心") ? 217 : layer.Contains("支撑") ? 262 : layer.Contains("基础数据") ? 175 : layer.Contains("通用") ? 35 : 215; // i18n-ignore: 数据解析（不上屏）
 // 域卡底（L1 域卡 / 切域钮当前态 / 依赖图节点）：暗 H,S45 L32；亮 H,S50 L40（styles.css:17-20/:38-40/:448/:473）
public string DomainCardFill(int hue) => Light ? HslHex(hue, 50, 40) : HslHex(hue, 45, 32);
    // 域色（悬停描边 / 切域钮竖条 / 域名 / 域区块左边条）：暗 H,S45 L55；亮 H,S50 L34（styles.css:451/:472/:539/:536）    
public string DomainAccent(int hue) => Light ? HslHex(hue, 50, 34) : HslHex(hue, 45, 55);
    // 选中域卡描边（styles.css:452）
    public string SelectionStroke => "#ffffff";
// 层框底：暗 H,S26 L15；亮 H,S55 L96（--dl-s/--dl-bg-l，styles.css:22-23/:42-43/:439）    
public string LayerBoxFill(int hue) => Light ? HslHex(hue, 55, 96) : HslHex(hue, 26, 15);
    // 层框描边（2 宽）：暗 H,S26 L38；亮 H,S55 L78（--dl-line-l，styles.css:24/:44/:439）    
public string LayerBoxStroke(int hue) => Light ? HslHex(hue, 55, 78) : HslHex(hue, 26, 38);
    // 层头徽标底（明暗同值，styles.css:441）    
public string LayerHeadFill(int hue) => HslHex(hue, 55, 42);
    // 图例层色点（明暗同值，DomainsSection.vue:379）    
public string LayerLegendDot(int hue) => HslHex(hue, 55, 45);
    // 彩底上的文字（styles.css:441/:448/:499/:508）
    public const string OnColorText = "#ffffff";
// 对象图三色（DomainsSection.vue:184-195；§6.6 表）    
public string ObjAggFill => "#2563eb";
    public string ObjAggStroke => Light ? "#1d4ed8" : "#60a5fa";
    public string ObjEntityFill => Light ? "#f0fdf4" : "#0f2a1a";
    public const string ObjEntityStroke = "#16a34a";
    public string ObjEntityText => Light ? "#14532d" : "#bbf7d0";
    public string ObjChildFill => Light ? "#f5f3ff" : "#1e1636";
    public const string ObjChildStroke = "#7c3aed";
    public string ObjChildText => Light ? "#3b0764" : "#ddd6fe";
    // 主干卡渐变两端（#2563eb → #1d4ed8，styles.css:499）
    public const string StageGradFrom = "#2563eb";
    public const string StageGradTo = "#1d4ed8";
    // 上排肋卡（styles.css:512）
    public const string RibUpperFill = "#f59e0b";
// 下排肋卡按 cat（styles.css:514-518）    
public const string RibBaseFill = "#0d9488";
     // base    
public const string RibPlatformFill = "#d97706";
 // platform
    public const string RibSupportFill = "#7c3aed";  // 其余
public static string RibLowerFill(string cat) => cat == "base" ? RibBaseFill : cat == "platform" ? RibPlatformFill : RibSupportFill;
}
// ---- 域间依赖图（§6.4） ----
/// <summary>一条域间边（节点用层分组序列里的下标；Dashed=被动反向虚线）。</summary>
public sealed record DepEdgeInput(int From, int To, bool Dashed);
/// <summary>域节点矩形（Index = 层分组序列里的域下标）。</summary>
public sealed record DepNodeBox(int Index, double X, double Y, double Width, double Height);
/// <summary>层框矩形 + 层头徽标区（徽标只写层名，不带序号与计数——§6.4 第 11 步）。</summary>
public sealed record DepLayerBox(int LayerIndex, double X, double Y, double Width, double Height, double HeadX, double HeadY, double HeadWidth, double HeadHeight);
/// <summary>一条边的折线与箭头：Points 折点序（恒为水平/垂直交替，I1）；箭头在目标端口，ArrowRight=true 朝右。</summary>
public sealed record DepEdgeDraw(DepEdgeInput Edge, IReadOnlyList<(double X, double Y)> Points, double ArrowX, double ArrowY, bool ArrowRight);
public sealed record DepGraphResult(    double Width,    double Height,    List<DepNodeBox> Nodes,    List<DepLayerBox> Layers,    List<DepEdgeDraw> Edges,    int Corridors,    int MaxLanes,    double CorridorWidth);
/// <summary>域间依赖图布局（§6.4 步骤 1–11；纯函数）。输入=层组序列（每层 = 域下标列表，层内序即契约序）、边、可用宽度。
/// 常量按 §6.4 表（可微调）；不变量 I1–I7 不能破。走廊宽按车道数自适应重算（第 9 步，最多 6 轮）。
/// 实施期对「行间通道在层框几何里的摆位」取了明确口径（设计只给层框高公式、未给逐段定位）：
/// 通道区紧跟行下缘（跨层/末行先通道后框底内距——通道线不穿框边；同层行间先 ROW_GAP 后通道），车道线 y = 通道顶 + 3 + SUB_PITCH·s。</summary>
public static class DepGraphLayout{
    // 常量（§6.4 表）    
public const double NodeW = 184;
    public const double NodeH = 50;
    public const double CorridorMin = 16;
    public const double LanePitch = 12;
    public const double LaneInset = 6;
    public const double RowGap = 12;
    public const double ChBase = 10;
    public const double SubPitch = 6;
    public const double BoxPadY = 12;
    public const double HeadH = 26;
    public const double HeadGap = 10;
    public const double LayerGap = 14;
    public const double Pad = 12;
    // 箭头（第 10 步：三角底 10、高 8，实心）    
public const double ArrowBase = 10;
    public const double ArrowDepth = 8;
    // 通道线离通道顶的空隙（第 6 步：y = 通道顶 + 3 + SUB_PITCH·s）    
public const double LaneTopInset = 3;
    public static DepGraphResult Layout(IReadOnlyList<IReadOnlyList<int>> layers, IReadOnlyList<DepEdgeInput> edges, double width)    {
        var g = CorridorMin;
        DepGraphResult result;
        for (var round = 0; round < 6; round++)        {
            result = Compute(layers, edges, width, g, out var maxLanes);
            var g2 = CorridorMin + LanePitch * Math.Max(0, maxLanes - 1);
            if (g2 <= g) return result;
 // 收敛（g2 == g）；g2 < g 不会发生（maxLanes ≥ 1 → g2 ≥ CorridorMin）
            g = g2;
        }
        return Compute(layers, edges, width, g, out _);
 // 最多 6 轮：按最后的 G 再算一次（第 9 步）    
}
    private static DepGraphResult Compute(IReadOnlyList<IReadOnlyList<int>> layers, IReadOnlyList<DepEdgeInput> edges, double width, double g, out int maxLanes)    {
        // 第 1 步：列数        
var cols = Math.Max(1, (int)Math.Floor((width - 2 * Pad - g) / (NodeW + g)));
        var gridW = g + cols * (NodeW + g);
        var canvasW = 2 * Pad + gridW;
        // 第 2 步：槽位。层 ℓ 第 k 个域 → 列 k%cols、层内行 k/cols；走廊 j = 列 j 左侧宽 g 的竖条（j=cols 在最右列右侧）。        
var colOf = new Dictionary<int, int>();
        var innerRowOf = new Dictionary<int, int>();
        for (var li = 0; li < layers.Count; li++)        {
            for (var k = 0; k < layers[li].Count; k++)            {
                var idx = layers[li][k];
                colOf[idx] = k % cols;
                innerRowOf[idx] = k / cols;
            }
        }
        // 第 3 步：视觉行（按层序、层内行序排成全局序列）。        
var rows = new List<List<int>>();
        var rowLayer = new List<int>();
        for (var li = 0; li < layers.Count; li++)        {
            var maxRow = layers[li].Count > 0 ? layers[li].Max(idx => innerRowOf[idx]) : -1;
            for (var r = 0; r <= maxRow; r++)            {
                var row = new List<int>();
                foreach (var idx in layers[li])                    if (innerRowOf[idx] == r) row.Add(idx);
                rows.Add(row);
                rowLayer.Add(li);
            }
        }
        var rowOfIdx = new Dictionary<int, int>();
        for (var r = 0; r < rows.Count; r++)            foreach (var idx in rows[r]) rowOfIdx[idx] = r;
        // 第 4 步：每条边的端口与走廊。目标列 ≤ 源列 → 源左/目标右，a=源列、b=目标列+1；否则源右/目标左，a=源列+1、b=目标列。        // 第 5 步：行间通道——目标在源下方取目标行上方（=目标行号−1 的行下通道）、上方取目标行下方（目标行下通道）、同行取该行下方。        
var aOf = new int[edges.Count];
        var bOf = new int[edges.Count];
        var bandOf = new int[edges.Count];
        var directOf = new bool[edges.Count];
        var srcSideLeft = new bool[edges.Count];
        var tgtSideLeft = new bool[edges.Count];
        for (var e = 0; e < edges.Count; e++)        {
            var sc = colOf[edges[e].From];
            var tc = colOf[edges[e].To];
            var sr = rowOfIdx[edges[e].From];
            var tr = rowOfIdx[edges[e].To];
            if (tc <= sc)            {
                srcSideLeft[e] = true;
                tgtSideLeft[e] = false;
                aOf[e] = sc;
                bOf[e] = tc + 1;
            }
            else            {
                srcSideLeft[e] = false;
                tgtSideLeft[e] = true;
                aOf[e] = sc + 1;
                bOf[e] = tc;
            }
            directOf[e] = aOf[e] == bOf[e];
            bandOf[e] = tr == sr ? sr : tr > sr ? tr - 1 : tr;
        }
        // 第 6 步：水平段子车道（非直达边）：同通道内按边序首次适配——走廊区间 [min(a,b), max(a,b)] 开区间相交者另起一道（I5）。        
var laneOf = new int[edges.Count];
        var bandLanes = new int[rows.Count];
        for (var e = 0; e < edges.Count; e++)        {
            if (directOf[e]) {
 laneOf[e] = 0;
 continue;
 }
            var band = bandOf[e];
            var lo = Math.Min(aOf[e], bOf[e]);
            var hi = Math.Max(aOf[e], bOf[e]);
            var lane = 0;
            for (; ; lane++)            {
                if (lane >= bandLanes[band]) {
 bandLanes[band] = lane + 1;
 break;
 }
                if (!BandLaneConflicts(e, band, lane, laneOf, aOf, bOf, directOf, bandOf, lo, hi)) break;
            }
            laneOf[e] = lane;
        }
        // 纵向装配：层框高 = BOX_PAD_Y + HEAD_H + HEAD_GAP + Σ(行 NODE_H + 行下通道) + 行间 ROW_GAP + BOX_PAD_Y。        // 通道区高度 = CH_BASE + SUB_PITCH×子车道数（未占用为 0，第 6 步）；同层行间先 ROW_GAP 后通道、        // 层框末行先通道后框底内距——通道线恒在两行之间、不穿节点与框边（I2）；车道线 y = 通道顶 + 3 + SUB_PITCH·s。        
var rowTop = new double[rows.Count];
        var rowBottom = new double[rows.Count];
        var bandTop = new double[rows.Count];
        var layerBoxes = new List<DepLayerBox>();
        var y = Pad;
        var r0 = 0;
 // 本层第一个视觉行的全局行号        
for (var li = 0; li < layers.Count; li++)        {
            var rowCount = 0;
            for (var r = r0; r < rows.Count && rowLayer[r] == li; r++) rowCount++;
            var boxTop = y;
            y += BoxPadY;
            var headY = y;
            y += HeadH + HeadGap;
            for (var k = 0; k < rowCount; k++)            {
                var ri = r0 + k;
                var cross = k == rowCount - 1;
 // 层框末行：下方是框底内距（跨层通道先于框边）
                rowTop[ri] = y;
                y += NodeH;
                rowBottom[ri] = y;
                bandTop[ri] = y + (cross ? 0 : RowGap);
                y += BandZone(bandLanes[ri]);
                if (!cross) y += RowGap;
            }
            y += BoxPadY;
            r0 += rowCount;
            layerBoxes.Add(new DepLayerBox(li, Pad, boxTop, gridW, y - boxTop, X0(0, g) + 4, headY, NodeW - 8, HeadH));
            if (li < layers.Count - 1) y += LayerGap;
        }
        var canvasH = y + Pad;
        double LaneY(int band, int lane) => bandTop[band] + LaneTopInset + SubPitch * lane;
        // 第 8 步：竖直段合并——出边干线按（源，侧，线型）合并（每侧每线型一条）；入边短桩按（目标，侧，线型）合并（只含非直达边）。        // 第 7 步：折点 y——直达边 = 目标端口 y；非直达边 = 它的子车道 y。        
var trunkKey = new List<(int Node, bool Left, bool Dashed)>();
        var trunkEdges = new List<List<int>>();
        var stubKey = new List<(int Node, bool Left, bool Dashed)>();
        var stubEdges = new List<List<int>>();
        for (var e = 0; e < edges.Count; e++)        {
            var tk = (edges[e].From, srcSideLeft[e], edges[e].Dashed);
            var ti = trunkKey.IndexOf(tk);
            if (ti < 0) {
 ti = trunkKey.Count;
 trunkKey.Add(tk);
 trunkEdges.Add(new List<int>());
 }
            trunkEdges[ti].Add(e);
            if (!directOf[e])            {
                var sk = (edges[e].To, tgtSideLeft[e], edges[e].Dashed);
                var si = stubKey.IndexOf(sk);
                if (si < 0) {
 si = stubKey.Count;
 stubKey.Add(sk);
 stubEdges.Add(new List<int>());
 }
                stubEdges[si].Add(e);
            }
        }
        double BendY(int e) => directOf[e] ? rowTop[rowOfIdx[edges[e].To]] + NodeH / 2 : LaneY(bandOf[e], laneOf[e]);
        var trunkSeg = new List<(int Corridor, double Lo, double Hi)>();
        for (var t = 0; t < trunkKey.Count; t++)        {
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (var e in trunkEdges[t])            {
                var sy = rowTop[rowOfIdx[edges[e].From]] + NodeH / 2;
                var by = BendY(e);
                lo = Math.Min(lo, Math.Min(sy, by));
                hi = Math.Max(hi, Math.Max(sy, by));
            }
            trunkSeg.Add((aOf[trunkEdges[t][0]], lo, hi));
        }
        var stubSeg = new List<(int Corridor, double Lo, double Hi)>();
        for (var s = 0; s < stubKey.Count; s++)        {
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (var e in stubEdges[s])            {
                var ty = rowTop[rowOfIdx[edges[e].To]] + NodeH / 2;
                var by = BendY(e);
                lo = Math.Min(lo, Math.Min(ty, by));
                hi = Math.Max(hi, Math.Max(ty, by));
            }
            stubSeg.Add((bOf[stubEdges[s][0]], lo, hi));
        }
        // 第 9 步：走廊内车道——每条走廊的竖直段按长度降序首次适配（y 开区间相交者不同道，I4）；        // 各走廊道数的最大值记 maxLanes；G′ = CORRIDOR_MIN + LANE_PITCH × max(0, maxLanes−1)；G′≠G 回第 1 步（外层循环）。        // 车道 x 必须在「该走廊全部竖直段定完道数」之后按最终道数统一定位——边分边算会早接「单道取中线」的 x，        // 后来道数变多后同一车道内的段 x 不一致（I4/I5 会假性相交；隔离自查抓获）。        
var laneXOfTrunk = new double[trunkSeg.Count];
        var laneXOfStub = new double[stubSeg.Count];
        maxLanes = 1;
        var segs = new List<(int Corridor, double Lo, double Hi, bool Trunk, int Idx)>();
        for (var i = 0; i < trunkSeg.Count; i++) segs.Add((trunkSeg[i].Corridor, trunkSeg[i].Lo, trunkSeg[i].Hi, true, i));
        for (var i = 0; i < stubSeg.Count; i++) segs.Add((stubSeg[i].Corridor, stubSeg[i].Lo, stubSeg[i].Hi, false, i));
        for (var c = 0; c <= cols; c++)        {
            var inCorridor = segs.Where(s => s.Corridor == c)                .OrderByDescending(s => Math.Abs(s.Hi - s.Lo)).ThenBy(s => s.Trunk ? 0 : 1).ThenBy(s => s.Idx)                .ToList();
            var lanes = new List<List<(double Lo, double Hi)>>();
            var assigned = new List<(int Idx, bool Trunk, int Lane)>();
            foreach (var seg in inCorridor)            {
                var lane = 0;
                for (; ; lane++)                {
                    if (lane >= lanes.Count) {
 lanes.Add(new List<(double, double)>());
 break;
 }
                    if (!lanes[lane].Any(iv => Math.Max(iv.Lo, seg.Lo) < Math.Min(iv.Hi, seg.Hi))) break;
                }
                lanes[lane].Add((seg.Lo, seg.Hi));
                assigned.Add((seg.Idx, seg.Trunk, lane));
            }
            maxLanes = Math.Max(maxLanes, lanes.Count);
            foreach (var (idx, isTrunk, lane) in assigned)            {
                var x = LaneX(c, lanes.Count, lane, g);
                if (isTrunk) laneXOfTrunk[idx] = x;
                else laneXOfStub[idx] = x;
            }
        }
        // 第 10 步：折线 + 箭头（同行直达边中间两点重合、退化成一条直线——Dedup 已去重合折点）        
var nodeBoxes = new List<DepNodeBox>();
        for (var ri = 0; ri < rows.Count; ri++)            foreach (var idx in rows[ri])                nodeBoxes.Add(new DepNodeBox(idx, X0(colOf[idx], g), rowTop[ri], NodeW, NodeH));
        var boxOf = nodeBoxes.ToDictionary(n2 => n2.Index);
        var drawn = new List<DepEdgeDraw>();
        for (var e = 0; e < edges.Count; e++)        {
            var sb = boxOf[edges[e].From];
            var tb = boxOf[edges[e].To];
            var sx = srcSideLeft[e] ? sb.X : sb.X + NodeW;
            var sy = sb.Y + NodeH / 2;
            var tx = tgtSideLeft[e] ? tb.X : tb.X + NodeW;
            var ty = tb.Y + NodeH / 2;
            var trunkX = laneXOfTrunk[trunkKey.IndexOf((edges[e].From, srcSideLeft[e], edges[e].Dashed))];
            var pts = new List<(double X, double Y)> {
 (sx, sy), (trunkX, sy) }
;
            if (directOf[e])            {
                pts.Add((trunkX, ty));
            }
            else            {
                pts.Add((trunkX, BendY(e)));
                var stubX = laneXOfStub[stubKey.IndexOf((edges[e].To, tgtSideLeft[e], edges[e].Dashed))];
                pts.Add((stubX, BendY(e)));
                pts.Add((stubX, ty));
            }
            pts.Add((tx, ty));
            drawn.Add(new DepEdgeDraw(edges[e], Dedup(pts), tx, ty, tgtSideLeft[e]));
        }
        return new DepGraphResult(canvasW, canvasH, nodeBoxes, layerBoxes, drawn, cols + 1, maxLanes, g);
    }
    // 列 c 左缘 X(c)（第 2 步）    
private static double X0(int c, double g) => Pad + g + c * (NodeW + g);
    // 走廊 c 内第 lane 条车道 x（第 9 步：车道在走廊内居中，车距 = min(LANE_PITCH, (G−2·LANE_INSET)/(道数−1))；单道取走廊中线）    
private static double LaneX(int corridor, int laneCount, int lane, double g)    {
        var x0 = Pad + corridor * (NodeW + g);
        if (laneCount <= 1) return x0 + g / 2;
        var pitch = Math.Min(LanePitch, (g - 2 * LaneInset) / (laneCount - 1));
        var span = pitch * (laneCount - 1);
        return x0 + (g - span) / 2 + lane * pitch;
    }
    // 行下通道区高度（第 6 步：CH_BASE + SUB_PITCH×子车道数；未占用为 0）    
private static double BandZone(int lanes) => lanes > 0 ? ChBase + SubPitch * lanes : 0;
    // 同通道同子车道的水平段走廊区间开区间互不相交（I5）：已占该 (band, lane) 的边与本边开区间相交 → 冲突    
private static bool BandLaneConflicts(int self, int band, int lane, int[] laneOf, int[] aOf, int[] bOf, bool[] directOf, int[] bandOf, int lo, int hi)    {
        for (var e2 = 0; e2 < self; e2++)        {
            if (directOf[e2] || bandOf[e2] != band || laneOf[e2] != lane) continue;
            var lo2 = Math.Min(aOf[e2], bOf[e2]);
            var hi2 = Math.Max(aOf[e2], bOf[e2]);
            if (Math.Max(lo, lo2) < Math.Min(hi, hi2)) return true;
        }
        return false;
    }
    private static List<(double X, double Y)> Dedup(List<(double X, double Y)> pts)    {
        var result = new List<(double X, double Y)>();
        foreach (var p in pts)            if (result.Count == 0 || Math.Abs(result[^1].X - p.X) > 0.01 || Math.Abs(result[^1].Y - p.Y) > 0.01)                result.Add(p);
        return result;
    }
}
// ---- 对象关系图（§6.6） ----
/// <summary>对象节点：Depth 列号、第二行有无（聚合根恒有）。</summary>
public sealed record ObjNodeDraw(int Index, DomainObject Obj, int Depth, double X, double Y, double Width, double Height, bool SecondLine);
/// <summary>一条关系边：源右缘中点 → 目标左缘中点的直线；箭头在目标端朝右；标签右缘距目标左缘 8、垂直居中于目标。</summary>
public sealed record ObjEdgeDraw(int From, int To, string Label, (double X, double Y) FromPt, (double X, double Y) ToPt, double LabelRight, double LabelCenterY);
public sealed record ObjGraphResult(double Width, double Height, List<ObjNodeDraw> Nodes, List<ObjEdgeDraw> Edges);
/// <summary>对象关系图布局（§6.6 步骤 1–7；纯函数）。聚合根 = 首个 type=aggregate 的对象，没有就是首对象；
/// 按名找宿主取对象序里的第一个同名对象（对齐 DomainsSection.vue:226 的 objects.find）；成环把被重访到的对象
/// 改挂到聚合根（深度 1、边从聚合根出发标签仍 1:N）——§5.3 的原生规则，Vue 会画逆向边、原生不画。</summary>
public static class ObjGraphLayout{
    public const double NodeW = 236;
    public const double Line1H = 20;
    public const double Line2H = 18;
    public const double PadV = 6;
    public const double ColGap = 168;
    public const double RowGap = 10;
    public const double Pad = 12;
    public const double LabelMaxWidth = 150;
    public const double LabelH = 18;
    public const double ArrowDepth = 8;
    public const double ArrowHalf = 5;
    public const double LabelGap = 8;
    public static ObjGraphResult Layout(IReadOnlyList<DomainObject> objects)    {
        var n = objects.Count;
        if (n == 0) return new ObjGraphResult(2 * Pad, 2 * Pad, new List<ObjNodeDraw>(), new List<ObjEdgeDraw>());
        // 第 1 步：聚合根 = 首个 type=aggregate；没有就是首对象（DomainsSection.vue:211）        
var agg = 0;
        for (var i = 0; i < n; i++)            if (objects[i].Type == "aggregate") {
 agg = i;
 break;
 }
        // 宿主：parent 非空、不等于自身名、且能按名找到（第一个同名对象）；三者任一不满足就没有宿主        
var host = new int?[n];
        var firstByName = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < n; i++)            if (!firstByName.ContainsKey(objects[i].Name)) firstByName[objects[i].Name] = i;
        for (var i = 0; i < n; i++)        {
            var p = objects[i].Parent;
            host[i] = string.IsNullOrEmpty(p) || p == objects[i].Name ? null : firstByName.TryGetValue(p, out var h) ? h : null;
        }
        // 第 2 步：深度（聚合根为 0；按对象序逐个求、结果缓存）。求法：沿宿主上溯记路径——        // 走到聚合根 / 已有深度的对象 → 停；没有宿主 → 该对象深度记 1；走到本轮路径里已过的对象 → 成环，        // 把被重访到的对象改挂聚合根（深度 1）；然后沿路径倒推，每个对象深度 = 宿主深度 + 1。        
var depth = new int[n];
        var done = new bool[n];
        depth[agg] = 0;
        done[agg] = true;
        for (var i = 0; i < n; i++)        {
            if (done[i]) continue;
            var path = new List<int> {
 i }
;
            var cur = i;
            int baseObj = cur, baseDepth = 1;
            int? cycleObj = null;
            while (true)            {
                if (cur == agg) {
 baseObj = cur;
 baseDepth = 0;
 break;
 }
                if (done[cur]) {
 baseObj = cur;
 baseDepth = depth[cur];
 break;
 }
                var h = host[cur];
                if (h == null) {
 baseObj = cur;
 baseDepth = 1;
 break;
 }
 // 没有宿主：深度记 1                
if (path.Contains(h.Value)) {
 cycleObj = h.Value;
 break;
 }
                cur = h.Value;
                path.Add(cur);
            }
            if (cycleObj != null)            {
                host[cycleObj.Value] = agg;
 // 改挂聚合根（持久——后续对象上溯也走这条链）
                depth[cycleObj.Value] = 1;
                done[cycleObj.Value] = true;
            }
            else            {
                depth[baseObj] = baseDepth;
                done[baseObj] = true;
            }
            for (var k = path.Count - 1; k >= 0; k--)            {
                var o = path[k];
                if (done[o]) continue;
                var h = host[o];
                depth[o] = h != null && done[h.Value] ? depth[h.Value] + 1 : 1;
                done[o] = true;
            }
        }
        // 第 3 步：分列。列 x = PAD + 深度×(NODE_W+COL_GAP)；列内按契约对象序自上而下堆叠；        // 聚合根列相对最高列垂直居中，其余列顶对齐。        
var maxDepth = depth.Max();
        var columns = new List<List<int>>();
        for (var d = 0; d <= maxDepth; d++) columns.Add(new List<int>());
        for (var i = 0; i < n; i++) columns[depth[i]].Add(i);
        double NodeH(int i) => Line1H + (HasSecond(objects[i]) ? Line2H : 0) + 2 * PadV;
        double ColHeight(int d) => columns[d].Sum(i => NodeH(i)) + Math.Max(0, columns[d].Count - 1) * RowGap;
        var tallest = Enumerable.Range(0, columns.Count).Select(ci => ColHeight(ci)).DefaultIfEmpty(0).Max();
        var nodes = new List<ObjNodeDraw>();
        var yOf = new double[n];
        for (var d = 0; d <= maxDepth; d++)        {
            var x = Pad + d * (NodeW + ColGap);
            var yy = d == 0 ? Pad + Math.Max(0, (tallest - ColHeight(d)) / 2) : Pad;
            foreach (var i in columns[d])            {
                yOf[i] = yy;
                nodes.Add(new ObjNodeDraw(i, objects[i], d, x, yy, NodeW, NodeH(i), HasSecond(objects[i])));
                yy += NodeH(i) + RowGap;
            }
        }
        var boxOf = nodes.ToDictionary(nd => nd.Index);
        // 第 5–7 步：边。parent 非空（≠自身名）→ 从宿主（找不到则聚合根）出发、标签 1:N；否则 relation 非空 → 从聚合根出发、        // 标签 = relation 瘦身（不做 16 字截断）；两者都没有 → 无边（孤立节点照画）。宿主取成环改挂后的有效宿主。        
var edges = new List<ObjEdgeDraw>();
        for (var i = 0; i < n; i++)        {
            if (i == agg) continue;
            var o = objects[i];
            int from;
            string label;
            if (!string.IsNullOrEmpty(o.Parent) && o.Parent != o.Name)            {
                from = host[i] ?? agg;
                label = "1:N";
            }
            else if (!string.IsNullOrEmpty(o.Relation))            {
                from = agg;
                label = NormRel(o.Relation);
            }
            else            {
                continue;
            }
            var f = boxOf[from];
            var t = boxOf[i];
            var fp = (f.X + NodeW, yOf[from] + f.Height / 2);
            var tp = (t.X, yOf[i] + t.Height / 2);
            edges.Add(new ObjEdgeDraw(from, i, label, fp, tp, tp.Item1 - LabelGap, tp.Item2));
        }
        // 第 4 步：画布尺寸。宽 = 2·PAD + (最大深度+1)·NODE_W + 最大深度·COL_GAP；高 = 2·PAD + 最高列高。        
var width = 2 * Pad + (maxDepth + 1) * NodeW + maxDepth * ColGap;
        var height = 2 * Pad + tallest;
        return new ObjGraphResult(width, height, nodes, edges);
    }
    // 第二行：聚合根恒有（table · 聚合根，table 空则只有「聚合根」）；其余对象只在 table 非空时显示 table    
private static bool HasSecond(DomainObject o) => o.Type == "aggregate" || !string.IsNullOrEmpty(o.Table);
    /// <summary>relation 瘦身（逐函数平移 DomainsSection.vue:177-181）：取全角「（」之前的部分去首尾空白；    /
// 含点号取末段并去结尾 JSON；不做 16 字截断（150 宽上限 + 省略号承担，§9.2 #9）。</summary>    
public static string NormRel(string rel)    {
        var s = (rel ?? "").Split('（')[0].Trim(); // i18n-ignore: 数据解析（不上屏）
if (s.Contains('.'))        {
            var last = s.Split('.')[^1];
            var trimmed = Regex.Replace(last, @"\s*JSON$", "", RegexOptions.IgnoreCase).Trim();
            if (trimmed.Length > 0) s = trimmed;
        }
        return s;
    }
    /// <summary>对象名/表名/条件里的 " &lt; &gt; 去掉（对齐 mmText，DomainsSection.vue:196）。</summary>
public static string MmText(string s) => (s ?? "").Replace("\"", "").Replace("<", "").Replace(">", "");
}
