# /fix 报告：恢复 Vue 同款 40px 自绘顶栏（2026-12-25）

> 入口：/fix（会话轨，只处理用户指出的一个问题，没重跑整条流水线）。
> 设计文档：`30-design-shell-left-pane.md` §2 / §3.1 / §4 / §7；`00-decisions.md` D-WN-2 修订注。

## 问题陈述

用户反馈（附标题栏截图）：WinUI 客户端把 Vue 版客户端那个「巨好看的顶部栏」弄没了，现在变成类似 UWP 的窗口栏；
并要求「Linux 的客户端也检查下」。

- 现象：`engine/gui-winui` 按 D-WN-2 使用标准系统标题栏（`AppWindow.TitleBar` 只改前景色，不 extend-into-titlebar）：
  小应用图标 + 页面标题「关于 — engine 工作台」+ 系统最小化/最大化/关闭按钮。
- 期望：恢复 Vue 老客户端 `.top-nav` 的观感——40px 顶栏：左侧 20px 渐变品牌砖（`#3b6fd4→#7c5cd6`）+
  「engine 工作台」（engine 半粗、工作台细体），右侧主题切换钮 + Win11 风格窗口控制。
- 初步判断的原因：D-WN-2 第一期选了标准系统标题栏；2026-12-13 左侧窗格轮把 NavigationView Top 换成 Left
  并移除了顶部导航条；2026-12-21 /fix 又把主题切换塞进窗格底部菜单——顶栏观感整体消失。
- **Linux 客户端检查**：全仓（`engine/gui-winui`、其它 `engine/` 目录）与 git 分支只有 Windows WinUI 客户端；
  macOS SwiftUI / Linux GTK4 仅列在 `00-roadmap.md`（未实施）。已退役的 Vue 客户端此前是跨平台网页形态，
  不是原生 Linux 客户端；本轮无 Linux 代码可改。

## 根因

`MainWindow.xaml` 的根是 `NavigationView` 直接铺满窗口，`MainWindow.xaml.cs` 只调
`_appWindow.TitleBar.ForegroundColor / ButtonForegroundColor`，没有设置 `ExtendsContentIntoTitleBar`、
没有自绘顶栏元素，也没有主题切换钮（它在窗格底部菜单里）。Vue 老客户端的 `.top-nav` 已在 2026-12-25
老客户端退役时随 `engine/gui/src` 删除（可从本仓历史 `06b3c3d^` 取回作对比）。

## 修复方案（用户选择：自绘顶栏 + 保留左窗格）

恢复 Vue 同款 40px 自绘顶栏；**左侧 NavigationView 窗格保留**（2026-12-13 方案 B 不变）；主题切换从窗格底部
菜单项迁回顶栏右侧（恢复 Vue 顶栏完整观感）。

## 改了什么

**产品**（`engine/gui-winui/MainWindow.xaml` / `MainWindow.xaml.cs`）

- `RootGrid` 改为两行：`Auto` 行放 40px `TitleBarShell`（`LayerFillColorDefaultBrush` 底 + 1px
  `CardStrokeColorDefaultBrush` 底边线），`*` 行放原 `NavigationView`；`BootPanel` `Grid.RowSpan="2"`。
- `TryEnableCustomTitleBar()`：`AppWindowTitleBar.IsCustomizationSupported()` → `ExtendsContentIntoTitleBar = true`
  + `SetTitleBar(TitleBarDragRegion)`；不支持或失败时折叠 `TitleBarShell`、回退系统标题栏（日志记原因）。
- `TitleBarDragRegion`（品牌区 + 中间空白）是拖拽区；右侧 `TitleThemeToggle`（`QuietButtonStyle` 34×30）与
  `TitleBarRightInset`（`AppWindow.TitleBar.RightInset / RasterizationScale`，缺省 138）列不在拖拽区。
- 品牌区照 Vue `.nav-logo` + `h1`：20px 圆角渐变砖（XAML 渐变 + 白色分层图形）+ `engine`（SemiBold）+
  `TitleBarBrandWord`（Light，`Shell.WorkbenchWord` 随语言：工作台 / Workbench）。
- 主题钮：`TitleThemeIcon` 字形按「点了会切到什么」（深色→`\uE706` 月亮/切到浅色，浅色→`\uE708` 太阳/切到深色），
  `AutomationProperties.Name` / ToolTip 同步；`OnTitleThemeClick` → `ToggleThemeAsync()`。
- `ApplyTitleBarThemeColors()`：自绘模式下系统 caption 按钮前景随主题、底色透明，悬停/按下用 Vue `.wc-btn`
  的文字色 9% / 16% 混色（关闭钮悬停由系统保持红色）；非自绘回退路径保持原行为。
- 移除 2026-12-21 的底部主题菜单项实现（`ThemeItemTag` / `_themeItem` / `_themeIcon` /
  `SyncSelectionToCurrentPage` / `OnNavItemInvoked` 的 theme 分支）；`ApplyShellStrings` 不再跳过主题项，
  改设 `TitleBarBrandWord.Text`。
- `Strings/{zh-CN,en-US}/Resources.json` 增 `Shell.WorkbenchWord`（工作台 / Workbench，530 键成对）；
  `check-res-keys` 的 14 条规则全过（新键 zh/en 都能在冻结快照里对上，无需进白名单）。

**冒烟驱动**（`engine/gui-winui/tools/smoke-ui/Program.cs`、`tools/smoke-ui.ps1`）

- 基础段 B：改为断言自绘顶栏品牌（`TitleBarBrandName` = `engine`、`TitleBarBrandWord` 取自
  `Shell.WorkbenchWord`）与顶栏主题钮 `TitleThemeToggle`；UI 触发切主题仍生效。
- 基础段「窗格折叠回归」的 `CheckPaneFooter`：窗格脚部判据只剩引擎信息行（展开在档/收起隐藏）+ 顶栏主题钮仍在
  + 窗格底部不得再有旧 `NavThemeToggle`。
- S27 浅色主题回归：改点 `TitleThemeToggle`。
- PF 段（`--pfonly` / `-PfOnly`）重写三行：
  - PF-01：顶栏横跨窗口顶端（`TitleBarRoot` 紧贴窗口左上、右侧只留系统捕获按钮区、高 40 逻辑像素量级），
    品牌名/品牌词、主题钮在品牌名右边且在顶栏纵坐标内、名称取 `Shell.ToDark`/`Shell.ToLight`；窗格底部无旧主题项、
    引擎信息在档。
  - PF-02：窗格收起后顶栏几何与主题钮位置不变、引擎信息行隐藏；UIA 触发与**真实鼠标点击**各切一次主题、不抢页签
    高亮、名称随当前主题更新；`pf-light.png` 留浅色态截图。
  - PF-03：窗格展开复原 + 顶栏判据复验 + 窗口移回原位。
  - 几何容差说明：UIA 窗口矩形含不可见缩放边框（本机 125% 实测约 9px），且自绘顶栏的自动化矩形止于系统捕获
    按钮区（`RightInset` 列不计入），PF 按「紧贴窗口左上、右侧只留捕获按钮区」判。

**文档**

- `README.md` / `README.en.md`：界面说明改为顶栏描述；`docs/screenshots/main-expanded.png`、
  `main-collapsed.png` 换成本轮隔离实例截图（新顶栏，深色主题，空列表态）。
- `engine/manual/04-workbench.md`：界面导览加「顶栏」行；排障改「点顶栏右侧的主题钮」。
- `engine/gui-winui/README.md`：MainWindow 结构说明、PF 段说明、构建/发布注释。
- `engine/design/engine-gui-winui-native/00-decisions.md` D-WN-2 加 2026-12-25 /fix 修订注；
  `30-design-shell-left-pane.md` §2 / §3.1 / §4 / §7 更新。
- `engine/INDEX.md`：`engine-gui` interaction note 追加本轮记录。

## 验证了什么（轻量验证五项）

| 项 | 结果 |
| --- | --- |
| 1 编译 | `dotnet build engine/gui-winui/EngineGuiWinUI.csproj -c Release`：0 警告 0 错误；`SmokeUi.csproj` 0 警告 0 错误 |
| 2 串表校验 | `node engine/gui-winui/tools/check-res-keys.mjs`：530 键成对、14 条规则通过；R9 代码硬编码扫描通过（XAML 无 CJK，品牌词走串表） |
| 3 受影响测试 | 全量 `smoke-ui.ps1`（独立 publish + 隔离 HOME/端口 47797，`-Keep`）：**exit 0，全部成立、0 FAIL**（含基础段 B 自绘顶栏品牌/主题钮、窗格折叠回归、S27 浅色主题；P6 en 通道泄漏/越界扫描 0 命中）；`smoke-ui.ps1 -PfOnly`：**PF-01~03 3/3 通过**（含真实鼠标点击顶栏主题钮，切主题并复原） |
| 4 视觉核对 | 隔离实例截图 `pf-expanded.png` / `pf-collapsed.png`（深色）/ `pf-light.png`（浅色）人工核对：渐变品牌砖、engine 工作台双字重、顶栏底边线、主题钮、透明底系统最小化/最大化/关闭按钮对齐；与 Vue 老客户端 `.top-nav` 对照一致；README 截图已换新 |
| 5 规则扫描 / 契约 | 改动面仅 `engine/gui-winui`（WinUI 客户端）+ 文档；无后端/接口变更（契约核对不适用）；ER-04 文案为人话；无敏感信息；DR-03 文档同步（README/手册/WinUI README/截图）完成 |

**反向验证**：修复前构建没有 `TitleBarRoot` / `TitleBarBrandName` / `TitleBarBrandWord` / `TitleThemeToggle`，
窗格底部有 `NavThemeToggle`——PF-01~03 与之相关判据必红（本轮未单独回退旧构建重跑，以修复前用户截图 + 代码
核读为据）。

## 没验证什么

- 未跑 `/validate` 全量 Gate 2 与全量规则扫描；未跑 cli/gui 测试（本轮未改 `engine/cli` 与 `engine/gui`）。
- 高对比度主题、Windows 10 回退路径、RTL、窗口失焦态的顶栏文字变暗未逐一实测（系统 caption 失焦色由
  `ButtonInactiveForegroundColor` 设定；品牌文字未做失焦变暗）。
- 鼠标悬停 hover 背景只在代码层面按 Vue 9%/16% 设定，未做像素级断言（真实鼠标点击已验证可点）；
  关闭钮悬停红色为系统行为，未单独截图。
- **Linux 侧**：无原生客户端可改（路线图未实施），无法验证。

## 待跟进项

- 无阻塞项。若用户希望顶栏底色更接近 Vue 的蓝灰面板色，可再把 `LayerFillColorDefaultBrush` 换成品牌面板画刷
  （会偏离当前 Fluent 主题画刷纪律，需先拍板）。

## 发版建议（按 RELEASING.md）

- 本次是 `engine/gui-winui` 客户端代码变更（新增 `Shell.WorkbenchWord` 串表、冒烟驱动与文档），
  **需要发一次客户端版本 `client-v*`**（bump csproj `<Version>` → 提交推送 `main` → 打 `client-v*` tag）。
- 未动 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、
  `engine-manifest.json`）的引擎侧代码；文档（README/手册/WinUI README/设计归档）随下次引擎版本带走即可，
  **无需单独发引擎 `v*`**。
