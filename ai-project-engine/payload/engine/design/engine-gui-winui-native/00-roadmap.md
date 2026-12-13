# engine-gui Windows 原生客户端重写 — 全量路线总纲（00-roadmap）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-12-10 |
| 形态 | 路线总纲（约六期分期 + 每期范围/依赖/验收口径 + 图表与 Markdown 原生重绘选型要点 + 跨平台路线 + 过渡期退役时点） |
| 决策细节 | 第一期决策见同目录 `00-decisions.md`（D-WN-1~11） |
| D0 定案 | Windows 客户端 WinUI3 全原生 XAML 重写（不再内嵌网页）；保留 Node 引擎后端（engine-cli + engine/gui/server.js 本机服务），新客户端只调它的接口；Markdown 文档与领域视图图表后续期全部原生重绘；macOS（SwiftUI）/Linux（GTK4）各自原生、排在 Windows 之后（本轮只记路线）；Tauri 壳与 Vue 界面保留作过渡期客户端，功能追平的那一期再删；关口 WARN=继续并记录、FAIL=阻断待用户决定 |
| 上轮三缺陷（必查项） | ① 发布目录不含引擎清单 → 自动探测失败（找不到 engine-manifest.json，项目显示 0）；② 强杀壳后服务子进程残留（Job Object 绑定失败）；③ 网页桥接调用类型错位（文件选择与外链失效）。三缺陷根因均已实证并归档于 `00-decisions.md` 考古节，第一期根治 |

## 0. 总原则（历轮实证，各期共用）

1. **单后端多客户端**：`engine/gui/server.js`（本机服务）与 `engine/cli`（引擎 core）保持零变更；任何客户端（Windows 原生 / macOS / Linux / 过渡期 Vue）只通过 HTTP 调 `http://127.0.0.1:<port>/api/*`。确需后端变更（如新增启动参数）必须显式决策并列 diff——第一期不需要（壳侧 `--port` 参数化即可，server.js 本就支持 `--port`，server.js:722 实读）。
2. **原生优先**：文档、图表、文件选择、外链、滚动、文字选择一律平台原生控件/绘制，不再引入任何嵌入式 Web 视图。
3. **文案一致**：用户已认可的 Vue 界面信息架构与文案（`engine/gui/src/lang/zh-CN.mjs`）是文案事实源；原生版逐字搬运，后端 API 错误消息由服务端 i18n（settings.lang）提供、不经客户端字典。
4. **每期验收口径统一**：三重门禁（gui `npm test` + `vite build` + `dotnet build` 全绿）→ 发布态隔离冒烟（`engine/gui-winui/tools/smoke.ps1`，退出码 0=通过）→ 用户真机验收清单。WARN=继续并记录；FAIL=阻断待用户决定。
5. **隔离纪律**：冒烟一律发布到独立目录、独立端口、隔离 USERPROFILE/HOME/TEMP；不 terminate 用户正在运行的实例、不向其 publish 目录发布、不读写用户真实设置与注册表。
6. **不 commit/push**（历轮纪律），工程未提交态回滚 = 删改即净。

## 1. 分期总览（约六期，可按依赖调整）

| 期 | 主题 | 交付物（摘要） | 依赖 | 状态 |
|----|------|----------------|------|------|
| P1 | 原生窗口骨架期（本期） | 全原生 XAML 窗口（标题栏/菜单栏/Mica/明暗主题）+ 项目列表 + 添加已有项目（原生文件夹选择器）+ 设置 + 关于 + 首启向导 + 双语骨架（zh-CN/en 资源成对）+ 发布态引擎闭包根治 + ServerHost/JobObject 修复 + smoke.ps1 契约 | — | 设计归档（本文档 + 00-decisions.md） |
| P2 | 项目详情期 | 详情页：状态与操作（doctor/check/off/sync/重激活）、激活区（业务可选+栈多选组合）、备注/改绑、操作历史、流水线驾驶舱 | P1 | 待启动 |
| P3 | 文档中心期 | 文档树/阅读/全文搜索/引用反链/就地编辑保存（PUT doc 写侧三闸语义不变）+ **Markdown 原生渲染**（§2 选型） | P2 | 待启动 |
| P4 | 领域视图期 | 领域全景/域详情：**鱼骨图、对象关系图、域间依赖图全部原生重绘**（§3 选型），实体卡联动 | P2（部分数据依赖 P3 快照链） | 待启动 |
| P5 | 技术栈与向导期 | 技术栈页签（列表/详情/资产文件查看编辑）+ 新建技术栈向导 + 孵化向导（AddView 双模式并入，从想法新建） | P1（页面框架）；栈文件编辑复用 P3 文档面 | 待启动 |
| P6 | 双语补全与打包发布期 | en 文案全量补齐与术语表、WinUI 发布流水线切换主产物、Tauri 壳与 Vue 界面退役清理（D-WN-8 清理清单执行）、真机长跑 | P2–P5 功能追平 | 待启动 |

调整规则：P3/P4 可合并为一期实施（同属"文档与视图"数据链）；若 P5 先于 P4 启动不影响依赖（P5 只依赖 P1/P3 的文件查看面）；「功能追平」判定表随每期实施记录滚动更新，追平即触发 P6 的退役段。

## 2. P1 原生窗口骨架期（本期）——范围与验收

范围（详见 `00-decisions.md` D-WN-1~11）：原地改造 `engine/gui-winui/`，移除 WebView2 承载页面；工程分层（Infrastructure/ViewModels/Views/Strings）；CommunityToolkit.Mvvm；导航=MenuBar（命令面）+ NavigationView Top 页签（项目/设置/关于）+ Frame；Mica 降级链与明暗主题跟随；ServerHost 复用并参数化（--port/--mutex-name）；Job Object 结构体修复（强杀回收根治）；发布闭包补全为引擎闭包（engine-manifest.json + engine/cli/** + profiles/**，根治自动探测失败）；MRT Core 双语骨架；四页 IA 与文案对齐 zh-CN.mjs；smoke.ps1 契约落地。

验收口径（第一期）：
1. 三重门禁全绿（绝对路径命令，历轮纪律）；
2. `tools/smoke.ps1` 退出码 0：进程存活、服务端口就绪、全新用户路径 `GET /api/settings` 返回 `source=auto` 且 `effectiveRoot=<publishDir>`、`GET /api/overview` 200（不再 503）、强杀壳后 node 子进程 ≤5s 回收、壳日志无失败行；
3. 用户真机验收清单（00-decisions.md D-WN-9）全过——含三缺陷真机复核项：发布目录首启自动探测命中、任务管理器强杀壳无残留、文件夹选择器与外链真机可用。

## 3. P2 项目详情期

- 范围：对齐 `engine/gui/src/views/DetailView.vue`（160 行实读）——状态与操作区（doctor 汇总/check/off/sync/重激活幂等重放）、激活区（业务 profile 单选可不选 + 技术栈多选，链内标注，`POST /api/projects/{id}/activate`；空组合=E-CMB-4 off 语义）、备注与改绑（`PATCH /api/projects/{id}`）、操作历史（`GET /api/projects/{id}/history`）、流水线驾驶舱（`GET /api/projects/{id}/pipeline`，阶段条+复制下一步命令）。列表页升级横幅的一键重放在 P1 已含，P2 详情页补"重新激活（当前引擎版本）"入口（DetailView 语义）。
- 依赖：P1（页面框架/EngineApi/列表页导航接入：本期起列表卡点击进详情，补上 P1 显式留空的点击行为）。
- 验收：与 Vue 详情功能逐区对齐清单 + 激活/摘除/同步在真机项目仓实测（对齐历轮"真机实测"口径）+ smoke.ps1 契约随新页面扩展（详情页断言）。

## 4. P3 文档中心期（Markdown 原生渲染）

- 范围：对齐 `DocsSection.vue` + `lib/docs.js` 服务面——文档树（`GET /api/projects/{id}/docs`）、阅读（`GET .../doc?path=`）、INDEX 板（`GET .../index-board`）、全文搜索（`GET .../search?q=`）、引用反链（`GET .../refs?path=`）、就地编辑保存（`PUT .../doc`，写侧三闸在服务端 docs.writeDoc，客户端只呈现错误）。
- **Markdown 原生渲染选型要点**（决策级，实施期按此落地）：
  - 主选：**Markdig（NuGet，成熟 AST 解析器）→ 自研 RichTextBlock 渲染器**。Markdig 输出 MarkdownDocument AST，映射到 WinUI RichTextBlock 的 Paragraph/Inline 集合（标题→字阶 Style、列表→Glyphs 缩进、代码块→等宽 Border+TextBlock、表格→Grid、引用→左侧描边、链接→HyperlinkButton/点击拦截）。优点：解析稳定、渲染完全受控、零 Web 依赖；代价：一次性渲染器实现（P3 主要工作量）。
  - 备选：**CommunityToolkit.Labs.WinUI.Controls.MarkdownTextBlock**（Windows Community Toolkit 8 拆包后的 Labs 组件，NuGet 0.1.251030-build.2370 等 preview/alpha 版本）——可作实施加速器或对照参考；alpha 质量风险如实：API 可能漂移，引入前须锁定版本并在实施记录标注。
  - 明确不做：文档区再嵌 WebView2（违背本轮全原生定案）；彩色代码语法高亮第一期不做（P3 交付等宽着色，语法高亮列为可选增强项）。
  - 链接策略（对齐 Vue 版 D-C2/DocsSection 语义）：`#/` 路由与项目内 `.md` 相对链接页内跳转；`http(s)/mailto` 走 `Launcher.LaunchUriAsync`；越出项目根的链接拒绝并提示（服务端 `gui.docs.linkEscapes` 同语义）。
  - 编辑态：TextBox 等宽编辑 + 保存前确认（放弃修改对话框，zh-CN `gui.docs.discard*` 文案），保存走 PUT doc 并就地刷新渲染。
- 验收：同一项目仓文档树/搜索结果与 Vue 版逐项对照一致；md 渲染抽查（标题/列表/代码块/表格/图片暂不做远程图——本地图片 Base64/文件流策略实施期决策）；写保存三闸错误提示直显服务端短句。

## 5. P4 领域视图期（鱼骨/对象/依赖图原生重绘）

- 范围：对齐 `DomainsSection.vue` + `lib/domains.js` 快照契约（`GET /api/projects/{id}/domains`）——领域全景（层分组+域卡）、域详情（领域对象清单/聚合根实体/流程与模块引用鱼骨图/对象关系图）、域间依赖图（related 解析，`GET .../funcview` 老契约管线 passthrough layer/related）。
- **原生重绘选型要点**：
  - 首选零新依赖：**XAML Shapes/Canvas 组合**（Line/Polyline/Path + TextBlock 手动布局）。鱼骨图本质是列布局（主线脊柱列 + 上排子功能/下排支撑按 col 对齐，zh-CN `gui.dom.fishboneSub` 即该语义）→ Grid+Border 卡即可；依赖图用分层布局（层间自上而下，域内 related 实线/反向虚线，≤百节点规模 XAML Shapes 完全够用）；对象图用实体卡 + 连线层（Canvas 绝对定位，构建后测量连线）。
  - 升级路径：节点规模/交互（缩放平移/自动布局）超出 Shapes 舒适区时引入 **Microsoft.Graphics.Win2D**（WinAppSDK 兼容的 CanvasControl 即时模式绘制）——roadmap 记选项不预引入；不引第三方图表库（历轮"不引第三方 UI 库"约束延续）。
  - 不做：mermaid 原生嵌入（mermaid 是 Web 技术，与全原生定案冲突）；发布闭包中的 mermaid/highlight.js 闭包已在 P1 从 WinUI 发布目录移除（原生客户端不消费；Vue 过渡期客户端用自己的仓库内副本，互不影响）。
  - 交互验收：点击鱼骨主干节点定位同名实体卡、点击域卡进域详情、依赖图实/虚线区分与图例（zh-CN `gui.dom.depHint` 文案）、mermaid 未就绪类降级文案在原生期不再存在（原生渲染无"未就绪"态，如实移除该降级提示）。
- 验收：同一项目仓快照数据下与 Vue 版三图信息面逐项对照；大仓（>50 域对象）渲染不卡顿（ScrollViewer 虚拟化）。

## 6. P5 技术栈与向导期

- 范围：技术栈页签（对齐 `StacksView.vue`/`StackDetailView.vue`：栈卡 manifest/资产计数/usedBy + 栈详情资产树 + 文件查看编辑复用 P3 文档面与 docs 端点 + 引擎仓注册项联动）；新建技术栈向导（`POST /api/stacks`，槽位化骨架不激活）；孵化向导（AddView「从想法新建」模式并入，`POST /api/projects/wizard` + idea 导入文件三态文案，WizardSteps 语义逐项对齐）。P5 交付后添加页恢复双模式带（P1 只渲染"接入已有项目"单模式，见 D-WN-6）。
- 依赖：P1（页面框架）；栈文件查看编辑依赖 P3 的文档面。
- 验收：栈清单/详情与 Vue 版对照；新建栈真机 check PASS；孵化向导真机全链路（建仓→git init→激活→注册→跳详情）——对齐历轮 improvements 轮验收口径。

## 7. P6 双语补全与打包发布期（含退役时点）

- 范围：
  1. **双语补全**：P1 建立的 resw 机制上全量补 en 文案（zh/en 键集校验脚本锁回归，对齐 gui 字典纪律）；关键术语表（profile/栈/激活/挂载等）一次审定；
  2. **发布切换**：desktop-client workflow 增 `build-winui` job（四步：setup-dotnet + NuGet cache + dotnet publish 自包含 + 产物 zip 进 client-latest），真机验收后升主产物；
  3. **退役清理**（执行 D-WN-8 清理清单）：删 `engine/gui/src-tauri/` 与 package.json desktop*/tauri devDeps；Vue 桥接适配退役（native.js 桥与 isShell 分支、App.vue bindShellCommands；保留 currentTitle 修复与字体栈）；tauri job 退役；
  4. 真机长跑（Mica/生命周期/桥无——原生面全部）。
- **退役时点（用户定案）**：Tauri 壳与 Vue 界面在「WinUI 版功能追平的那一期」删除。按本分期表，功能追平判定落在 P6 启动前（P2–P5 交付齐）；若追平提前（例如 P5 完成后用户即满意），退役段可由用户决定提前执行——调整规则记入每期实施记录，不默认提前。

## 8. 跨平台路线（macOS / Linux，本轮只记路线不实施）

- 用户定案：macOS 用 SwiftUI、Linux 用 GTK4，各自**全原生**，排在 Windows 六期之后；共用同一后端接口。
- 共用面（跨平台契约基线）：
  1. 后端：`node server.js --port <p>`（127.0.0.1）+ `~/.ai-project-engine/{settings.json,projects.json}` 语义不变；
  2. 接口面：本机 REST（§10 契约清单）；
  3. 信息架构与文案：各期 Vue 版 IA + zh-CN/en 字典语义照搬（字典文件可直复用 zh-CN.mjs/en.mjs 作翻译底稿）；
  4. 生命周期语义平移：spawn node + 端口探活复用 + 等待就绪 + 优雅关闭 + **强杀兜底**（macOS 用进程组 kill / Linux 用 PR_SET_PDEATHSIG 或 sd_notify 等价物——具体机制在对应平台设计轮调研决策，本轮不预设）。
- 平台差异（记录为对应轮的前置调研项，不现在拍板）：macOS SwiftUI 的文档/图表原生等价物（SwiftUI Charts/Canvas）、沙盒与 notarization；Linux GTK4 的 Gtk.TextView 渲染与 Snapshots 绘图、打包形态（deb/flatpak）。
- 排序与前提：Windows P6 完成后启动 macOS 设计轮；Linux 随后。两平台客户端不经 Web 视图，同 Windows 口径。

## 9. 后端接口契约面（客户端消费清单，跨平台共用）

第一期消费（实读 `engine/gui/server.js:261-650` ROUTES 表）：

| 端点 | 用途 | P1 |
|------|------|----|
| GET /api/projects | 注册表清单 | ✓ |
| POST /api/projects | 添加已有项目（validateRoot 锚定） | ✓ |
| DELETE /api/projects/{id} | 移除 | ✓ |
| GET /api/overview | 舰队总览（doctor+激活+版本） | ✓ |
| GET/PUT /api/settings | 设置（engineRoot/defaultParentDir/theme/onboarded/lang） | ✓ |
| POST /api/projects/{id}/activate | 升级横幅幂等重放 | ✓ |

后续期消费：PATCH /api/projects/{id}（P2）；POST .../{id}/{doctor,check,use,off,sync,fix}、GET .../{id}/history、GET .../{id}/pipeline（P2）；GET .../{id}/{docs,doc,index-board,search,refs}、PUT .../{id}/doc（P3）；GET .../{id}/{domains,funcview}（P4）；GET /api/stacks{,/{name}}、POST /api/stacks、GET /api/engine/catalog、POST /api/projects/wizard（P5）；/dc/api/* 老版文档中心六端点在原生期不消费（Vue 老页专用，保留服务面）。

契约纪律：字段只增不删（历轮 API 口径）；错误统一 `{ok:false,error}` + statusCode；非 2xx 一律可呈现。任何端点形状不足以支撑原生期需求时，走「后端变更显式决策」而非客户端绕行。

## 10. 里程碑依赖图（文字版）

```
P1 骨架 ──→ P2 详情 ──→ P3 文档中心 ──→ P4 领域视图
   └────────→ P5 栈与向导（依赖 P1；文件编辑依赖 P3 完成后并轨）
P2–P5 追平 ──→ P6 双语补全+发布切换+Tauri/Vue 退役 ──→ macOS SwiftUI 轮 ──→ Linux GTK4 轮
```

## 11. 本轮已实证的考古与基线（路线依据，全部实读/实跑）

| 项 | 证据 |
|----|------|
| gui 测试基线 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` → `# tests 46 # pass 46 # fail 0`（本轮实跑） |
| dotnet SDK | `C:/Program Files/dotnet/dotnet.exe --list-sdks` → `8.0.428` 与 `10.0.405` 并存（本轮实跑；`dotnet --version` 返回 10.0.405，net8.0 TFM 两代 SDK 均可构建） |
| 用户 publish 布局（缺陷1 实证） | 只读清点 `engine/gui-winui/bin/x64/Release/net8.0-windows10.0.22000.0/win-x64/publish`：含 gui/（www-dist 在内）、cli/、doc-center/，**无 engine-manifest.json、无 engine/、无 profiles/**；356M |
| Job Object 绑定失败（缺陷2 实证） | `%TEMP%/engine-gui-winui.log` 两处 `[...] Job Object 绑定失败——强杀父进程时子进程可能残留`；根因=ServerHost.cs:142-150 结构体 marshal 232 字节 ≠ 原生 144 字节（本轮 PowerShell Add-Type 实测 + MS Learn winnt.h 布局核对） |
| 桥类型错位（缺陷3 实证） | 同日志三处 `桥调用处理失败: The requested operation requires an element of type 'Number', but the target element has type 'String'.`；静态根因=native.js:22 字符串 id（`c1`）↔ MainWindow.xaml.cs:192 `TryGetInt64` 只认数字 |
| 官方文档核对 | JOBOBJECT_EXTENDED_LIMIT_INFORMATION 布局 / WinAppSDK 1.7+ TitleBar 控件 / XAML theme resources（Segoe UI Variable、主题画刷结构）/ MRT Core localize-strings（unpackaged 语义与 ResourceContext.Languages）/ WindowsAppSDK #1687（unpackaged PrimaryLanguageOverride 不可靠）/ WCT8 MarkdownTextBlock=Labs alpha——全部本轮检索核对，详见 00-decisions.md 各决策引用 |
| 观察项（不依赖） | 设计时 `netstat` 47730 无监听——用户实例似已退出；隔离纪律不因此放宽 |
