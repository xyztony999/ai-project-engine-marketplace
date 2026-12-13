# /fix 报告：栈详情 Markdown 布局环竞态——根治（2026-12-13）

## 问题陈述

用户在技术栈详情的 Markdown 阅读器里操作时客户端整进程崩溃（0xc000027b，XAML 布局死循环 failfast，
node 后端随 Job Object 陪葬）。Windows 错误记录近 3 天共 **28 次同一崩点**（Microsoft.UI.Xaml.dll 偏移
0x3a7515）：25 次出自隔离冒烟/二分实例（12-12 深夜与 13 凌晨的自动化轮次），3 次出自用户本地发布目录
（含 12-12 21:35 用户真机实炸那次）。实例日志均有 `LayoutCycleException: Layout cycle detected.
Layout could not complete.`；736cb09（12-12 /fix 表格窄列 Auto 环）修掉的是同一家族的第一个触发面，
本片是它的第二个触发面。

## 根因（有追踪实证，不再是推断）

`MarkdownView` 根是 `ItemsRepeater` + `StackLayout`（块级虚拟化）。`StackLayout` 靠「已实体化块的
平均高度」估算布局原点与文档总高，`ItemsRepeater` 的视口偏移记账（期望偏移 → 滚动器没兑现 → 记成
「兑不了的偏移」→ `TryInvalidateMeasure`）在块高参差 + 快速重渲染下与估算互相触发、不收敛——每轮
布局它都在 `LayoutUpdated` 里把自己再标成需要度量，XAML 布局管理器 250 轮后 failfast。

本轮拿到的实证（`DebugSettings.LayoutCycleTracingLevel = High` + ShellDebugger 调试采集，14 次崩溃
追踪骨架完全一致）：最后 8 轮迭代里每轮都是 `ItemsRepeater "Blocks"` 的 `LayoutUpdated` → `Measure`
→ `Arrange`（其中一块 DesiredSize 0→21.33 反复变化）→ 下一轮 `LayoutUpdated`……倒数到 0 后记
`AG_E_LAYOUT_CYCLE` 并退出。

复现用例（本轮建起，回归工具已留）：隔离实例 + `--dbgout` 调试采集，快节奏路径 =「点开
backend-rules.md → 进编辑 → 赋值 → 保存重渲染」。**修复前 14/14 崩**；缩放（125%/150%）、窗口高度
（2080×2600 / 2080×1456）、保存前是否有 UIA 滚动均非必要条件。此前 60+ 遍常规路径不复现的原因是
驱动节奏：常规 C9 在保存后先做一轮很重的 UIA 子树遍历才滚动，重渲染早已收敛；快节奏用例把这段压紧了。

## 改了什么

- `Views/Controls/MarkdownView.xaml`：根 `ItemsRepeater`+`StackLayout` → 普通 `StackPanel`（去块级
  虚拟化，来由写在根元素注释）
- `Views/Controls/MarkdownView.Render.cs`：`BuildBlocks` 整体换 `Children`；`TryBringIntoView` 删掉
  「估算偏移滚宿主 + 分拍重试」两级回退（估算机制随虚拟化作废），直接按序号取元素 `StartBringIntoView`
- `Views/Controls/MarkdownView.xaml.cs`：失败路径 `Blocks.ItemsSource = Array.Empty…` → `Children.Clear()`
- `engine/gui-winui/README.md`：「布局约定」新增「高度参差的富文本块不要进虚拟化 ItemsRepeater」纪律；
  「冒烟断言的边界」更新 Markdown 块的 UIA 可见性（去虚拟化后视口外的块也在树上）
- `12-design-p3.md` v1.4：决策 2（结构）改写、R-11 换成实测数字、修订行
- `30-design-shell-left-pane.md` §6：开放项结案
- `engine/INDEX.md`：engine 模块 requirement note 追加本轮
- 驱动回归工具（保留在 `tools/smoke-ui`）：`--p5cycle` 压力段、`--dbgout` 调试采集
  （`ShellDebugger.cs`）、`SMOKEUI_SHELL_STARTPOS`（壳出生屏指定，拿「从启动起就在 150% 下排版」）、
  `SMOKEUI_P5_FAST_C9=1` 快节奏复现用例（配套 `SMOKEUI_FAST_C9_TRIPS / _NOUIA / _NOPROBE / _SETTLE_MS`）
- 临时探针（进程内密集滚动扫描、首开耗时量测）验证完已删，不进提交

## 验证了什么

- 编译：app 0 警告 0 错误；驱动 2 条既有可空警告（662/777 行，非本轮区段）
- 崩溃用例：修复前 14/14 崩（150% 高窗 5、去滚动 3、125% 3、矮窗 3）；修复后同四组配置 + 最终
  探针摘除版 3 遍，共 17 遍全不崩、壳全程存活、0 条布局环日志、0 行追踪
- 进程内密集滚动扫描（探针构建）：11 种视口高度 × 细步进/随机跳变/底顶往返 × 三种等待方式，约
  2.7 万步滚动无崩溃（125% 与 150% 各一轮）
- 全量元素冒烟：**239/239 exit 0**（隔离实例、窗口摆虚拟屏右缘外；I–N 49、P3 28、S 27、P5 62+不覆盖 13、
  P6 34；首跑 P5 段 72 败为本轮早前快节奏运行残留的夹具栈 E-STK-1，清后复跑全绿——非产品问题）
- 首开耗时实测（R-11）：同机同探针四篇文档，修复前后各一遍——5.2K→86/125ms、80K→170/466ms、
  134K→474/816ms、合成 403K→1023/2359ms（虚拟化/去虚拟化）。代价如实登记：大文档首开 +0.3–1.3s。
  附带收益：虚拟化的估算总高偏差很大（134K 文档估 21636 vs 实际 44325），去虚拟化后滚动条长度准确

## 没验证什么 / 已知残留

- **用户真机复测**未做（修复只跑过隔离实例；发布/版本号动作等用户拍板，未提交未推送）
- 常规 C9 出现一次断言失败（约 45 遍常规路径里 1 次，今天首次）：保存后服务端回读仍是原文——UIA
  `SetValue` 已改 TextBox 文本、但绑定源（pane.EditText，`UpdateSourceTrigger` 语义）尚未跟上时保存
  已发出，写回的是原文。与阅读器内部无关（服务端真值不受渲染层影响），属驱动 UIA 写入与保存时序的
  既有竞态面；未在本轮修（改断言语义会有掩盖真问题的风险），登记待观察
- 带调试采集（`--dbgout`）时壳进程整体变慢（UIA Invoke 秒级、SetScrollPercent ≈2s）：OutputDebugString
  被调试泵同步消费拖住 UI 线程，是取证工具自身开销、不是产品行为；不带采集的运行无此现象
- 快节奏用例只覆盖 backend-rules.md 夹具一篇文档；布局环机制上与文档内容无关（平均高度估算对任何
  块高参差文档成立），但「其他文档形态」没有逐一跑复现
- 大文档（403K 合成）去虚拟化后的滚动流畅度只量了布局耗时（跳滚后同步布局均 <10ms），真人滚轮手感
  未验
