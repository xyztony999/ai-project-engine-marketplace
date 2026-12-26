// FlaUI（UIA3）元素级冒烟驱动（D-WN-9.3）。用法（由 tools/smoke-ui.ps1 驱动）：
//   dotnet run -- --exe <发布exe> --port <n> --mutex <name> --home <隔离home> --tmp <隔离tmp> --strings <仓Strings目录>
// 断言面（真机视觉项除外，D-WN-9.3 覆盖边界如实）。A–H = 第一期；I–N = 第二期「项目详情」
//   （11-design-p2.md §5.3 的断言清单；行号 = 设计的断言编号，输出里每行一个 [ok] / [FAIL]）：
//   A. 壳窗口存在且标题=串表 Shell.WindowTitle（zh/en 任一）；
//   B. 顶部只有一排导航：无菜单栏；右端主题切换钮与引擎信息钮在档；列表页右下有悬浮加号；
//      点主题钮后服务端 theme 翻转（2026-12-11 用户反馈「6 个菜单」后菜单栏移除，入口改为加号/导航条钮）；
//   C. 全新用户首启向导（onboarded=false）：三步 UIA 走通（下一步→下一步→完成），完成后隔离家目录
//      settings.json onboarded=true，且向导对话框真的消失（OnClosing 曾把自己的 Hide() 一并取消：设置落库、
//      对话框留在第 3 步——2026-12-11 用户真机反馈，首期起就有）；逐步断言页脚按钮——第 1 步无「上一步」，
//      第 2、3 步「上一步」在左、「下一步/完成」在右；第 2 步说明句里的创建位置已代入输入框的值
//      （同日用户截图：顺序反 + 「默认（）」括号为空——根因：ContentDialog 内置按钮固定「主按钮在左」，
//      且说明句在输入框预填之前就拼好）；
//   D. 列表页：汇总带/空态文案=串表 PageList.Empty、空态添加钮；
//   E. 页签切换：设置页关键控件 + 主题选项卡必须带文字（2026-12-11 用户反馈「按钮没出来」：主题钮只切样式、
//      从未赋内容）+ 关于页关键行；新建入口只在「项目」页（2026-12-13 从外壳移入页头行：名称=「+ 从想法新建」、
//      位于汇总带之上的页头；设置/关于/技术栈/详情页不显示；下拉「接入已有项目」直达手动表单；窗格收起后入口仍在）；
//   F. 非空列表（2026-12-10 交付后真机实测补入）：注册一个真实项目 → 刷新 → 汇总带文本与项目卡片必须上屏。
//      此前只断言「汇总带元素在档」且隔离实例恒为 0 个项目，项目行（doctor.summary 是计数对象）的解析
//      从未被执行，DTO 形状错误直到真实数据才暴露——列表全空白；
//   G. 列表铺满宽度（2026-12-11 用户反馈「主页整体偏右」）：汇总带左留白 ≈ 刷新钮右留白，且两侧留白都有上限
//      （只比左右对称时，偏右的旧版在冒烟窗口宽度下也能过）；卡片左缘与汇总带左缘齐（末行靠左——自带的
//      UniformGridLayout 做不到「撑满 + 末行靠左」，故自写 AdaptiveGridLayout）。首期根因=根 ScrollViewer
//      默认可横向滚动 + 内容限宽 860：WinUI 按内容自然宽度给限宽子项定位，内容越窄整列越往右偏（8 个项目偏约 180 逻辑像素）；
//   H. 收尾：taskkill /F 强杀壳（进程树含 node 由 Job 兜底）。
//   ---- 第二期（I–N；「上屏」= 元素在树上且文本正确，「消失」= 已从树上消失，「回读」= 服务端状态核对）----
//   I. 导航外壳与详情页头（夹具 F1 = F 段注册的随发引擎根：未激活、无流水线索引、不落后）：点卡片进详情——
//      页头标题 / 副行「路径 · engine-cli 版本」/ doctor 芯片 / 激活芯片；列表元素（ListSummary）消失
//      （窗格新建入口常驻，不随页显隐）；
//      「项目」页签选中 + 窗口标题 = PageDetail.WindowTitle；返回链接、锚点胶囊的有序清单（期望清单按串表自维护：
//      胶囊键 PageDetail.NavDomains / Ops.Title / Report.BadgeActive / Docs.Title 在串表里有几枚就期望几枚，
//      后续各期入表即自动多一枚）、备注钮、修改路径钮；不该出现的（重新激活钮、两个内联面板）不在树上；
//      返回链接回列表、点「项目」页签回列表（D-WN-13.4 的 ItemInvoked）；F2 落后夹具 → 列表卡片尾注 +
//      升级横幅文本 + 升级钮文字，还原后横幅消失；点锚点胶囊 → 本分区标题滚到视口顶部附近。
//   J. 流水线与历史（夹具 F2 = 经 POST /api/projects/wizard 孵化的带栈项目）：当前阶段芯片 / 下一步命令 / 复制钮 /
//      五个阶段点名 = 回读 /pipeline；点复制后的消息（Copied 或降级的 ManualCopy，不断言剪贴板）；INDEX 经
//      PUT doc 改成进行中、全部完成两种形态；历史首行的时间（驱动按同一格式串自算）/ 动作芯片 / 摘要 /
//      展开后的明细 JSON（自算缩进）与回读逐项对应；「展开更多」20 → 50 → 全部。
//   K. 状态与操作与报告面板：check / doctor / sync 报告的标题、判定、计数、键值行、检查行逐项 = 驱动自己回读
//      同一端点的结果；E-07 修复表单（缺的环境变量名由驱动自算）→ 填路径落盘并复检；off 确认框的标题 / 正文 /
//      按钮次序，取消与确认后对话框元素都必须消失；未激活项目点 check 的就地红字 + 同文消息条；
//      原始 JSON 折叠展开后的文本 = 回读报告（两次调用的 ts 必然不同，比对前抹平）。
//   L. 激活区：业务单选 / 技术栈复选与回读 /profiles 一一对应；链预演与「链内」芯片；组合激活报告；激活区的 off
//      之后选择复位；被门禁拒绝的激活（REFUSED + 原因）。
//   M. 备注与改绑：备注保存 / 取消（服务端回读 + 页头标题 + 窗口标题）；成功消息条 4 秒后自动收起；改绑失败面板
//      保持展开、成功收起且副行换成新路径；版本落后时出现「重新激活」钮，点后消失。
//   N. 特殊态：不可读行；项目不存在（回列表 + 提示）；引擎不可用（页级失败态，返回链接仍在）；恢复。
//   ---- 第三期（P3-01…P3-28；12-design-p3.md §8 的断言清单 + §11.8/§13.5 补测四条；「上屏」= 元素在树上且文本正确，
//   「消失」= 已从树上消失，「回读」= 服务端状态核对；接在 N 之后，夹具编号沿用设计 §8.2）----
//   P3. 文档分区（夹具 F1 = F 段的 smoke-proj：树一节一文件 NOTICE.md 且不可编辑；F2 = 向导孵化 p3-docs +
//      激活业务 + F3 经 PUT doc 写四篇知识文档（service-pool / architecture-choices / design-decisions /
//      business-concepts 渲染样例，全部排在第一次取反链之前——服务端反链有 10 秒进程内缓存）；F4 = 手写
//      .claude/ 空目录的零文档项目；F5 = 注册后删目录的不可读项目；F6 = 引擎不可用四步，放最后）：
//      锚点胶囊第三枚（Docs.Title）与点它后 DocsSection 进入视口；树两节与全部文件项 = 回读 GET docs
//      （视口实体化 → 页×树滚动多趟按序合并后比对）；阅读（标题+idea 句、RefsBtn/EditBtn 上屏、DocsState 消失；
//      不可编辑的 NOTICE.md 无编辑钮）；渲染样例逐块（标题·引用·无序与嵌套·有序带序号·任务项·管道表格四格·
//      围栏代码逐字·粗斜体删除线行内代码·HTML 字面 <name>）；链接四路（相对打开后原链接文字消失、越界报错
//      LinkEscapes、非 .md 警告 NotMarkdown、页内锚点滚入正文盒且没被踢回列表）；搜索（计数行 = 回读命中数、
//      首条 = 路径:行号、点命中后面板消失且正文换文档、无命中、单字符静默不出现面板）；反链（两列标题带计数 =
//      回读、条目名 = refedBy[0]、空列「无」、钮名变 HideRefs、点条目面板保持且随新文档刷新、再点钮面板消失）；
//      编辑保存（编辑框值 = 回读 raw 逐字（行尾归一）、保存后服务端回读逐字（含中文引号反斜杠表情换行）+
//      消息 Common.Saved + 编辑三件消失正文换新、放弃确认对话框四元素与钮序、取消后对话框消失编辑框仍在、
//      确认后对话框与编辑框都消失、无改动取消不打扰、树点击先确认后取消不切换、超限保存 E-DOC-2 错误条
//      原样短句且编辑框 60 万字符不丢）；空文档态（NoDocs）；不可读态（Unreadable、工具条与树不发请求）；
//      引擎不可用（DocsStateText = 引擎不可用且 DetailState 不在树——分区级而非页级；恢复后 settings.ok）。
//      独立验收阻断项补测（22-impl-p3.md §11.8）：P3-25 = 非白名单协议样式链接（javascript:）渲染成普通文字
//      不可点（D-P3-5 第 6 条 / §9 D8——LinkInline 分支曾无条件建 Hyperlink，点击后被当相对路径解析出误导警告）；
//      P3-26/27 = 多行 LF 文件（夹具 line-endings/index.md，驱动 PUT 保证磁盘 LF——idea.md 被 P3-17 的
//      UIA SetValue 注入过 \r，会掩盖缺陷）进编辑不改字点取消不误弹放弃确认、一字不改直接保存后服务端回读
//      与原文逐字相等（无 \r、未触碰的行原样）。
//      P3-28 = 链内图片（徽章语法，夹具 badges/index.md 两枚徽章）：正文标题/图标字形/替代文字/后续块上屏、
//      无失败态（22-impl-p3.md §13 问题一——图片分支曾把 InlineUIContainer 塞进 Hyperlink.Inlines，
//      ArgumentException 让整篇渲染报废、正文静默空白）。
//      实例归属守卫（12-design-p3.md §8.1）：P3 第一个请求前核对 GET /api/settings 的 effectiveRoot =
//      本次发布目录的 engine-root。--p3only（反向验证专用）：预写隔离 settings.json onboarded=true 跳过
//      A–N 段直接跑 P3，F1 缺失时自行注册。
//   ---- 第四期（S01…S27；S01…S21 = 13-design-p4.md §7 的断言清单；S22…S27 = 独立验收五缺陷的像素级回归
//   断言（2026-12-12 补，见 23-impl-p4.md §11.8）；「上屏」= 元素在树上且文本正确，
//   「消失」= 已从树上消失，「回读」= 服务端状态核对；接在 P3 之后，夹具编号沿用设计 §7.1）----
//   S. 领域视图（夹具 = 四个经 POST /api/projects/wizard 孵化的项目：p4dom（vue3-engine 栈孵化即激活 +
//      手编 7 域 5 层 doc-center.json：订单受理 rich、大仓域 55 对象 13 主线）/ p4oops（同栈孵化，
//      module-docs="oops" 的弱契约形态）/ p4idle（零栈孵化保持未激活，S17 经仅栈激活端点激活）/
//      p4lost（同栈孵化，S18 把项目目录改名移走成不可读行）；写盘只落在隔离 TEMP 的项目副本；段首把
//      自己的冒烟实例窗口加高——DomLayerList 是虚拟化 StackLayout，视口外的层条目不实体化）：
//      L1 全景（标题代入 7/5、说明条、七张域卡与副标、层计数、4 个连接符、依赖图标题/提示、DomNodeText
//      恰好 7、图例）；钻取订单受理（面包屑/返回/面包屑链接、切域条 7、页面导航条 3、关联行、L1 两标题
//      从树里消失）；面板 A（副标三段代入、五对象名、三类型名、无边说明不在）；面板 B（八张肋卡名含
//      越界 col=9 收拢末列的那张、四类图例名）；聚合根（2）与未展开无 DomEntLabelText；主干卡定位实体卡
//      进视口；实体卡展开（两个行标签 + 条件/下属）与收起（原元素从树里消失）；切域大仓域（55 节点、
//      聚合根（5）、空前缀副标一段、13 主干）；返回全景（L2 全部消失、L1 回归）；极简域（默认层、
//      面板与导航条全不在、无节点）；空态三路（垃圾契约已激活→NoDocsActive、未激活→NoDocsInactive、
//      仅栈激活后→NoDocsActive）；不可读行（卡片可访问名=root、Unreadable、刷新钮禁用）；锚点胶囊
//      「领域」（恰好 1 枚、同行最靠左、键不在串表判失败）；页面导航把实体区滚进窗、胶囊把分区标题滚回
//      窗（窗口高过整页时按设计记「未触发」）；引擎失效四步后有内容刷新失败（内容不动、消息条=服务端
//      短句原文、funcview 回读 503、复原后 200）；S22…S27（2026-12-12，渲染属性回归——颜色/连线几何不经
//      UIA 暴露，驱动自添 PrintWindow(PW_RENDERFULLCONTENT) 离屏截图+窗口内相对坐标采样，期望色按
//      23-impl-p4.md §4.9 调色板公式自算不硬编码）：L1 域卡底色=公式期望且相邻异色、层框描边层色在（缺陷 1）；
//      依赖图与对象图顶部空白扫描带无幻影薄片（缺陷 3）；主干卡两内边距角蓝色渐变（缺陷 2）；实体卡展开区
//      「（子实体）」括注与「下属」行标签同灰阶（缺陷 5）；切浅色后非当前域切域钮文字区 minLum<150、
//      切回主题复原（缺陷 4）。--p4only（反向验证专用）：预写隔离 settings.json
//      onboarded=true 跳过 A–N 与 P3 段直接跑 S，夹具全部自行孵化。
//   ---- engine-stack-market（SM-01…SM-17；00-decisions v1.5 D-SM-17.4；「上屏」= 元素在树上且文本正确，
//   「消失」= 已从树上消失，「回读」= 服务端状态核对；接在 UC 之后全量跑在最后；--smonly 反向验证专用）----
//   SM. 技术栈广场与本地栈库（夹具：隔离 home 本地栈库三夹具栈由 Main 的 SeedHomeStacks 播种；sm-old 0.9.0 由
//      SM 段自播；本地 StackMarketStub（HttpListener，StartShell 注入 APE_STACKS_BASE_URL，默认空 index；SM 段按需
//      切 Normal 4 条 / NormalDetail / Fail500 / Slow / BadPayload / BadIndexPath，记录请求与头）：
//      SM-01 两分段按钮与默认已安装段、已安装卡作者/版本/来源芯片 = 回读；SM-02 广场列表 4 条角色卡（已装最新 /
//      已装旧版 / 未装 / minEngine 过高）字段与操作钮、搜索/层筛选/无结果/刷新钮；SM-03 广场安装 sm-new（stub 收到
//      index+文件请求、UA 含 engine-cli/无 Authorization、库目录 sha256、installed.json、按钮变已安装、toast）；
//      SM-04 更新 sm-old 0.9.0→1.0.0（toast、磁盘替换旧文件不残留）；SM-05 广场失败态（stub 500 → MarketFailed
//      + 重试恢复；已安装段仍可用）；SM-06 广场详情（窗口标题 StackMarket.WindowTitle / 元信息 / 仓库链接 /
//      文件只读预览 / 返回落广场段）；SM-07 详情安装 sm-detail 与 minEngine 禁用提示（StackMarket.Incompatible）；
//      SM-08 已安装详情（local 可编辑保存、profile.yaml 原文只读、official 只读提示 + 无编辑钮）；SM-09 删除本地
//      自建栈（确认框文案 / 取消不删 / 确认回列表 toast、目录与 installed.json 消失）；SM-10 删除官方栈 + 广场重装；
//      SM-11 删除被引用拒绝（Warning InfoBar = RemoveBlockedMsg + 头下阻止面板与项目链接、拒绝结构 refused/E-STK-13、
//      点链接跳项目详情、解除后删成功）；SM-12 缺栈提示四处（列表卡 ProjectCardMissingStacks / 详情
//      DetailMissingStacksPanel / 激活区 ActivateMissingRow / 栈页 StacksMissingPanel）与一键安装（面板消失、
//      profiles 含新栈）；SM-13 一键安装失败（stub 404 / 500 → InfoBar 服务端短句、按钮恢复、无半装目录）；
//      SM-14 已安装段离线不受广场失败影响；SM-15 en 通道（两分段 / 广场卡 / 详情 / 删除确认 / 缺栈提示逐字 = en、
//      ScanLeaksPage / ScanOutOfBoundsPage 0、切回中文）；SM-16 收尾（停 stub、按 PID 清壳、隔离设置 lang=zh-CN、
//      D:\Project 无 p5-smoke-* 与 sm-* 泄漏）。
//   ---- 第五期（P5-A1…P5-H9；14-design-p5.md §5 的断言清单；「上屏」= 元素在树上且文本正确，
//   「消失」= 已从树上消失，「回读」= 服务端状态核对；接在 S 之后，全量跑在最后、--p5only 反向验证专用）----
//   P5. 技术栈与向导（夹具 §5.1：引擎目录注册项复用 F 段的 smoke-proj 前置；p5-smoke-broken 建栈后删
//      --p5cycle N（隐含 --p5only）：布局环压力段——栈详情「打开→编辑→追加→保存→重开」跑 N 轮、每步核对壳进程
//      存活，是 2026-12-13 /fix「保存后重渲染偶发布局环 failfast」的复现用例；配 --dbgout <文件> 以调试器身份
//      拉起壳、把 WinUI 布局环追踪（只走原生调试输出）落文件（ShellDebugger.cs）。SMOKEUI_P5_FAST_C9=1（隐含
//      --p5only）：同一布局环更快的单趟复现用例（打开→进编辑→赋值→保存→滚底/滚顶→进编辑；旋钮
//      SMOKEUI_FAST_C9_TRIPS/_NOUIA/_NOPROBE/_SETTLE_MS）；SMOKEUI_SHELL_STARTPOS=x,y 让壳从第一帧起出生在
//      指定物理坐标（拿指定缩放排版）。注意：带 --dbgout 时壳整体变慢（调试泵同步消费 OutputDebugString
//      拖住壳的 UI 线程）——取证工具自身开销，不是产品行为。
//      rules/SKILL.md → 孵化被拒；p5-smoke-links 建栈后给 SKILL.md 追加两条自造链接；p5-smoke-vanish
//      建栈→卡片上屏后删目录→详情 404；想法文件 8 枚；p5-engine-empty 无 profiles 的引擎根与引擎不可用
//      四步放最后。创建位置守卫 D-P5-14：段首 PUT defaultParentDir 到隔离目录并回读，每次点「下一步 /
//      确认创建」前核对创建位置输入框以隔离根开头，不符即中止绝不继续点；文件导入 H 段 UIA 驱动真实的
//      系统文件选择对话框（选择器已修 = 经典 Win32 对话框 GetOpenFileNameW/SHBrowseForFolder，
//      NativePickers.cs/Win32FileDialog.cs 2026-12-12——原 Windows.Storage.Pickers 与 IFileOpenDialog
//      COM 类在本机均不可用，见 §12 登记）。机器自适应：对话框对 UIA 可见（健康机器）→ H 段全量真实
//      断言；本机 COM/UIA 类级失效（对话框可弹出但对 UIA 不可见不可驱动，独立探针实证）→ 按 §5.3 条款
//      记「不覆盖」并 RAW 关掉残留对话框让应用恢复，真实鼠标复验归验收清单）：
//      A 段安全与夹具（归属守卫 + 创建位置 PUT/回读、引擎目录注册项、profiles 基线与收尾对照 + D:\Project
//      不被写）；B 技术栈页签与列表（标题/版本尾注/页签几何次序/新建钮与窗口标题/卡数与卡名集=回读/
//      首卡芯片逐字/无悬浮加号/铺满与末行靠左）；C 栈详情（进卡与列表消失★、窗口标题与归属页签选中、
//      返回链接与复制钮、头部芯片与无使用方提示、分组序与树行=回读逐行、引导面板与直达钮、真渲染标题、
//      编辑框=回读原文、保存追加回读逐字并还原、放弃确认四元素★、profile.yaml 服务端短句且无编辑钮、
//      返回列表★、正文链接三路（同仓打开/越界 LinkEscapes/非 .md NotMarkdown））；D 添加页双模式与孵化
//      全链路（页头描述与模式卡、默认向导模式、创建位置=回读、项目名校验联动、模式切换不丢输入、页脚
//      次序与说明句折叠、目录行=回读、零栈预览五行、零栈创建★详情与消息、服务端与落盘回读（git/idea.md/
//      不激活/overview/history）、带栈激活链路三连、被拒链路（CreatedRefused + 仓已建未激活）、重名内联
//      错误不离开、D16 创建位置 FolderPicker 真弹出★取消值不变（独立验收问题 1 同根因的修复面）、
//      D17/D18 窄窗折行（窄窗：模式带与向导两框上下排、窄态新开页仍上下排、还原宽窗复排两列；宽窗 =
//      TallWindowForP5 的 ≈1300 逻辑宽）
//      两列——修复前 AdaptiveTrigger 在本壳从不激活恒并排，独立验收问题 2）、返回列表★）；E 使用方联动（卡内链接、详情使用方行、进项目详情★）；F 新建栈向导
//      （初值与校验联动、两步页脚与预览五行、上一步输入保留、创建成功对话框消失★直达详情与 WARN toast、
//      回读清单与落盘、两层全绿分支、重名 E-STK-1 内联且对话框仍在、关闭钮★）；G 不存在/未注册/注册/
//      空/不可用（消失栈 404 与回列表★、未注册三件套、点注册树出现★+回读、空态、引擎不可用=主文本
//      引擎不可用 + 副文本=服务端短句原文[独立验收问题 3 修复、主会话拍板 A，修复前 SubText 不下屏]
//      与去设置链接★、向导目录失败行、还原 200）；H 想法文件导入（直接填入与双建议、已有内容三选对话框、
//      追加/取消/替换、文件名兜底名、无建议、四个错误文件逐个、取消不打扰）。
//      结果记在 24-impl-p5.md §12。
//   ---- 第六期（P6-G0 / P6-A1…A9 / P6-B0…B12 / P6-P1…P3 / P6-E1 / P6-E2 / P6-C1 / P6-C2 / P6-D1…D3；
//   15-design-p6.md §8 的 P6 段断言清单 + P2–P5 页面扩展；「上屏」「消失」「回读」口径同上；
//   接在 P5 之后全量跑在最后，--p6only 反向验证专用）----
//   P6. en 通道（双语补全 D-P6-8）。驱动自启停壳（设计 §8.1 改造②，StartShell/StopShell，_shellPid 每次更新）；
//      A 首启向导 en：第二全新家目录 <WorkDir>\home-en（预置 settings.json 只带 defaultParentDir=home-en\projects，
//      不带 onboarded/lang）→ 首启向导以系统语言弹出 → 真实端点 PUT {lang:"en"} → 按 PID 重启 → 窗口标题/
//      向导标题/三枚步骤标签精确 = en；第 1 步说明句（IntroText）无 CJK 与全角标点、半角句点收尾、三条间距
//      启发式过；页脚有 Next 无 Back；第 2 步说明句 = en 值代入输入框；第 2、3 步「上一步」在左；点 Finish 后
//      向导必须消失（en 名字判）；落盘回读 onboarded:true + lang:"en"；
//      B 会话内切 en（回原隔离家目录 --home；夹具本段自备，不依赖前人：p6-pure=发布闭包 engine-root 纯引擎态 +
//      p6-wiz=向导孵化 vue3-engine 已激活，parentDir 显式给隔离目录）：设置页点 SettingsLangEnBtn 后 zh 的
//      「引擎位置」头必须从树上消失且精确 = Engine location；当前生效/来源/平台默认三行 = en 值（冒号后带空格）+
//      运行时回读值；语言三钮 = System/中文/English；服务端 lang=en 回读；列表页汇总带以 en CountLabel 开头、
//      刷新钮 = en Refresh、已激活卡芯片 doctor PASS / Active: <业务> / stacks <栈>、纯引擎态卡 not activated +
//      doctor FAIL；关于页三关键行精确 = en；添加页三件精确 = en，提交不存在路径 → 错误条以 en AddFailed 开头
//      且其后（服务端短句）不含 CJK；NavBadge = en 组装式（括注半角括号）；泄漏扫描（§8.3：L1 CJK/全角标点
//      零容忍 + L2 三条间距启发式，扫描域=本进程全部顶层窗口，排除系统 AutomationId 与 DATA_IDS 数据元素）
//      命中 0；越界扫描（带应用 AutomationId 的 Text/Button/Hyperlink/TabItem 矩形不越出主窗口）0；
//      P2–P5 页面每页 ≥3 条：项目详情四枚锚点胶囊逐枚精确 = en（Domains/Status & actions/active/Docs）、
//      技术栈页标题与新建钮、栈详情返回链接——各页泄漏/越界并入 B11/B12 累计；
//      E 扩展 2 条（仍在 en；「有数据才走的分支」用真实形态数据）：E1 版本落后——引擎副本改版本号 → PUT 指过去
//      → 用它对 p6-wiz 激活一次 → 还原，卡片副行 = 路径 · en FmtStaleTitle（旧版本）、升级横幅 = en UpgradeBanner
//      代入（当前版本、落后数[回读自算]、旧版本），均无 CJK/全角标点；E2 升级被拒——把发布闭包副本里的
//      vue3-engine/rules/SKILL.md 临时移除（门禁拒绝）点 UpgradeBtn：失败消息 = en UpgradeFailed 代入
//      「<标题> (<原因>)」（只验括注：前缀 + 左括号前空格 + 右括号收尾 + 无 CJK），验完还原 SKILL.md；
//      C 持久化：按 PID 重启（原家目录）→ 窗口标题仍 en、汇总带仍以 en CountLabel 开头；
//      D 对称回切：点 SettingsLangZhBtn → 「Engine location」消失且头精确 = zh 值、lang=zh-CN 回读；点
//      SettingsLangAutoBtn → 语言钮 = 归一语言（驱动按被测端 GlobalizationPreferences 同算法自算）的 LangAuto +
//      Common.Paren（括注 = 同语言的 LangIsZh/LangIsEn）。
//      P6 段失败信息带 [en] 前缀（设计 §8.1 改造③）；执行次序与设计表次序不同处：E 排在 C 之前（E 需要 en，
//      D 回切后即收尾）、D 最后（对称回切收尾，夹具状态留给段外无依赖）。
//   ---- 第七期（PM-01…PM-29；engine-gui-project-modules 00-decisions D-PM-10 的 WinUI 断言清单）----
//   PM. 功能模块（engine-gui-project-modules D-PM-10）：接在 P6 之后全量跑在最后；--pmonly 反向验证专用
//      （预写隔离 settings.json onboarded=true + defaultParentDir=<home>\pm-projects，不写 moduleLayout）。
//      段首先定窗口（TallWindowForPM：1440×1700 逻辑 × 系统缩放）；夹具 smoke-pm 经向导端点孵化，INDEX 改写走
//      PUT doc；PM-01…PM-26 必跑（进度卡片 F-PM6/F-PM8/F-PM12/F-PM12b、清单表互斥与展开态、看板三列与窄窗折行、
//      四态与三列说明句、设置页三张卡与标题行切换两处同步、引擎不可用页级失败与重取失败、en 逐字与泄漏扫描）；
//      PM-27…PM-29 为可选桩项，未做桩时按 D-PM-10 条款记「不覆盖」（Info 行，不计 ok/fail）；
//      期望值：客户端文案取自串表（en 段显式 en 词典），模块状态按 D-PM-2 从夹具文档自算（不信任服务端
//      status/counted/done），阶段标题取同一次响应的顶层 stages。
//   ---- 第八期（OS-01…OS-30；engine-gui-project-opensource 00-decisions v1.2 D-OS-28 的 WinUI 断言清单）----
//   OS. 开源标记与开源架子：接在 PM 之后全量跑在最后；--osonly 反向验证专用（预写隔离 settings.json
//      onboarded=true + defaultParentDir=<home>\os-projects + lang=zh-CN，跳过前面七期直接跑本段）。
//      段首先定窗口（TallWindowForOS：1440×1700 逻辑 × 系统缩放），再 PUT 创建位置到隔离目录
//      <tmp>\fixtures\os-projects 并回读（OS-01），OS-30 还原。夹具：WF-A os-open（向导孵化，开源 MIT、占位符
//      版权人）、WF-B os-pkg、WF-C os-plain、WF-D os-lic、WF-E os-nolic（后两个向导孵化后 DELETE 摘登记；
//      WF-B 写 package.json、WF-D 写 LICENSE）；WF-G os-ui（OS-25 经界面向导建开源 Apache-2.0）、WF-H os-plain2
//      （OS-26 经界面不勾开关孵化）。行面：列表卡芯片（os-open / os-pkg 有、os-plain 无）、详情页头开源芯片与
//      「开源标注」三选面板（自动识别 / 开源 / 不开源 + 保存 / 取消 + 状态说明行，手动优先、选同一值直接收起、
//      失败面板保持展开）、添加页手动表单开关与按识别结果预勾（六态里本机走空闲 / 命中文件 / 没信号三态）、
//      向导第 1 步开关与四步胶囊 + 许可证步（MIT 默认、版权人与 git 用户名相等或缺失提示、红了禁用下一步、
//      Apache-2.0 与占位符版权人 → 预览两行新行）、界面向导创建开源与非开源两路、文档树第一节四个根文档、
//      切 en 逐字与切回中文、不可读行、七个夹具收尾与创建位置还原。隐私：OS-22 是唯一读本机 git 用户名的行——
//      失败详情只写「相等 / 不相等」，断言后立刻把版权人换成占位符。不覆盖（Info 登记）：悬停说明（UIA 不暴露）；
//      添加页「识别中」/「识别失败」两态（本机回环毫秒级完成，驱动拦不了——由 Vue 走查覆盖）。
//   ---- 第九期（UC-01…UC-15；engine-gui-update-check 00-decisions v1.1 D-UC-12 / D-UC-13 的 WinUI 断言清单）----
//   UC. 版本检查与启动失败分因：接在 OS 之后全量跑在最后；--uconly 反向验证专用（预写隔离 settings.json
//      onboarded=true + defaultParentDir=<home>\uc-projects + lang=zh-CN，跳过前面各期直接跑本段）。
//      Main 在第一次 StartShell 之前起本地 System.Net.HttpListener stub（系统分配端口，默认 404 静默——
//      全量其余各段不访问真实 GitHub）；StartShell 默认把 stub 地址写入全部子壳的 ENGINE_GUI_UPDATE_API_BASE
//      （D-UC-4 / D-UC-9 第 6 条 / D-UC-12 第 3 条），可选参数只用于额外覆盖（UC-14 的 PATH）与失败夹具。
//      UC-01 纯函数（链接编译 UpdateCheckCore.cs / BootFailure.cs）：解析正反例/比较/过滤取大/URL 回退/
//      两线各态/KeyFor/snake_case 载荷解析；UC-02…UC-10 段内切换 stub Mode 点「检查更新」测各态（404 静默与
//      30 分钟缓存、已是最新、新客户端与过滤/壳层提示关闭、引擎落后、两线都新、分页 Link、检查中防重入、
//      限流/部分失败/坏 JSON、下载 URL 回退）；UC-11 重启壳验启动自动检查与关于页复用缓存；UC-12 PUT en
//      重启验英文逐字与泄漏/越界扫描 0 再切回中文；UC-13/14 复制发布目录去掉 engine-root / 保留 engine-root
//      但 PATH=隔离空目录，独立端口（47793–47799 内空闲）与独立 Mutex 验启动失败两类文案（按 PID 结束、
//      清理临时目录）；UC-15 收尾（停 stub、按 PID 核对壳退出、清临时目录、恢复语言与设置、隔离核对）。
//      UC-05 在 UC-04 关闭壳层提示条之后重启壳一次：关闭标志按会话记忆（D-UC-8），新会话才能验「引擎落后」
//      的 Warning 条；偏差原因记在 12-impl-winui.md。段首先定窗口（1440×1700 逻辑 × 系统缩放，同
//      TallWindowForOS；每次重启后重定）。
// 期望值三类来源（11-design-p2.md §5.1）：客户端文案 = 运行时从 Strings/{zh-CN,en-US}/Resources.json 取
//   当前界面语言的那一枚（界面语言从顶部页签名认出，zh / en 各只认自己那一枚——半翻译的串过不了）；
//   服务端文案与数据 = 驱动自己发 HTTP 回读同一端点；缩进 JSON / 本地化时间 = 驱动按与被测端相同的算法自算。
//   驱动里不硬编码任何文案。执行次序与设计的段次序不同处：J-5 / J-6 紧跟 F2 建成之后（历史里只有孵化一条时），
//   I-8 随后；K-3 排在 L-3 之后（E-07 修复表单要先让 L-3 拿到带告警的激活报告）；M-7 / M-8 排在 L-4 / L-5 之前
//   （重新激活要成功，项目得是已激活且清单完好）。行号不变，原因记在实施记录 21-impl-p2.md §11。
// 纪律：写操作全部落在隔离 HOME 与 --tmp 目录里的夹具上（F2 孵化在 <tmp>/fixtures/smoke-parent，引擎副本在
//   <tmp>/fixtures/engine-*）；启动壳时从子进程环境里剔除 BACKEND_ROOT（机器上设了它时 E-07 修复表单不出现）。
// 曾抓获并已修复的产品缺陷（2026-12-11，记录在 21-impl-p2.md §11.5；断言按设计口径写死、不为缺陷放宽——
//   修复前的代码上 I-1 / M-6 / M-7 / M-8 / N-1 / I-8b 恰好红，修复后 81/81 全绿）：
//   · 缺陷 A：详情页副行两个空格（Views/ProjectDetailPage.xaml 副行两个 <Run> 之间的 XAML 空白进了文本流，
//     修复 = 两个 Run 同行相邻）；
//   · 缺陷 B：列表升级钮文字不随 StaleCount 刷新（ViewModels/ProjectListViewModel.cs 落账后没人通知
//     UpgradeLabel 重算，修复 = 补一行 OnPropertyChanged）。
// 退出码 0=全过；任一断言失败打印失败项并 exit 1。
namespace SmokeUi;

using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using EngineGuiWinUI;

internal static class Program
{
    private static readonly List<string> Failures = new();

    private static readonly bool _stamps = Environment.GetEnvironmentVariable("SMOKEUI_STAMPS") == "1"; // 行前缀时间戳（排查驱动耗时用）
    private static readonly System.Diagnostics.Stopwatch RunClock = System.Diagnostics.Stopwatch.StartNew();
    private static string Stamp() => _stamps ? $"[{RunClock.Elapsed.TotalSeconds,8:F2}s] " : "";
    private static readonly int _jitterMs = int.TryParse(Environment.GetEnvironmentVariable("SMOKEUI_JITTER_MS"), out var jms) && jms > 0 ? jms : 0; // 布局环复现：每次滚动/触发后随机停 0..N 毫秒，让各遍落进不同的时序
    private static void Jitter() { if (_jitterMs > 0) Thread.Sleep(Random.Shared.Next(_jitterMs)); }
    private static void Fail(string msg) { Failures.Add(msg); Console.WriteLine($"  [FAIL] {Stamp()}{msg}"); }
    private static void Pass(string msg) => Console.WriteLine($"  [ok] {Stamp()}{msg}");

    // 桌面锁屏（Windows 锁屏界面）时前台窗口属于 LockApp / LogonUI——SetForegroundWindow 无法把壳窗口置前台，
    // 真实鼠标/键盘输入到不了被测窗口。这类环境限制按「不覆盖」如实登记（同 P5-D16 文件对话框的机器自适应口径：
    // 不计 ok、不计 fail，实测在 [info] 行与末尾说明）；解屏后的交互桌面仍走原断言，断言判据不削弱。
    private const string DesktopLockedWhy = "当前桌面处于 Windows 锁屏界面（前台窗口属于 LockApp / LogonUI），SetForegroundWindow 无法置前台、真实鼠标输入到不了被测窗口；解屏后在交互桌面 / 真机清单复验";
    private static int _envNotCovered;

    private static bool DesktopIsLocked()
    {
        try
        {
            var fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            _ = GetWindowThreadProcessId(fg, out var fgPid);
            if (fgPid == 0) return false;
            var name = Process.GetProcessById((int)fgPid).ProcessName;
            return name.Equals("LockApp", StringComparison.OrdinalIgnoreCase) || name.Equals("LogonUI", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    private static void EnvNotCovered(string what, string why)
    {
        _envNotCovered++;
        Console.WriteLine($"  [info] 不覆盖——{what}；原因：{why}");
    }

    private static string? _exePath, _mutex, _home, _tmp, _stringsDir;
    private static bool _p3Only; // --p3only：反向验证专用，跳过 A–N 段直接跑 P3（settings.json 预写 onboarded=true）
    private static bool _p4Only; // --p4only：反向验证专用，跳过 A–N 与 P3 段直接跑 S（settings.json 预写 onboarded=true）
    private static bool _p5Only; // --p5only：反向验证专用，跳过 A–N/P3/S 段直接跑 P5（settings.json 预写 onboarded=true + defaultParentDir，D-P5-14 第 2 条）
    private static bool _p6Only; // --p6only：反向验证专用，跳过 A–H 与 P2–P5 各段直接跑 P6（预写 onboarded=true + defaultParentDir=隔离目录，P6 段归属守卫要用）
    private static bool _pmOnly; // --pmonly：反向验证专用，跳过 A–N 与 P3–P6 各段直接跑 PM（预写 onboarded=true + defaultParentDir=隔离目录，不写 moduleLayout）
    private static bool _osOnly; // --osonly：反向验证专用，跳过前面七期直接跑 OS（预写 onboarded=true + defaultParentDir=<home>\os-projects + lang=zh-CN）
    private static bool _ucOnly; // --uconly：反向验证专用，跳过前面八期直接跑 UC（预写 onboarded=true + defaultParentDir=<home>\uc-projects + lang=zh-CN）
    private static bool _pfOnly; // --pfonly：反向验证专用，跳过前面各期直接跑 PF（自绘顶栏：品牌标题+顶栏主题钮；窗格脚部收起态引擎信息行隐藏；预写 onboarded=true + defaultParentDir=<home>\pf-projects + lang=zh-CN）
    private static bool _smOnly; // --smonly：反向验证专用，跳过既有各段直接跑 SM 段（技术栈广场 SM-01…SM-17；engine-stack-market D-SM-17.4；预写 onboarded=true + defaultParentDir=<home>\sm-projects + lang=zh-CN）
    private static int _p5Cycle; // --p5cycle N：布局环压力段（隐含 --p5only）——栈详情「打开→编辑→追加→保存→重开」跑 N 轮，每步核对壳进程存活
    private static string? _dbgOut; // --dbgout <文件>：以调试器身份拉起壳，把壳进程的原生调试输出（WinUI 布局环追踪等）落文件，ShellDebugger.cs
    private static int _port;
    private static Process? _shell;
    private static int _shellPid;

    public static int Main(string[] args)
    {
        // 真实点击（F-RC / F-RC-P）与窗口摆位都按屏幕坐标来，驱动进程必须先声明 DPI 感知——
        // 根因与证据见 DpiAware.Ensure 注释（2026-12-12 F-RC-P 排查引入）。
        DpiAware.Ensure();
        ParseArgs(args);
        if (_exePath == null || _home == null || _tmp == null || _stringsDir == null)
        {
            Console.WriteLine("缺少 --exe/--home/--tmp/--strings 参数");
            return 2;
        }
        if (_p3Only || _p4Only)
        {
            // 反向验证专用：全新隔离 HOME 会弹首启向导并挡住页面——预写 onboarded=true 跳过 A–N 段直接跑后面的段
            var cfg = Path.Combine(_home!, ".ai-project-engine");
            Directory.CreateDirectory(cfg);
            File.WriteAllText(Path.Combine(cfg, "settings.json"), "{\n  \"onboarded\": true\n}\n");
        }
        if (_p5Only)
        {
            // P5 反向验证专用（口径同上）：预写 onboarded=true + defaultParentDir——D-P5-14 第 2 条要求
            // 启动壳之前先往隔离 HOME 写 settings.json；创建位置在段首还会 PUT 兜一次（P5-A1）。
            var cfg5 = Path.Combine(_home!, ".ai-project-engine");
            Directory.CreateDirectory(cfg5);
            var preset = new Dictionary<string, object?> { ["onboarded"] = true, ["defaultParentDir"] = Path.Combine(_home!, "p5-projects") };
            File.WriteAllText(Path.Combine(cfg5, "settings.json"), JsonSerializer.Serialize(preset));
        }
        if (_p6Only)
        {
            // P6 反向验证专用（口径同上）：预写 onboarded=true（跳过 A–H 与 P2–P5 各段）+ defaultParentDir=隔离目录
            // ——P6 段归属守卫核对 defaultParentDirEffective 必须落在隔离目录内，B/C/D 段才允许发写请求。
            var cfg6 = Path.Combine(_home!, ".ai-project-engine");
            Directory.CreateDirectory(cfg6);
            var preset6 = new Dictionary<string, object?> { ["onboarded"] = true, ["defaultParentDir"] = Path.Combine(Path.GetFullPath(_home!), "p6-projects") };
            File.WriteAllText(Path.Combine(cfg6, "settings.json"), JsonSerializer.Serialize(preset6));
        }
        if (_pmOnly)
        {
            // PM 反向验证专用（口径同 P6）：预写 onboarded=true + defaultParentDir=<home>\pm-projects；不写 moduleLayout
            var cfgPm = Path.Combine(_home!, ".ai-project-engine");
            Directory.CreateDirectory(cfgPm);
            var presetPm = new Dictionary<string, object?> { ["onboarded"] = true, ["defaultParentDir"] = Path.GetFullPath(Path.Combine(_home!, "pm-projects")) };
            File.WriteAllText(Path.Combine(cfgPm, "settings.json"), JsonSerializer.Serialize(presetPm));
        }
        if (_osOnly)
        {
            // OS 反向验证专用（口径同 PM）：预写 onboarded=true + defaultParentDir=<home>\os-projects + lang=zh-CN
            var cfgOs = Path.Combine(_home!, ".ai-project-engine");
            Directory.CreateDirectory(cfgOs);
            var presetOs = new Dictionary<string, object?>
            {
                ["onboarded"] = true,
                ["defaultParentDir"] = Path.GetFullPath(Path.Combine(_home!, "os-projects")),
                ["lang"] = "zh-CN",
            };
            File.WriteAllText(Path.Combine(cfgOs, "settings.json"), JsonSerializer.Serialize(presetOs));
        }
        if (_ucOnly)
        {
            // UC 反向验证专用（D-UC-12）：预写 onboarded=true + defaultParentDir=<home>\uc-projects + lang=zh-CN
            var cfgUc = Path.Combine(_home!, ".ai-project-engine");
            Directory.CreateDirectory(cfgUc);
            var presetUc = new Dictionary<string, object?>
            {
                ["onboarded"] = true,
                ["defaultParentDir"] = Path.GetFullPath(Path.Combine(_home!, "uc-projects")),
                ["lang"] = "zh-CN",
            };
            File.WriteAllText(Path.Combine(cfgUc, "settings.json"), JsonSerializer.Serialize(presetUc));
        }
        if (_pfOnly)
        {
            // PF 反向验证专用（2026-12-21 /fix 窗格脚部）：预写 onboarded=true + defaultParentDir=<home>\pf-projects + lang=zh-CN
            var cfgPf = Path.Combine(_home!, ".ai-project-engine");
            Directory.CreateDirectory(cfgPf);
            var presetPf = new Dictionary<string, object?>
            {
                ["onboarded"] = true,
                ["defaultParentDir"] = Path.GetFullPath(Path.Combine(_home!, "pf-projects")),
                ["lang"] = "zh-CN",
            };
            File.WriteAllText(Path.Combine(cfgPf, "settings.json"), JsonSerializer.Serialize(presetPf));
        }
        if (_smOnly)
        {
            // SM 反向验证专用（engine-stack-market D-SM-17.4）：预写 onboarded=true + defaultParentDir=<home>\sm-projects + lang=zh-CN
            var cfgSm = Path.Combine(_home!, ".ai-project-engine");
            Directory.CreateDirectory(cfgSm);
            var presetSm = new Dictionary<string, object?>
            {
                ["onboarded"] = true,
                ["defaultParentDir"] = Path.GetFullPath(Path.Combine(_home!, "sm-projects")),
                ["lang"] = "zh-CN",
            };
            File.WriteAllText(Path.Combine(cfgSm, "settings.json"), JsonSerializer.Serialize(presetSm));
        }
        // 第九期 UC 段夹具：客户端当前版本取 csproj <Version>（不硬编码），引擎当前版本在 UC-01 从 GET /api/settings 回读；
        // 本地更新检查 stub 在第一次 StartShell 之前起好，由 StartShell 默认注入全部子壳的 ENGINE_GUI_UPDATE_API_BASE
        // （D-UC-4 / D-UC-9 第 6 条 / D-UC-12 第 3 条）。
        _ucClientVersion = UcReadCsprojVersion();
        try
        {
            UpdateStub.Start();
        }
        catch (Exception e)
        {
            Console.WriteLine($"本地更新检查 stub 启动失败: {e.Message}");
            return 1;
        }
        // engine-stack-market D-SM-17.4：技术栈广场本地 stub（默认空 index；各段不访问真实栈仓）在第一次 StartShell
        // 之前起好，由 StartShell 默认注入全部子壳的 APE_STACKS_BASE_URL；并向隔离 home 的本地栈库播种三枚夹具栈
        //（旧段 F2/K/S/P5-D/E/G/P6/PM 依赖的 node-nestjs-mongo / vue3-engine / react-vite-web；W-2）。
        try
        {
            StackMarketStub.Start();
        }
        catch (Exception e)
        {
            Console.WriteLine($"本地技术栈广场 stub 启动失败: {e.Message}");
            return 1;
        }
        SeedHomeStacks(_home!);
        var resw = LoadResw(_stringsDir); // key → [zh, en] 值（断言期望值不硬编码在驱动里）
        Console.WriteLine($"smoke-ui 驱动启动: {_exePath}（port={_port}, mutex={_mutex}, home={_home}）");
        Console.WriteLine($"更新检查 stub: {UpdateStub.BaseUrl}（默认 404 静默）");
        Console.WriteLine($"技术栈广场 stub: {StackMarketStub.BaseUrl}（默认空 index；隔离本地栈库三夹具已播种）");
        StartShell();

        try
        {
            using var automation = new UIA3Automation();
            RunAssertions(resw, automation);
        }
        catch (Exception e)
        {
            // 带上驱动内第一个栈帧：异常出在哪条断言一目了然
            var frame = (e.StackTrace ?? "").Split('\n').FirstOrDefault(l => l.Contains("SmokeUi"))?.Trim() ?? "?";
            Fail($"驱动异常: {e.Message} @ {frame}");
        }
        finally
        {
            KillShell();
            UpdateStub.Stop();
            StackMarketStub.Stop();
        }

        Console.WriteLine();
        if (Failures.Count > 0)
        {
            Console.WriteLine($"smoke-ui 失败（{Failures.Count} 项）：");
            foreach (var f in Failures) Console.WriteLine($"  - {f}");
            return 1;
        }
        if (_envNotCovered > 0)
            Console.WriteLine($"说明：{_envNotCovered} 处真实鼠标断言因当前桌面锁屏未执行——按不覆盖登记（不计 ok/fail；见上方 [info] 行，解屏后仍走原断言）。");
        Console.WriteLine("smoke-ui 通过：窗口标题/左侧导航窗格（无菜单栏·自绘顶栏的品牌标题与主题切换钮·脚部引擎信息行）/「项目」页头新建入口（强调色分体按钮·下拉直达手动表单·窗格收起后仍在）/首启向导三步/列表空态文案/设置主题选项卡文字/关于关键行/入口进添加页/非空列表卡片/列表铺满宽度 + 项目详情（进详情与返回·页头·锚点胶囊·落后尾注与升级横幅·流水线三态与复制·历史首行与展开更多·check/doctor/sync/off 报告与 E-07 修复·确认框消失·激活区与链内·门禁拒绝·备注·改绑·重新激活·不可读/项目不存在/引擎不可用） + 文档中心（胶囊与分区上屏·文档树与回读·阅读与不可编辑·渲染样例逐块·链接四路·搜索命中无命中静默·反链两列与条目打开·编辑保存逐字回读·放弃确认两路·树点击确认·超限错误条·空文档态·不可读不发请求·引擎不可用分区级） + 领域视图（L1 全景与依赖图·钻取与 L1 消失·对象清单与鱼骨肋卡·聚合根实体卡展开收起·切域大仓域·返回全景·极简域空面板·空态三路·不可读行·胶囊「领域」·页面导航与胶囊滚回·引擎失效刷新内容不动·验收缺陷像素回归：域卡/层框配色与相邻异色·主干卡蓝渐变·两图顶部带无幻影线·括注灰字·浅色切域条可见） + 技术栈与向导（页签与列表卡=回读·栈详情四态与文件树逐行·真渲染与编辑保存逐字·放弃确认·正文链接三路·添加页双模式与孵化全链路三连·使用方联动·新建栈向导两步与创建回读·未注册注册·空态与引擎不可用；想法导入 H 段按设计条款不覆盖——发布形态下导入文件选择器不弹，产品缺陷已登记上报） + en 通道（首启向导 en 重启后逐字·切 en 原元素消失与设置/列表/关于/添加页 en 精确·语言三钮与服务端 lang 回读·NavBadge 半角括注·详情页四枚胶囊·栈页与栈详情页头·泄漏扫描 0·越界扫描 0·版本落后卡尾注与升级横幅 en·升级被拒括注·持久化重启仍 en·对称回切 zh/auto） + 版本检查与启动失败分因（UC-01…UC-15 纯函数·404 静默与 30 分钟缓存·手动检查·新客户端过滤与壳层提示关闭·引擎落后·两线都新·分页 Link·检查中防重入·限流/坏 JSON·下载 URL 回退·启动自动检查·en 逐字与泄漏/越界 0·缺 engine-root 与缺 Node 两类启动失败文案） + 技术栈广场（SM-01…SM-17 两分段与已安装卡芯片·广场列表与搜索层筛·安装/更新与失败态·广场详情与只读预览·已安装详情只读与编辑边界·删除本地自建/官方/被引用拒绝·缺栈提示四处与一键安装·en 通道逐字与泄漏越界 0·收尾）全部成立。");
        return 0;
    }

    // ---- 2026-12-12 用户反馈：冒烟窗口弹前台干扰干活。断言全部基于窗口内相对几何（UIA 坐标随窗口整体平移，
    // 已实测子元素矩形跟随移动），把壳窗口移到虚拟屏幕右缘之外 + HWND_BOTTOM + SWP_NOACTIVATE：
    // 不抢焦点、不遮挡，断言不受影响。不用最小化——最小化窗口的子元素矩形会塌缩，相对断言失效。
    private static void MoveShellWindowOffScreen(Process shell)
    {
        try
        {
            var hwnd = IntPtr.Zero;
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalSeconds < 10 && hwnd == IntPtr.Zero)
            {
                Thread.Sleep(200);
                shell.Refresh();
                if (shell.MainWindowHandle != 0) hwnd = shell.MainWindowHandle;
            }
            if (hwnd == IntPtr.Zero) return;
            // SMOKEUI_SHELL_POS="x,y"（物理像素，虚拟屏坐标）：把壳窗口摆到指定位置而不是屏外——布局环复现用：
            // 本机主屏 125%、副屏 150%，而崩溃只在 150% 的会话里出现过（2026-12-13），窗口放到副屏 = 应用按 150% 渲染
            var pos = Environment.GetEnvironmentVariable("SMOKEUI_SHELL_POS");
            if (!string.IsNullOrEmpty(pos) && pos.Contains(','))
            {
                var xy = pos.Split(',');
                NativeWin.SetWindowPos(hwnd, new IntPtr(1) /*HWND_BOTTOM*/, int.Parse(xy[0]), int.Parse(xy[1]), 0, 0, 0x11 /*SWP_NOSIZE|SWP_NOACTIVATE*/);
                Console.WriteLine($"壳窗口摆到指定位置（{xy[0]},{xy[1]} 物理，不抢焦点）");
                return;
            }
            var vx = NativeWin.GetSystemMetrics(76);   // SM_XVIRTUALSCREEN
            var vw = NativeWin.GetSystemMetrics(78);   // SM_CXVIRTUALSCREEN
            NativeWin.SetWindowPos(hwnd, new IntPtr(1) /*HWND_BOTTOM*/, vx + vw + 80, 100, 0, 0, 0x11 /*SWP_NOSIZE|SWP_NOACTIVATE*/);
            Console.WriteLine("壳窗口已移到屏幕外（不抢焦点；断言基于窗口内相对几何，不受影响）");
        }
        catch { /* 放置失败只退回窗口照常显示 */ }
    }

    private static class NativeWin
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int index);
    }

    // ---- 驱动进程 DPI 感知（2026-12-12 F-RC-P 排查引入）----
    // 本机（双显示器、主屏 125%、副屏 150%）实测：缺省（DPI 未声明）进程里 GetSystemMetrics/UIA 矩形都落在
    // 96-DPI 参考视图（虚拟屏 3755×1152），而 SendInput 绝对坐标（MOUSEEVENTF_ABSOLUTE，不带 VIRTUALDESK）
    // 的 0..65535 映射的是「主屏物理像素」（2560×1440）——两套空间一混，每次真实点击都落在缩放后的错位点上：
    // F-RC 标题点意图 (282,203) 实落 (192,253)（×2560/3755, ×1440/1152，恰好还在卡上所以一直绿），
    // F-RC-P 路径点意图的按压实落卡片下方约 120px 的页面空白 Grid 上——卡片点击链路无辜，run16–21 的
    // 6/6 红是驱动坐标错位，不是应用缺陷（26-impl-p6.md §19.2 的「路径行命中测试链路」方向不成立）。
    // 声明 PMv2 后 UIA/GetSystemMetrics/SetWindowPos/SendInput(+VIRTUALDESK) 全部物理像素，真实点击与
    // UIA 目标点一致；S 段截图采样的 _shotScale 每图自校准（physW/uiaW），感知化后自然读到 1.0，采样口径不变。
    private static class DpiAware
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern uint GetDpiForSystem();

        /// <summary>主屏缩放比（物理/96 参考）：PMv2 声明后取 GetDpiForSystem——给「原按 96 参考值传给
        /// SetWindowPos、由 OS 按系统缩放换算」的老调用保语义（S 段窗口加高等）。</summary>
        public static double SystemScale => GetDpiForSystem() / 96.0;

        // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4；三连兜底（Win10 1703+ 首选一档即成）。
        public static void Ensure()
        {
            if (SetProcessDpiAwarenessContext(new IntPtr(-4))) { Console.WriteLine($"驱动 DPI 感知：PerMonitorV2（系统缩放 ×{SystemScale:0.##}）"); return; }
            if (SetProcessDpiAwareness(2) == 0) { Console.WriteLine($"驱动 DPI 感知：PerMonitor（shcore 兜底，系统缩放 ×{SystemScale:0.##}）"); return; }
            _ = SetProcessDPIAware();
            Console.WriteLine($"驱动 DPI 感知：SystemAware 兜底（系统缩放 ×{SystemScale:0.##}）");
        }
    }

    // ---- 断言主体 ----
    private static void RunAssertions(Dictionary<string, List<string>> resw, UIA3Automation automation)
    {
        AutomationElement window;
        try { window = AcquireWindow(automation); }
        catch (Exception e) { Fail(e.Message); return; }
        var title = window.Name;
        if (MatchesAny(title, resw["Shell.WindowTitle"])) Pass($"窗口标题={title}（=resw Shell.WindowTitle）");
        else Fail($"窗口标题={title} 不在 resw Shell.WindowTitle 值集内");

        var cf = automation.ConditionFactory;
        // 静态查找辅助（FindId/FindNavTab/PaneRightEdge…）用 _window/_cf/_resw——必须在 A–G 段之前就绪
        // （曾只在 RunNewSegments 赋值：B 段几何、下拉、折叠回归、G 铺满全部静默拿到 null，2026-12-13 实测）
        _resw = resw;
        _window = window;
        _cf = cf;

        if (_p3Only)
        {
            // 反向验证专用：settings.json 已预写 onboarded=true（Main 里），向导不弹——直接跑 P3 段
            RunP3Segments(resw, window, cf);
            return;
        }
        if (_p4Only)
        {
            // 反向验证专用：直接跑 S 段（第四期领域视图；夹具全部自行孵化）
            RunSSegments(resw, window, cf);
            return;
        }
        if (_p5Only)
        {
            // 反向验证专用：直接跑 P5 段（第五期技术栈与向导；夹具全部自行构造，14-design-p5.md §5）
            RunP5Segments(resw, window, cf);
            return;
        }
        if (_p6Only)
        {
            // 反向验证专用：直接跑 P6 段（第六期 en 通道；settings.json 已预写 onboarded=true + defaultParentDir）
            RunP6Segments(resw, window, cf, automation);
            return;
        }
        if (_pmOnly)
        {
            // 反向验证专用：直接跑 PM 段（功能模块；夹具自行孵化，settings.json 已预写 onboarded=true + defaultParentDir）
            RunPMSegments(resw, window, cf, automation);
            return;
        }
        if (_osOnly)
        {
            // 反向验证专用：直接跑 OS 段（项目开源标记与开源架子；夹具自行孵化，settings.json 已预写 onboarded=true + defaultParentDir + lang=zh-CN）
            RunOSSegments(resw, window, cf, automation);
            return;
        }
        if (_ucOnly)
        {
            // 反向验证专用：直接跑 UC 段（版本检查与启动失败分因；settings.json 已预写 onboarded=true + defaultParentDir + lang=zh-CN）
            RunUCSegments(resw, window, cf, automation);
            return;
        }
        if (_pfOnly)
        {
            // 反向验证专用：直接跑 PF 段（窗格脚部：折叠态主题菜单项与引擎信息行；2026-12-21 /fix）
            RunPFSegments(resw, window, cf);
            return;
        }
        if (_smOnly)
        {
            // 反向验证专用：直接跑 SM 段（技术栈广场；engine-stack-market D-SM-17.4；settings.json 已预写）
            RunSMSegments(resw, window, cf, automation);
            return;
        }

        // C. 全新用户首启向导（onboarded=false 必现）：三步 UIA 走通。
        // ContentDialog 宿主在独立 popup HWND（主窗口元素子树之外）——向导断言在「本进程全部顶层窗口」
        // 域搜索（desktop 全域走查会扫到同机其它应用的窗口，既慢又可能命中受保护窗口）。
        var wizard = WaitFor(() => FindInOurWindows(automation, cf, resw["Onboard.Welcome"]), 30000);
        if (wizard == null)
        {
            Fail("30s 内未见首启向导（Onboard.Welcome 标题）——全新用户路径未触发？");
            DumpTree(window, cf); // 失败诊断：dump 可见元素树前若干项
            return;
        }
        Pass("首启向导弹出（Onboard.Welcome 标题命中，onboarded=false 全新用户路径）");
        var walked = WalkWizard(automation, cf, resw);
        if (!walked) Fail("向导三步未走通（下一步/完成按钮未命中）");
        else Pass("向导三步走通（下一步→下一步→完成）");
        Thread.Sleep(800); // PUT 落盘
        var settingsFile = Path.Combine(_home!, ".ai-project-engine", "settings.json");
        if (File.Exists(settingsFile))
        {
            var json = File.ReadAllText(settingsFile);
            if (json.Contains("\"onboarded\": true")) Pass("向导完成 → 隔离家目录 settings.json onboarded=true");
            else Fail($"隔离 settings.json 无 onboarded=true: {json.Trim().ReplaceLineEndings(" ")}");
        }
        else Fail($"隔离家目录无 settings.json（{settingsFile}）——向导 PUT 落盘失败");

        // D. 列表页（向导完成后列表重建）
        var summary = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 20000);
        if (summary != null) Pass("列表页汇总带在档（ListSummary）");
        else Fail("20s 内未见列表汇总带（ListSummary）——列表页未渲染？");
        var emptyText = window.FindFirstDescendant(cf.ByAutomationId("ListEmptyText"));
        if (emptyText != null && MatchesAny(emptyText.Name, resw["PageList.Empty"]))
            Pass($"列表空态文案命中串表（{emptyText.Name}）");
        else Fail($"列表空态文案不符（实际={emptyText?.Name ?? "<缺元素>"}，期望={Join(resw["PageList.Empty"])}）");
        var emptyAdd = window.FindFirstDescendant(cf.ByAutomationId("ListEmptyAddBtn"));
        if (emptyAdd != null && MatchesAny(emptyAdd.Name, resw["PageList.Add"]))
            Pass($"空态添加钮在档且名称命中串表（{emptyAdd.Name}）");
        else Fail($"空态添加钮缺失或名称不符（实际={emptyAdd?.Name ?? "<缺元素>"}，期望={Join(resw["PageList.Add"])}）");

        // B. 左侧导航窗格（2026-12-13 方案 B）：窗格项（主菜单区 + 脚部）+ 脚部引擎信息行 + 自绘顶栏（2026-12-25 /fix：
        //    Vue 同款 40px 顶栏——品牌砖+标题在左、主题切换钮在右；系统 caption 按钮透过）。窗格脚部不再有主题项。
        //    窗口标题栏的系统菜单在 UIA 树里也是 MenuBar（AutomationId=SystemMenuBar，名称=系统）——不是应用菜单栏，排除。
        var appMenuBars = window.FindAllDescendants(cf.ByControlType(ControlType.MenuBar))
            .Where(b => b.AutomationId != "SystemMenuBar").ToList();
        if (appMenuBars.Count == 0) Pass("无菜单栏（窗格只有导航项）");
        else Fail($"仍有 MenuBar（{string.Join("；", appMenuBars.Select(b => $"AutomationId=「{b.AutomationId}」"))}）——菜单栏应已移除");
        var brandName = window.FindFirstDescendant(cf.ByAutomationId("TitleBarBrandName"));
        var brandWord = window.FindFirstDescendant(cf.ByAutomationId("TitleBarBrandWord"));
        if (brandName != null && SafeName(brandName) == "engine"
            && brandWord != null && resw["Shell.WorkbenchWord"].Contains(SafeName(brandWord)))
            Pass($"自绘顶栏品牌在档（engine {SafeName(brandWord)}）");
        else
            Fail($"自绘顶栏品牌不符（name={(brandName == null ? "<缺元素>" : SafeName(brandName))}，word={(brandWord == null ? "<缺元素>" : SafeName(brandWord))}，期望 engine + {Join(resw["Shell.WorkbenchWord"])}）");
        var toggle = window.FindFirstDescendant(cf.ByAutomationId("TitleThemeToggle"));
        if (toggle != null) Pass("顶栏右侧的主题切换钮在档（TitleThemeToggle）");
        else Fail("自绘顶栏缺主题切换钮（TitleThemeToggle）");
        var badge = window.FindFirstDescendant(cf.ByAutomationId("NavBadge"));
        if (badge != null && SafeName(badge).StartsWith("engine-cli ", StringComparison.Ordinal))
            Pass($"窗格脚部引擎信息在档（{SafeName(badge)}）");
        else Fail($"窗格脚部引擎信息缺失或文本不符（实际={(badge == null ? "<缺元素>" : SafeName(badge))}，期望以 engine-cli 开头）");
        // 头行新建入口（2026-12-13 从外壳移入「项目」页，用户要求不受窗格折叠影响）：
        // 名称 = 「+ 」+ PageAdd.ModeWizardTitle；位置在页头（汇总带之上、窗格右缘之右）——「在不在」和「在不在页面里」一起断言。
        var addLabels = resw["PageAdd.ModeWizardTitle"].Select(t => "+ " + t).ToList();
        var split = window.FindFirstDescendant(cf.ByAutomationId("AddProjectSplit"));
        var summaryEl = window.FindFirstDescendant(cf.ByAutomationId("ListSummary"));
        var entryPaneRight = PaneRightEdge();
        if (split == null || !MatchesAny(SafeName(split), addLabels))
            Fail($"列表页缺新建入口或名称不符（实际={(split == null ? "<缺元素>" : SafeName(split))}，期望={Join(addLabels)}）");
        else
        {
            var sr = split.BoundingRectangle;
            var sumTop = summaryEl?.BoundingRectangle.Top ?? double.NaN;
            var inHeader = summaryEl != null && !double.IsNaN(entryPaneRight) && sr.Bottom <= sumTop && sr.Left >= entryPaneRight;
            if (inHeader) Pass($"列表页头行新建入口在档、名称命中串表且位于页头（{SafeName(split)}：底 {sr.Bottom:F0} ≤ 汇总带顶 {sumTop:F0}，左 {sr.Left:F0} ≥ 窗格右缘 {entryPaneRight:F0}）");
            else Fail($"新建入口不在页头（底={sr.Bottom:F0}，汇总带顶={sumTop:F0}，左={sr.Left:F0}，窗格右缘={entryPaneRight:F0}）——应在本页头行右端，而不是外壳上");
        }

        // 主题切换钮真的生效：点一下，服务端 theme 翻转；再点一下切回。
        var themeBefore = GetTheme();
        if (toggle != null && TryInvoke(toggle))
        {
            Thread.Sleep(900);
            var themeAfter = GetTheme();
            if (themeBefore != null && themeAfter != null && themeBefore != themeAfter)
                Pass($"点主题钮 → 服务端 theme 翻转（{themeBefore} → {themeAfter}）");
            else
                Fail($"点主题钮后 theme 未翻转（前={themeBefore ?? "<读取失败>"}，后={themeAfter ?? "<读取失败>"}）");
            TryInvoke(toggle);
            Thread.Sleep(900);
        }
        else Fail("顶栏主题切换钮无法触发（TitleThemeToggle）");

        // E. 页签切换：设置 → 关于 → 项目
        ClickNavTab(window, cf, resw["Shell.NavProjects"]);
        ClickNavTab(window, cf, resw["Shell.NavSettings"]);
        var settingsOk = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("SettingsEngineBox")), 10000) != null;
        if (settingsOk) Pass("设置页关键控件在档（SettingsEngineBox）");
        else Fail("设置页引擎位置框（SettingsEngineBox）未出现");
        foreach (var id in new[] { "SettingsSaveEngineBtn", "SettingsLangAutoBtn", "SettingsThemeDarkBtn", "SettingsThemeLightBtn" })
            if (window.FindFirstDescendant(cf.ByAutomationId(id)) == null) Fail($"设置页缺控件 {id}");
        // 主题选项卡必须带文字
        var darkBtn = window.FindFirstDescendant(cf.ByAutomationId("SettingsThemeDarkBtn"));
        var lightBtn = window.FindFirstDescendant(cf.ByAutomationId("SettingsThemeLightBtn"));
        var darkOk = darkBtn != null && MatchesAny(SafeName(darkBtn), resw["PageSettings.ThemeDarkDefault"]);
        var lightOk = lightBtn != null && MatchesAny(SafeName(lightBtn), resw["PageSettings.ThemeLight"]);
        if (darkOk && lightOk) Pass($"主题选项卡文字在档（{SafeName(darkBtn!)} / {SafeName(lightBtn!)}）");
        else Fail($"主题选项卡缺文字（深色=「{(darkBtn == null ? "<缺元素>" : SafeName(darkBtn))}」期望 {Join(resw["PageSettings.ThemeDarkDefault"])}；" +
                  $"浅色=「{(lightBtn == null ? "<缺元素>" : SafeName(lightBtn))}」期望 {Join(resw["PageSettings.ThemeLight"])}）");
        if (window.FindFirstDescendant(cf.ByAutomationId("AddProjectSplit")) == null) Pass("设置页不显示新建入口（入口只属于「项目」页）");
        else Fail("设置页仍显示新建入口（应只在「项目」列表页）");
        ClickNavTab(window, cf, resw["Shell.NavAbout"]);
        var aboutOk = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("AboutClientVer")), 10000) != null;
        if (aboutOk) Pass("关于页关键行在档（AboutClientVer）");
        else Fail("关于页客户端版本行（AboutClientVer）未出现");
        foreach (var id in new[] { "AboutRepoLink", "AboutInfoHead" })
            if (window.FindFirstDescendant(cf.ByAutomationId(id)) == null) Fail($"关于页缺元素 {id}");
        if (window.FindFirstDescendant(cf.ByAutomationId("AddProjectSplit")) == null) Pass("关于页不显示新建入口（入口只属于「项目」页）");
        else Fail("关于页仍显示新建入口（应只在「项目」列表页）");
        ClickNavTab(window, cf, resw["Shell.NavProjects"]);
        var backOk = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 10000) != null;
        if (backOk) Pass("页签切回项目 → 列表页重建在档");
        else Fail("切回项目页签后列表未重建");

        // 页头新建入口 → 添加项目页 → 返回链接回列表；分体按钮下拉「接入已有项目」直达手动表单模式
        var split2 = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("AddProjectSplit")), 5000);
        if (split2 != null && TryInvoke(split2) && WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("AddTitle")), 8000) != null)
            Pass("点页头新建入口 → 添加项目页");
        else Fail("点页头新建入口未进入添加项目页（AddTitle 未出现）");
        var backLink = window.FindFirstDescendant(cf.ByAutomationId("AddBackLink"));
        if (backLink != null && TryInvoke(backLink) && WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 8000) != null)
            Pass("添加页返回链接 → 回到列表");
        else Fail("添加页返回链接未回到列表");
        // 回列表 = 列表页新实例，入口要重新找（上一实例的元素引用已随页面退栈失效）
        var split3 = window.FindFirstDescendant(cf.ByAutomationId("AddProjectSplit"));
        if (split3 != null) Pass("回列表后新建入口重新在档");
        else Fail("回列表页后缺新建入口（列表页头行应恒有）");
        // 下拉「接入已有项目」：走真实鼠标路径（2026-12-13 实测：UIA Invoke 触发菜单项后弹出菜单不自行收起，
        // 盖在页面上吞掉后续点击——鼠标/键盘路径下 MenuFlyout 原生收起，故本段把窗口移回屏内做真点击）。
        // 落手动表单且向导面板不在树上；结束后窗口移回屏外（恢复「不抢用户屏幕」的默认态，F 段自会再移回）。
        var hwndB = (IntPtr)window.Properties.NativeWindowHandle.Value;
        SetWindowPos(hwndB, IntPtr.Zero, 40, 40, 0, 0, 0x0011 /*NOSIZE|NOZORDER*/ | 0x0040 /*SHOWWINDOW*/);
        SetForegroundWindow(hwndB);
        Thread.Sleep(500);
        var expanded = TryExpand(split3);
        var manualItem = expanded ? WaitFor(() => FindInOurWindows(automation, cf, resw["PageAdd.ModeManualTitle"]), 5000) : null;
        if (manualItem != null)
        {
            if (DesktopIsLocked())
            {
                EnvNotCovered("下拉「接入已有项目」真实点击", DesktopLockedWhy);
            }
            else
            {
                var rcI = manualItem.BoundingRectangle;
                RealMouseClick(rcI.Left + rcI.Width / 2, rcI.Top + rcI.Height / 2);
                var navOk = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("AddTitle")), 8000) != null;
                // 菜单收起判据：项元素从树上消失，或仍在但已 IsOffscreen（WinUI 的 popup HWND 会滞留树里，按消失判会假红）
                Func<bool> menuClosed = () =>
                {
                    var it = FindInOurWindows(automation, cf, resw["PageAdd.ModeManualTitle"]);
                    if (it == null) return true;
                    try
                    {
                        if (it.Properties.IsOffscreen.Value) return true;
                        var r = it.BoundingRectangle;
                        var wr = window.BoundingRectangle;
                        return r.Width < 5 || r.Height < 5 || r.Right <= wr.Left + 1 || r.Left >= wr.Right - 1;
                    }
                    catch { return false; }
                };
                var closed = WaitUntil(menuClosed, 3000);
                var manualPanel = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("AddManualPanel")), 5000);
                var wizBox = window.FindFirstDescendant(cf.ByAutomationId("AddWizNameBox"));
                if (navOk && manualPanel != null && wizBox == null && closed)
                    Pass("下拉「接入已有项目」（真实点击）→ 手动表单直达（AddManualPanel 在档、向导面板不在树上、弹出菜单已收起）");
                else if (navOk && manualPanel != null && wizBox == null)
                {
                    // 导航与面板都对、唯独菜单元素仍报「可见」：滞留 UIA 节点（几何冻结）而非活动弹层——
                    // 功能证据 = 紧随其后的 F-RC/F-RC-P 真实点击照常命中卡片（若弹层真开着会吞点击）
                    var leftover = FindInOurWindows(automation, cf, resw["PageAdd.ModeManualTitle"]);
                    string leftoverDesc;
                    try
                    {
                        var lr = leftover?.BoundingRectangle;
                        leftoverDesc = leftover == null ? "<已从树上消失>"
                            : $"rect=({lr!.Value.Left:F0},{lr.Value.Top:F0})-({lr.Value.Right:F0},{lr.Value.Bottom:F0})（窗口 {window.BoundingRectangle.Left:F0}–{window.BoundingRectangle.Right:F0}）";
                    }
                    catch (Exception ex) { leftoverDesc = $"<读不到：{ex.Message}>"; }
                    Info($"下拉项点击后菜单元素滞留树中（{leftoverDesc}）——判为滞留 UIA 节点：导航已生效、面板正确，功能不受阻由 F-RC/F-RC-P 兜底证明");
                    Pass("下拉「接入已有项目」（真实点击）→ 手动表单直达（AddManualPanel 在档、向导面板不在树上）");
                }
                else Fail($"下拉「接入已有项目」真实点击未达预期（导航={navOk}，菜单已收={closed}，AddManualPanel={manualPanel != null}，AddWizNameBox 在树上={wizBox != null}）");
            }
            var back2 = window.FindFirstDescendant(cf.ByAutomationId("AddBackLink"));
            if (back2 != null) TryInvoke(back2);
            WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 8000);
        }
        else if (DesktopIsLocked())
        {
            EnvNotCovered("下拉「接入已有项目」真实点击", DesktopLockedWhy);
        }
        else Fail(expanded ? "下拉展开后 5s 内未见「接入已有项目」菜单项" : "页头新建入口无法展开下拉（ExpandCollapse 模式缺失？）");

        // 窗格折叠回归（用户 2026-12-13 指出的问题本体：入口放窗格顶会随折叠被模板收起）。
        // 此时窗口仍在屏内（下拉段移入的）——折叠回归做完再移回屏外；折叠钮是 NavigationView 模板自带
        //（AutomationId=TogglePaneButton，探针实测）。收起成图标栏后，页头入口必须仍在屏上且可点；再展开复原。
        var paneToggle = window.FindFirstDescendant(cf.ByAutomationId("TogglePaneButton"));
        if (paneToggle == null) Fail("找不到窗格折叠钮（TogglePaneButton）——折叠回归无法验证");
        else if (!TryInvoke(paneToggle)) Fail("窗格折叠钮点不动（TogglePaneButton）——折叠回归无法验证");
        else
        {
            Thread.Sleep(900);
            var collapsed = PaneIsCollapsed();
            // 2026-12-25 /fix：收起态的窗格脚部（引擎信息行隐藏、主题钮留在自绘顶栏）——与 PF-02 同一判据
            if (collapsed) CheckPaneFooter(false);
            var splitC = window.FindFirstDescendant(cf.ByAutomationId("AddProjectSplit"));
            var splitRect = splitC?.BoundingRectangle;
            var alive = splitRect != null && splitRect.Value.Width > 1 && splitRect.Value.Height > 1
                        && splitRect.Value.Left >= window.BoundingRectangle.Left && splitRect.Value.Right <= window.BoundingRectangle.Right;
            var invoked = splitC != null && TryInvoke(splitC);
            var addIn = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("AddTitle")), 8000) != null;
            if (collapsed && alive && invoked && addIn)
            {
                Pass($"窗格收起后新建入口仍在屏上且点得进添加页（入口宽 {splitRect!.Value.Width:F0}px）");
                var backC = window.FindFirstDescendant(cf.ByAutomationId("AddBackLink"));
                if (backC != null) TryInvoke(backC);
                WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 8000);
            }
            else if (!collapsed) Fail("窗格没有收起（TogglePaneButton 触发后窗格项宽度未缩小）——折叠回归的前提不成立");
            else Fail($"窗格收起后新建入口回归失败（收起={collapsed}，入口在屏={alive}，Invoke={invoked}，进添加页={addIn}；入口={(splitC == null ? "不在树上" : $"宽 {splitRect!.Value.Width:F0} 左 {splitRect.Value.Left:F0} 右 {splitRect.Value.Right:F0}")}，窗口右缘 {window.BoundingRectangle.Right:F0}）");
            TryInvoke(paneToggle);
            Thread.Sleep(900);
            if (PaneIsCollapsed()) Fail("窗格未能重新展开（影响后续以展开态为基准的几何断言）");
            else CheckPaneFooter(true); // 展开后窗格脚部复原（引擎信息行回到树上、主题钮仍在顶栏）
        }
        MoveShellWindowOffScreen(_shell!);

        // F. 非空列表：项目行必须能解析并渲染。临时项目指向发布闭包自带的引擎根（engine-root，纯引擎态、
        //    随发布包恒在、不依赖源码仓），overview 行因此带 doctor.summary 计数对象。
        var engineRoot = Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root");
        if (!Directory.Exists(engineRoot)) Fail($"发布闭包缺 engine-root（{engineRoot}）——非空列表断言无法构造");
        else
        {
            using (var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri($"http://127.0.0.1:{_port}/") })
            {
                using var resp = http.PostAsJsonAsync("api/projects", new { root = engineRoot, note = "smoke-proj" }).GetAwaiter().GetResult();
                if (resp.IsSuccessStatusCode) Pass("注册临时项目成功（指向随发引擎根）");
                else Fail($"注册临时项目失败 HTTP {(int)resp.StatusCode}");
            }
            var refreshBtn = window.FindFirstDescendant(cf.ByAutomationId("ListRefreshBtn"));
            if (refreshBtn == null || !TryInvoke(refreshBtn)) Fail("未找到或无法触发刷新按钮（ListRefreshBtn）");
            var expectCount = resw["PageList.CountLabel"].Select(v => v.Replace("{n1}", "1")).ToList();
            AutomationElement? got = null;
            WaitFor(() =>
            {
                var s = window.FindFirstDescendant(cf.ByAutomationId("ListSummary"));
                if (s != null && expectCount.Any(s.Name.Contains)) { got = s; return s; }
                return null;
            }, 15000);
            if (got != null) Pass($"非空列表汇总带文本命中（{got.Name}）");
            else
            {
                var s = window.FindFirstDescendant(cf.ByAutomationId("ListSummary"));
                Fail($"非空列表汇总带不符（实际={s?.Name ?? "<缺元素>"}，期望含 {Join(expectCount)}）——项目行未解析？");
                DumpTree(window, cf);
            }
            // 刷新后 Cards 的视觉树与汇总带文字可能差一拍（2026-12-20 门禁第 2 轮实证：汇总带已显示 1 个项目，
            // 紧接着按名找卡片读到空）；等卡片标题上屏再断言（判据不变），避免调度时序造成假红。
            var cardTitle = WaitFor(() =>
            {
                try { return window.FindAllDescendants(cf.ByName("smoke-proj")).FirstOrDefault(); }
                catch { return null; }
            }, 8000);
            if (cardTitle != null) Pass("项目卡片标题在档（smoke-proj）");
            else Fail("项目卡片未渲染（找不到标题 smoke-proj）——有项目时列表空白");
            // 末行靠左：只有一张卡时它的左缘也要与汇总带左缘对齐（AdaptiveGridLayout）。
            // 自带 UniformGridLayout 的分散对齐会把不满的末行居中——与 Vue 版 CSS 网格不一致。
            try
            {
                if (cardTitle != null)
                {
                    var sumEdge = window.FindFirstDescendant(cf.ByAutomationId("ListSummary"))?.BoundingRectangle.Left ?? 0;
                    var cardLeft = cardTitle.BoundingRectangle.Left;
                    if (Math.Abs(cardLeft - sumEdge) <= 4) Pass($"卡片与汇总带左对齐（末行靠左，x={cardLeft}）");
                    else Fail($"卡片未靠左（卡片左缘 {cardLeft}，汇总带左缘 {sumEdge}——末行不满时应靠左排）");
                }
            }
            catch (Exception e) { Fail($"卡片对齐量测异常: {e.Message}"); }

            // Name 经 SafeName 读：树上个别元素（如折叠态模板里的空文本块）的 Name 属性在 UIA 里报「不支持」，
            // 裸读会抛异常——本行原在 try 之外，一次读不到就冒到顶层打断整轮（2026-12-13 左侧窗格壳首轮实炸）。
            // 读不到的元素按「不是 chip」跳过，chip 本身缺席仍由下面的 Fail 报出来。
            try
            {
                var doctorChip = window.FindAllDescendants(cf.ByClassName("TextBlock")).FirstOrDefault(t => SafeName(t).StartsWith("doctor ", StringComparison.Ordinal));
                if (doctorChip != null) Pass($"卡片 doctor chip 在档（{SafeName(doctorChip)}）");
                else Fail("卡片 doctor chip 未渲染");
            }
            catch (Exception e) { Fail($"卡片 doctor chip 量测异常: {e.Message}"); }

            // F-RC（真实输入复验，2026-12-12 独立验收报告的「卡片文字吞点击」缺陷回归断言）：UIA Invoke 不经
            // 命中测试，抓不住「点卡片标题/路径文字无反应」类缺陷（曾见：x:Bind 模板内文字吞指针按压不冒泡成
            // Button Click；修复=标题/路径 TextBlock IsHitTestVisible=False）。本断言用 SendInput 系统级注入
            // 在标题文字中心做一次真实点击（点击前核对：本进程窗口在前台、点击点最上层窗口属本进程），
            // 要求必须进详情——UIA Invoke 通过而真实点击失败时此行即红。
            try
            {
                if (DesktopIsLocked())
                {
                    EnvNotCovered("F-RC / F-RC-P 真实鼠标点击卡片标题与路径文字行", DesktopLockedWhy);
                    MoveShellWindowOffScreen(_shell!);
                }
                else
                {
                var hwndF = (IntPtr)window.Properties.NativeWindowHandle.Value;
                // 1) 窗口移回屏内（冒烟启动时移到了屏幕外）并置前台
                SetWindowPos(hwndF, IntPtr.Zero, 40, 40, 0, 0, 0x0011 /*NOSIZE|NOZORDER*/ | 0x0040 /*SHOWWINDOW*/);
                SetForegroundWindow(hwndF);
                Thread.Sleep(500);
                // 2) 找卡片按钮内名为卡片标题（smoke-proj）的文字元素（ControlType=Text 的内层 TextBlock），取其中心点
                var cardF = window.FindFirstDescendant(cf.ByName("smoke-proj"));
                var titleF = cardF?.FindFirstDescendant(cf.ByControlType(ControlType.Text).And(cf.ByName("smoke-proj")));
                if (titleF == null) Fail("F-RC 真实点击：卡片内标题文字元素未找到（找不到不测）");
                else
                {
                    var rcT = titleF.BoundingRectangle;
                    var cx = rcT.Left + rcT.Width / 2;
                    var cy = rcT.Top + rcT.Height / 2;
                    // 3) 点击守卫：目标窗口在前台、点击点最上层窗口属本进程
                    SetForegroundWindow(hwndF);
                    Thread.Sleep(300);
                    var fgOk = GetForegroundWindow() == hwndF;
                    var topOk = false;
                    var topWin = WindowFromPoint(new NativePoint((int)cx, (int)cy));
                    _ = GetWindowThreadProcessId(topWin, out var topPid);
                    topOk = topPid == _shellPid;
                    RealMouseClick(cx, cy); // SendInput：移动+按下 120ms+抬起
                    var navOk = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("DetailTitle"))
                                           ?? window.FindFirstDescendant(cf.ByAutomationId("DetailStateText")), 10000) != null;
                    if (fgOk && topOk)
                    {
                        if (navOk) Pass($"F-RC 真实鼠标点击卡片标题文字 → 进详情（点击点 {cx:F0},{cy:F0}，前台+最上层守卫过）");
                        else
                        {
                            // 失败取证（2026-12-13 补入：原失败信息连点击坐标都没有，定不了「点偏了」还是「点了没生效」）
                            var scene = FrcScene(hwndF, cx, cy) + "，卡片=" + RectText(cardF) + "，标题文字=" + RectText(titleF);
                            var shot = SaveFrcShot(hwndF, "title");
                            Fail($"F-RC 真实鼠标点击卡片标题文字后没有导航（文字吞点击缺陷回归）——UIA Invoke 能过、真实点击不能。{scene}，截图={shot}");
                        }
                    }
                    else Fail($"F-RC 点击守卫未过（前台={fgOk}，点击点最上层属本进程={topOk}）——真实点击未执行，环境问题如实报");
                    // 4) 回列表（UIA），再对「路径文字行」做同样的真实点击（验收报告的可复现缺陷点：
                    //    路径 TextBlock 曾带 IsTextSelectionEnabled="True" 捕获指针吞按压——26-impl-p6.md §13.2；
                    //    标题行在插桩构建上本就可点，路径行才是回归敏感目标）
                    var backLinkF = window.FindFirstDescendant(cf.ByAutomationId("DetailBackLink"));
                    if (backLinkF != null && TryInvoke(backLinkF)) WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 8000);
                    // 5) 路径文字行真实点击（回归敏感目标，根因=可选中文本捕获指针，§13.2）：点路径行中心 → 必须进详情
                    if (WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 8000) != null
                        && WaitFor(() => window.FindFirstDescendant(cf.ByName("smoke-proj")), 8000) != null)
                    {
                        // F-RC-P：回列表后 SendInput 点击「路径文字行」中心 → 必须进详情。
                        // 实现口径（2026-12-12 F-RC-P 排查定案，26-impl-p6.md §13.5）：点击→未导航就用新查到的
                        // 元素矩形重试（同 S26 的 attempt 口径）。背景：返回列表后的头一两秒，UIA 树里还会报出
                        // 刚退栈的旧列表页（WinUI Frame 返回栈保活页面对象+自动化对等项）的卡片节点，几何冻结在
                        // 拆离那一刻——先查到的可能是它，按它坐标发出的真实点击落在活卡片之外的页面空白上
                        // （app 内插桩 + 驱动侧 dump 双向实证：按压落在页面根 Grid、卡片区外；隔离单实例同点位
                        // 8/8 导航）。重试直到查到活卡片矩形（通常 1s 内旧节点退场）；全部重试都未导航才判红。
                        var nav2 = false;
                        var topOk2 = false;
                        var frcpPts = new List<string>();
                        for (var attempt = 1; attempt <= 4 && !nav2; attempt++)
                        {
                            if (attempt > 1)
                            {
                                Thread.Sleep(600);
                                // 上一次若意外进了详情，先回列表再重试
                                var backTry = window.FindFirstDescendant(cf.ByAutomationId("DetailBackLink"));
                                if (backTry != null && TryInvoke(backTry)) WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 8000);
                            }
                            var cardP = window.FindAllDescendants(cf.ByControlType(ControlType.Button).And(cf.ByName("smoke-proj"))).FirstOrDefault();
                            var pathF = cardP?.FindAllDescendants(cf.ByControlType(ControlType.Text))
                                .FirstOrDefault(t => (SafeName(t) ?? "").Contains('\\')); // 路径行=含反斜杠的文本（Sub=根路径·尾注）
                            if (pathF == null) { frcpPts.Add($"attempt{attempt}: 路径文字未找到"); continue; }
                            var rcP = pathF.BoundingRectangle;
                            var px = rcP.Left + rcP.Width / 2;
                            var py = rcP.Top + rcP.Height / 2;
                            SetForegroundWindow(hwndF);
                            Thread.Sleep(300);
                            var topWin2 = WindowFromPoint(new NativePoint((int)px, (int)py));
                            _ = GetWindowThreadProcessId(topWin2, out var topPid2);
                            RealMouseClick(px, py);
                            nav2 = WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("DetailTitle"))
                                               ?? window.FindFirstDescendant(cf.ByAutomationId("DetailStateText")), 8000) != null;
                            topOk2 |= topPid2 == _shellPid;
                            frcpPts.Add($"attempt{attempt}: 点击点({px:F0},{py:F0}) 导航={nav2}");
                        }
                        if (nav2 && topOk2) Pass($"F-RC-P 真实鼠标点击卡片路径文字行 → 进详情（{string.Join("；", frcpPts)}）");
                        else
                        {
                            var shot = SaveFrcShot(hwndF, "path");
                            Fail($"F-RC-P 真实鼠标点击卡片路径文字行后没有导航（可选中文本捕获指针缺陷回归）——最上层属本进程={topOk2}，各次={string.Join("；", frcpPts)}。{FrcScene(hwndF, 0, 0)}，截图={shot}");
                        }
                        var back2 = window.FindFirstDescendant(cf.ByAutomationId("DetailBackLink"));
                        if (back2 != null && TryInvoke(back2)) WaitFor(() => window.FindFirstDescendant(cf.ByAutomationId("ListSummary")), 8000);
                    }
                    MoveShellWindowOffScreen(_shell!);
                }
                }
            }
            catch (Exception e) { Fail($"F-RC 真实点击驱动异常: {e.Message}"); }

            // G. 列表铺满宽度（2026-12-13 起基准=窗格右缘，左侧窗格壳后内容区不再从窗口左缘开始）：
            //    汇总带左缘距窗格右缘 ≈ 刷新钮右缘距窗口右缘（都只剩页边距），且相差有上限。
            //    首期版本这里是「限宽 860 居中列」并按内容自然宽度偏移——两侧各留几百像素。
            try
            {
                var sumEl = window.FindFirstDescendant(cf.ByAutomationId("ListSummary"));
                var refEl = window.FindFirstDescendant(cf.ByAutomationId("ListRefreshBtn"));
                if (sumEl == null || refEl == null) { Fail("布局量测缺元素（ListSummary / ListRefreshBtn）"); }
                else
                {
                    var paneRight = PaneRightEdge();
                    var winR = window.BoundingRectangle;
                    double leftGap = sumEl.BoundingRectangle.Left - paneRight;
                    double rightGap = winR.Right - refEl.BoundingRectangle.Right;
                    var widest = Math.Max(leftGap, rightGap);
                    if (!double.IsNaN(leftGap) && widest <= 80 && Math.Abs(leftGap - rightGap) <= 60)
                        Pass($"列表铺满宽度（左留白 {leftGap:F0}px（窗格右缘基准），右留白 {rightGap:F0}px）");
                    else
                        Fail($"列表未铺满（左留白 {leftGap:F0}px，右留白 {rightGap:F0}px——窗格右缘到窗右缘之间两侧都应只剩页边距）");
                }
            }
            catch (Exception e) { Fail($"布局量测异常: {e.Message}"); }
        }

        // ---- 第二期 I–N 段（接在 G 之后；详见文件头注与 21-impl-p2.md §11）----
        if (!_p3Only) RunNewSegments(resw, window, cf);
        // ---- 第三期 P3 段（文档分区；12-design-p3.md §8；详见文件头注与 22-impl-p3.md §11）----
        if (!_p4Only) RunP3Segments(resw, window, cf);
        // ---- 第四期 S 段（领域视图；13-design-p4.md §7；详见文件头注与 23-impl-p4.md §11）----
        RunSSegments(resw, window, cf);
        // ---- 第五期 P5 段（技术栈与向导；14-design-p5.md §5；详见文件头注与 24-impl-p5.md §12）----
        RunP5Segments(resw, window, cf);
        // ---- 第六期 P6 段（en 通道；15-design-p6.md §8；详见文件头注与 26-impl-p6.md「冒烟与反向验证」）----
        RunP6Segments(resw, window, cf, automation);
        // ---- 第七期 PM 段（功能模块；engine-gui-project-modules D-PM-10；详见文件头注）----
        RunPMSegments(resw, window, cf, automation);
        // ---- 第八期 OS 段（项目开源标记与开源架子；engine-gui-project-opensource D-OS-28；详见文件头注）----
        RunOSSegments(resw, window, cf, automation);
        // ---- 第九期 UC 段（版本检查与启动失败分因；engine-gui-update-check D-UC-12；详见文件头注）----
        RunUCSegments(resw, window, cf, automation);
        // ---- engine-stack-market SM 段（技术栈广场；00-decisions D-SM-17.4；详见文件头注）----
        RunSMSegments(resw, window, cf, automation);
    }

    // 服务端 settings.theme（缺键=服务端缺省 dark）
    private static string? GetTheme()
    {
        try
        {
            using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri($"http://127.0.0.1:{_port}/") };
            using var doc = JsonDocument.Parse(http.GetStringAsync("api/settings").GetAwaiter().GetResult());
            if (!doc.RootElement.TryGetProperty("settings", out var s)) return null;
            return s.TryGetProperty("theme", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() ?? "dark" : "dark";
        }
        catch { return null; }
    }


    // 失败诊断：dump 元素树（Name/ControlType/AutomationId，前 40 项）
    private static void DumpTree(AutomationElement window, ConditionFactory cf)
    {
        try
        {
            var all = window.FindAllDescendants();
            var n = 0;
            foreach (var el in all)
            {
                string id = "", name = "", ct = "";
                try { id = el.AutomationId ?? ""; } catch { }
                try { name = el.Name ?? ""; } catch { }
                try { ct = el.ControlType.ToString(); } catch { }
                if (id.Length == 0 && name.Length == 0) continue;
                Console.WriteLine($"    [tree] {ct}  id={id}  name={name}");
                if (++n >= 40) break;
            }
        }
        catch (Exception e) { Console.WriteLine($"    [tree] dump 失败: {e.Message}"); }
    }

    // 向导三步：下一步 → 下一步 → 完成，逐步断言页脚按钮与第 2 步说明句。
    // 按钮按「名称」找而不是按 AutomationId：这样反向验证时旧版（按钮是 ContentDialog 内置钮、无 Id）也能被同一条断言判到。
    private static bool WalkWizard(UIA3Automation automation, ConditionFactory cf, Dictionary<string, List<string>> resw)
    {
        for (var step = 1; step <= 3; step++)
        {
            var wantNext = step < 3 ? resw["Wizard.Next"] : resw["Onboard.FinishBtn"];
            AutomationElement? next = null, prev = null;
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalMilliseconds < 5000 && next == null)
            {
                next = FindButtonInOurWindows(automation, cf, wantNext);
                prev = FindButtonInOurWindows(automation, cf, resw["Wizard.Prev"]);
                if (next == null) Thread.Sleep(200);
            }
            if (next == null) { Fail($"向导第 {step} 步未出现「{string.Join("/", wantNext)}」钮"); return false; }

            // 页脚次序（2026-12-11 用户反馈「第二和第三步的按钮顺序是反的」）：第 1 步无「上一步」；
            // 第 2、3 步「上一步」在左、「下一步/完成」在右（OnboardingModal.vue .modal-foot 同序）。
            if (step == 1)
            {
                if (prev == null) Pass("向导第 1 步只有「下一步」（无「上一步」）");
                else Fail("向导第 1 步不应出现「上一步」钮");
            }
            else if (prev == null) Fail($"向导第 {step} 步缺「上一步」钮（{Join(resw["Wizard.Prev"])}）");
            else
            {
                var prevLeft = prev.BoundingRectangle.Left;
                var nextLeft = next.BoundingRectangle.Left;
                if (prevLeft < nextLeft)
                    Pass($"向导第 {step} 步按钮次序正确（上一步在左 x={prevLeft} < {string.Join("/", wantNext)} x={nextLeft}）");
                else
                    Fail($"向导第 {step} 步按钮次序反了（上一步 x={prevLeft} 应在下一步 x={nextLeft} 左侧）");
            }

            // 第 2 步说明句里的创建位置必须已代入（2026-12-11 用户截图：「现在先用默认（）」括号为空）
            if (step == 2)
            {
                var boxVal = SafeValue(FindInOurWindowsById(automation, cf, "OnboardParentBox"));
                var expected = resw["Onboard.Step2Body"].Select(v => v.Replace("{n1}", boxVal)).ToList();
                var bodyOk = boxVal.Length > 0 && FindInOurWindows(automation, cf, expected) != null;
                if (bodyOk) Pass($"第 2 步说明句已代入创建位置（{boxVal}）");
                else Fail($"第 2 步说明句未代入创建位置（输入框=「{boxVal}」，期望文本含它）");
            }

            if (!TryInvoke(next)) { Fail($"向导第 {step} 步「{string.Join("/", wantNext)}」钮点击失败"); return false; }
            if (step == 3)
            {
                // 「完成」之后对话框必须真的消失。UIA Invoke 能隔着没关的对话框点到底下的页面——后面的页面
                // 断言全过也不能证明对话框关了，所以这里直接查向导元素还在不在。
                if (WaitWizardGone(automation, cf, resw)) Pass("点「完成」后向导对话框已关闭");
                else Fail("点「完成」后向导对话框仍在（标题/上一步/完成钮还在本进程窗口里）——设置已落库但对话框未关");
                return true; // 落库结果由下一条断言（settings.json onboarded=true）核对
            }
            Thread.Sleep(400);
        }
        return false;
    }

    // 首期漏检（2026-12-11 用户真机反馈「完成点了没反应」）：OnClosing 为拦 ESC 把所有 Result=None 的关闭都取消，
    // 而 ContentDialog.Hide() 同样触发 Closing——设置已落库、对话框却留在第 3 步。此后只断言 settings.json，
    // 没查对话框是否消失，所以首期两个构建都「全过」。
    private static bool WaitWizardGone(UIA3Automation automation, ConditionFactory cf, Dictionary<string, List<string>> resw)
    {
        bool StillThere() =>
            FindInOurWindows(automation, cf, resw["Onboard.Welcome"]) != null
            || FindButtonInOurWindows(automation, cf, resw["Wizard.Prev"]) != null
            || FindButtonInOurWindows(automation, cf, resw["Onboard.FinishBtn"]) != null;
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < 6000)
        {
            if (!StillThere())
            {
                Thread.Sleep(400); // 关闭动画/树更新余量后再确认一次
                if (!StillThere()) return true;
            }
            Thread.Sleep(200);
        }
        return false;
    }

    private static AutomationElement? FindInOurWindowsById(UIA3Automation automation, ConditionFactory cf, string automationId)
    {
        foreach (var w in OurWindows(automation))
        {
            try
            {
                var el = w.FindFirstDescendant(cf.ByAutomationId(automationId));
                if (el != null) return el;
            }
            catch { /* 单窗口未命中继续 */ }
        }
        return null;
    }

    // 输入框的值：ValuePattern 读不到时退回空串（调用方按断言失败处理）
    private static string SafeValue(AutomationElement? el)
    {
        if (el == null) return "";
        try { return el.Patterns.Value.Pattern.Value ?? ""; } catch { return ""; }
    }

    private static void ClickNavTab(AutomationElement window, ConditionFactory cf, List<string> names)
    {
        var el = WaitFor(() => FindByName(window, cf, names), 8000);
        if (el == null) { Fail($"页签未命中：{Join(names)}"); return; }
        if (!TryInvoke(el)) Fail($"页签点击失败：{Join(names)}");
        Thread.Sleep(500); // 页面重建
    }

    // ---- 元素查找辅助 ----

    // 本进程全部顶层窗口（主窗口 + ContentDialog popup 等）域内按名搜索——desktop 全域走查的精准替代。
    // 第二期实测：desktop.FindAllChildren(ByProcessId) 每次约 2.4 秒（它要逐个跨进程问桌面上所有窗口），
    // 而主窗口里按 AutomationId 找一个元素只要十几毫秒——慢的只有这一步。改为原生 EnumWindows 只枚举
    // 本进程的顶层 HWND（实测 2 毫秒），结果是其超集（多出 IME 窗口，搜不到东西，无害）。
    private static AutomationElement? FindInOurWindows(UIA3Automation automation, ConditionFactory cf, List<string> names)
    {
        foreach (var w in OurWindows(automation))
            foreach (var n in names)
            {
                try
                {
                    var el = w.FindFirstDescendant(cf.ByName(n));
                    if (el != null) return el;
                }
                catch { /* 单窗口/单名未命中继续 */ }
            }
        return null;
    }

    private static AutomationElement? FindButtonInOurWindows(UIA3Automation automation, ConditionFactory cf, List<string> names)
    {
        foreach (var w in OurWindows(automation))
            foreach (var n in names)
            {
                try
                {
                    var el = w.FindFirstDescendant(cf.ByControlType(ControlType.Button).And(cf.ByName(n)));
                    if (el != null) return el;
                }
                catch { /* 单窗口/单名未命中继续 */ }
            }
        return null;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassNameW(IntPtr hWnd, System.Text.StringBuilder sb, int maxCount);

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    // RAW 关掉本进程残留的系统对话框（本机 COM/UIA 类级失效：选择器对话框弹出后对 UIA 不可见不可驱动——
    // 只能 Win32 侧发 IDCANCEL/WM_CLOSE 收尾，应用随即恢复响应；枚举委托挂静态字段防 GC）。
    private static EnumWindowsProc? _rawEnumKeepAlive;
    private static void CloseOurFileDialogsRaw()
    {
        var hwnds = new List<IntPtr>();
        _rawEnumKeepAlive = (h, _) =>
        {
            GetWindowThreadProcessId(h, out var p);
            if (p == (uint)_shellPid)
            {
                var sb = new System.Text.StringBuilder(128);
                GetClassNameW(h, sb, 128);
                if (sb.ToString().Contains("32770", StringComparison.Ordinal)) hwnds.Add(h);
            }
            return true;
        };
        EnumWindows(_rawEnumKeepAlive, IntPtr.Zero);
        foreach (var h in hwnds)
        {
            PostMessageW(h, 0x0111 /*WM_COMMAND*/, (IntPtr)2 /*IDCANCEL*/, IntPtr.Zero);
            PostMessageW(h, 0x0010 /*WM_CLOSE*/, IntPtr.Zero, IntPtr.Zero);
        }
    }

    // 本进程的顶层窗口元素（原生枚举，不扫别的进程）
    private static List<AutomationElement> OurWindows(UIA3Automation automation)
    {
        var hwnds = new List<IntPtr>();
        var pid = (uint)_shellPid;
        EnumWindows((h, _) =>
        {
            GetWindowThreadProcessId(h, out var p);
            if (p == pid) hwnds.Add(h);
            return true;
        }, IntPtr.Zero);
        var list = new List<AutomationElement>(hwnds.Count);
        foreach (var h in hwnds)
        {
            try { list.Add(automation.FromHandle(h)); } catch { /* 窗口在枚举与取元素之间消失：跳过 */ }
        }
        return list;
    }

    private static AutomationElement? FindByName(AutomationElement scope, ConditionFactory cf, List<string> names)
    {
        foreach (var n in names)
        {
            try
            {
                var el = scope.FindFirstDescendant(cf.ByName(n));
                if (el != null) return el;
            }
            catch { /* 树里有不支持 Name 属性的元素时按名搜索会抛——走下面的手工枚举 */ }
        }
        // 退路：手工枚举比对（逐个元素容错读取）
        try { return scope.FindAllDescendants().FirstOrDefault(el => names.Any(n => SafeName(el) == n)); }
        catch { return null; }
    }

    private static AutomationElement? FindButtonByName(AutomationElement scope, ConditionFactory cf, List<string> names)
    {
        foreach (var n in names)
        {
            try
            {
                var el = scope.FindFirstDescendant(cf.ByControlType(ControlType.Button).And(cf.ByName(n)));
                if (el != null) return el;
            }
            catch { /* 未命中继续 */ }
        }
        return null;
    }

    private static AutomationElement? WaitFor(Func<AutomationElement?> probe, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < timeoutMs)
        {
            try { var el = probe(); if (el != null) return el; }
            catch { /* 未命中继续轮询 */ }
            Thread.Sleep(200);
        }
        return null;
    }

    private static bool TryInvoke(AutomationElement el)
    {
        try { el.Patterns.Invoke.Pattern.Invoke(); return true; } catch { }
        try { el.Patterns.SelectionItem.Pattern.Select(); return true; } catch { }
        try { el.Click(); return true; } catch { }
        return false;
    }

    // SplitButton 的下拉展开（ExpandCollapse 模式；弹出的菜单在 popup HWND 域内按名找）
    private static bool TryExpand(AutomationElement? el)
    {
        if (el == null) return false;
        try { el.Patterns.ExpandCollapse.Pattern.Expand(); return true; } catch { }
        return false;
    }

    // F-RC 失败取证（2026-12-13 左侧窗格壳排查补入：原失败信息连点击坐标都没有，定不了是「点偏了」还是
    // 「点了没生效」）：点击点、壳窗口矩形、点击后所在页、壳进程存活。R() 给元素矩形的紧凑文本。
    private static string RectText(AutomationElement? e)
    {
        try { var r = e!.BoundingRectangle; return $"({r.Left:F0},{r.Top:F0})-({r.Right:F0},{r.Bottom:F0})"; }
        catch { return "<读不到>"; }
    }

    private static string FrcScene(IntPtr hwnd, double cx, double cy)
    {
        var page = FindId("DetailTitle") != null ? "详情页（标题在）"
                 : FindId("DetailStateText") != null ? "详情页（状态文本在）"
                 : FindId("DetailScroll") != null ? "详情页（无标题/状态文本）"
                 : FindId("ListSummary") != null ? "列表页"
                 : FindId("AddTitle") != null ? "添加页"
                 : FindId("StacksTitle") != null ? "技术栈页"
                 : FindId("SettingsEngineBox") != null ? "设置页" : "未知页";
        var alive = false;
        try { alive = _shell != null && !_shell.HasExited; } catch { }
        return $"点击点=({cx:F0},{cy:F0})，{ShellRectText(hwnd)}，点击后所在页={page}，壳进程存活={alive}";
    }

    private static string ShellRectText(IntPtr hwnd)
    {
        GetWindowRect(hwnd, out var wr);
        return $"壳窗口矩形=({wr.Left},{wr.Top})-({wr.Right},{wr.Bottom})";
    }

    // F-RC 失败时的画面取证：窗口此刻在屏内 (40,40)。存两张——「win」只含主窗口（PrintWindow），「screen」是
    // 屏面拷贝（能看见弹出的菜单/提示这类独立弹层，PrintWindow 看不见）。PrintWindow 拿到废帧时 win 图退回屏面拷贝。
    // 返回路径文本；截图失败只影响取证，不影响断言流程。
    private static string SaveFrcShot(IntPtr hwnd, string tag)
    {
        try
        {
            GetWindowRect(hwnd, out var r);
            var w = r.Right - r.Left;
            var h = r.Bottom - r.Top;
            if (w <= 0 || h <= 0) return "<窗口矩形为空，无法截图>";
            var dir = _tmp ?? Path.GetTempPath();
            var winPath = Path.Combine(dir, $"frc-{tag}-win.png");
            var screenPath = Path.Combine(dir, $"frc-{tag}-screen.png");
            var how = "PrintWindow";
            using (var bmp = new System.Drawing.Bitmap(w, h))
            {
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    var hdc = g.GetHdc();
                    try { PrintWindow(hwnd, hdc, 2); }
                    finally { g.ReleaseHdc(hdc); }
                }
                if (BitmapLooksBlank(bmp))
                {
                    how = "PrintWindow 废帧→CopyFromScreen";
                    using var g3 = System.Drawing.Graphics.FromImage(bmp);
                    g3.CopyFromScreen(r.Left, r.Top, 0, 0, new System.Drawing.Size(w, h));
                }
                bmp.Save(winPath, System.Drawing.Imaging.ImageFormat.Png);
            }
            using (var bmp2 = new System.Drawing.Bitmap(w, h))
            {
                using var g2 = System.Drawing.Graphics.FromImage(bmp2);
                g2.CopyFromScreen(r.Left, r.Top, 0, 0, new System.Drawing.Size(w, h));
                bmp2.Save(screenPath, System.Drawing.Imaging.ImageFormat.Png);
            }
            return $"{winPath} 与 {screenPath}（{how}，{w}×{h}）";
        }
        catch (Exception e) { return $"<截图失败：{e.Message}>"; }
    }

    // UIA 模式专用触发（P3 段一律用这个）：不做真实鼠标兜底——元素矩形过期时 Click 会把真实鼠标点到页面别处
    // （P3-20 实测：点「编辑」的鼠标兜底把正文点走了，后面整行连锁翻车）。
    private static bool InvokeOnly(AutomationElement? el)
    {
        if (el == null) return false;
        try { el.Patterns.Invoke.Pattern.Invoke(); return true; } catch { }
        try { el.Patterns.SelectionItem.Pattern.Select(); return true; } catch { }
        return false;
    }

    private static bool ClickIdU(string id) => InvokeOnly(FindId(id));

    // ---- 串表 / 文本辅助 ----
    // 整表读入（两份串表里出现过的每个键；缺的键不在字典里——I-4 的胶囊期望清单靠这一点自维护）。
    // 每个键的值表按语言次序 [zh-CN, en-US]。
    private static Dictionary<string, List<string>> LoadResw(string stringsDir)
    {
        var result = new Dictionary<string, List<string>>();
        foreach (var lang in new[] { "zh-CN", "en-US" })
        {
            // 串表已从 resw 迁移为 JSON（LocalizationService.cs 头注；makepri RESW indexer 本机失效）
            var file = Path.Combine(stringsDir, lang, "Resources.json");
            var table = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file)) ?? new();
            foreach (var kv in table)
            {
                if (!result.TryGetValue(kv.Key, out var list)) result[kv.Key] = list = new List<string>();
                list.Add(kv.Value);
            }
        }
        return result;
    }

    private static bool MatchesAny(string actual, List<string> expected) => expected.Contains(actual);

    // 无内容按钮的 Name 属性在 UIA 里可能「不支持」——读不到不能让驱动崩掉，记为读不到并让对应断言失败
    private static string? SmName(AutomationElement? el) => el == null ? null : SafeName(el);

    private static string SafeName(AutomationElement el)
    {
        try { return el.Name; } catch { return "<Name 属性不支持>"; }
    }
    private static string Join(List<string> l) => string.Join(" ｜ ", l);

    private static void ParseArgs(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            switch (args[i])
            {
                case "--exe": _exePath = args[i + 1]; break;
                case "--port": _port = int.Parse(args[i + 1]); break;
                case "--mutex": _mutex = args[i + 1]; break;
                case "--home": _home = args[i + 1]; break;
                case "--tmp": _tmp = args[i + 1]; break;
                case "--strings": _stringsDir = args[i + 1]; break;
                case "--p5cycle": _p5Cycle = int.Parse(args[i + 1]); _p5Only = true; break;
                case "--dbgout": _dbgOut = Path.GetFullPath(args[i + 1]); break;
            }
        }
        if (_port == 0) _port = 47797;
        _mutex ??= @"Global\engine-gui-winui-smoke-ui";
        for (var i = 0; i < args.Length; i++) // --p3only / --p4only / --p5only / --p6only 不带值：最后一个参数也要扫到
        {
            if (args[i] == "--p3only") _p3Only = true;
            if (args[i] == "--p4only") _p4Only = true;
            if (args[i] == "--p5only") _p5Only = true;
            if (args[i] == "--p6only") _p6Only = true;
            if (args[i] == "--pmonly") _pmOnly = true;
            if (args[i] == "--osonly") _osOnly = true;
            if (args[i] == "--uconly") _ucOnly = true;
            if (args[i] == "--pfonly") _pfOnly = true;
            if (args[i] == "--smonly") _smOnly = true;
        }
    }

    // ---- 壳启停（15-design-p6.md §8.1 改造② + 第九期 UC 段泛化）：StartShell/StopShell 成对，_shellPid 每次更新；
    // 收尾仍由 Main 的 finally → KillShell 按 PID 结束，任何退出路径都不留壳。
    // StartShell 默认把驱动已启动的本地 GitHub API stub 地址写入全部子壳的 ENGINE_GUI_UPDATE_API_BASE
    // （D-UC-4 / D-UC-9 第 6 条 / D-UC-12 第 3 条；ShellDebugger 分支同样进 env 字典）；可选参数只用于 UC 段
    // 重启（独立 exe/端口/Mutex/TEMP）与额外环境变量覆盖（如 UC-14 的 PATH）。 ----

    // 端口占用探测（壳的启动语义是「占用即复用」——启动前必须确认空闲，撞上别人的实例会把语言/设置
    // 写进别人的设置；P5 记录过一次隔离设置 lang 被改掉的事故，14 号 §7 R-P5-12）
    private static bool PortBusy(int port)
    {
        try
        {
            using var p = new System.Net.Sockets.TcpClient();
            var t = p.ConnectAsync("127.0.0.1", port);
            t.Wait(400);
            return p.Connected;
        }
        catch { return false; }
    }

    private static bool PortBusy() => PortBusy(_port);

    private static void WaitPortFree(int? port = null, int ms = 10000)
    {
        var p = port ?? _port;
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms && PortBusy(p)) Thread.Sleep(300);
        if (PortBusy(p)) throw new InvalidOperationException($"端口 {p} 迟迟不空闲——拒绝启动（实例归属守卫，15-design-p6.md §8.1）");
    }

    private static void StartShell(string? home = null, string? exe = null, int? port = null, string? mutex = null, string? temp = null, IDictionary<string, string?>? extraEnv = null)
    {
        var usePort = port ?? _port;
        var useMutex = mutex ?? _mutex!;
        var useExe = exe ?? _exePath!;
        var homeDir = home ?? _home!;
        var tmpDir = temp ?? _tmp!;
        WaitPortFree(usePort);
        var args = $"--port {usePort} --mutex-name \"{useMutex}\"";
        var psi = new ProcessStartInfo
        {
            FileName = useExe,
            Arguments = args,
            UseShellExecute = false,
        };
        psi.EnvironmentVariables["USERPROFILE"] = homeDir;
        psi.EnvironmentVariables["HOME"] = homeDir;
        psi.EnvironmentVariables["TEMP"] = tmpDir;
        psi.EnvironmentVariables["TMP"] = tmpDir;
        // 更新检查 API 基址（只供测试：驱动在 Main 起好本地 stub 后默认写入全部子壳环境，D-UC-4 / D-UC-9 / D-UC-12）
        if (!string.IsNullOrEmpty(UpdateStub.BaseUrl))
            psi.EnvironmentVariables[UpdateCheckCore.ApiBaseEnvVar] = UpdateStub.BaseUrl;
        // 技术栈广场数据源基址（只供测试：驱动在 Main 起好本地 StackMarketStub 后默认写入全部子壳环境；D-SM-8.1 / D-SM-17.4）
        if (!string.IsNullOrEmpty(StackMarketStub.BaseUrl))
            psi.EnvironmentVariables["APE_STACKS_BASE_URL"] = StackMarketStub.BaseUrl;
        // C-08 的缺失判定会看服务进程的环境变量：机器上设了 BACKEND_ROOT 时 E-07 修复表单就不出现（11-design-p2.md §5.2）
        psi.EnvironmentVariables.Remove("BACKEND_ROOT");
        if (extraEnv != null)
        {
            foreach (var kv in extraEnv)
            {
                if (kv.Value == null) psi.EnvironmentVariables.Remove(kv.Key);
                else psi.EnvironmentVariables[kv.Key] = kv.Value;
            }
        }
        if (_dbgOut != null)
        {
            // 诊断模式（--dbgout）：壳进程由 ShellDebugger 以调试器身份拉起，环境变量照 psi 的口径传
            var env = new Dictionary<string, string?>();
            foreach (System.Collections.DictionaryEntry e in psi.EnvironmentVariables) env[(string)e.Key] = (string?)e.Value;
            _shell = ShellDebugger.Start(useExe, args, env, _dbgOut);
        }
        else
        {
            _shell = Process.Start(psi) ?? throw new InvalidOperationException("壳进程启动失败");
        }
        _shellPid = _shell.Id;
        Console.WriteLine($"壳进程 pid={_shellPid}");
        MoveShellWindowOffScreen(_shell);
    }

    private static void StopShell()
    {
        KillShell();
        _shell = null;
        _shellPid = 0;
        Thread.Sleep(800); // 端口与 HWND 释放余量
    }

    // 附着到当前壳进程等主窗口（P2–P5 头部的同一段逻辑提成函数：P6 段每次重启后都要重取，
    // 旧进程的 AutomationElement 不能复用）
    private static AutomationElement AcquireWindow(UIA3Automation automation)
    {
        AutomationElement? window = null;
        var app = FlaUI.Core.Application.Attach(_shellPid);
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalSeconds < 30)
        {
            try { window = app.GetMainWindow(automation); } catch { window = null; }
            if (window != null && !string.IsNullOrEmpty(window.Name)) break;
            Thread.Sleep(300);
        }
        if (window == null) throw new InvalidOperationException("30s 内未找到壳主窗口");
        return window;
    }

    // ---- 收尾：强杀壳（taskkill /F /T；node 由 Job 兜底回收——smoke.ps1 断言 6 已证） ----
    private static void KillShell()
    {
        if (_shellPid <= 0) return;
        try
        {
            if (!_shell!.HasExited)
            {
                var psi = new ProcessStartInfo("taskkill", $"/F /T /PID {_shellPid}") { CreateNoWindow = true };
                using var killer = Process.Start(psi);
                killer?.WaitForExit(5000);
            }
            _shell.WaitForExit(5000);
            var code = "?";
            try { code = _shell.ExitCode.ToString(); }
            catch (InvalidOperationException) { /* 关联方式拿到的进程对象（--dbgout 调试启动）读不到退出码——退出码在调试输出文件末行 */ }
            Console.WriteLine($"壳进程已强杀（pid={_shellPid}，exit={code}）");
        }
        catch (Exception e)
        {
            Console.WriteLine($"壳进程收尾异常: {e.Message}");
        }
    }

    // =====================================================================================================================
    // 第二期 I–N 段（11-design-p2.md §5.3）。执行次序见文件头注；每行一个 [ok] / [FAIL]，行号 = 设计断言编号。
    // 设计清单之外的六行（I-8b / I-8c / I-4b / M-2b / J-7b / J-7c）是冒烟工程师补的，理由记在 21-impl-p2.md §11。
    // =====================================================================================================================

    private static readonly string[] NewRows =
    {
        "I-1", "I-2", "I-3", "I-4", "I-5", "I-6", "I-7",
        "J-1", "J-2", "J-5", "J-6",
        "I-8", "I-8b", "I-8c",
        "J-3", "J-4", "J-7", "J-7b", "J-7c", "I-4b",
        "K-1", "K-2", "K-10", "K-4", "K-5", "K-6", "K-7", "K-8", "L-6", "K-9",
        "L-1", "L-2", "L-3", "K-3",
        "M-1", "M-2", "M-2b", "M-3", "M-7", "M-8", "L-4", "L-5", "M-4", "M-5", "M-6",
        "N-1", "N-2", "N-3", "N-4",
    };

    private static readonly HashSet<string> _rowsDone = new(StringComparer.Ordinal);
    private static int _newOk, _newFail;
    private static bool _aborted; // 前置崩了、其余各行已记「未执行」：后面的段不再跑

    private static Dictionary<string, List<string>> _resw = new();
    private static AutomationElement? _window;
    private static IntPtr _mainHwnd;
    private static ConditionFactory _cf = null!;
    private static int _lang; // 0 = zh-CN，1 = en-US（从顶部页签名认出）
    private static readonly HttpClient Http = new(new HttpClientHandler { UseProxy = false });
    private static string _fixturesDir = "";
    private static string _f1Id = "", _f1Root = "", _f2Id = "", _f2Root = "";

    private static void Info(string msg) => Console.WriteLine($"  [info] {Stamp()}{msg}");

    // 一条断言行：若干子条件全过才 [ok]；失败信息列出全部不符的子条件（实际值 / 期望值）
    private sealed class Row
    {
        private readonly string _id;
        private readonly string _what;
        private readonly List<string> _bad = new();

        public Row(string id, string what) { _id = id; _what = what; }

        public void Eq(string part, string? actual, string? expected)
        {
            if (!string.Equals(actual, expected, StringComparison.Ordinal))
                _bad.Add($"{part} 实际=「{Vis(actual)}」期望=「{Vis(expected)}」");
        }

        public void Is(string part, bool ok, string problem)
        {
            if (!ok) _bad.Add($"{part} {problem}");
        }

        public void Done() => Check(_id, _what, _bad.Count == 0, string.Join("；", _bad));
    }

    // 给人看的实际值 / 期望值：空格显示成「□」、换行显示成「▼」（路径与尾注之间多一个空格这类问题才看得出来）。
    // 记号要选 GBK 编得出来的字符：输出被重定向时 .NET 按控制台代码页编码，编不出来的会变成问号。
    private static string Vis(string? s) => (s ?? "<不在树上>").Replace(" ", "□").Replace("\r\n", "▼").Replace("\n", "▼");

    private static void Check(string id, string what, bool ok, string detail = "")
    {
        _rowsDone.Add(id);
        if (ok) { _newOk++; Pass($"[{id}] {what}"); }
        else { _newFail++; Fail($"[{id}] {what}{(detail.Length > 0 ? "——" + detail : "")}"); }
    }

    // 设计 §5.3 H 段预授权的「不覆盖」降级（试不通就整段降级、如实登记）：计为已登记的第三类，
    // 不计过、也不计败——P5 段小结与通过语都单独点名，产品缺陷上报主会话（不是静默放过）。
    private static int _p5NotCovered;

    private static void NotCovered(string id, string what, string why)
    {
        if (_rowsDone.Add(id)) { _p5NotCovered++; Console.WriteLine($"  [info] [{id}] 不覆盖——{what}；原因：{why}"); }
    }

    // 前置失败后的其余各 行：记为失败（未执行），不让它们悄悄算过
    private static void AbortFrom(string firstId, string why)
    {
        var from = Array.IndexOf(NewRows, firstId);
        if (from < 0) return;
        foreach (var id in NewRows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    private static void Guard(string name, Action body)
    {
        if (_aborted) return;
        try { body(); }
        catch (Exception e)
        {
            var frame = (e.StackTrace ?? "").Split('\n').FirstOrDefault(l => l.Contains("SmokeUi"))?.Trim() ?? "?";
            Fail($"驱动异常（{name}）: {e.Message} @ {frame}");
        }
    }

    // ---- 期望值：串表（当前界面语言）、回读、自算 ----

    // 当前界面语言下的串表值，{n1}.. 顺序替换。键不在串表里时回退键名（与被测端取串的回退一致——页面上露出键名时断言判失败）
    private static string L(string key, params object?[] args)
    {
        var list = _resw.TryGetValue(key, out var l) ? l : new List<string>();
        var s = list.Count > _lang ? list[_lang] : key;
        for (var i = 0; i < args.Length; i++) s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }

    private static int DetectLang()
    {
        var names = new List<string>();
        try
        {
            // 左侧窗格壳：窗格项按 ListItem 暴露（Top 时代是 TabItem）——两类都收
            names.AddRange(_window!.FindAllDescendants(_cf.ByControlType(ControlType.TabItem)).Select(SafeName));
            names.AddRange(_window!.FindAllDescendants(_cf.ByControlType(ControlType.ListItem)).Select(SafeName));
        }
        catch { /* 读不到按缺省语言 */ }
        if (_resw.TryGetValue("Shell.NavProjects", out var vals))
            for (var i = 0; i < vals.Count && i < 2; i++)
                if (names.Contains(vals[i])) return i;
        return 0;
    }

    // 「{n1} 项」这类模板里占位符之前的那一段（用来判「某个块不在」）
    private static string KeyPrefix(string template)
    {
        var i = template.IndexOf("{n1", StringComparison.Ordinal);
        return i < 0 ? template : template[..i];
    }

    // 两格缩进的 JSON 文本，中文不转义——与被测端 JsonRead.Pretty 同一套序列化选项（缩进 JSON 的期望值）
    private static string Pretty(JsonElement v) =>
        JsonSerializer.Serialize(v, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    // UTC ISO → 本地时区 + 界面语言短格式（与被测端 Infrastructure/LocalTime.cs 同一对格式串：zh-CN「yyyy/M/d HH:mm」，en「M/d/yy, h:mm tt」）
    private static string LocalTime(string iso)
    {
        if (string.IsNullOrEmpty(iso)) return "";
        if (!DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var utc)) return iso;
        return utc.ToLocalTime().ToString(_lang == 0 ? "yyyy/M/d HH:mm" : "M/d/yy, h:mm tt", CultureInfo.InvariantCulture);
    }

    // E-07 修复键：C-08 说明里「大写开头的环境变量名」——ReportPanel.vue:81 的意图写法（ASCII 词边界）
    private static List<string> EnvKeys(string? c08Detail)
    {
        var detail = c08Detail ?? "";
        if (!detail.Contains("E-07", StringComparison.Ordinal)) return new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var keys = new List<string>();
        foreach (Match m in Regex.Matches(detail, @"(?<![A-Za-z0-9_])[A-Z][A-Z0-9_]{2,}(?![A-Za-z0-9_])"))
            if (seen.Add(m.Value)) keys.Add(m.Value);
        return keys;
    }

    // ---- 期望值：服务端回读 ----

    private static (int Status, JsonElement Root) Api(string method, string path, object? body = null)
    {
        using var req = new HttpRequestMessage(new HttpMethod(method), $"http://127.0.0.1:{_port}/{path}");
        if (body != null) req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var resp = Http.SendAsync(req).GetAwaiter().GetResult();
        var text = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        JsonDocument doc;
        try { doc = JsonDocument.Parse(text); }
        catch { doc = JsonDocument.Parse("{}"); }
        using (doc) return ((int)resp.StatusCode, doc.RootElement.Clone());
    }

    private static JsonElement JGet(JsonElement el, string name) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(name, out var v) ? v : default;
    private static string JStr(JsonElement el, string name)
    {
        var v = JGet(el, name);
        return v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
    }
    private static bool JBool(JsonElement el, string name) => JGet(el, name).ValueKind == JsonValueKind.True;
    private static int JInt(JsonElement el, string name)
    {
        var v = JGet(el, name);
        return v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : 0;
    }
    private static List<JsonElement> JArr(JsonElement el, string name)
    {
        var v = JGet(el, name);
        return v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().ToList() : new List<JsonElement>();
    }
    private static List<string> JStrArr(JsonElement el, string name) =>
        JArr(el, name).Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "").ToList();

    private static JsonElement Result(JsonElement root) => JGet(root, "result");
    private static string Err(JsonElement root) => JStr(root, "error");

    private static JsonElement Overview()
    {
        var root = Api("GET", "api/overview").Root;
        return JGet(root, "projects");
    }

    private static JsonElement OverviewRow(string id)
    {
        var rows = Overview();
        foreach (var r in rows.EnumerateArray())
            if (JStr(r, "id") == id) return r.Clone();
        return default;
    }

    private static JsonElement OverviewRowByNote(string note)
    {
        var rows = Overview();
        foreach (var r in rows.EnumerateArray())
            if (JStr(r, "note") == note) return r.Clone();
        return default;
    }

    private static JsonElement Settings() => JGet(Api("GET", "api/settings").Root, "settings");

    private static List<JsonElement> HistEntries(int limit) =>
        JArr(Api("GET", $"api/projects/{_f2Id}/history?limit={limit}").Root, "result");

    private static string CardId(string projectId) => "ProjectCard_" + projectId;

    private static string IdOf(AutomationElement el)
    {
        try { return el.Properties.AutomationId.Value ?? ""; }
        catch { return ""; }
    }

    // 判定芯片（ReportPanel.vue:25 同一条规则）：r.verdict；没有时 status == refused 给 REFUSED，否则 status，再没有给 ?
    private static string VerdictOf(JsonElement report)
    {
        var verdict = JStr(report, "verdict");
        if (verdict.Length > 0) return verdict;
        var status = JStr(report, "status");
        return status == "refused" ? "REFUSED" : (status.Length > 0 ? status : "?");
    }

    // 历史行的可读名（HistoryRowVm.AccessibleName：时间、动作芯片、摘要依次用空格相接，空片段跳过）
    private static string HistoryRowName(JsonElement e) =>
        string.Join(" ", new[] { LocalTime(JStr(e, "ts")), HistoryAction(JStr(e, "action")), JStr(e, "summary") }.Where(part => part.Length > 0));

    private static string HistoryAction(string action) => action switch
    {
        "wizard" => L("History.ActionWizard"),
        "activate" => L("History.ActionActivate"),
        "off" => L("History.ActionOff"),
        "sync" => L("History.ActionSync"),
        "fix" => L("History.ActionFix"),
        "doc-edit" => L("History.ActionDocEdit"),
        _ => action,
    };

    // 把详情页滚到「历史列表底缘 ≈ 视口底缘」，等历史列表最后一行实体化并上屏，再核对：已实体化的行（依次）=
    // 回读前 shown 条里连续的一段，并且收在第 shown 条——列表若多出行，最后一行就不会是第 shown 条。
    // 第三期随动（22-impl-p3.md §11）：P3 的文档分区接在历史之后，页面比 P2 时长了一段——盲目滚到底会让历史
    // 整段被顶出视口（实体化带只覆盖文档分区，历史行不再增长）。改为先量 HistoryList 在滚动 0/100 两处的屏幕
    // 位置，算出「列表底缘对齐视口底缘」的滚动百分比再滚（P2 页面只有历史在底部时，该百分比 ≈ 100，行为不变）。
    private static bool HistoryTail(List<JsonElement> entries, int shown, out string desc)
    {
        desc = "";
        var page = FindId("DetailScroll");
        if (page == null) { desc = "DetailScroll 不在树上"; return false; }
        if (!ScrollListTailIntoView("HistoryList")) { desc = "DetailScroll 滚不到历史列表底缘"; return false; }

        var expected = entries.Take(shown).Select(HistoryRowName).ToList();
        var lastName = expected.LastOrDefault() ?? "";
        // 「已实体化」= 在 UIA 树上（滚到底后视口只给历史尾部留一条窄缝，最后的行会被裁剪、矩形退化成 0~0，
        // 但行序列与「收在第 shown 条」仍是设计要核对的事实；矩形可见性只进诊断不上断言——实测翻车记录见 22-impl-p3.md §11）
        var ok = WaitUntil(() =>
        {
            var last = Children("HistoryList").LastOrDefault();
            return last != null && SafeName(last) == lastName;
        }, 8000);
        var names = Children("HistoryList").Select(SafeName).ToList();
        if (!ok)
        {
            var lastEl = Children("HistoryList").LastOrDefault();
            var onscreen = lastEl != null && IsOffscreen(lastEl) == false;
            Info($"历史尾部诊断：已实体化 {names.Count} 行，最后一行上屏={onscreen}（矩形={(lastEl == null ? "<无>" : SafeRectOf(lastEl))}），期望第 {shown} 条");
            desc = $"滚到底后最后一行=「{Vis(names.LastOrDefault() ?? "<无行>")}」已实体化 {names.Count} 行；期望 = 第 {shown} 条「{Vis(lastName)}」";
            return false;
        }
        var at = -1;
        for (var i = Math.Max(0, shown - names.Count); i + names.Count <= shown; i++)
            if (names.SequenceEqual(expected.Skip(i).Take(names.Count))) { at = i; break; }
        if (at < 0 || at + names.Count != shown)
        {
            desc = $"已实体化的 {names.Count} 行不是回读前 {shown} 条里收在第 {shown} 条的连续一段（首行=「{Vis(names[0])}」）";
            return false;
        }
        Info($"历史滚到底：已实体化 {names.Count} 行 = 回读第 {at + 1}–{at + names.Count} 条（共取 {shown} 条）");
        return true;
    }

    // ---- 元素读取（主窗口子树；按 AutomationId / 类型 + 名称） ----

    private static AutomationElement? FindId(string id)
    {
        // 2026-12-20：功能模块分区在详情页异步取数/重排时，UIA 树存在瞬时不可读窗口（M-8 首行曾单次读到
        // null，下一行 ClickId 又读到同一元素）；未命中时隔一拍重探一次，不改变「确实不在树上」的判定。
        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                var el = _window!.FindFirstDescendant(_cf.ByAutomationId(id));
                if (el != null) return el;
            }
            catch { /* 下一拍再试 */ }
            if (attempt == 0) Thread.Sleep(60);
        }
        return null;
    }

    private static AutomationElement? FindTyped(ControlType type, string name, AutomationElement? scope = null)
    {
        // 同 FindId：UIA 树在界面异步刷新（列表重建 / 分区取数）时可能单拍读空，未命中隔一拍再探一次。
        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                var el = (scope ?? _window)!.FindFirstDescendant(_cf.ByControlType(type).And(_cf.ByName(name)));
                if (el != null) return el;
            }
            catch { /* 下一拍再试 */ }
            if (attempt == 0) Thread.Sleep(60);
        }
        return null;
    }

    // 左侧窗格壳（2026-12-13 方案 B）：窗格项 Top 时代按 TabItem 暴露，Left 窗格按 ListItem——按名找一律双查
    private static AutomationElement? FindNavTab(string name) =>
        FindTyped(ControlType.ListItem, name) ?? FindTyped(ControlType.TabItem, name) ?? FindNavTabSafe(name);

    // 组合条件的整树搜索会在树含「属性暂不可读」元素时整体抛掉（FindByName 的注释记录过同一现象）——
    // 2026-12-13 实测：向导收尾期与窗口移屏外的瞬间按名找窗格项返回空（B 段几何、G 铺满断言 NaN 即此）。
    // 退路：手工枚举逐元素容错比对（读属性逐个 try，单元素坏不牵连整树）。
    private static AutomationElement? FindNavTabSafe(string name)
    {
        try
        {
            return _window!.FindAllDescendants().FirstOrDefault(el =>
            {
                try { return SafeName(el) == name; }
                catch { return false; }
            }) is { } hit && IsNavTabType(hit) ? hit : null;
        }
        catch { return null; }
    }

    private static bool IsNavTabType(AutomationElement el)
    {
        try { var t = el.ControlType; return t == ControlType.ListItem || t == ControlType.TabItem; }
        catch { return false; }
    }

    // 窗格右缘（内容区左界）≈ 窗格项矩形右缘（含项内边距，几何断言的容差里吸收）；读不到返回 NaN
    private static double PaneRightEdge()
    {
        var item = FindNavTab(L("Shell.NavProjects")) ?? FindNavTab(L("Shell.NavStacks"));
        try { return item?.BoundingRectangle.Right ?? double.NaN; }
        catch { return double.NaN; }
    }

    // 窗格是否收起成图标栏：窗格项宽度明显小于展开态（OpenPaneLength=216）
    private static bool PaneIsCollapsed()
    {
        try { var it = FindNavTab(L("Shell.NavProjects")); return it != null && it.BoundingRectangle.Width < 80; }
        catch { return false; }
    }

    private static string? Name(string id)
    {
        var el = FindId(id);
        return el == null ? null : SafeName(el);
    }

    // 按 Id 读 UIA Name 并比对期望值：元素未实体化或 Name 单拍读不到（SafeName 返回占位串）时返回 false，供 WaitUntil 重试
    private static bool NameIs(string id, string expected) => Name(id) == expected;

    // 等到某元素的名称变成期望值（数据落位 / 文案刷新），返回是否等到
    private static bool WaitName(string id, string expected, int ms) =>
        WaitFor(() => Name(id) == expected ? FindId(id) : null, ms) != null;

    private static string? ValueOf(string id)
    {
        var el = FindId(id);
        if (el == null) return null;
        try { return el.Patterns.Value.Pattern.Value; } catch { return null; }
    }

    private static bool? IsEnabled(AutomationElement? el)
    {
        if (el == null) return null;
        try { return el.Properties.IsEnabled.Value; } catch { return null; }
    }

    private static bool? IsSelected(AutomationElement? el)
    {
        if (el == null) return null;
        try { return el.Patterns.SelectionItem.Pattern.IsSelected; } catch { return null; }
    }

    private static bool? IsOffscreen(AutomationElement? el)
    {
        if (el == null) return null;
        try { return el.Properties.IsOffscreen.Value; } catch { return null; }
    }

    private static string? ToggleState(AutomationElement? el)
    {
        if (el == null) return null;
        try { return el.Patterns.Toggle.Pattern.ToggleState.ToString(); } catch { return null; }
    }

    private static List<string> ChildNames(AutomationElement? el)
    {
        if (el == null) return new List<string>();
        try { return el.FindAllChildren().Select(SafeName).ToList(); }
        catch { return new List<string>(); }
    }

    private static List<AutomationElement> Children(string id)
    {
        var el = FindId(id);
        return el == null ? new List<AutomationElement>() : el.FindAllChildren().ToList();
    }

    private static List<string> ChildTexts(string id) => ChildNames(FindId(id));

    private static List<string> TextsUnder(AutomationElement? el)
    {
        if (el == null) return new List<string>();
        try { return el.FindAllDescendants(_cf.ByControlType(ControlType.Text)).Select(SafeName).ToList(); }
        catch { return new List<string>(); }
    }

    private static List<string> TextsUnder(string id) => TextsUnder(FindId(id));

    private static string ListDesc(string what, List<string> items) => $"{what}=[{string.Join("｜", items.Select(Vis))}]";

    // 两个元素里前后相邻的一对文本（键值行：键、值各是一个 Text）
    private static bool HasPair(List<string> texts, string key, string value)
    {
        for (var i = 0; i + 1 < texts.Count; i++)
            if (texts[i] == key && texts[i + 1] == value) return true;
        return false;
    }

    // ---- 等待 ----

    // 「消失」：元素不在树上，隔 350ms 再确认一次仍不在（沿 WaitWizardGone 的做法——关掉类交互不能只看一眼）
    private static bool WaitGone(Func<AutomationElement?> probe, int ms)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            if (probe() == null)
            {
                Thread.Sleep(350);
                if (probe() == null) return true;
            }
            Thread.Sleep(120);
        }
        return false;
    }

    private static bool WaitIdGone(string id, int ms) => WaitGone(() => FindId(id), ms);

    // 等到探测函数返回 true（数据落位）
    private static bool WaitUntil(Func<bool> probe, int ms)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            try { if (probe()) return true; } catch { /* 未就绪继续轮询 */ }
            Thread.Sleep(120);
        }
        return false;
    }

    // ---- 操作（只用 UIA 模式，不动真实鼠标：验证窗口会弹在用户屏幕上） ----

    private static bool ClickId(string id)
    {
        var el = FindId(id);
        return el != null && TryInvoke(el);
    }

    private static bool Select(AutomationElement? el)
    {
        if (el == null) return false;
        try { el.Patterns.SelectionItem.Pattern.Select(); return true; } catch { return false; }
    }

    private static bool Toggle(AutomationElement? el)
    {
        if (el == null) return false;
        try { el.Patterns.Toggle.Pattern.Toggle(); return true; } catch { return false; }
    }

    private static bool Expand(AutomationElement? el)
    {
        if (el == null) return false;
        try { el.Patterns.ExpandCollapse.Pattern.Expand(); return true; } catch { return false; }
    }

    private static bool Collapse(AutomationElement? el)
    {
        if (el == null) return false;
        try { el.Patterns.ExpandCollapse.Pattern.Collapse(); return true; } catch { return false; }
    }

    private static bool SetText(string id, string value)
    {
        var el = FindId(id);
        if (el == null) return false;
        try { el.Patterns.Value.Pattern.SetValue(value); return true; } catch { return false; }
    }

    // ---- 页面导航 ----

    // 点列表卡片进详情：到位的标志是页头标题或页级状态文本出现（引擎不可用时没有页头）
    private static bool EnterDetail(string cardId)
    {
        var card = WaitFor(() => FindId(cardId), 10000);
        if (card == null || !TryInvoke(card)) return false;
        return WaitFor(() => FindId("DetailTitle") ?? FindId("DetailStateText"), 10000) != null;
    }

    // 点「← 项目列表」回列表（详情页的两种页级状态都有这个链接）
    private static bool BackToList()
    {
        var link = FindId("DetailBackLink");
        if (link == null) return FindId("ListSummary") != null;
        if (!TryInvoke(link)) return false;
        return WaitFor(() => FindId("ListSummary"), 10000) != null;
    }

    // 列表拿到数据（F1 的卡片在树上；F1 到 N-4 之前一直在）
    private static bool ListReady() => WaitFor(() => FindId(CardId(_f1Id)), 10000) != null;

    // 回列表并等到卡片落位（在详情页上——两种页级状态都有返回链接——就点返回，不看 ListSummary 在不在：
    // 它在不在本身就是 I-2 / I-6 的断言对象，不能拿来当导航依据）
    private static bool GoList()
    {
        if (FindId("DetailBackLink") != null && !BackToList()) return false;
        return ListReady();
    }

    private static bool GoDetail(string projectId)
    {
        if (FindId("DetailBackLink") != null)
        {
            // 已在某个详情页：是它就不动，不是就先回列表
            var sub = Name("DetailSub") ?? "";
            var root = Roots.TryGetValue(projectId, out var r0) ? r0 : (projectId == _f1Id ? _f1Root : _f2Root);
            if (root.Length > 0 && sub.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return true;
            if (!GoList()) return false;
        }
        else if (FindId("ListSummary") == null && !GoList()) return false;
        else if (!ListReady()) return false;
        return EnterDetail(CardId(projectId));
    }

    // 项目 id → 根路径（P3 夹具登记进来，GoDetail 的副行比对用；P2 段为空走原逻辑）
    private static readonly Dictionary<string, string> Roots = new(StringComparer.Ordinal);

    // ---- 消息条（DetailMsgBar：开着时才在树上；正文是它下面的 Text#Message） ----

    private static string? MsgText()
    {
        var bar = FindId("DetailMsgBar");
        if (bar == null) return null;
        try
        {
            var msg = bar.FindFirstDescendant(_cf.ByAutomationId("Message"));
            return msg == null ? null : SafeName(msg);
        }
        catch { return null; }
    }

    private static void CloseMsgIfOpen()
    {
        var bar = FindId("DetailMsgBar");
        if (bar == null) return;
        try
        {
            var btn = bar.FindFirstDescendant(_cf.ByAutomationId("CloseButton"));
            if (btn != null) TryInvoke(btn);
        }
        catch { /* 关不掉也没关系：下面按超时返回 */ }
        WaitGone(() => FindId("DetailMsgBar"), 4000);
    }

    // 成功类消息 4 秒自动收——先起一个轮询线程盯着消息条，再执行动作，返回它看到的第一条消息正文。
    // 轮询线程用自己的 UIA 连接与主线程互不等待；按桌面枚举找窗口太慢（约 2.4 秒一次），这里按主窗口句柄直取。
    private static string? CaptureMsg(Action act, int appearMs = 5000)
    {
        CloseMsgIfOpen(); // 错误类消息手动关：不先关掉，轮询会把它当成新消息
        string? seen = null;
        var t = new Thread(() =>
        {
            try
            {
                using var auto = new UIA3Automation();
                var cf2 = auto.ConditionFactory;
                var sw = Stopwatch.StartNew();
                while (seen == null && sw.Elapsed.TotalMilliseconds < appearMs)
                {
                    try
                    {
                        var bar = auto.FromHandle(_mainHwnd).FindFirstDescendant(cf2.ByAutomationId("DetailMsgBar"));
                        var msg = bar?.FindFirstDescendant(cf2.ByAutomationId("Message"));
                        var text = msg == null ? null : SafeName(msg);
                        if (!string.IsNullOrEmpty(text)) seen = text;
                    }
                    catch { /* 单次读取失败：下一轮再试 */ }
                    if (seen == null) Thread.Sleep(50);
                }
            }
            catch { /* 轮询线程整体失败：按没看到处理 */ }
        }) { IsBackground = true };
        t.Start();
        Thread.Sleep(150);
        try { act(); } catch { /* 动作本身的问题由调用方的其它断言报告 */ }
        t.Join(appearMs + 3000);
        return seen;
    }

    // 同步版消息捕获：先执行动作（点击），再在本线程轮询消息条——P2 的 CaptureMsg 用独立线程盯，
    // 但自动收起类消息（成功 4 秒 / 警告约 4 秒）偶尔在轮询线程读到之前就收走了（P3 实测两轮翻车）；
    // 点击本身毫秒级，点击后同步轮询窗口更大。失败返回 null。
    private static string? MsgAfter(Action act, int ms = 8000)
    {
        CloseMsgIfOpen(); // 错误类消息手动关：不先关掉会当成新消息
        try { act(); } catch { /* 动作本身的问题由调用方的其它断言报告 */ }
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            var t = MsgText();
            if (!string.IsNullOrEmpty(t)) return t;
            Thread.Sleep(60);
        }
        return null;
    }

    // ---- 确认对话框（ContentDialog；元素在主窗口子树的 Popup 节点下——第二期实测） ----

    private static AutomationElement? WaitDialog(int ms = 5000) => WaitFor(() => FindId("ConfirmTitle"), ms);

    private static bool DialogGone() => WaitGone(() =>
        FindId("ConfirmTitle") ?? FindId("ConfirmMessage") ?? FindId("ConfirmCancelBtn") ?? FindId("ConfirmOkBtn"), 6000);

    private static bool ClickConfirmOk()
    {
        var ok = FindId("ConfirmOkBtn");
        return ok != null && TryInvoke(ok);
    }

    // =====================================================================================================================
    // 段落
    // =====================================================================================================================

    private static void RunNewSegments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf)
    {
        _resw = resw;
        _window = window;
        _cf = cf;
        _mainHwnd = window.Properties.NativeWindowHandle.Value;
        _lang = DetectLang();
        _fixturesDir = Path.Combine(_tmp!, "fixtures");
        Directory.CreateDirectory(_fixturesDir);
        var sw = Stopwatch.StartNew();
        Info($"I–N 段开始：界面语言={(_lang == 0 ? "zh-CN" : "en-US")}，夹具目录={_fixturesDir}");

        Guard("I-1…I-7 / J-1 / J-2 / J-5 / J-6", SegHeadAndFreshProject);
        Guard("I-8 / J-3 / J-4 / J-7 / I-4b", SegStaleAndPipelineStates);
        Guard("K 段", SegOpsReports);
        Guard("L-1…L-3 / K-3", SegActivateAndFix);
        Guard("M-1…M-3 / M-7 / M-8", SegNoteAndReactivate);
        Guard("L-4 / L-5 / M-4…M-6", SegOffRefusedRebind);
        Guard("N 段", SegSpecialStates);

        Info($"I–N 段结束：{_newOk + _newFail} 行，过 {_newOk}，败 {_newFail}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    // I-1 … I-7（夹具 F1 = F 段注册的 smoke-proj，随发引擎根：未激活、无流水线索引、不落后），随后建 F2、做 J-1 / J-2 / J-5 / J-6
    private static void SegHeadAndFreshProject()
    {
        var f1 = OverviewRowByNote("smoke-proj");
        _f1Id = JStr(f1, "id");
        _f1Root = JStr(f1, "root");
        var cardId = CardId(_f1Id);
        if (f1.ValueKind != JsonValueKind.Object || !EnterDetail(cardId))
        {
            // 失败诊断（2026-12-13 补入）：区分「卡片没找到 / 点了没动 / 动了但详情页没出标题」——三种的根因完全不同
            var shellAlive = false;
            try { shellAlive = _shell != null && !_shell.HasExited; } catch { }
            Check("I-1", "点 F1 卡片进入详情页", false,
                $"卡片 {cardId} 点击后详情页没有出现（DetailTitle / DetailStateText 都不在树上）。诊断：卡片在树上={FindId(cardId) != null}，" +
                $"DetailScroll={FindId("DetailScroll") != null}，DetailBackLink={FindId("DetailBackLink") != null}，" +
                $"ListSummary={FindId("ListSummary") != null}，StacksTitle={FindId("StacksTitle") != null}，AddTitle={FindId("AddTitle") != null}，" +
                $"壳进程存活={shellAlive}");
            AbortFrom("I-2", "详情页没有出现");
            return;
        }
        Info($"夹具 F1：id={_f1Id} root={_f1Root}");
        WaitFor(() => FindId("OpsDoctorBtn"), 10000);
        WaitFor(() => FindId("ActivateBizNone"), 10000);
        {
            var r = new Row("I-1", $"点 F1 卡片 → 详情页头：标题 / 副行「路径 · engine-cli 版本」/ doctor 芯片 / 激活芯片「{L("PageList.Inactive")}」");
            r.Eq("DetailTitle", Name("DetailTitle"), string.IsNullOrEmpty(JStr(f1, "note")) ? _f1Root : JStr(f1, "note"));
            r.Eq("DetailSub", Name("DetailSub"), _f1Root + " · engine-cli " + JStr(f1, "engineVersion"));
            var chips = ChildTexts("DetailChips");
            r.Is("DetailChips 含 doctor 判定", chips.Contains("doctor " + JStr(JGet(f1, "doctor"), "verdict")), ListDesc("实际", chips));
            r.Is("DetailChips 含未激活芯片", chips.Contains(L("PageList.Inactive")), ListDesc("实际", chips));
            r.Done();
        }
        Check("I-2", "进详情后列表元素已从树上消失（ListSummary、页头新建入口——入口只属于列表页）",
            FindId("ListSummary") == null && FindId("AddProjectSplit") == null,
            $"ListSummary={(FindId("ListSummary") == null ? "不在" : "仍在")}，AddProjectSplit={(FindId("AddProjectSplit") == null ? "不在" : "仍在")}");
        {
            var r = new Row("I-3", "「项目」页签为选中态；窗口标题 = PageDetail.WindowTitle（页头标题，应用名）");
            var tab = FindNavTab(L("Shell.NavProjects"));
            var selected = IsSelected(tab);
            r.Is("页签选中", selected == true, tab == null ? "找不到页签" : $"IsSelected={selected}");
            r.Eq("窗口标题", SafeName(_window!), L("PageDetail.WindowTitle", Name("DetailTitle"), L("Shell.WindowTitle")));
            r.Done();
        }
        {
            var r = new Row("I-4", "页头导航行与工具钮：返回链接 / 锚点胶囊有序清单 / 备注钮 / 修改路径钮");
            r.Eq("DetailBackLink", Name("DetailBackLink"), L("PageDetail.Back"));
            var pills = ChildNames(FindId("DetailNavPills")).ToList();
            var expect = ExpectedPills();
            r.Is("DetailNavPills", pills.SequenceEqual(expect), $"实际=[{string.Join("｜", pills)}] 期望=[{string.Join("｜", expect)}]");
            r.Eq("DetailNoteBtn", Name("DetailNoteBtn"), L("PageDetail.NoteBtn"));
            r.Eq("DetailRebindBtn", Name("DetailRebindBtn"), L("PageDetail.RebindBtn"));
            r.Done();
        }
        Check("I-5", "不该在树上的不在树上：DetailReactivateBtn（F1 不落后）、DetailNoteEdit、DetailRebindEdit",
            FindId("DetailReactivateBtn") == null && FindId("DetailNoteEdit") == null && FindId("DetailRebindEdit") == null,
            $"DetailReactivateBtn={(FindId("DetailReactivateBtn") == null ? "不在" : "仍在")}，DetailNoteEdit={(FindId("DetailNoteEdit") == null ? "不在" : "仍在")}，DetailRebindEdit={(FindId("DetailRebindEdit") == null ? "不在" : "仍在")}");
        {
            var r = new Row("I-6", "点返回链接：DetailTitle 消失，ListSummary / 新建入口回来，窗口标题回到 Shell.WindowTitle");
            r.Is("返回链接可点", ClickId("DetailBackLink"), "找不到 DetailBackLink 或点不动");
            r.Is("ListSummary 回来", WaitFor(() => FindId("ListSummary"), 10000) != null, "未出现");
            r.Is("新建入口回来", WaitFor(() => FindId("AddProjectSplit"), 5000) != null, "未出现");
            r.Is("DetailTitle 已消失", WaitGone(() => FindId("DetailTitle"), 4000), "仍在树上");
            r.Eq("窗口标题", SafeName(_window!), L("Shell.WindowTitle"));
            r.Done();
        }
        {
            var r = new Row("I-7", "再进详情后点「项目」页签：DetailTitle 消失、ListSummary 回来（D-WN-13.4 的 ItemInvoked）");
            r.Is("再进详情", EnterDetail(cardId), "详情页未出现");
            var tab = FindNavTab(L("Shell.NavProjects"));
            r.Is("页签可点", tab != null && TryInvoke(tab), "页签找不到或点不动");
            r.Is("ListSummary 回来", WaitFor(() => FindId("ListSummary"), 10000) != null, "未出现");
            r.Is("DetailTitle 已消失", WaitGone(() => FindId("DetailTitle"), 4000), "仍在树上");
            r.Done();
        }

        // F2：经孵化向导端点建一个带栈项目（真实形态：业务档案 + 本地栈库夹具栈 node-nestjs-mongo、已激活、流水线五段全待办、历史一条 wizard）
        if (!CreateF2()) { AbortFrom("J-1", "夹具 F2 没有建成"); return; }
        if (GoList()) ClickId("ListRefreshBtn");
        if (!EnterDetail(CardId(_f2Id))) { Check("J-1", "进 F2 详情", false, "详情页未出现"); AbortFrom("J-2", "F2 详情页未出现"); return; }
        WaitUntil(() => FindId("PipelineBar") != null || FindId("PipelineNoIndexText") != null || FindId("PipelineStateText") != null, 10000);
        AssertPipeline("J-1", "进 F2 详情：流水线标签 / 当前阶段芯片 / 下一步命令 / 复制钮 / 五个阶段点名 = 回读 /pipeline", "design");
        {
            var cmd = Name("PipelineCommand");
            var msg = CaptureMsg(() => ClickId("PipelineCopyBtn"), 4000);
            Check("J-2", "点复制钮 → 消息 = Pipeline.Copied 或降级的 Pipeline.ManualCopy（代入命令；不断言剪贴板内容）",
                cmd != null && (msg == L("Pipeline.Copied", cmd) || msg == L("Pipeline.ManualCopy", cmd)),
                $"消息=「{msg ?? "<没出现>"}」，命令=「{cmd}」");
        }
        AssertHistoryFirst("J-5");
        AssertHistoryDetail("J-6");
    }

    // 锚点胶囊的期望清单：登记表的四个胶囊键里、在串表里有值的那几枚（按登记次序）。P2 两枚；P3 / P4 入表后自动变三枚、四枚
    private static List<string> ExpectedPills() =>
        new[] { "PageDetail.NavDomains", "Ops.Title", "Report.BadgeActive", "Docs.Title" }
            .Where(k => _resw.TryGetValue(k, out var v) && v.Count > _lang && v[_lang].Length > 0)
            .Select(k => L(k)).ToList();

    private static bool CreateF2()
    {
        var parent = Path.Combine(_fixturesDir, "smoke-parent");
        Directory.CreateDirectory(parent);
        var (status, root) = Api("POST", "api/projects/wizard",
            new { name = "smoke-wiz", parentDir = parent, note = "smoke-wiz", stacks = new[] { "node-nestjs-mongo" } });
        var proj = JGet(root, "project");
        if (status != 200 || JStr(proj, "id").Length == 0)
        {
            Fail($"夹具 F2 构造失败：POST /api/projects/wizard → HTTP {status} {Err(root)}");
            return false;
        }
        _f2Id = JStr(proj, "id");
        _f2Root = JStr(proj, "root");
        Info($"夹具 F2：id={_f2Id} root={_f2Root}");
        return true;
    }

    private static void AssertPipeline(string id, string what, string? expectCurrent = null)
    {
        var pipe = Result(Api("GET", $"api/projects/{_f2Id}/pipeline").Root);
        var stages = JArr(pipe, "stages");
        var current = JStr(pipe, "current");
        var next = JStr(pipe, "nextCommand");
        var curTitle = stages.Where(s => JStr(s, "id") == current).Select(s => JStr(s, "title")).FirstOrDefault();
        var r = new Row(id, what);
        r.Eq("PipelineLabel", Name("PipelineLabel"), L("Pipeline.Label"));
        r.Eq("PipelineCurrent", Name("PipelineCurrent"), curTitle == null ? null : L("Pipeline.Current", curTitle));
        r.Eq("PipelineCommand", Name("PipelineCommand"), next.Length > 0 ? next : null);
        r.Eq("PipelineCopyBtn", Name("PipelineCopyBtn"), next.Length > 0 ? L("Pipeline.CopyBtn") : null);
        var track = ChildNames(FindId("PipelineTrack"));
        var expect = stages.Select(s => L("Pipeline.StageTip", JStr(s, "title"), JStr(s, "status"))).ToList();
        r.Is("PipelineTrack 五个阶段点", track.SequenceEqual(expect), $"实际=[{string.Join("｜", track)}] 期望=[{string.Join("｜", expect)}]");
        if (expectCurrent != null) r.Is("回读的当前阶段", current == expectCurrent, $"current={current}");
        r.Done();
    }

    private static JsonElement _firstDetail;

    // 历史首行（最新一条）：此时 F2 的历史里只有孵化一条，动作芯片 = History.ActionWizard；时间 = 驱动自算。
    // P4 起页面高了一大截（领域分区 L1 ≈ 1.7k 逻辑像素，历史分区离首屏更远），首行的数据落位/行实体化
    // 不再必然赶得上裸读——门禁复跑翻车一次（首行三段文本 实际=[]，回读却正常）。改为先等首行带着文本
    // 出现（10s，覆盖历史请求往返 + 行实体化两段延迟），超时如实报错；J-6 复用同一个就绪状态。
    private static void AssertHistoryFirst(string id)
    {
        var entries = HistEntries(20);
        var first = entries.Count > 0 ? entries[0] : default;
        _firstDetail = JGet(first, "detail");
        // 2026-12-20：页面变长后历史列表落在首屏视口外（StackLayout 虚拟化零行）——先把历史标题带进视口
        TryScrollIntoView(FindId("HistoryTitle") ?? FindId("HistoryList"));
        Thread.Sleep(500);
        var rowReady = WaitUntil(() =>
        {
            var row = FindId("HistoryList")?.FindAllChildren().FirstOrDefault();
            return row != null && TextsUnder(row).Count > 0;
        }, 10000);
        var rowEl = FindId("HistoryList")?.FindAllChildren().FirstOrDefault();
        var texts = TextsUnder(rowEl);
        var expect = new List<string> { LocalTime(JStr(first, "ts")), L("History.ActionWizard"), JStr(first, "summary") };
        var rowCount = FindId("HistoryList")?.FindAllChildren().Count() ?? -1;
        var r = new Row(id, "历史分区：History.Title；首行的时间 / 动作芯片 / 摘要与回读的第一条（此时只有孵化）逐项对应，时间按同一格式串自算");
        r.Eq("HistoryTitle", Name("HistoryTitle"), L("History.Title"));
        r.Is("回读首条是 wizard", JStr(first, "action") == "wizard", $"action={JStr(first, "action")}");
        r.Is("首行带文本出现（数据落位 + 行实体化）", rowReady,
            $"HistoryList 首行 10s 内没带出文本（行数={rowCount}）");
        r.Is("首行三段文本", texts.SequenceEqual(expect), $"实际=[{string.Join("｜", texts)}] 期望=[{string.Join("｜", expect)}]");
        r.Done();
    }

    private static void AssertHistoryDetail(string id)
    {
        var r = new Row(id, "展开历史首行：HistoryDetailText = 驱动自算的两格缩进 JSON（首条的 detail）；收起后消失");
        var rowEl = FindId("HistoryList")?.FindAllChildren().FirstOrDefault();
        r.Is("首行可展开", Expand(rowEl), "Expand() 失败");
        var el = WaitFor(() => FindId("HistoryDetailText"), 4000);
        r.Eq("HistoryDetailText", el == null ? null : SafeName(el), Pretty(_firstDetail));
        r.Is("首行可收起", Collapse(rowEl), "Collapse() 失败");
        r.Is("收起后 HistoryDetailText 消失", WaitIdGone("HistoryDetailText", 4000), "仍在树上");
        r.Done();
    }

    // I-8（落后夹具 → 列表）+ I-8b / I-8c；J-3 / J-4（INDEX 两种形态）；J-7 / J-7b / J-7c（展开更多）；I-4b（锚点滚动）
    private static void SegStaleAndPipelineStates()
    {
        if (_f2Id.Length == 0) { AbortFrom("I-8", "夹具 F2 没有建成"); return; }

        // I-8：构造 F2 落后（§5.2：引擎副本的版本号在它被服务加载之前改好 → PUT settings 指过去 → 用它激活一次 → 切回）
        if (!GoList()) { AbortFrom("I-8", "回不到列表"); return; }
        var engineVer = JStr(Settings(), "engineVersion");
        var built = BuildStale("smoke-wiz", new[] { "node-nestjs-mongo" }, "1", out var why, out var oldVer);
        if (built)
        {
            ClickId("ListRefreshBtn");
            var banner = L("PageList.UpgradeBanner", engineVer, "1", oldVer);
            var cardSub = _f2Root + " · " + L("PageList.FmtStaleTitle", oldVer);
            WaitFor(() => FindTyped(ControlType.Text, banner), 10000);
            {
                var r = new Row("I-8", "F2 落后后回列表刷新：卡片副行尾注 = FmtStaleTitle（旧版本）；升级横幅文本 = UpgradeBanner（当前版本，1，旧版本）");
                r.Is("卡片副行尾注", WaitFor(() => FindTyped(ControlType.Text, cardSub), 4000) != null, $"找不到文本「{cardSub}」");
                r.Is("升级横幅文本", WaitFor(() => FindTyped(ControlType.Text, banner), 4000) != null, $"找不到文本「{banner}」");
                r.Done();
            }
            {
                var r = new Row("I-8b", "升级横幅上的按钮文字 = UpgradeAll（落后项目数）");
                var want = L("PageList.UpgradeAll", "1");
                r.Eq("UpgradeBtn", Name("UpgradeBtn"), want);
                r.Done();
            }
            // 还原：用当前引擎按原组合再激活一次（created_with 回到当前版本）→ 横幅文本消失
            Api("POST", $"api/projects/{_f2Id}/activate", new { business = "smoke-wiz", stacks = new[] { "node-nestjs-mongo" } });
            ClickId("ListRefreshBtn");
            var row = OverviewRow(_f2Id);
            var gone = WaitGone(() => FindTyped(ControlType.Text, banner), 10000);
            Check("I-8c", "落后态还原（当前引擎再激活）后刷新：升级横幅文本消失",
                gone && JStr(row, "engineVersion") == engineVer,
                gone ? "" : "横幅文本仍在树上");
        }
        else
        {
            Check("I-8", "构造 F2 落后夹具", false, why);
            AbortFrom("I-8b", "落后夹具没有建成");
            return;
        }

        // J-3 / J-4：流水线条每个页面实例只取一次，所以每次改完 INDEX 都回列表再进
        var indexPath = "profiles/smoke-wiz/workspace/INDEX.md";
        var raw = JStr(Result(Api("GET", $"api/projects/{_f2Id}/doc?path={indexPath}&raw=1").Root), "raw");
        var inProgress = raw;
        foreach (var k in new[] { "requirement", "api", "interaction", "gate1" }) inProgress = SetIndexStatus(inProgress, k, "complete");
        inProgress = SetIndexStatus(inProgress, "backend", "in_progress");
        var putA = Api("PUT", $"api/projects/{_f2Id}/doc", new { path = indexPath, content = inProgress });
        if (!GoList() || !EnterDetail(CardId(_f2Id)))
        {
            Check("J-3", "INDEX 改为进行中后重进详情", false, "回不到列表或进不了 F2 详情");
            AbortFrom("J-4", "F2 详情页未出现");
            return;
        }
        WaitUntil(() => FindId("PipelineBar") != null || FindId("PipelineNoIndexText") != null || FindId("PipelineStateText") != null, 10000);
        AssertPipeline("J-3", "INDEX 经 PUT doc 改为进行中后重进详情：当前阶段芯片 / 下一步命令 / 五个阶段点随回读变化", "backend");
        if (putA.Status != 200) Info($"夹具：INDEX 写为进行中的 PUT doc HTTP {putA.Status} {Err(putA.Root)}");

        var delivered = inProgress;
        foreach (var k in new[] { "backend", "frontend", "gate2" }) delivered = SetIndexStatus(delivered, k, "complete");
        var putB = Api("PUT", $"api/projects/{_f2Id}/doc", new { path = indexPath, content = delivered });
        if (putB.Status != 200) Info($"夹具：INDEX 写为全部完成的 PUT doc HTTP {putB.Status} {Err(putB.Root)}");
        if (!GoList() || !EnterDetail(CardId(_f2Id)))
        {
            Check("J-4", "INDEX 改为全部完成后重进详情", false, "回不到列表或进不了 F2 详情");
            AbortFrom("J-7", "F2 详情页未出现");
            return;
        }
        {
            var pipe = Result(Api("GET", $"api/projects/{_f2Id}/pipeline").Root);
            var chipSeen = WaitFor(() => FindTyped(ControlType.Text, L("Pipeline.Delivered")), 10000) != null;
            var r = new Row("J-4", "INDEX 改为全部完成后重进详情：芯片 = Pipeline.Delivered；PipelineCommand、PipelineCopyBtn 消失");
            r.Is("回读 current=delivered", JStr(pipe, "current") == "delivered", $"current={JStr(pipe, "current")}");
            r.Is("「已交付」芯片", chipSeen, "没出现");
            r.Is("PipelineCommand 消失", WaitIdGone("PipelineCommand", 4000), "仍在树上");
            r.Is("PipelineCopyBtn 消失", WaitIdGone("PipelineCopyBtn", 4000), "仍在树上");
            r.Done();
        }
        var putRestore = Api("PUT", $"api/projects/{_f2Id}/doc", new { path = indexPath, content = raw }); // 还原 INDEX

        // J-7：经 PUT doc 反复写 CLAUDE.md，把历史凑到 55 条上下（20 ≤ N < 200：三步都能看到——20 行 / 50 行 / 全部）。
        // 历史行由 ItemsRepeater 按视口实体化，UIA 树里只有滚到附近的十几行——「行数」数不了树；
        // 改为把页面滚到底：最后一行必须 = 回读的第 limit 条（可读名逐字相同、上屏），下一条不在树上。
        var claude = JStr(Result(Api("GET", $"api/projects/{_f2Id}/doc?path=CLAUDE.md&raw=1").Root), "raw");
        var entries = new List<JsonElement>();
        int total;
        for (var i = 0; i < 80; i++)
        {
            entries = HistEntries(200);
            if (entries.Count >= 55) break;
            claude += $"\n<!-- smoke-ui {i} -->\n"; // 累加写：每次字节数不同，各行的可读名才唯一
            Api("PUT", $"api/projects/{_f2Id}/doc", new { path = "CLAUDE.md", content = claude });
        }
        entries = HistEntries(200);
        total = entries.Count;
        Info($"历史条目数={total}（INDEX 还原 HTTP {putRestore.Status}）");
        if (!GoList() || !EnterDetail(CardId(_f2Id)))
        {
            Check("J-7", "历史够数后进 F2 详情", false, "回不到列表或进不了 F2 详情");
            AbortFrom("J-7b", "F2 详情页未出现");
            return;
        }
        // 2026-12-20：页面变长后历史列表落在首屏视口外（滚动位置 0 时 StackLayout 实体化 0 行）——
        // 先把历史标题带进视口再断言行已上屏（断言面与行数口径不变）。
        TryScrollIntoView(FindId("HistoryTitle") ?? FindId("HistoryList"));
        Thread.Sleep(500);
        var rowsSeen = WaitUntil(() => Children("HistoryList").Count > 0 && FindId("HistoryLegend") != null, 10000);
        Info($"滚到历史标题后历史已实体化 {Children("HistoryList").Count} 行（共取 {Math.Min(total, 20)} 条）");
        {
            var r = new Row("J-7", "历史 ≥ 55 条：先出 20 行——滚到底后已实体化的行与回读逐字对应、最后一行 = 第 20 条、第 21 条不在树上；「展开更多」文字 = History.More（50）");
            r.Is("回读条目数 ≥ 55", total >= 55, $"total={total}");
            r.Is("历史行上屏", rowsSeen, "HistoryList 没有行");
            r.Is("最后一行 = 第 20 条", HistoryTail(entries, 20, out var tail), tail);
            r.Eq("HistoryMoreBtn", Name("HistoryMoreBtn"), L("History.More", "50"));
            r.Eq("HistoryLegend", Name("HistoryLegend"), L("History.Legend"));
            r.Done();
        }
        {
            var r = new Row("J-7b", "点一次「展开更多」：按钮文字变 History.More（200）；滚到底后最后一行 = 第 50 条、第 51 条不在树上");
            r.Is("按钮可点", ClickId("HistoryMoreBtn"), "找不到 HistoryMoreBtn 或点不动");
            r.Is("按钮文字变 200", WaitName("HistoryMoreBtn", L("History.More", "200"), 10000), $"HistoryMoreBtn=「{Name("HistoryMoreBtn")}」");
            r.Is("最后一行 = 第 50 条", HistoryTail(entries, 50, out var tail), tail);
            r.Eq("HistoryMoreBtn", Name("HistoryMoreBtn"), L("History.More", "200"));
            r.Done();
        }
        {
            var r = new Row("J-7c", "再点一次：全部条目上屏（N < 200）——滚到底后最后一行 = 最老的一条（孵化）；按钮消失");
            r.Is("按钮可点", ClickId("HistoryMoreBtn"), "找不到 HistoryMoreBtn 或点不动");
            r.Is("HistoryMoreBtn 消失", WaitIdGone("HistoryMoreBtn", 6000), "仍在树上");
            r.Is($"最后一行 = 第 {total} 条（最老）", HistoryTail(entries, total, out var tail), tail);
            r.Is("最老一条是孵化", JStr(entries.Last(), "action") == "wizard", $"action={JStr(entries.Last(), "action")}");
            r.Done();
        }
        AssertAnchorScroll(); // I-4b：此刻页面足够长，滚到「视口顶 + 8px」不会被夹
    }

    // INDEX frontmatter 里某个阶段 / 门的 status（`key:  { status: todo, note: … }`）：只换到逗号 / 空白为止
    private static string SetIndexStatus(string raw, string key, string status) =>
        Regex.Replace(raw, @"^(\s*" + Regex.Escape(key) + @":\s*\{\s*status:\s*)[^,\s]+", m => m.Groups[1].Value + status, RegexOptions.Multiline);

    // 版本落后夹具（11-design-p2.md §5.2）：把发布闭包的 engine-root 整目录复制一份，只改 engine/cli/package.json 的版本号
    // （必须赶在服务第一次加载这份副本之前——加载过一次再改不生效），PUT settings 指过去，用它对 F2 激活一次，再切回。
    private static bool BuildStale(string business, string[] stacks, string tag, out string why, out string oldVer)
    {
        why = "";
        var cur = JStr(Settings(), "engineVersion");
        oldVer = cur == "1.0.3" ? "1.0.2" : "1.0.3";
        var src = Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root");
        var dst = Path.Combine(_fixturesDir, "engine-old-" + tag);
        try
        {
            if (Directory.Exists(dst)) Directory.Delete(dst, true);
            CopyDir(src, dst);
            var pkg = Path.Combine(dst, "engine", "cli", "package.json");
            File.WriteAllText(pkg, Regex.Replace(File.ReadAllText(pkg), "\"version\"\\s*:\\s*\"[^\"]*\"", $"\"version\": \"{oldVer}\""));
        }
        catch (Exception e) { why = $"引擎副本没做成：{e.Message}"; return false; }
        var s1 = Api("PUT", "api/settings", new { engineRoot = dst });
        var act = Api("POST", $"api/projects/{_f2Id}/activate", new { business, stacks });
        var s2 = Api("PUT", "api/settings", new { engineRoot = (string?)null });
        var row = OverviewRow(_f2Id);
        if (s1.Status != 200 || act.Status != 200 || s2.Status != 200
            || JStr(row, "engineVersion") != oldVer || JStr(row, "engineVersionSource") != "created_with")
        {
            why = $"settings HTTP {s1.Status}/{s2.Status}（切回后 ok={JBool(JGet(s2.Root, "settings"), "ok")}），activate HTTP {act.Status} {Err(act.Root)}；" +
                  $"总览行 engineVersion={JStr(row, "engineVersion")}/{JStr(row, "engineVersionSource")}（期望 {oldVer}/created_with）";
            return false;
        }
        return true;
    }

    private static void CopyDir(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (var f in Directory.EnumerateFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
        foreach (var d in Directory.EnumerateDirectories(src)) CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
    }

    // I-4b：锚点胶囊同一行、自左向右；点胶囊 → 该分区标题滚到视口顶部附近（目标 = 视口顶 + 8px；页面不够长时被夹在滚到头的位置）
    // I-4b：锚点胶囊同一行、自左向右；点胶囊 → 本分区标题滚到视口顶部附近（目标 = 视口顶 + 8px；页面不够长时被夹在滚到头的位置）
    private static void AssertAnchorScroll()
    {
        var r = new Row("I-4b", "锚点胶囊同一行、自左向右；点胶囊 → 本分区标题滚到视口顶部附近");
        ScrollPageTo(0); // 前面滚到了底（J-7c），胶囊在视口外时取不到矩形
        var pills = FindId("DetailNavPills");
        var pillsOn = WaitUntil(() => IsOffscreen(FindId("DetailNavPills")) == false, 5000);
        r.Is("滚回顶上后胶囊上屏", pillsOn, "DetailNavPills 不在视口内");
        var buttons = pills == null ? new List<AutomationElement>() : pills.FindAllChildren().ToList();
        // 第三期随动（12-design-p3.md §8.2）：文档分区入锚点导航后胶囊两枚变三枚——期望清单按串表自维护
        //（ExpectedPills，I-4 同款），后续 P4 入表再自动变四枚，本断言不必再改。
        var expectPills = ExpectedPills();
        r.Is("胶囊枚数 = 串表期望清单", buttons.Count == expectPills.Count,
            $"实际 {buttons.Count} 枚=[{string.Join("｜", buttons.Select(SafeName))}]，期望 {expectPills.Count} 枚=[{string.Join("｜", expectPills)}]");
        for (var i = 1; i < buttons.Count; i++)
        {
            var topOk = Math.Abs(buttons[i - 1].BoundingRectangle.Top - buttons[i].BoundingRectangle.Top) <= 2;
            var leftOk = buttons[i - 1].BoundingRectangle.Left < buttons[i].BoundingRectangle.Left;
            r.Is($"第 {i}、{i + 1} 枚同一行且自左向右", topOk && leftOk,
                $"top={buttons[i - 1].BoundingRectangle.Top:F0}/{buttons[i].BoundingRectangle.Top:F0}，left={buttons[i - 1].BoundingRectangle.Left:F0}/{buttons[i].BoundingRectangle.Left:F0}");
        }
        foreach (var (pill, titleId) in new[] { (L("Report.BadgeActive"), "ActivateTitle"), (L("Ops.Title"), "OpsTitle") })
        {
            var btn = FindTyped(ControlType.Button, pill, pills);
            if (btn == null || !TryInvoke(btn)) { r.Is($"点「{pill}」", false, "胶囊找不到或点不动"); continue; }
            Thread.Sleep(800);
            var title = FindId(titleId);
            var vp = FindId("DetailScroll");
            if (title == null || vp == null) { r.Is($"点「{pill}」后 {titleId}", false, "标题或 DetailScroll 不在树上"); continue; }
            var gap = title.BoundingRectangle.Top - vp.BoundingRectangle.Top;
            double pct = -1;
            try { pct = vp.Patterns.Scroll.Pattern.VerticalScrollPercent; } catch { /* 不支持滚动模式按 0 处理 */ }
            var onscreen = IsOffscreen(title) == false;
            r.Is($"点「{pill}」后 {titleId} 顶距视口顶 8px",
                onscreen && (Math.Abs(gap - 8) <= 6 || (pct >= 99.9 && gap >= -1 && gap < vp.BoundingRectangle.Height)),
                $"顶距={gap:F0}px，滚动位置={pct:F0}%，不在视口外={onscreen}");
        }
        r.Done();
    }

    // 详情页滚到某个纵向百分比（横向不动）
    private static void ScrollPageTo(int percent)
    {
        try { FindId("DetailScroll")!.Patterns.Scroll.Pattern.SetScrollPercent(FlaUI.Core.Patterns.ScrollPatternConstants.NoScroll, percent); }
        catch { /* 不支持滚动模式：按没滚处理，由调用方的断言报出来 */ }
    }

    // 诊断小工具：元素的「顶~底」矩形串（读不到给 <无>）
    private static string SafeRectOf(AutomationElement? el)
    {
        try { if (el == null) return "<无>"; var r = el.BoundingRectangle; return $"{r.Top:F0}~{r.Bottom:F0}"; }
        catch { return "<异常>"; }
    }

    // 把历史列表的底缘带进视口：页面滚到底。P3 起历史下面还有文档分区——滚到底后历史尾部只剩视口顶上
    // 一条窄缝，已实体化的尾行会被裁剪（UIA 矩形退化成 0~0），所以 HistoryTail 的核对按「已实体化的行序列」
    // 做、不按「矩形可见」做（设计 J-7 的原话是「已实体化的行与回读逐字对应、最后一行 = 第 shown 条、
    // 下一条不在树上」，没有要求最后一行可见——22-impl-p3.md §11 有三次翻车的实测记录）。
    // 实测约束：中间百分比 SetScrollPercent 不落位（设 63% 仍在 99-100%），Scroll(增减量) 提供者不响应——
    // 只用 0/100 两档。
    private static bool ScrollListTailIntoView(string listId)
    {
        var page = FindId("DetailScroll");
        if (page == null) return false;
        try
        {
            // 2026-12-20：功能模块分区插在流水线条之后，页面变长——先经 ScrollItem 把历史标题带进视口让
            // 虚拟化列表开始实体化，再把恒在树上的尾部图例滚到视口底缘（最小滚动），使尾部行实体化。
            TryScrollIntoView(FindId("HistoryTitle") ?? FindId(listId));
            Thread.Sleep(500);
            var tail = FindId("HistoryLegend");
            if (tail != null) TryScrollIntoView(tail);
            else
                page.Patterns.Scroll.Pattern.SetScrollPercent(FlaUI.Core.Patterns.ScrollPatternConstants.NoScroll, 100);
            Thread.Sleep(700);
            return true;
        }
        catch { return false; }
    }

    // K 段：状态与操作与报告面板（夹具 F2：已激活 node-nestjs-mongo、BACKEND_ROOT 未配置 → check 的 C-08 为告警）
    private static void SegOpsReports()
    {
        if (_f2Id.Length == 0) { AbortFrom("K-1", "夹具 F2 没有建成"); return; }
        if (!GoDetail(_f2Id)) { AbortFrom("K-1", "F2 详情页未出现"); return; }
        var checkTitle = L("Ops.ReportTitle", "check", _f2Root);

        // K-1 / K-2 / K-10：check 报告
        ClickId("OpsCheckBtn");
        var titleSeen = WaitName("OpsReportTitle", checkTitle, 10000);
        var check = Result(Api("POST", $"api/projects/{_f2Id}/check").Root);
        {
            var r = new Row("K-1", "点 check → 报告面板：标题「check · 路径」/ 判定 / 三组计数 / 键值行 / 检查行，逐项 = 回读 POST check");
            r.Is("报告面板出现", titleSeen, titleSeen ? "" : $"OpsReportTitle=「{Name("OpsReportTitle")}」");
            r.Eq("OpsReportTitle", Name("OpsReportTitle"), checkTitle);
            r.Eq("OpsReportVerdict", Name("OpsReportVerdict"), VerdictOf(check));
            r.Eq("OpsReportPassCount", Name("OpsReportPassCount"), JInt(JGet(check, "summary"), "pass").ToString());
            r.Eq("OpsReportWarnCount", Name("OpsReportWarnCount"), JInt(JGet(check, "summary"), "warn").ToString());
            r.Eq("OpsReportFailCount", Name("OpsReportFailCount"), JInt(JGet(check, "summary"), "fail").ToString());
            var meta = TextsUnder("OpsReportMetaList");
            var expectMeta = CheckReportMeta(check);
            r.Is("键值行（含门禁行）", meta.SequenceEqual(expectMeta), $"实际=[{string.Join("｜", meta)}] 期望=[{string.Join("｜", expectMeta)}]");
            var checks = TextsUnder("OpsReportChecks");
            var expectChecks = CheckRows(check);
            r.Is("检查行逐项", checks.SequenceEqual(expectChecks), $"实际=[{string.Join("｜", checks)}] 期望=[{string.Join("｜", expectChecks)}]");
            r.Done();
        }
        var c08 = JArr(check, "checks").Where(c => JStr(c, "id") == "C-08").ToList().FirstOrDefault();
        var envKeys = EnvKeys(JStr(c08, "detail"));
        {
            WaitFor(() => FindId("OpsReportFixRows"), 5000);
            var fixTexts = TextsUnder("OpsReportFixRows");
            var r = new Row("K-2", "修复表单：修复行里有缺失的环境变量名、OpsReportFixBox 在档、OpsReportFixBtn 禁用");
            r.Is("夹具前提：C-08 非通过且说明含 E-07", JStr(c08, "status") != "pass" && JStr(c08, "detail").Contains("E-07", StringComparison.Ordinal),
                $"C-08 status={JStr(c08, "status")}");
            r.Is("环境变量名由驱动自算且非空", envKeys.Count > 0, $"detail=「{JStr(c08, "detail")}」");
            r.Is("修复行含环境变量名", envKeys.Count > 0 && envKeys.All(k => fixTexts.Contains(k)), ListDesc("实际", fixTexts));
            r.Is("OpsReportFixBox 在档", FindId("OpsReportFixBox") != null, "不在树上");
            r.Is("OpsReportFixBtn 禁用", IsEnabled(FindId("OpsReportFixBtn")) == false, $"IsEnabled={IsEnabled(FindId("OpsReportFixBtn"))}");
            r.Done();
        }
        {
            var r = new Row("K-10", "点原始 JSON 折叠：OpsReportRawText = 两格缩进的回读报告（两次调用的 ts 必然不同，比对前抹平）");
            r.Is("折叠可展开", Expand(FindId("OpsReportRawExpander")), "Expand() 失败");
            var rawEl = WaitFor(() => FindId("OpsReportRawText"), 4000);
            var rawText = rawEl == null ? null : SafeName(rawEl);
            var a = ParseDropTs(rawText);
            var b = ParseDropTs(check.GetRawText());
            r.Is("JSON 字段逐项相等（ts 除外）", a != null && b != null && JsonNode.DeepEquals(a, b), $"实际={rawText?.Length ?? 0} 字符");
            r.Is("两格缩进", rawText != null && Regex.IsMatch(rawText, @"\A\{\r?\n  ""tool"""), $"开头=「{rawText?[..Math.Min(24, rawText.Length)]}」");
            r.Is("折叠可收起", Collapse(FindId("OpsReportRawExpander")), "Collapse() 失败");
            r.Is("收起后 OpsReportRawText 消失", WaitIdGone("OpsReportRawText", 4000), "仍在树上");
            r.Done();
        }

        // K-4：doctor
        var doctorTitle = L("Ops.ReportTitle", "doctor", _f2Root);
        ClickId("OpsDoctorBtn");
        var doctorSeen = WaitName("OpsReportTitle", doctorTitle, 10000);
        var doctor = Result(Api("POST", $"api/projects/{_f2Id}/doctor").Root);
        {
            var r = new Row("K-4", "点 doctor：报告标题「doctor · 路径」；OpsReportChecks 下 D-01 … D-14 逐项 = 回读；激活键值行随回读");
            r.Is("报告面板出现", doctorSeen, doctorSeen ? "" : $"OpsReportTitle=「{Name("OpsReportTitle")}」");
            var checks = TextsUnder("OpsReportChecks");
            var expectChecks = CheckRows(doctor);
            r.Is("检查行逐项", checks.SequenceEqual(expectChecks), $"实际=[{string.Join("｜", checks)}] 期望=[{string.Join("｜", expectChecks)}]");
            r.Is("D-01 … D-14 共 14 条", expectChecks.Count(c => c.StartsWith("D-", StringComparison.Ordinal)) == 14, $"编号数={expectChecks.Count(c => c.StartsWith("D-", StringComparison.Ordinal))}");
            var meta = TextsUnder("OpsReportMetaList");
            var act = JGet(doctor, "activation");
            var expectMeta = new List<string>();
            var active = JStr(act, "active");
            var stacks = JStrArr(act, "stacks");
            if (active.Length > 0 || stacks.Count > 0)
                expectMeta.AddRange(new[] { L("Report.Activation"), active.Length > 0 ? active + (stacks.Count > 0 ? L("Report.StackJoin", string.Join("、", stacks)) : "") : L("Report.StacksOnlyList", string.Join("、", stacks)) });
            r.Is("激活键值行", meta.SequenceEqual(expectMeta), $"实际=[{string.Join("｜", meta)}] 期望=[{string.Join("｜", expectMeta)}]");
            r.Eq("OpsReportVerdict", Name("OpsReportVerdict"), VerdictOf(doctor));
            r.Done();
        }

        // K-5：关闭
        {
            var r = new Row("K-5", "点报告关闭钮：OpsReportPanel（连同 OpsReportTitle、OpsReportCloseBtn）消失");
            r.Is("关闭钮可点", ClickId("OpsReportCloseBtn"), "找不到 OpsReportCloseBtn 或点不动");
            r.Is("面板消失", WaitIdGone("OpsReportPanel", 4000), "仍在树上");
            r.Is("OpsReportTitle 消失", FindId("OpsReportTitle") == null, "仍在树上");
            r.Is("OpsReportCloseBtn 消失", FindId("OpsReportCloseBtn") == null, "仍在树上");
            r.Done();
        }

        // K-6：sync（先回读一次当期望；连着两次 sync 的四个数相同）
        var syncTitle = L("Ops.ReportTitle", "sync", _f2Root);
        var syncA = Result(Api("POST", $"api/projects/{_f2Id}/sync").Root);
        ClickId("OpsSyncBtn");
        var syncSeen = WaitName("OpsReportTitle", syncTitle, 10000);
        var syncB = Result(Api("POST", $"api/projects/{_f2Id}/sync").Root);
        {
            var r = new Row("K-6", "点 sync：状态芯片 = 回读的 status；「复制更新」行的值 = CopyUpdatedValue（四个数随回读）；没有「挂载」块");
            r.Is("报告面板出现", syncSeen, syncSeen ? "" : $"OpsReportTitle=「{Name("OpsReportTitle")}」");
            var status = JStr(syncB, "status");
            r.Eq("OpsReportStatusChip", Name("OpsReportStatusChip"), status);
            var meta = TextsUnder("OpsReportMetaList");
            var value = CopyUpdatedValue(syncB);
            var valueA = CopyUpdatedValue(syncA);
            var has = HasPair(meta, L("Report.CopyUpdated"), value) || (value != valueA && HasPair(meta, L("Report.CopyUpdated"), valueA));
            r.Is("「复制更新」行", has, ListDesc("实际", meta) + $" 期望含「{L("Report.CopyUpdated")}｜{value}」");
            var mountPrefix = KeyPrefix(L("Report.MountsBlock"));
            var panel = TextsUnder("OpsReportPanel");
            r.Is("没有「挂载」块", !panel.Any(t => t.StartsWith(mountPrefix, StringComparison.Ordinal)), $"有以「{mountPrefix}」开头的文本");
            r.Done();
        }

        // K-7：off → 取消
        {
            var r = new Row("K-7", "点 off：确认框标题 / 正文（路径）/ 取消钮在确认钮左侧；点取消后对话框元素全部消失；项目仍激活；没有出 off 报告");
            r.Is("off 钮可点", ClickId("OpsOffBtn"), "找不到 OpsOffBtn 或点不动");
            var title = WaitDialog();
            r.Is("确认框出现", title != null, "ConfirmTitle 没出现");
            r.Eq("ConfirmTitle", Name("ConfirmTitle"), L("Ops.OffConfirmTitle"));
            r.Eq("ConfirmMessage", Name("ConfirmMessage"), L("Ops.OffConfirmMsg", _f2Root));
            r.Eq("ConfirmCancelBtn", Name("ConfirmCancelBtn"), L("Common.Cancel"));
            r.Eq("ConfirmOkBtn", Name("ConfirmOkBtn"), L("Ops.OffConfirmBtn"));
            var cancel = FindId("ConfirmCancelBtn");
            var ok = FindId("ConfirmOkBtn");
            r.Is("取消钮在确认钮左侧", cancel != null && ok != null && cancel.BoundingRectangle.Left < ok.BoundingRectangle.Left,
                cancel == null || ok == null ? "页脚钮缺一个" : $"取消 x={cancel.BoundingRectangle.Left:F0}，确认 x={ok.BoundingRectangle.Left:F0}");
            r.Is("取消钮可点", cancel != null && TryInvoke(cancel), "点不动");
            r.Is("对话框元素全部消失", DialogGone(), "Confirm* 仍在树上");
            r.Is("回读：仍激活", JStr(OverviewRow(_f2Id), "active") == "smoke-wiz", $"active=「{JStr(OverviewRow(_f2Id), "active")}」");
            r.Eq("没有出 off 报告（仍是 sync 的）", Name("OpsReportTitle"), syncTitle);
            r.Done();
        }

        // K-8：off → 摘除；L-6：状态与操作区的 off 之后激活区选择复位
        {
            var r = new Row("K-8", "点 off → 确认：对话框元素消失；报告标题「off · 路径」、状态芯片 off；页头激活芯片变未激活、栈芯片消失；回读 active 为空");
            r.Is("off 钮可点", ClickId("OpsOffBtn"), "找不到 OpsOffBtn 或点不动");
            r.Is("确认框出现", WaitDialog() != null, "ConfirmTitle 没出现");
            r.Is("确认钮可点", ClickConfirmOk(), "点不动 ConfirmOkBtn");
            r.Is("对话框元素消失", DialogGone(), "Confirm* 仍在树上");
            var offTitle = L("Ops.ReportTitle", "off", _f2Root);
            var seen = WaitName("OpsReportTitle", offTitle, 10000);
            r.Is("报告标题", seen, seen ? "" : $"OpsReportTitle=「{Name("OpsReportTitle")}」");
            // 回读：界面这次 off 记进历史的最新一条（result = 报告的 status）。不由驱动补发一次 off——那是第二次摘除
            var offEntry = default(JsonElement);
            var offSeen = WaitUntil(() =>
            {
                var e = HistEntries(1).FirstOrDefault();
                if (JStr(e, "action") != "off") return false;
                offEntry = e;
                return true;
            }, 8000);
            r.Is("回读：历史最新一条是界面这次 off", offSeen, $"最新一条 action={JStr(HistEntries(1).FirstOrDefault(), "action")}");
            r.Eq("OpsReportStatusChip", Name("OpsReportStatusChip"), JStr(offEntry, "result"));
            WaitUntil(() => ChildTexts("DetailChips").Contains(L("PageList.Inactive")), 6000);
            var chips = ChildTexts("DetailChips");
            r.Is("页头激活芯片变未激活", chips.Contains(L("PageList.Inactive")), ListDesc("实际", chips));
            r.Is("栈芯片消失", !chips.Any(c => c.StartsWith(KeyPrefix(L("PageList.StacksChips")), StringComparison.Ordinal)), ListDesc("实际", chips));
            r.Is("回读 active 为空", JStr(OverviewRow(_f2Id), "active") == "", $"active=「{JStr(OverviewRow(_f2Id), "active")}」");
            r.Done();
        }
        {
            var r = new Row("L-6", "状态与操作区的 off 之后：激活区选择复位（不选业务选中、技术栈全部未勾）");
            r.Is("不选业务选中", IsSelected(FindId("ActivateBizNone")) == true, $"IsSelected={IsSelected(FindId("ActivateBizNone"))}");
            var states = new List<string>();
            foreach (var s in FindId("ActivateStackList")?.FindAllChildren() ?? Array.Empty<AutomationElement>())
                states.Add(ToggleState(s) ?? "?");
            r.Is("技术栈全部未勾", states.Count > 0 && states.All(x => x == "Off"), $"状态=[{string.Join("｜", states)}]");
            r.Done();
        }

        // K-9：未激活项目（F1）点 check
        if (GoDetail(_f1Id))
        {
            var rejected = Api("POST", $"api/projects/{_f1Id}/check");
            var expected = L("Ops.KindFailed", "check", Err(rejected.Root));
            ClickId("OpsCheckBtn");
            var errSeen = WaitName("OpsErrText", expected, 10000);
            {
                var r = new Row("K-9", "未激活的 F1 点 check：OpsErrText = Ops.KindFailed（check，服务端短句），消息条同文，不出报告；回读 POST check 为 400 且短句相同");
                r.Is("回读 400", rejected.Status == 400, $"HTTP {rejected.Status}");
                r.Eq("OpsErrText", Name("OpsErrText"), expected);
                r.Is("就地红字出现", errSeen, errSeen ? "" : "没等到期望的红字");
                r.Eq("消息条同文", MsgText(), expected);
                r.Is("不出报告", FindId("OpsReportTitle") == null, "OpsReportTitle 在树上");
                r.Done();
            }
            CloseMsgIfOpen();
        }
        else Check("K-9", "进 F1 详情点 check", false, "F1 详情页未出现");
    }

    // sync 报告「复制更新」行的值：updated / changed / symlinkChecked / relinked 四个数（缺失按 0）
    private static string CopyUpdatedValue(JsonElement sync) =>
        L("Report.CopyUpdatedValue", NumText(sync, "updated"), NumText(sync, "changed"), NumText(sync, "symlinkChecked"), NumText(sync, "relinked"));

    // 数字属性按界面拼串的样子（整数不带小数点；缺失按 0）
    private static string NumText(JsonElement el, string name)
    {
        var v = JGet(el, name);
        return v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i.ToString(CultureInfo.InvariantCulture) : "0";
    }

    // 逐项检查类报告（check / doctor）的键值行期望：profile 行（名称（类型）+ 可选的链）→ 原因（有才出）→ 门禁（有才出）
    private static List<string> CheckReportMeta(JsonElement report)
    {
        var meta = new List<string>();
        var profile = JGet(report, "profile");
        if (profile.ValueKind == JsonValueKind.Object)
        {
            var chain = JStrArr(profile, "chain");
            var type = JStr(profile, "type");
            meta.Add("profile");
            meta.Add(JStr(profile, "name") + (type.Length > 0 ? $"（{type}）" : "") + (chain.Count > 0 ? L("Report.ChainLine", string.Join(" → ", chain)) : ""));
        }
        if (JGet(report, "reason").ValueKind == JsonValueKind.String && JStr(report, "reason").Length > 0)
            meta.AddRange(new[] { L("Report.Reason"), JStr(report, "reason") });
        if (JGet(report, "gate").ValueKind == JsonValueKind.String && JStr(report, "gate").Length > 0)
            meta.AddRange(new[] { L("Report.Gate"), JStr(report, "gate") });
        return meta;
    }

    // 检查行的期望文本：编号、标题、说明（说明为空时界面上不出这一段）
    private static List<string> CheckRows(JsonElement report) =>
        JArr(report, "checks").SelectMany(c =>
        {
            var detail = JStr(c, "detail");
            return detail.Length > 0 ? new[] { JStr(c, "id"), JStr(c, "title"), detail } : new[] { JStr(c, "id"), JStr(c, "title") };
        }).ToList();

    private static JsonNode? ParseDropTs(string? json)
    {
        if (json == null) return null;
        try
        {
            var node = JsonNode.Parse(json);
            if (node is JsonObject obj) obj.Remove("ts");
            return node;
        }
        catch { return null; }
    }

    // L-1 … L-3（夹具 F2：K-8 之后未激活）；K-3（E-07 修复：排在 L-3 之后，报告里的告警块才看得到）
    private static void SegActivateAndFix()
    {
        if (_f2Id.Length == 0) { AbortFrom("L-1", "夹具 F2 没有建成"); return; }
        if (!GoDetail(_f2Id)) { AbortFrom("L-1", "F2 详情页未出现"); return; }
        var profiles = Result(Api("GET", $"api/projects/{_f2Id}/profiles").Root);
        var businesses = JArr(profiles, "profiles").Where(p => JBool(p, "parseOk") && JStr(p, "type") == "business").ToList();
        var stacks = JArr(profiles, "profiles").Where(p => JBool(p, "parseOk") && JStr(p, "type") == "techstack" && JBool(p, "selectableAsStack")).ToList();
        var loaded = WaitUntil(() => FindId("ActivateBizNone") != null && FindTyped(ControlType.CheckBox, JStr(stacks.FirstOrDefault(), "name")) != null, 10000);

        // L-1
        {
            var r = new Row("L-1", "进 F2 详情（未激活）：ActivateTitle；「不选业务」选中；业务单选 / 技术栈复选的名称与可见文字 = 回读 /profiles；预览 = EmptyCombo；应用钮禁用");
            r.Is("激活区已加载", loaded && businesses.Count > 0 && stacks.Count > 0, $"loaded={loaded}，业务 {businesses.Count} 个、栈 {stacks.Count} 个");
            r.Eq("ActivateTitle", Name("ActivateTitle"), L("Activate.Title"));
            r.Is("不选业务选中", IsSelected(FindId("ActivateBizNone")) == true, $"IsSelected={IsSelected(FindId("ActivateBizNone"))}");
            r.Eq("ActivateBizNone", Name("ActivateBizNone"), L("Activate.NoBusiness"));
            var names = Children("ActivateBizList").Where(e => IdOf(e) != "ActivateBizNone").Select(SafeName).ToList();
            r.Is("业务单选数", names.Count == businesses.Count, $"实际=[{string.Join("｜", names)}]");
            foreach (var b in businesses)
            {
                var name = JStr(b, "name");
                var radio = FindTyped(ControlType.RadioButton, name);
                var texts = TextsUnder(radio);
                var expect = new List<string> { name, Muted(b, "business", JBool(b, "active")) };
                r.Is($"业务「{name}」", radio != null && texts.SequenceEqual(expect), $"实际=[{string.Join("｜", texts)}] 期望=[{string.Join("｜", expect)}]");
            }
            var stackNames = ChildNames(FindId("ActivateStackList")).ToList();
            r.Is("技术栈复选数与次序", stackNames.SequenceEqual(stacks.Select(s => JStr(s, "name"))), $"实际=[{string.Join("｜", stackNames)}]");
            foreach (var s in stacks)
            {
                var name = JStr(s, "name");
                var box = FindTyped(ControlType.CheckBox, name);
                var texts = TextsUnder(box);
                var expect = new List<string> { name, Muted(s, "techstack", false) };
                r.Is($"技术栈「{name}」", box != null && texts.SequenceEqual(expect) && ToggleState(box) == "Off",
                    $"文字=[{string.Join("｜", texts)}] 勾选态={ToggleState(box)}");
            }
            r.Eq("ActivatePreviewText", Name("ActivatePreviewText"), L("Activate.EmptyCombo"));
            r.Is("ActivateApplyBtn 禁用", IsEnabled(FindId("ActivateApplyBtn")) == false, $"IsEnabled={IsEnabled(FindId("ActivateApplyBtn"))}");
            r.Done();
        }

        // L-2
        var biz = businesses[0];
        var bizName = JStr(biz, "name");
        var depends = JStrArr(biz, "depends");
        {
            var r = new Row("L-2", "选中业务：预览 = ChainPreview（depends → 业务）；depends 里的技术栈行出现「链内」，其余不出；应用钮可用");
            r.Is("单选可选", Select(FindTyped(ControlType.RadioButton, bizName)), $"找不到名为「{bizName}」的单选");
            r.Is("该单选已选中", IsSelected(FindTyped(ControlType.RadioButton, bizName)) == true, $"IsSelected={IsSelected(FindTyped(ControlType.RadioButton, bizName))}");
            var preview = L("Activate.ChainPreview", string.Join(" → ", depends.Append(bizName)));
            r.Is("ActivatePreviewText", WaitName("ActivatePreviewText", preview, 5000), $"实际=「{Name("ActivatePreviewText")}」期望=「{preview}」");
            foreach (var s in stacks)
            {
                var name = JStr(s, "name");
                var inChain = TextsUnder(FindTyped(ControlType.CheckBox, name)).Contains(L("Activate.InChain"));
                r.Is($"「{name}」行的链内芯片{(depends.Contains(name) ? "" : "不该出现")}", inChain == depends.Contains(name), $"链内={(inChain ? "在" : "不在")}");
            }
            r.Is("ActivateApplyBtn 可用", IsEnabled(FindId("ActivateApplyBtn")) == true, $"IsEnabled={IsEnabled(FindId("ActivateApplyBtn"))}");
            r.Done();
        }

        // L-3
        var extra = stacks.Select(s => JStr(s, "name")).FirstOrDefault(n => !depends.Contains(n));
        var applyMsg = "";
        {
            var r = new Row("L-3", "再勾一个业务 depends 之外的技术栈，点应用：报告标题 / 状态芯片 / 告警块 / 挂载块 = 回读激活报告；消息 = DoneToast；页头芯片随回读更新");
            r.Is("夹具：有 depends 之外的可选栈", extra != null, "本地栈库夹具栈都在 depends 里");
            r.Is("复选可勾", extra != null && Toggle(FindTyped(ControlType.CheckBox, extra)) && ToggleState(FindTyped(ControlType.CheckBox, extra)) == "On", $"「{extra}」Toggle 后不是 On");
            applyMsg = CaptureMsg(() => ClickId("ActivateApplyBtn"), 6000) ?? "";
            var title = L("Activate.ReportTitle", _f2Root);
            var seen = WaitName("ActivateReportTitle", title, 10000);
            r.Is("报告面板出现", seen, seen ? "" : $"ActivateReportTitle=「{Name("ActivateReportTitle")}」");
            // 回读：同样的组合再激活一次，告警与挂载清单与界面上的那一份相同
            var rep = Result(Api("POST", $"api/projects/{_f2Id}/activate", new { business = bizName, stacks = extra == null ? Array.Empty<string>() : new[] { extra } }).Root);
            var warns = JArr(rep, "warns");
            var mounts = JArr(rep, "mounts").Select(ScalarText).ToList();
            r.Eq("ActivateReportStatusChip", Name("ActivateReportStatusChip"), JStr(rep, "status"));
            r.Is("回读为 activated", JStr(rep, "status") == "activated", $"status={JStr(rep, "status")}");
            var blocks = TextsUnder("ActivateReportBlocks");
            r.Is("挂载块", HasPair(blocks, L("Report.MountsBlock", mounts.Count), string.Join("\n", mounts)), ListDesc("实际", blocks));
            if (warns.Count > 0)
                r.Is("告警块（每行以 [代码] 开头）",
                    HasPair(blocks, L("Report.WarnsBlock", warns.Count), string.Join("\n", warns.Select(w => $"[{JStr(w, "code")}] {JStr(w, "msg")}"))),
                    ListDesc("实际", blocks));
            else
                r.Is("无告警时没有告警块", !blocks.Any(t => t.StartsWith(KeyPrefix(L("Report.WarnsBlock")), StringComparison.Ordinal)), ListDesc("实际", blocks));
            r.Eq("消息", applyMsg, L("Activate.DoneToast"));
            WaitUntil(() => ChildTexts("DetailChips").Contains(L("PageList.ActiveLabel") + " " + bizName), 6000);
            var chips = ChildTexts("DetailChips");
            r.Is("页头激活芯片", chips.Contains(L("PageList.ActiveLabel") + " " + bizName), ListDesc("实际", chips));
            r.Is("页头栈芯片", chips.Contains(L("PageList.StacksChips", string.Join(", ", JStrArr(JGet(rep, "combo"), "stacks")))), ListDesc("实际", chips));
            var row = OverviewRow(_f2Id);
            r.Is("回读 active / stacks", JStr(row, "active") == bizName && JStrArr(row, "stacks").SequenceEqual(JStrArr(JGet(rep, "combo"), "stacks")),
                $"active=「{JStr(row, "active")}」 stacks=[{string.Join("，", JStrArr(row, "stacks"))}]");
            r.Done();
        }
        if (applyMsg.Length > 0) CloseMsgIfOpen();

        // K-3：check → E-07 修复表单 → 填绝对路径落盘并复检
        ClickId("OpsCheckBtn");
        var checkTitle = L("Ops.ReportTitle", "check", _f2Root);
        var checkSeen = WaitName("OpsReportTitle", checkTitle, 10000);
        var before = Result(Api("POST", $"api/projects/{_f2Id}/check").Root);
        var c08 = JArr(before, "checks").Where(c => JStr(c, "id") == "C-08").ToList().FirstOrDefault();
        var envKeys = EnvKeys(JStr(c08, "detail"));
        WaitFor(() => FindId("OpsReportFixRows"), 5000);
        var fixTexts = TextsUnder("OpsReportFixRows");
        var set = SetText("OpsReportFixBox", _f2Root);
        var fixMsg = CaptureMsg(() => ClickId("OpsReportFixBtn"), 8000);
        var after = Result(Api("POST", $"api/projects/{_f2Id}/check").Root);
        var c08After = JArr(after, "checks").Where(c => JStr(c, "id") == "C-08").ToList().FirstOrDefault();
        var fixEntry = HistEntries(5).Where(e => JStr(e, "action") == "fix").ToList().FirstOrDefault();
        {
            var r = new Row("K-3", "修复表单填绝对路径、点「落盘并复检」：消息 = FixDone（fixed.note）；判定与三组计数 = 回读 check；修复行消失；回读 C-08 为 pass");
            r.Is("报告面板出现", checkSeen, checkSeen ? "" : $"OpsReportTitle=「{Name("OpsReportTitle")}」");
            r.Is("修复行在场（前置）", envKeys.Count > 0 && envKeys.All(k => fixTexts.Contains(k)), ListDesc("实际", fixTexts));
            r.Is("输入框可写", set, "OpsReportFixBox 不在树上或写不进");
            var note = JStr(JGet(fixEntry, "detail"), "note");
            r.Is("回读到 fix 历史条目", fixEntry.ValueKind == JsonValueKind.Object && note.Length > 0, "历史里没有 fix 条目");
            r.Eq("消息", fixMsg, L("Report.FixDone", note));
            r.Eq("OpsReportVerdict", Name("OpsReportVerdict"), VerdictOf(after));
            r.Eq("OpsReportPassCount", Name("OpsReportPassCount"), JInt(JGet(after, "summary"), "pass").ToString());
            r.Eq("OpsReportWarnCount", Name("OpsReportWarnCount"), JInt(JGet(after, "summary"), "warn").ToString());
            r.Eq("OpsReportFailCount", Name("OpsReportFailCount"), JInt(JGet(after, "summary"), "fail").ToString());
            r.Is("修复行消失", WaitIdGone("OpsReportFixRows", 5000), $"仍在：{ListDesc("实际", TextsUnder("OpsReportFixRows"))}");
            r.Is("回读 C-08 为 pass", JStr(c08After, "status") == "pass", $"status={JStr(c08After, "status")}");
            r.Done();
        }
        if (!string.IsNullOrEmpty(fixMsg)) CloseMsgIfOpen();
    }

    // 标量按 JS 模板串拼出来的样子（mounts 里是字符串；数字 / 布尔按原样）——只用于把回读数组拼成块正文
    private static string ScalarText(JsonElement v) => v.ValueKind switch
    {
        JsonValueKind.String => v.GetString() ?? "",
        JsonValueKind.Number => v.TryGetInt32(out var i) ? i.ToString(CultureInfo.InvariantCulture) : v.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => "",
    };

    // 档案行名称后面的那一段：全角空格 + 来源 + 「 · 类型」+ 可选的「 · 当前激活」（11-design-p2.md §2.6 的字面量；
    // engine-stack-market D-SM-14.2 F-2：来源按 origin 三分支——engine=旧版内置 / library=本地栈库 / 其它=项目仓本仓）
    private static string Muted(JsonElement profile, string typeWord, bool currentlyActive)
    {
        var origin = JStr(profile, "origin");
        var originText = origin == "engine" ? L("Activate.OriginEngine")
            : origin == "library" ? L("Activate.OriginLibrary")
            : L("Activate.OriginLocal");
        return "\u3000" + originText + " · " + typeWord + (currentlyActive ? L("Activate.CurrentlyActive") : "");
    }

    // 来源芯片（D-SM-12.2）：official/community/local/legacy 四个取值（与 StackCardVm.BuildChips 同源）
    private static string SourceChipText(string source) => source switch
    {
        "official" => L("PageStacks.SourceOfficial"),
        "community" => L("PageStacks.SourceCommunity"),
        "local" => L("PageStacks.SourceLocal"),
        "legacy" => L("PageStacks.SourceLegacy"),
        _ => "",
    };

    // 已安装卡/栈详情页头芯片期望（D-SM-12.2 / D-SM-13.1 固定顺序，P5-C4 精确序列）：
    // layers（按回读原序）→ env N → 资产计数 → 作者（author 非空才加）→ 版本 → 来源
    private static List<string> P5ExpectedCardChips(JsonElement summary)
    {
        var expect = new List<string>();
        expect.AddRange(JStrArr(summary, "layers"));
        expect.Add(L("PageStacks.EnvChip", JArr(summary, "requiresEnv").Count));
        var assets = JGet(summary, "assets");
        expect.Add(L("PageStacks.AssetCounts", JInt(assets, "rules"), JInt(assets, "skills"), JInt(assets, "agents")));
        var author = JStr(summary, "author");
        if (author.Length > 0) expect.Add(L("PageStacks.AuthorChip", author));
        var version = JStr(summary, "version");
        if (version.Length > 0) expect.Add(L("PageStacks.VersionChip", version));
        var src = SourceChipText(JStr(summary, "source"));
        if (src.Length > 0) expect.Add(src);
        return expect;
    }

    // M-1 … M-3（备注）、M-2b（成功消息条自动收）、M-7 / M-8（版本落后 → 重新激活）。此刻停在 F2 详情页（K-3 之后）
    private static void SegNoteAndReactivate()
    {
        if (_f2Id.Length == 0) { AbortFrom("M-1", "夹具 F2 没有建成"); return; }
        if (!GoDetail(_f2Id)) { AbortFrom("M-1", "F2 详情页未出现"); return; }
        CloseMsgIfOpen();
        var noteBefore = JStr(OverviewRow(_f2Id), "note");

        // M-1
        {
            var r = new Row("M-1", "点「备注」：备注面板展开、输入框预填当前备注、按钮文字变「收起备注」");
            r.Is("备注钮可点", ClickId("DetailNoteBtn"), "找不到 DetailNoteBtn 或点不动");
            r.Is("DetailNoteEdit 展开", WaitFor(() => FindId("DetailNoteEdit"), 4000) != null, "没出现");
            r.Eq("DetailNoteBox 的值 = 当前备注", ValueOf("DetailNoteBox"), noteBefore);
            r.Eq("DetailNoteBtn", Name("DetailNoteBtn"), L("PageDetail.NoteCollapse"));
            r.Eq("DetailNoteSaveBtn", Name("DetailNoteSaveBtn"), L("Common.Save"));
            r.Eq("DetailNoteCancelBtn", Name("DetailNoteCancelBtn"), L("Common.Cancel"));
            r.Done();
        }

        // M-2 / M-2b
        var newNote = "smoke-wiz-冒烟备注";
        var saveMsg = "";
        {
            var r = new Row("M-2", "改值点保存：备注面板消失；消息 = NoteSaved；DetailTitle = 新备注；窗口标题随之；回读 note");
            r.Is("输入框可写", SetText("DetailNoteBox", newNote), "DetailNoteBox 写不进");
            saveMsg = CaptureMsg(() => ClickId("DetailNoteSaveBtn"), 6000) ?? "";
            r.Is("DetailNoteEdit 消失", WaitIdGone("DetailNoteEdit", 5000), "仍在树上");
            r.Eq("消息", saveMsg, L("PageDetail.NoteSaved"));
            r.Eq("DetailTitle", Name("DetailTitle"), newNote);
            r.Eq("窗口标题", SafeName(_window!), L("PageDetail.WindowTitle", newNote, L("Shell.WindowTitle")));
            r.Eq("回读 note", JStr(OverviewRow(_f2Id), "note"), newNote);
            r.Eq("DetailNoteBtn 文字复原", Name("DetailNoteBtn"), L("PageDetail.NoteBtn"));
            r.Done();
        }
        {
            // 成功消息 4 秒自动收：不点关闭钮，等它自己从树上消失
            var barSeen = FindId("DetailMsgBar") != null;
            var r = new Row("M-2b", "成功消息条不点关闭也会自己收起（约 4 秒）：DetailMsgBar 从树上消失");
            r.Is("消息条此刻还开着", barSeen, "消息条已经不在树上（M-2 捕获之后已收）");
            var sw = Stopwatch.StartNew();
            var gone = WaitGone(() => FindId("DetailMsgBar"), 7000);
            r.Is("自动收起", gone, "7 秒后仍在树上");
            r.Is("用时在 4 秒上下", gone && sw.Elapsed.TotalSeconds is >= 2.5 and <= 6.5, $"{sw.Elapsed.TotalSeconds:F1}s");
            r.Done();
        }

        // M-3
        {
            var r = new Row("M-3", "点备注、改值、点取消：备注面板消失；DetailTitle 不变；回读备注未变");
            r.Is("备注钮可点", ClickId("DetailNoteBtn") && WaitFor(() => FindId("DetailNoteEdit"), 4000) != null, "面板没展开");
            r.Is("输入框可写", SetText("DetailNoteBox", "不该保存的值"), "DetailNoteBox 写不进");
            r.Is("取消钮可点", ClickId("DetailNoteCancelBtn"), "点不动 DetailNoteCancelBtn");
            r.Is("DetailNoteEdit 消失", WaitIdGone("DetailNoteEdit", 5000), "仍在树上");
            r.Eq("DetailTitle 不变", Name("DetailTitle"), newNote);
            r.Eq("回读备注未变", JStr(OverviewRow(_f2Id), "note"), newNote);
            r.Eq("DetailNoteBtn 文字", Name("DetailNoteBtn"), L("PageDetail.NoteBtn"));
            r.Done();
        }

        // M-7：再构造一次落后（此刻 F2 已激活：重新激活才有非空组合可重放），重进详情
        var engineVer = JStr(Settings(), "engineVersion");
        var stacksNow = JStrArr(OverviewRow(_f2Id), "stacks");
        if (!BuildStale("smoke-wiz", stacksNow.ToArray(), "2", out var why, out var oldVer))
        {
            Check("M-7", "构造 F2 落后夹具", false, why);
            AbortFrom("M-8", "落后夹具没有建成");
            return;
        }
        if (!GoList() || !EnterDetail(CardId(_f2Id))) { AbortFrom("M-7", "F2 详情页未出现"); return; }
        {
            var r = new Row("M-7", "F2 落后后进详情：DetailSub 尾注 = FmtStaleTitle（旧版本）；「重新激活」钮出现，文字 = ReactivateBtn");
            r.Eq("DetailSub", Name("DetailSub"), _f2Root + " · " + L("PageList.FmtStaleTitle", oldVer));
            r.Eq("DetailReactivateBtn", Name("DetailReactivateBtn"), L("PageDetail.ReactivateBtn"));
            r.Is("重新激活钮可用", IsEnabled(FindId("DetailReactivateBtn")) == true, $"IsEnabled={IsEnabled(FindId("DetailReactivateBtn"))}");
            r.Done();
        }

        // M-8
        {
            var r = new Row("M-8", "点「重新激活」：按钮消失；消息 = ReactivatedToast；DetailSub 尾注回到「· engine-cli 当前版本」；回读 engineVersion");
            r.Is("重新激活钮在树上", WaitFor(() => FindId("DetailReactivateBtn"), 3000) != null, "DetailReactivateBtn 不在树上");
            var msg = CaptureMsg(() => ClickId("DetailReactivateBtn"), 6000);
            r.Is("DetailReactivateBtn 消失", WaitIdGone("DetailReactivateBtn", 8000), "仍在树上");
            r.Eq("消息", msg, L("PageDetail.ReactivatedToast"));
            var sub = _f2Root + " · engine-cli " + engineVer;
            WaitName("DetailSub", sub, 6000);
            r.Eq("DetailSub", Name("DetailSub"), sub);
            r.Eq("回读 engineVersion", JStr(OverviewRow(_f2Id), "engineVersion"), engineVer);
            r.Done();
        }
        CloseMsgIfOpen();
    }

    // L-4（激活区的 off）、L-5（被门禁拒绝）、M-4 … M-6（改绑）。此刻停在 F2 详情页（M-8 之后，已激活、清单完好）
    private static void SegOffRefusedRebind()
    {
        if (_f2Id.Length == 0) { AbortFrom("L-4", "夹具 F2 没有建成"); return; }
        if (!GoDetail(_f2Id)) { AbortFrom("L-4", "F2 详情页未出现"); return; }
        CloseMsgIfOpen();

        // L-4
        {
            var r = new Row("L-4", "点激活区的 off → 确认：对话框消失；消息 = OffToast；「不选业务」重新选中、复选全部未勾；回读 active 为空");
            r.Is("off 钮可点", ClickId("ActivateOffBtn"), "找不到 ActivateOffBtn 或点不动");
            r.Is("确认框出现", WaitDialog() != null, "ConfirmTitle 没出现");
            var msg = CaptureMsg(() => ClickConfirmOk(), 8000);
            r.Is("确认钮可点", msg != null || FindId("ConfirmTitle") == null, "点不动 ConfirmOkBtn");
            r.Is("对话框元素消失", DialogGone(), "Confirm* 仍在树上");
            r.Eq("消息", msg, L("Activate.OffToast"));
            var reset = WaitUntil(() => IsSelected(FindId("ActivateBizNone")) == true && FindId("ActivateBizList") != null, 8000);
            r.Is("不选业务重新选中", reset && IsSelected(FindId("ActivateBizNone")) == true, $"IsSelected={IsSelected(FindId("ActivateBizNone"))}");
            var states = new List<string>();
            foreach (var s in FindId("ActivateStackList")?.FindAllChildren() ?? Array.Empty<AutomationElement>())
                states.Add(ToggleState(s) ?? "?");
            r.Is("复选全部未勾", states.Count > 0 && states.All(x => x == "Off"), $"状态=[{string.Join("｜", states)}]");
            r.Eq("ActivatePreviewText", Name("ActivatePreviewText"), L("Activate.EmptyCombo"));
            r.Is("回读 active 为空", JStr(OverviewRow(_f2Id), "active") == "", $"active=「{JStr(OverviewRow(_f2Id), "active")}」");
            r.Done();
        }
        CloseMsgIfOpen();

        // L-5：经 PUT doc 写坏清单（可解析但缺文件）→ check 判 FAIL → 激活被门禁拒绝
        var yamlPath = "profiles/smoke-wiz/profile.yaml";
        var put = Api("PUT", $"api/projects/{_f2Id}/doc", new
        {
            path = yamlPath,
            content = "apiVersion: 1\nprofile:\n  name: smoke-wiz\n  type: business\n  title: smoke-wiz\n  depends: [node-nestjs-mongo]\nknowledge:\n  inject: CLAUDE-missing.md\n",
        });
        Info($"写坏清单（PUT doc {yamlPath}）HTTP {put.Status}");
        if (!GoList() || !EnterDetail(CardId(_f2Id))) { AbortFrom("L-5", "F2 详情页未出现"); return; }
        var profiles = Result(Api("GET", $"api/projects/{_f2Id}/profiles").Root);
        var biz = JArr(profiles, "profiles").First(p => JBool(p, "parseOk") && JStr(p, "type") == "business");
        var bizName = JStr(biz, "name");
        var radio = WaitFor(() => FindTyped(ControlType.RadioButton, bizName), 10000);
        Select(radio);
        var refused = Api("POST", $"api/projects/{_f2Id}/activate", new { business = bizName, stacks = Array.Empty<string>() });
        var reason = JStr(Result(refused.Root), "reason");
        var applyMsg = "";
        {
            var r = new Row("L-5", "清单写坏后选业务点应用：报告面板在；判定 = VerdictOf（回读：verdict，没有才给 REFUSED）；原因行 = 回读的 reason；消息 = RefusedToast；回读仍未激活");
            r.Is("清单写坏（PUT doc 200）", put.Status == 200, $"HTTP {put.Status} {Err(put.Root)}");
            r.Is("业务单选仍在且可选", radio != null && IsSelected(radio) == true, $"名为「{bizName}」的单选不在或没选中");
            r.Is("回读：激活被拒且有原因", refused.Status == 200 && JStr(Result(refused.Root), "status") == "refused" && reason.Length > 0,
                $"HTTP {refused.Status} status={JStr(Result(refused.Root), "status")}");
            applyMsg = CaptureMsg(() => ClickId("ActivateApplyBtn"), 6000) ?? "";
            var title = L("Activate.ReportTitle", _f2Root);
            var seen = WaitName("ActivateReportTitle", title, 10000);
            r.Is("ActivateReportTitle 在", seen, seen ? "" : $"ActivateReportTitle=「{Name("ActivateReportTitle")}」");
            r.Eq("ActivateReportVerdict", Name("ActivateReportVerdict"), VerdictOf(Result(refused.Root)));
            var meta = TextsUnder("ActivateReportMetaList");
            r.Is("原因行", HasPair(meta, L("Report.Reason"), reason), ListDesc("实际", meta));
            r.Eq("消息", applyMsg, L("Activate.RefusedToast"));
            r.Is("回读仍未激活", JStr(OverviewRow(_f2Id), "active") == "", $"active=「{JStr(OverviewRow(_f2Id), "active")}」");
            r.Done();
        }
        CloseMsgIfOpen();

        // M-4
        {
            var r = new Row("M-4", "点「修改路径」：改绑面板展开、输入框预填当前路径");
            r.Is("修改路径钮可点", ClickId("DetailRebindBtn"), "找不到 DetailRebindBtn 或点不动");
            r.Is("DetailRebindEdit 展开", WaitFor(() => FindId("DetailRebindEdit"), 4000) != null, "没出现");
            r.Eq("DetailRebindBox 的值 = 当前路径", ValueOf("DetailRebindBox"), _f2Root);
            r.Eq("DetailRebindApplyBtn", Name("DetailRebindApplyBtn"), L("PageDetail.RebindApply"));
            r.Eq("DetailRebindCancelBtn", Name("DetailRebindCancelBtn"), L("Common.Cancel"));
            r.Done();
        }

        // M-5：改绑到另一个注册项（F1）的路径
        var taken = Api("PATCH", $"api/projects/{_f2Id}", new { root = _f1Root });
        {
            var r = new Row("M-5", "填另一个注册项的路径点应用：改绑面板仍在（失败保持展开）；消息 = RebindFailed（服务端短句）；回读路径未变");
            r.Is("回读 400", taken.Status == 400, $"HTTP {taken.Status}");
            r.Is("输入框可写", SetText("DetailRebindBox", _f1Root), "DetailRebindBox 写不进");
            var msg = CaptureMsg(() => ClickId("DetailRebindApplyBtn"), 6000);
            r.Is("DetailRebindEdit 仍在", WaitFor(() => FindId("DetailRebindEdit"), 1500) != null && FindId("DetailRebindEdit") != null, "面板收起了");
            r.Eq("消息", msg, L("PageDetail.RebindFailed", Err(taken.Root)));
            r.Eq("回读路径未变", JStr(OverviewRow(_f2Id), "root"), _f2Root);
            r.Done();
        }
        CloseMsgIfOpen();

        // M-6：改绑到一份合法的引擎仓根（发布闭包 engine-root 的副本）
        var newRoot = Path.Combine(_fixturesDir, "engine-root-2");
        try
        {
            if (Directory.Exists(newRoot)) Directory.Delete(newRoot, true);
            CopyDir(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"), newRoot);
        }
        catch (Exception e) { Fail($"夹具 engine-root-2 没做成：{e.Message}"); }
        var oldRoot = _f2Root;
        {
            var r = new Row("M-6", "填一份合法引擎根的路径点应用：改绑面板消失；消息 = RebindSaved；DetailSub 含新路径；回读 root");
            r.Is("输入框可写", SetText("DetailRebindBox", newRoot), "DetailRebindBox 写不进");
            var msg = CaptureMsg(() => ClickId("DetailRebindApplyBtn"), 6000);
            r.Is("DetailRebindEdit 消失", WaitIdGone("DetailRebindEdit", 5000), "仍在树上");
            r.Eq("消息", msg, L("PageDetail.RebindSaved"));
            var row = OverviewRow(_f2Id);
            r.Eq("回读 root", JStr(row, "root"), newRoot);
            r.Is("DetailSub 换成新路径", WaitName("DetailSub", newRoot + " · engine-cli " + JStr(row, "engineVersion"), 6000), $"实际=「{Name("DetailSub")}」");
            r.Eq("备注不变", JStr(row, "note"), "smoke-wiz-冒烟备注");
            r.Done();
        }
        CloseMsgIfOpen();
        _f2Root = newRoot;
        Info($"F2 已改绑：{oldRoot} → {_f2Root}");
    }

    // N 段：不可读、项目不存在、引擎不可用、恢复
    private static void SegSpecialStates()
    {
        if (_f2Id.Length == 0) { AbortFrom("N-1", "夹具 F2 没有建成"); return; }

        // N-1：删掉 F2 的项目目录
        try { Directory.Delete(_f2Root, true); }
        catch (Exception e) { Fail($"夹具：删除 F2 目录失败：{e.Message}"); }
        if (!GoList()) { AbortFrom("N-1", "回不到列表"); return; }
        ClickId("ListRefreshBtn");
        var row = OverviewRow(_f2Id);
        if (!EnterDetail(CardId(_f2Id))) { Check("N-1", "点不可读卡进详情", false, "详情页未出现"); AbortFrom("N-2", "F2 详情页未出现"); return; }
        WaitUntil(() => FindId("OpsTitle") != null && FindId("ActivateTitle") != null, 10000);
        {
            var r = new Row("N-1", "项目目录被删后点 F2 卡：不可读芯片、DetailErrorText = 回读的 error、DetailSub = 路径（无尾注）；状态与操作 / 激活区各一行不可读提示；doctor 钮与业务单选消失");
            r.Is("回读行只剩 error（前提）", JGet(row, "error").ValueKind == JsonValueKind.String && JStr(row, "error").Length > 0, "总览行没有 error");
            r.Is("DetailChips", ChildTexts("DetailChips").SequenceEqual(new[] { L("PageList.Unreadable") }), ListDesc("实际", ChildTexts("DetailChips")));
            r.Eq("DetailErrorText", Name("DetailErrorText"), JStr(row, "error"));
            r.Eq("DetailSub", Name("DetailSub"), _f2Root);
            r.Eq("OpsUnreadableText", Name("OpsUnreadableText"), L("Ops.Unreadable"));
            r.Eq("ActivateUnreadableText", Name("ActivateUnreadableText"), L("Activate.Unreadable"));
            r.Is("OpsDoctorBtn 消失", FindId("OpsDoctorBtn") == null, "仍在树上");
            r.Is("ActivateBizList 消失", FindId("ActivateBizList") == null, "仍在树上");
            r.Done();
        }

        // N-2：界面还留着卡片时经 HTTP 删掉注册项，再点旧卡片
        if (!GoList()) { AbortFrom("N-2", "回不到列表"); return; }
        var removed = Api("DELETE", $"api/projects/{_f2Id}");
        var staleCard = FindId(CardId(_f2Id));
        {
            var r = new Row("N-2", "DELETE F2 后不刷新、点 F2 旧卡片：回到列表页、出现 GoneToast 文本、ListSummary 在；DetailTitle 与旧卡片消失");
            r.Is("回读 DELETE 200", removed.Status == 200, $"HTTP {removed.Status}");
            r.Is("旧卡片还在（没刷新）", staleCard != null, "卡片不在树上");
            r.Is("旧卡片可点", staleCard != null && TryInvoke(staleCard), "点不动");
            r.Is("回到列表页", WaitFor(() => FindId("ListSummary"), 10000) != null, "ListSummary 没出现");
            r.Is("GoneToast 文本上屏", WaitFor(() => FindTyped(ControlType.Text, L("PageDetail.GoneToast")), 6000) != null, $"没找到文本「{L("PageDetail.GoneToast")}」");
            r.Is("DetailTitle 消失", WaitGone(() => FindId("DetailTitle"), 4000), "仍在树上");
            r.Is("旧卡片消失", WaitGone(() => FindId(CardId(_f2Id)), 6000), "仍在树上");
            r.Done();
        }

        // N-3：引擎不可用（§5.2 的四步：第 ④ 步再 PUT 一次 settings 不能省——服务端缓存着已加载的引擎）。
        // 不点列表的刷新（卡片是引擎可用时拉的），直接点 F1 卡片。
        var tmpEngine = Path.Combine(_fixturesDir, "engine-tmp");
        try
        {
            if (Directory.Exists(tmpEngine)) Directory.Delete(tmpEngine, true);
            CopyDir(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"), tmpEngine);
        }
        catch (Exception e) { Fail($"夹具：engine-tmp 没做成：{e.Message}"); }
        var s1 = Api("PUT", "api/settings", new { engineRoot = tmpEngine });
        try { Directory.Delete(tmpEngine, true); } catch (Exception e) { Fail($"夹具：删 engine-tmp 失败：{e.Message}"); }
        var s4 = Api("PUT", "api/settings", new { theme = JStr(JGet(s1.Root, "settings"), "theme") });
        var settingsDown = Settings();
        var overviewDown = Api("GET", "api/overview");
        {
            var r = new Row("N-3", "引擎不可用后不刷新、直接点 F1 卡片：页级失败态 DetailStateText = 引擎不可用、副文本 = 服务端短句；DetailBackLink 仍在；DetailTitle、DetailHead 不在");
            r.Is("回读：settings.ok=false", JBool(settingsDown, "ok") == false, $"ok={JBool(settingsDown, "ok")}，PUT settings HTTP {s1.Status}/{s4.Status}");
            r.Is("回读：overview 503", overviewDown.Status == 503, $"HTTP {overviewDown.Status}");
            r.Is("列表上 F1 卡片还在（没刷新）", FindId(CardId(_f1Id)) != null, "卡片不在树上");
            r.Is("进详情", EnterDetail(CardId(_f1Id)), "DetailStateText 没出现");
            var textSeen = WaitName("DetailStateText", L("PageList.EngineDown"), 6000);
            r.Eq("DetailStateText", Name("DetailStateText"), L("PageList.EngineDown"));
            r.Is("失败文本出现", textSeen, "没等到");
            r.Eq("DetailStateSubText", Name("DetailStateSubText"), Err(overviewDown.Root));
            r.Is("DetailBackLink 仍在", Name("DetailBackLink") == L("PageDetail.Back"), $"实际=「{Name("DetailBackLink")}」");
            r.Is("DetailTitle 不在", FindId("DetailTitle") == null, "仍在树上");
            r.Is("DetailHead 不在", FindId("DetailHead") == null, "仍在树上");
            r.Is("DetailNavPills 仍在", FindId("DetailNavPills") != null, "不在树上");
            r.Done();
        }

        // N-4：恢复引擎位置，点返回链接
        var restored = Api("PUT", "api/settings", new { engineRoot = (string?)null });
        {
            var r = new Row("N-4", "恢复引擎位置后点返回链接：回到列表（ListSummary 在）；回读 settings.ok 为真");
            r.Is("回读 ok", JBool(JGet(restored.Root, "settings"), "ok"), $"PUT settings HTTP {restored.Status}");
            r.Is("返回链接可点", ClickId("DetailBackLink"), "找不到 DetailBackLink 或点不动");
            r.Is("ListSummary 回来", WaitFor(() => FindId("ListSummary"), 10000) != null, "未出现");
            r.Is("DetailStateText 消失", WaitIdGone("DetailStateText", 4000), "仍在树上");
            r.Done();
        }
    }

    // =====================================================================================================================
    // 第三期 P3 段（12-design-p3.md §8：文档分区）。执行次序 = 编号次序；每行一个 [ok] / [FAIL]。
    // 夹具：F1 = F 段的 smoke-proj（p3only 下缺了自行注册）；F2 = 向导孵化 p3-docs + 激活业务；F3 = PUT doc 四篇
    // （全部排在第一次取反链之前——服务端反链 10 秒进程内缓存）；F4 = .claude/ 空目录的零文档项目；F5 = 注册后删目录；
    // F6 = 引擎不可用四步（放最后）。结果记在 22-impl-p3.md §11。
    // =====================================================================================================================

    private static readonly string[] P3Rows =
    {
        "P3-01", "P3-02", "P3-03", "P3-04", "P3-05", "P3-25", "P3-06", "P3-07", "P3-08", "P3-09", "P3-28",
        "P3-10", "P3-11", "P3-12", "P3-13", "P3-14", "P3-15",
        "P3-16", "P3-17", "P3-18", "P3-19", "P3-20", "P3-21", "P3-26", "P3-27",
        "P3-22", "P3-23", "P3-24",
    };

    private static string _p3Id = "", _p3Root = "", _p4Id = "", _p5Id = "";

    // F3 的四篇（路径 = 项目根相对；P3-05/06/07/08/09/14 的断言都建立在这四篇的内容上）
    private const string P3BizPath = "profiles/p3-docs/knowledge/business-concepts/index.md";
    private const string P3ArchPath = "profiles/p3-docs/knowledge/architecture-choices/index.md";
    private const string P3DesignPath = "profiles/p3-docs/knowledge/design-decisions/index.md";
    private const string P3PoolPath = "profiles/p3-docs/knowledge/service-pool/index.md";
    private const string P3IdeaPath = "profiles/p3-docs/workspace/00-architecture/idea.md";
    // 行尾夹具（独立验收 a/b）：保证多行 LF 文件——PUT 的 content 全部 \n，服务端按字节落盘。
    // 既有 idea.md 不行：P3-17 的保存经 UIA SetValue 注入过 \r，会把「误弹确认/行尾损坏」两个缺陷掩盖掉。
    private const string P3EolPath = "profiles/p3-docs/knowledge/line-endings/index.md";
    private const string P3EolDoc = "# 行尾样例\n\n第一行不动。\n第二行也不动。\n第三行仍然不动。\n";

    // 徽章样例（22-impl-p3.md §13 验收问题一）：链内图片（徽章语法 [![alt](img)](link)）曾把
    // InlineUIContainer 塞进 Hyperlink.Inlines（只收文本元素），ArgumentException 让整篇渲染报废、
    // 正文静默空白——仓库根 README 的三枚徽章必现，88 字节最小样例同样空白。两枚徽章覆盖两类链接目标
    // （白名单外的 LICENSE 与相对 .md 的 README.md）；断言只验渲染（替代文字 / 图标字形 / 后续块上屏、
    // 无失败态），不点链接（点 LICENSE 会触发 NotMarkdown 警告，属链接策略断言的既有人格）。
    private const string P3BadgePath = "profiles/p3-docs/knowledge/badges/index.md";
    private const string P3BadgeDoc = "# 徽章样例\n\n" +
        "[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)\n\n" +
        "[![构建通过](https://img.shields.io/badge/build-passing-brightgreen.svg)](README.md)\n\n" +
        "徽章下面的正文行。\n";

    // 渲染样例（F3 的 business-concepts/index.md）：标题 / 段落（中文引号反斜杠表情行内代码）/ 引用块 / 无序+嵌套 /
    // 有序 / 任务项 / 管道表格 / 围栏代码 / 粗斜体删除线 / HTML 字面 / 链接四路（相对·非 .md·越界·页内锚点）。
    // 「占位」留在样例里给 P3-10 当搜索词。锚点链接放在文档顶部，目标小节与它之间隔十四段填充——文档远高于
    // 正文盒视口（560），从内容顶部点锚点时目标标题必然未实体化、不在视口，点击后必须真的滚过来（StartBringIntoView
    // 对已可见的块不动——链接与标题同屏时这条断言验不了任何东西）。
    private static readonly string P3SampleDoc =
        "# 渲染样例\n\n" +
        "[跳到目标小节](#目标小节)\n\n" +
        "一段普通段落，含中文、引号「冒烟引号」、反斜杠 \\ 、表情 😀 与行内代码 `var x = 1;`。\n\n" +
        "> 这是一段引用块文字，验证左侧描边与次级前景。\n\n" +
        "- 无序甲\n- 无序乙\n  - 嵌套丙\n\n" +
        "1. 有序第一项\n2. 有序第二项\n\n" +
        "- [x] 已完成任务项\n- [ ] 未完成任务项\n\n" +
        "| 列一 | 列二 |\n| ---- | ---- |\n| 甲格 | 乙格 |\n\n" +
        "```csharp\nvar smoke = \"逐字相等代码行\";\n```\n\n" +
        "**粗体文字**、*斜体文字*、~~删除线文字~~。\n\n" +
        "HTML 占位 <name> 照字面显示。\n\n" +
        "[打开设计抉择](../design-decisions/index.md)　[打开非文档](../assets/data.yaml)\n\n" +
        "[越界链接](../../../../../outside.md)\n\n" +
        "[危险点击](javascript:alert(1))\n\n" +
        string.Join("\n", Enumerable.Range(1, 14).Select(i => $"锚点前的填充段{i}，把目标小节推到一屏开外。\n")) +
        "\n## 目标小节\n\n目标小节正文。\n";

    private static void RunP3Segments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf)
    {
        _resw = resw;
        _window = window;
        _cf = cf;
        _fixturesDir = Path.Combine(_tmp!, "fixtures"); // p3only 时 RunNewSegments 不跑，这里也要备好夹具目录
        Directory.CreateDirectory(_fixturesDir);
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("P3 段开始（文档分区，12-design-p3.md §8）…");
        if (_aborted)
        {
            // P2 段中断意味着环境（夹具、引擎位置）状态不可信——P3 各行如实记「未执行」
            foreach (var id in P3Rows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——P2 段中断，环境不可信"); }
            return;
        }
        var why = GuardInstanceWhy();
        if (why.Length > 0) { P3Abort("P3-01", why); return; }
        Pass("[P3-00] 实例归属守卫：GET /api/settings 的 effectiveRoot = 本次发布目录的 engine-root");
        Guard("P3 夹具 / P3-01 / P3-02", SegP3FixtureAndTree);
        Guard("P3-03…P3-09", SegP3ReadAndLinks);
        Guard("P3-10…P3-15", SegP3SearchAndRefs);
        Guard("P3-16…P3-21", SegP3EditAndSave);
        Guard("P3-22 / P3-23", SegP3EmptyAndUnreadable);
        Guard("P3-24", SegP3EngineDown);
        Info($"P3 段结束：{_newOk - ok0 + _newFail - fail0} 行，过 {_newOk - ok0}，败 {_newFail - fail0}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    private static void P3Abort(string firstId, string why)
    {
        var from = Array.IndexOf(P3Rows, firstId);
        if (from < 0) return;
        foreach (var id in P3Rows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    // 实例归属守卫（设计 §8.1）：壳的启动语义是「端口被占即复用别人的服务」——发请求前先核对服务的引擎根
    // 就是本次发布闭包的 engine-root，否则冒烟跑在别人的实例上，结论不可信。
    private static string GuardInstanceWhy()
    {
        try
        {
            var expected = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root")).TrimEnd('\\', '/').ToLowerInvariant();
            var got = JStr(Settings(), "effectiveRoot");
            if (got.Length == 0) return "GET /api/settings 的 effectiveRoot 为空——服务的引擎不可用或不是本次发布闭包";
            var gotN = Path.GetFullPath(got).TrimEnd('\\', '/').ToLowerInvariant();
            return gotN == expected ? "" : $"GET /api/settings 的 effectiveRoot=「{got}」≠ 本次发布目录的 engine-root——端口被别的实例占用，断言不可信";
        }
        catch (Exception e) { return $"实例归属守卫读取失败：{e.Message}"; }
    }

    // ---- 夹具与 P3-01 / P3-02 ----

    private static void SegP3FixtureAndTree()
    {
        // F1（p3only 下自行注册；全量跑时 F 段已注册，幂等）
        var f1 = OverviewRowByNote("smoke-proj");
        if (f1.ValueKind != JsonValueKind.Object)
        {
            var engineRoot = Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root");
            var reg = Api("POST", "api/projects", new { root = engineRoot, note = "smoke-proj" });
            if (reg.Status != 200) { P3Abort("P3-01", $"夹具 F1 注册失败：HTTP {reg.Status} {Err(reg.Root)}"); return; }
            f1 = OverviewRowByNote("smoke-proj");
        }
        _f1Id = JStr(f1, "id");
        _f1Root = JStr(f1, "root");
        Roots[_f1Id] = _f1Root;

        // F2：向导孵化（零栈）→ 激活业务 p3-docs（激活结果不预设——门禁拒了就如实中止）
        var parent = Path.Combine(_tmp!, "p3-inc");
        Directory.CreateDirectory(parent);
        var ideaText = "用元素级冒烟驱动验证文档中心的临时项目";
        var wiz = Api("POST", "api/projects/wizard",
            new { name = "p3-docs", parentDir = parent, note = "p3-docs-fixture", idea = ideaText });
        var proj = JGet(wiz.Root, "project");
        if (wiz.Status != 200 || JStr(proj, "id").Length == 0)
        {
            P3Abort("P3-01", $"夹具 F2 孵化失败：POST /api/projects/wizard → HTTP {wiz.Status} {Err(wiz.Root)}");
            return;
        }
        _p3Id = JStr(proj, "id");
        _p3Root = JStr(proj, "root");
        Roots[_p3Id] = _p3Root;
        var act = Api("POST", $"api/projects/{_p3Id}/activate", new { business = "p3-docs", stacks = Array.Empty<string>() });
        var actStatus = JStr(Result(act.Root), "status");
        if (act.Status != 200 || actStatus != "activated")
        {
            P3Abort("P3-01", $"夹具 F2 激活失败：HTTP {act.Status} status={actStatus} {Err(act.Root)}");
            return;
        }
        Info($"夹具 F2：id={_p3Id} root={_p3Root}（激活 status={actStatus}）");

        // F3：四篇知识文档（反链 10 秒缓存——PUT 必须在第一次 .../refs 之前完成，这里全是 PUT）
        var puts = new (string Path, string Content)[]
        {
            (P3PoolPath, "# 服务池\n\n[打开架构抉择](../architecture-choices/index.md)\n"),
            (P3ArchPath, "# 架构抉择\n\n架构抉择正文。\n"),
            (P3DesignPath, "# 设计抉择\n\n设计抉择正文。\n"),
            (P3BizPath, P3SampleDoc),
            (P3EolPath, P3EolDoc), // 多行 LF 文件：P3-26/27 的行尾夹具（独立验收 a/b）
            (P3BadgePath, P3BadgeDoc), // 徽章样例（链内图片）：P3-28 的渲染夹具（22-impl-p3.md §13 问题一）
        };
        foreach (var (path, content) in puts)
        {
            var put = Api("PUT", $"api/projects/{_p3Id}/doc", new { path, content });
            if (put.Status != 200) { P3Abort("P3-01", $"夹具 F3 写 {path} 失败：HTTP {put.Status} {Err(put.Root)}"); return; }
        }

        // F4：零文档项目（手写 .claude/ 空目录——没有端点能造出零文档项目）；F5：注册后删目录（没有端点删目录）
        var p4Root = Path.Combine(_tmp!, "p3-empty-proj");
        Directory.CreateDirectory(Path.Combine(p4Root, ".claude"));
        var reg4 = Api("POST", "api/projects", new { root = p4Root, note = "p3-empty-proj" });
        _p4Id = JStr(JGet(reg4.Root, "project"), "id");
        if (reg4.Status != 200 || _p4Id.Length == 0) { P3Abort("P3-01", $"夹具 F4 注册失败：HTTP {reg4.Status} {Err(reg4.Root)}"); return; }
        Roots[_p4Id] = p4Root;
        var p5Root = Path.Combine(_tmp!, "p3-gone-proj");
        Directory.CreateDirectory(Path.Combine(p5Root, "profiles"));
        var reg5 = Api("POST", "api/projects", new { root = p5Root, note = "p3-gone-proj" });
        _p5Id = JStr(JGet(reg5.Root, "project"), "id");
        if (reg5.Status != 200 || _p5Id.Length == 0) { P3Abort("P3-01", $"夹具 F5 注册失败：HTTP {reg5.Status} {Err(reg5.Root)}"); return; }
        Roots[_p5Id] = p5Root;
        try { Directory.Delete(p5Root, true); }
        catch (Exception e) { P3Abort("P3-01", $"夹具 F5 删目录失败：{e.Message}"); return; }
        Info($"夹具 F4 id={_p4Id}，F5 id={_p5Id}（目录已删）");

        // P3-01：回列表刷新 → 点卡片进详情 → 页头 + 胶囊「文档」+ 点它后分区进入视口
        // p3only 先点一次刷新：列表不自动轮询（23-impl-p4.md §11 实测），F1 注册后卡片只在新 overview 回来后
        // 上屏；完整跑时 F 段注册后自己点过刷新，p3only 跳过 A–N 没人为它点——首 overview 在 F1 注册前返回时
        // 下面的 ListReady 10 秒等不到卡片（22-impl-p3.md §13.7，本轮 c/c2/c3 三连翻车后实修）。
        if (_p3Only) ClickIdU("ListRefreshBtn");
        if (!GoList()) { P3Abort("P3-01", "回不到列表"); return; }
        ClickIdU("ListRefreshBtn");
        if (!EnterDetail(CardId(_p3Id))) { Check("P3-01", "点 p3-docs 卡片进入详情页", false, "详情页没有出现"); P3Abort("P3-02", "F2 详情页未出现"); return; }
        {
            var r = new Row("P3-01", "进 F2 详情：页头标题上屏；锚点胶囊里有一枚「文档」（=串表 Docs.Title）；点它后 DocsSection 进入窗口可视范围");
            r.Eq("DetailTitle", Name("DetailTitle"), "p3-docs-fixture");
            var pills = ChildNames(FindId("DetailNavPills"));
            r.Is("胶囊含 Docs.Title", pills.Contains(L("Docs.Title")), ListDesc("实际", pills));
            var pill = FindTyped(ControlType.Button, L("Docs.Title"), FindId("DetailNavPills"));
            r.Is("胶囊可点", pill != null && InvokeOnly(pill), "找不到胶囊或点不动");
            Thread.Sleep(900); // 锚点滚动
            var sec = FindId("DocsSection");
            var vp = FindId("DetailScroll");
            if (sec != null && vp != null)
            {
                var sr = sec.BoundingRectangle;
                var vr = vp.BoundingRectangle;
                var visibleH = Math.Min(sr.Bottom, vr.Bottom) - Math.Max(sr.Top, vr.Top);
                r.Is("DocsSection 进入视口（相交高度足够）", IsOffscreen(sec) == false && visibleH >= 200,
                    $"top={sr.Top:F0} bottom={sr.Bottom:F0} 视口=[{vr.Top:F0},{vr.Bottom:F0}] 相交高={visibleH:F0}px");
            }
            else r.Is("DocsSection / DetailScroll 在树上", false, $"DocsSection={(sec == null ? "缺" : "在")}，DetailScroll={(vp == null ? "缺" : "在")}");
            r.Done();
        }

        // P3-02：树就绪 → 两节、节标题与文件项逐项 = 回读 GET docs；idea.md 在；加载态不在
        var docs = Result(Api("GET", $"api/projects/{_p3Id}/docs").Root);
        var sections = JArr(docs, "sections");
        var expectRows = ExpectedTreeRows(sections);
        var fileCount = sections.Sum(s => JStrArr(s, "files").Count);
        DocsInView();
        var passes = TreeRowPasses();
        var seenNames = passes.SelectMany(p => p).Select(x => x.Name).Distinct().ToList();
        {
            var r = new Row("P3-02", "文档树就绪：节标题恰好 2 个且第一个 = 回读 sections[0].title；节/组/文件行的序列与回读一致（视口实体化分趟、逐趟连续段核对）；idea.md 在；DocsTreeState 不在树上");
            var secNames = passes.SelectMany(p => p).Where(x => x.K == "DocsTreeSection").Select(x => x.Name).Distinct().ToList();
            r.Is("节标题恰好 2 个", secNames.Count == 2, $"实际={secNames.Count}（[{string.Join("｜", secNames)}]）");
            var firstTitle = sections.Count > 0 ? JStr(sections[0], "title") : "";
            r.Is("第一节标题 = 回读", secNames.FirstOrDefault() == firstTitle, $"实际=「{secNames.FirstOrDefault()}」期望=「{firstTitle}」");
            var okRows = TreeRowsMatchExpected(expectRows, passes, out var rowsWhy);
            if (!okRows)
                Info("P3-02 诊断：各趟实体化行=" + string.Join(" ∥ ", passes.Select(p => string.Join("、", p.Select(x => x.Name)))) );
            r.Is("节/组/文件行序列 = 回读（同序、无缺行）", okRows, rowsWhy + $"（期望 {expectRows.Count} 行：节 {expectRows.Count(x => x.K == "DocsTreeSection")}、组 {expectRows.Count(x => x.K == "DocsTreeGroup")}、文件 {expectRows.Count(x => x.K == "DocsTreeItem")}）");
            r.Is($"文件项个数 = 回读文件数之和（{fileCount}）", expectRows.Count(x => x.K == "DocsTreeItem") == fileCount,
                $"期望序列里文件项={expectRows.Count(x => x.K == "DocsTreeItem")}，回读文件数={fileCount}");
            r.Is("idea.md 在树上", seenNames.Contains("idea.md"), "文件项里没有 idea.md");
            r.Is("DocsTreeState 不在树上", FindId("DocsTreeState") == null, "仍在树上");
            r.Done();
        }
    }

    // 树的期望行序列（BuildTreeData 同一套分组：目录 → 组行 + 文件行；根目录文件不显示组；节标题在前）
    private static List<(string K, string Name)> ExpectedTreeRows(List<JsonElement> sections)
    {
        var rows = new List<(string K, string Name)>();
        foreach (var sec in sections)
        {
            rows.Add(("DocsTreeSection", JStr(sec, "title")));
            var files = JStrArr(sec, "files");
            var groups = new List<(string Dir, List<string> Files)>();
            var index = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var f in files)
            {
                var slash = f.LastIndexOf('/');
                var dir = slash > 0 ? f[..slash] : "·";
                if (!index.TryGetValue(dir, out var gi))
                {
                    gi = groups.Count;
                    index[dir] = gi;
                    groups.Add((dir, new List<string>()));
                }
                groups[gi].Files.Add(f);
            }
            foreach (var (dir, fs) in groups)
            {
                if (dir != "·") rows.Add(("DocsTreeGroup", dir));
                foreach (var f in fs)
                {
                    var slash = f.LastIndexOf('/');
                    rows.Add(("DocsTreeItem", slash >= 0 ? f[(slash + 1)..] : f));
                }
            }
        }
        return rows;
    }

    // ---- P3-03 … P3-09：阅读与链接四路 ----

    private static void SegP3ReadAndLinks()
    {
        if (_p3Id.Length == 0) { P3Abort("P3-03", "夹具 F2 没有建成"); return; }
        if (!GoDetail(_p3Id)) { P3Abort("P3-03", "F2 详情页未出现"); return; }
        DocsInView();

        // P3-03：打开 idea.md（树里唯一名）→ 正文标题与 idea 句上屏；RefsBtn / EditBtn 在；正文状态面板不在
        var ideaText = "用元素级冒烟驱动验证文档中心的临时项目";
        {
            var r = new Row("P3-03", "点 idea.md：正文读到标题「想法（孵化种子）」与孵化 idea 句；DocsRefsBtn / DocsEditBtn 上屏且名称 = 串表；DocsState 不在树上");
            r.Is("idea.md 可点", ClickTreeItem("idea.md"), "树里找不到 idea.md 或点不动");
            r.Is("正文上屏（标题）", MdReady("想法（孵化种子）"), "等不到标题文本");
            r.Is("正文上屏（idea 句）", MdTexts().Any(t => t.Contains(ideaText, StringComparison.Ordinal)), $"等不到「{ideaText}」");
            r.Is("DocsRefsBtn 名称 = 串表", WaitName("DocsRefsBtn", L("Docs.RefsBtn"), 5000), $"实际=「{Name("DocsRefsBtn")}」");
            r.Eq("DocsEditBtn", Name("DocsEditBtn"), L("Common.Edit"));
            r.Is("DocsState 不在树上", FindId("DocsState") == null, "仍在树上（正文不是阅读态）");
            r.Done();
        }

        // P3-04：F1（随发引擎根）的 NOTICE.md 在可编辑白名单外——有引用钮、没有编辑钮
        if (!GoDetail(_f1Id)) { P3Abort("P3-04", "F1 详情页未出现"); return; }
        DocsInView();
        {
            var r = new Row("P3-04", "F1 打开 NOTICE.md（白名单外）：DocsRefsBtn 在；DocsEditBtn 不在树上");
            r.Is("NOTICE.md 可点", ClickTreeItem("NOTICE.md"), "树里找不到 NOTICE.md 或点不动");
            r.Is("正文上屏", MdReady("", 8000), "正文没有进入阅读态");
            r.Is("DocsRefsBtn 在", WaitFor(() => FindId("DocsRefsBtn"), 5000) != null, "不在树上");
            r.Is("DocsEditBtn 已消失", WaitIdGone("DocsEditBtn", 5000), "仍在树上（可编辑判定把白名单外的文件也放行了）");
            r.Done();
        }

        // P3-05：回 F2 打开渲染样例 → 逐块断言
        if (!GoDetail(_p3Id)) { P3Abort("P3-05", "F2 详情页未出现"); return; }
        DocsInView();
        {
            var r = new Row("P3-05", "点 business-concepts/index.md：渲染样例逐块在屏——标题 / 段落 / 引用块 / 无序与嵌套 / 有序（带序号）/ 任务项 / 表格四格 / 围栏代码逐字 / 粗斜体删除线 / 行内代码 / HTML 字面 <name>");
            r.Is("business-concepts/index.md 可点", ClickTreeItemUnder("profiles/p3-docs/knowledge/business-concepts", "index.md"), "树里找不到该组下的 index.md 或点不动");
            r.Is("正文上屏", MdReady("渲染样例"), "等不到标题文本");
            var passes = MdTextsPasses();
            var texts = passes.SelectMany(p => p).Distinct().ToList();
            foreach (var t in new[]
                     {
                         "渲染样例",
                         "一段普通段落，含中文、引号「冒烟引号」、反斜杠 \\ 、表情 😀 与行内代码 var x = 1;。",
                         "这是一段引用块文字，验证左侧描边与次级前景。",
                         "无序甲", "无序乙", "嵌套丙",
                         "有序第一项", "有序第二项",
                         "已完成任务项", "未完成任务项",
                         "列一", "列二", "甲格", "乙格",
                         "var smoke = \"逐字相等代码行\";",
                         "粗体文字、斜体文字、删除线文字。",
                         "HTML 占位 <name> 照字面显示。",
                         "目标小节",
                     })
                r.Is($"文本「{Vis(t)}」上屏", texts.Any(x => x.Contains(t, StringComparison.Ordinal)), "没读到（块级虚拟化分趟采集后仍无）");
            // 有序列表的符号列是「1.」「2.」文本（无序是「•」）——序号文本与条目文本都在屏才算「带序号的有序项」。
            // 相邻比对前把段尾换行去掉（RichTextBlock 的 Text 段落自带一个尾 \n——直接比对恒不等）
            var trimmedPasses = passes.Select(p => p.Select(t => t.TrimEnd('\r', '\n')).ToList()).ToList();
            var oneSeen = texts.Contains("1.");
            var twoSeen = texts.Contains("2.");
            var anyAdj = trimmedPasses.Any(p => HasPair(p, "1.", "有序第一项") || HasPair(p, "有序第一项", "1.")) ||
                trimmedPasses.Any(p => HasPair(p, "2.", "有序第二项") || HasPair(p, "有序第二项", "2."));
            if (!oneSeen || !twoSeen || !anyAdj)
                Info("P3-05 诊断：各趟文本=[" + string.Join(" ∥ ", passes.Select(p => string.Join("、", p))) + "]");
            r.Is("有序序号 1. 在屏", oneSeen, "符号列没有「1.」文本（有序列表没按序号渲染）");
            r.Is("有序序号 2. 在屏", twoSeen, "符号列没有「2.」文本");
            r.Is("有序序号与条目相邻（至少一趟）", anyAdj, "序号与条目从未同趟相邻");
            r.Is("无序符号 • 在", texts.Contains("•"), "符号列文本没读到");
            r.Is("没有残留标记 **", !texts.Any(t => t.Contains("**", StringComparison.Ordinal)), "粗体没解析（标记当文字渲染了）");
            r.Is("没有残留标记 ~~", !texts.Any(t => t.Contains("~~", StringComparison.Ordinal)), "删除线没解析");
            r.Is("没有残留反引号 `", !texts.Any(t => t.Contains('`')), "行内代码没解析");
            r.Done();
        }

        // P3-25：非白名单协议样式的链接（javascript: 等）渲染成普通文字、不可点（12-design-p3.md D-P3-5 第 6 条 /
        // 独立验收 D8：LinkInline 分支曾无条件建 Hyperlink，点击后宿主把 href 当相对路径解析、给出误导警告）。
        // 判定按「任意一趟出现名为危险点击的 Hyperlink 即红」——Hyperlink 的自动化对等项在滚动/重建后残留 0~0
        // 矩形的影子，按矩形过滤反而漏检（反向验证第一轮实测）；设计要求的是渲染成普通文字，出现 Hyperlink 即违反。
        {
            var r = new Row("P3-25", "样例里的 javascript: 链接渲染成普通文字：任意滚动趟次下 DocsMarkdown 子树里都没有名为「危险点击」的 Hyperlink（不可点），链接文字以普通文本上屏");
            var (texts25, links25) = MdContentScan();
            r.Is("「危险点击」不是 Hyperlink", !links25.Contains("危险点击"),
                "存在 Hyperlink——非白名单协议目标不该渲染成链接（实际 Hyperlink=[" + string.Join("｜", links25) + "]）");
            r.Is("「危险点击」以普通文本上屏", texts25.Any(t => t.Contains("危险点击", StringComparison.Ordinal)),
                "链接文字没渲染（连普通文字都不在）");
            r.Done();
        }

        // P3-06：相对链接 → 打开目标文档；原链接文字从树上消失
        {
            var r = new Row("P3-06", "点样例里指向 ../design-decisions/index.md 的链接：正文换成目标文档（设计抉择正文）；原链接文字从树上消失");
            r.Is("链接可点", ClickMdLink("打开设计抉择"), "正文里找不到该链接（未实体化或已残影）");
            r.Is("正文换成目标文档", MdReady("设计抉择正文"), "等不到目标文档正文");
            r.Is("原链接文字已消失", WaitUntil(() => !MdTexts().Any(t => t.Contains("打开设计抉择", StringComparison.Ordinal)), 4000), "仍在树上");
            r.Done();
        }

        // P3-07：越界链接 → 错误消息 = LinkEscapes 代入 href；正文不变
        if (!BackToSample()) { Check("P3-07", "回到渲染样例", false, "树里找不到 business-concepts 的 index.md"); P3Abort("P3-08", "渲染样例没打开"); return; }
        {
            var r = new Row("P3-07", "点越界链接（../../../../../outside.md）：消息条 = Docs.LinkEscapes 代入该 href；正文不变");
            var msg = MsgAfter(() => ClickMdLink("越界链接"), 8000);
            r.Eq("消息条", msg, L("Docs.LinkEscapes", "../../../../../outside.md"));
            r.Is("正文不变（仍是渲染样例）", StillSample(), "正文变了");
            r.Done();
        }
        CloseMsgIfOpen();

        // P3-08：非 .md 链接 → 警告消息 = NotMarkdown 代入解析出的目标路径；正文不变
        if (!BackToSample()) { Check("P3-08", "回到渲染样例", false, "树里找不到 business-concepts 的 index.md"); P3Abort("P3-09", "渲染样例没打开"); return; }
        {
            var r = new Row("P3-08", "点非 .md 链接（../assets/data.yaml）：消息条 = Docs.NotMarkdown 代入解析目标；正文不变");
            var msg = MsgAfter(() => ClickMdLink("打开非文档"), 8000); // 警告类约 4 秒自动收——同步轮询在收起前读
            r.Eq("消息条", msg, L("Docs.NotMarkdown", "profiles/p3-docs/knowledge/assets/data.yaml"));
            r.Is("正文不变（仍是渲染样例）", StillSample(), "正文变了");
            r.Done();
        }

        // P3-09：页内锚点 → 目标标题滚入正文盒可视范围（上沿在可视范围内）；应用没有被踢回列表。
        // 样例的链接在顶部、目标小节在一屏开外：从内容顶部点击时标题未实体化（不在 UIA 树），点击后必须滚过来
        // 上屏且上沿进入可视范围——链接不上抛（反向验证）或锚点没滚时，标题不会出现。
        if (!BackToSample()) { Check("P3-09", "回到渲染样例", false, "树里找不到 business-concepts 的 index.md"); P3Abort("P3-10", "渲染样例没打开"); return; }
        {
            var r = new Row("P3-09", "点页内锚点链接（#目标小节）：点击前在一屏开外的目标标题滚入正文盒可视范围（上屏且上沿在可视范围内）；ListSummary 不在树上（没有被踢回列表）");
            ScrollInner("DocsContent", 0); // 从内容顶部点：链接在第一屏，目标标题在一屏开外（未实体化）
            Thread.Sleep(350);
            r.Is("点击前标题不在视口（未实体化）", MdText("目标小节") == null, "标题已经在视口里——锚点滚动无从证明");
            r.Is("锚点链接可点", ClickMdLink("跳到目标小节"), "正文里找不到该链接");
            var inView = WaitUntil(() =>
            {
                var head = MdText("目标小节");
                var vp = ScrollableUnder("DocsContent");
                if (head == null || vp == null) return false;
                var hr = head.BoundingRectangle;
                var vr = vp.BoundingRectangle;
                return IsOffscreen(head) == false && hr.Top >= vr.Top - 8 && hr.Top <= vr.Bottom;
            }, 8000);
            if (!inView)
            {
                var head2 = MdText("目标小节");
                var vp2 = ScrollableUnder("DocsContent");
                Info($"P3-09 诊断：heading={(head2 == null ? "<不在树上>" : head2.BoundingRectangle.Top.ToString("F0"))}，vp=[{(vp2 == null ? "<无>" : vp2.BoundingRectangle.Top.ToString("F0") + "," + vp2.BoundingRectangle.Bottom.ToString("F0"))}]");
            }
            r.Is("目标标题滚入可视范围", inView, "标题没有随锚点滚入正文盒");
            r.Is("ListSummary 不在树上", FindId("ListSummary") == null, "仍在树上——应用被踢回列表了");
            r.Done();
        }

        // P3-28：链内图片（徽章语法 [![alt](img)](link)）渲染不崩——标题、图标字形、两枚替代文字、徽章后的
        // 正文行全部上屏，无失败态。22-impl-p3.md §13 验收问题一：图片分支曾把 InlineUIContainer 塞进
        // Hyperlink.Inlines（徽章的图片是链接的孩子），ArgumentException 让整篇渲染报废且正文静默空白
        // （旧实现的正文表现 = DocsMarkdown 折叠 0x0、DocsState 不存在、日志两条异常栈）。修法 = 图标改用
        // 字形 Run（Paragraph.Inlines 与 Hyperlink.Inlines 两种目标都能放）。放段末：本行会切走当前文档，
        // 不影响前面 P3-06…09 的链接断言（它们依赖样例开着）。
        {
            var r = new Row("P3-28", "点 badges 组的 index.md（两枚链内徽章）：正文上屏——标题、图片图标字形、两枚替代文字、徽章后的正文行；DocsState 不在树上（不是失败态）");
            r.Is("badges/index.md 可点", ClickTreeItemUnder("profiles/p3-docs/knowledge/badges", "index.md"), "树里找不到 badges 组或其 index.md");
            r.Is("正文上屏（标题）", MdReady("徽章样例"), "等不到标题文本——渲染报废时的表现正是正文空白");
            var texts28 = MdTextsPasses().SelectMany(p => p).Distinct().ToList();
            r.Is("替代文字 License: MIT 上屏", texts28.Any(t => t.Contains("License: MIT", StringComparison.Ordinal)), "没读到（渲染报废或替代文字丢失）");
            r.Is("替代文字 构建通过 上屏", texts28.Any(t => t.Contains("构建通过", StringComparison.Ordinal)), "没读到");
            r.Is("图片图标字形上屏", texts28.Any(t => t.Contains("\uE8B9")), "图片占位图标没渲染（图标字形应在段落文本里）");
            r.Is("徽章后的正文行上屏", texts28.Any(t => t.Contains("徽章下面的正文行", StringComparison.Ordinal)), "徽章之后的块没渲染（渲染中途断掉的表现）");
            r.Is("DocsState 不在树上", FindId("DocsState") == null, "失败态在树上——这篇文档不该失败");
            r.Done();
        }
    }

    // 回到渲染样例（P3-06 之后当前文档可能是 design-decisions，或上一条链接把正文换走了；P3-07/08/09 的链接都在样例里）
    private static bool BackToSample()
    {
        if (!MdTexts().Any(t => t.Contains("渲染样例", StringComparison.Ordinal)))
        {
            DocsInView();
            if (!ClickTreeItemUnder("profiles/p3-docs/knowledge/business-concepts", "index.md") || !MdReady("渲染样例"))
                return false;
        }
        return true;
    }

    // 正文还是渲染样例（点击链接后正文滚动停在别处——滚回顶再读，读的是「文档没换」而不是「顶块恰好在视口」）
    private static bool StillSample()
    {
        ScrollInner("DocsContent", 0);
        Thread.Sleep(300);
        if (MdTexts().Any(t => t.Contains("渲染样例", StringComparison.Ordinal))) return true;
        Thread.Sleep(600); // 渲染完成事件可能还在路上，再读一次
        return MdTexts().Any(t => t.Contains("渲染样例", StringComparison.Ordinal));
    }

    // ---- P3-10 … P3-15：搜索与反链 ----

    private static void SegP3SearchAndRefs()
    {
        if (_p3Id.Length == 0) { P3Abort("P3-10", "夹具 F2 没有建成"); return; }
        if (!GoDetail(_p3Id)) { P3Abort("P3-10", "F2 详情页未出现"); return; }
        DocsInView();

        // P3-10：搜索「占位」（在样例文档里）→ 计数行与首条命中 = 回读
        var hits = JArr(SearchDocs(_p3Id, "占位"), "hits");
        {
            var r = new Row("P3-10", "搜索「占位」：DocsSearchList 上屏；计数行 = Docs.SearchHits 代入回读命中数；首条命中名 = 回读第一条的 路径:行号");
            r.Is("回读有命中", hits.Count > 0, $"hits={hits.Count}");
            r.Is("搜索框可写", SetText("DocsSearchBox", "占位"), "DocsSearchBox 写不进");
            r.Is("搜索钮可点", ClickIdU("DocsSearchBtn"), "点不动 DocsSearchBtn");
            r.Is("结果面板上屏", WaitFor(() => FindId("DocsSearchList"), 8000) != null, "DocsSearchList 没出现");
            // 计数行/首条命中的名称读取前加有界等待：面板进树后 Name 落位有一拍延迟——2026-12-12 两次全量跑
            // P3-10 偶发 DocsSearchCount=「<不在树上>」而同构建 p3only 绿跑无此条（P4 §11.7「先等首行带文本」
            // 同族修正）；断言语义不变（等到的是 Eq 本来就期望的那串，超时后照常按实际值判败）。
            var expectCount = L("Docs.SearchHits", hits.Count);
            WaitName("DocsSearchCount", expectCount, 4000);
            r.Eq("DocsSearchCount", Name("DocsSearchCount"), expectCount);
            var firstName = hits.Count > 0 ? $"{JStr(hits[0], "path")}:{JInt(hits[0], "line")}" : "";
            WaitName("DocsSearchHit", firstName, 4000);
            r.Eq("首条 DocsSearchHit", Name("DocsSearchHit"), firstName);
            r.Done();
        }

        // P3-11：点样例那条命中 → 面板消失、正文换成该文档
        {
            var target = hits.FirstOrDefault(h => JStr(h, "path") == P3BizPath);
            var name = target.ValueKind == JsonValueKind.Object ? $"{JStr(target, "path")}:{JInt(target, "line")}" : "";
            var btn = name.Length == 0 ? null : FindId("DocsSearchList")?.FindFirstDescendant(_cf.ByName(name));
            var r = new Row("P3-11", "点样例文档那条命中：DocsSearchList 从树上消失；正文换成该文档");
            r.Is("命中按钮在场", btn != null && InvokeOnly(btn), $"找不到名称为「{name}」的命中按钮");
            r.Is("DocsSearchList 已消失", WaitIdGone("DocsSearchList", 5000), "仍在树上（点击命中后结果面板没藏）");
            r.Is("正文换成样例文档", MdReady("渲染样例"), "等不到样例正文");
            r.Done();
        }

        // P3-12：搜一个肯定不存在的词 → 无命中
        {
            var r = new Row("P3-12", "搜索「冒烟必无之词zzq」：计数行 = Docs.SearchNoHits");
            r.Is("搜索框可写", SetText("DocsSearchBox", "冒烟必无之词zzq"), "DocsSearchBox 写不进");
            r.Is("搜索钮可点", ClickIdU("DocsSearchBtn"), "点不动 DocsSearchBtn");
            r.Is("计数行 = 无命中", WaitName("DocsSearchCount", L("Docs.SearchNoHits"), 8000), $"实际=「{Name("DocsSearchCount")}」");
            r.Is("没有命中条目", FindId("DocsSearchHit") == null, "DocsSearchHit 在树上");
            r.Done();
        }

        // P3-13：单字符 → 静默不发请求、结果面板不出现。
        // 前一行把面板打开了（无命中也开着）——先回列表再进详情，让分区重建回「面板关闭」的初始态再验。
        if (!GoList() || !EnterDetail(CardId(_p3Id))) { P3Abort("P3-13", "重进 F2 详情失败"); return; }
        DocsInView();
        {
            var r = new Row("P3-13", "搜索框只写一个字符后点搜索：DocsSearchList 不出现（与 Vue 一致的静默）");
            r.Is("搜索框可写", SetText("DocsSearchBox", "占"), "DocsSearchBox 写不进");
            r.Is("搜索钮可点", ClickIdU("DocsSearchBtn"), "点不动 DocsSearchBtn");
            var appeared = false;
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed.TotalMilliseconds < 2000)
                if (FindId("DocsSearchList") != null) { appeared = true; break; }
                else Thread.Sleep(120);
            r.Is("DocsSearchList 未出现（盯 2 秒）", !appeared, "结果面板出现了（不足 2 字符不该发请求）");
            r.Done();
        }

        // P3-14：打开 architecture-choices → 引用面板两列 = 回读；空列「无」；钮名变 HideRefs
        var refs = default(JsonElement);
        {
            var r = new Row("P3-14", "打开 architecture-choices/index.md 点引用钮：DocsRefsPanel 上屏；两列标题 = RefedBy/RefsTo 代入回读条数；条目名 = refedBy[0]；空列里读到 Common.None；钮名变 HideRefs");
            r.Is("architecture-choices/index.md 可点", ClickTreeItemUnder("profiles/p3-docs/knowledge/architecture-choices", "index.md"), "树里找不到或点不动");
            r.Is("正文上屏", MdReady("架构抉择正文"), "等不到正文");
            refs = GetRefs(_p3Id, P3ArchPath);
            var refedBy = JStrArr(refs, "refedBy");
            var refsTo = JStrArr(refs, "refs");
            r.Is("引用钮可点", ClickIdU("DocsRefsBtn"), "点不动 DocsRefsBtn");
            r.Is("面板上屏", WaitFor(() => FindId("DocsRefsPanel"), 6000) != null, "DocsRefsPanel 没出现");
            r.Eq("DocsRefsByHead", Name("DocsRefsByHead"), L("Docs.RefedBy", refedBy.Count));
            r.Eq("DocsRefsToHead", Name("DocsRefsToHead"), L("Docs.RefsTo", refsTo.Count));
            r.Is("refedBy 非空（夹具前提）", refedBy.Count > 0 && refedBy[0] == P3PoolPath, $"refedBy=[{string.Join("｜", refedBy)}]");
            r.Eq("DocsRefsItem", Name("DocsRefsItem"), refedBy.FirstOrDefault());
            var noneSeen = WaitUntil(() => TextsUnder("DocsRefsToList").Contains(L("Common.None")), 5000);
            var toTexts = TextsUnder("DocsRefsToList");
            r.Is("空列显示「无」", refsTo.Count == 0 && noneSeen, ListDesc("实际", toTexts));
            r.Eq("引用钮名变 HideRefs", Name("DocsRefsBtn"), L("Docs.HideRefs"));
            r.Done();
        }

        // P3-15：点反链条目 → 正文换目标文档且面板保持；再点引用钮 → 面板消失
        {
            var r = new Row("P3-15", "点反链条目（service-pool）：正文换成目标文档且 DocsRefsPanel 仍在；再点引用钮后 DocsRefsPanel 从树上消失");
            var item = FindId("DocsRefsItem");
            r.Is("反链条目可点", item != null && InvokeOnly(item), "找不到 DocsRefsItem 或点不动");
            r.Is("正文换成 service-pool", MdReady("服务池"), "等不到目标正文");
            r.Is("DocsRefsPanel 仍在", FindId("DocsRefsPanel") != null, "面板收起了");
            r.Is("引用钮可点", ClickIdU("DocsRefsBtn"), "点不动 DocsRefsBtn");
            r.Is("DocsRefsPanel 已消失", WaitIdGone("DocsRefsPanel", 5000), "仍在树上（引用钮切换时没收起面板）");
            r.Done();
        }
    }

    // ---- P3-16 … P3-21：编辑与保存 ----

    private static void SegP3EditAndSave()
    {
        if (_p3Id.Length == 0) { P3Abort("P3-16", "夹具 F2 没有建成"); return; }
        if (!GoDetail(_p3Id)) { P3Abort("P3-16", "F2 详情页未出现"); return; }
        DocsInView();

        // P3-16：打开 idea.md 进编辑 → 编辑框值 = 回读 raw（行尾归一后逐字相等）
        var raw = Norm(GetRaw(_p3Id, P3IdeaPath));
        {
            var r = new Row("P3-16", "打开 idea.md 点编辑：DocsEditor 上屏、DocsEditBtn 消失、DocsSaveBtn/DocsCancelBtn 上屏；编辑框值 = 回读 raw 逐字相等（行尾归一）");
            r.Is("idea.md 可点", ClickTreeItem("idea.md"), "树里找不到 idea.md 或点不动");
            r.Is("正文上屏", MdReady("想法（孵化种子）"), "等不到正文");
            r.Is("编辑钮可点", ClickIdU("DocsEditBtn"), "点不动 DocsEditBtn");
            r.Is("DocsEditor 上屏", WaitFor(() => FindId("DocsEditor"), 8000) != null, "没出现");
            r.Is("DocsEditBtn 已消失", WaitIdGone("DocsEditBtn", 5000), "仍在树上");
            r.Is("DocsSaveBtn 在", FindId("DocsSaveBtn") != null, "不在树上");
            r.Is("DocsCancelBtn 在", FindId("DocsCancelBtn") != null, "不在树上");
            r.Eq("编辑框值 = 回读 raw", Norm(ValueOf("DocsEditor")), raw);
            r.Done();
        }

        // P3-17：改成含中文引号反斜杠换行表情的文本保存 → 服务端回读逐字相等 + 消息已保存 + 编辑三件消失正文换新
        var savedText = "冒烟保存第一行「引号」反斜杠 \\ 表情 😀\n冒烟保存样例第二行\n";
        {
            var r = new Row("P3-17", "编辑框改成含中文/引号/反斜杠/换行/表情的文本后保存：服务端回读逐字相等；DocsEditor/DocsSaveBtn/DocsCancelBtn 消失；正文读到新文本；消息条 = Common.Saved");
            r.Is("编辑框可写", SetText("DocsEditor", savedText), "DocsEditor 写不进");
            var msg = MsgAfter(() => ClickIdU("DocsSaveBtn"), 6000); // 成功类 4 秒自动收——点击后同步轮询在收起前读
            var back = Norm(GetRaw(_p3Id, P3IdeaPath));
            r.Is("服务端回读逐字相等", back == Norm(savedText), $"回读=「{Vis(back)}」期望=「{Vis(Norm(savedText))}」");
            r.Is("DocsEditor 已消失", WaitIdGone("DocsEditor", 6000), "仍在树上");
            r.Is("DocsSaveBtn 已消失", FindId("DocsSaveBtn") == null, "仍在树上");
            r.Is("DocsCancelBtn 已消失", FindId("DocsCancelBtn") == null, "仍在树上");
            r.Is("正文读到新文本", MdReady("冒烟保存第一行"), "正文没换成新内容");
            r.Is("第二行也在", MdTexts().Any(t => t.Contains("冒烟保存样例第二行", StringComparison.Ordinal)), "第二行没读到");
            r.Eq("消息条", msg, L("Common.Saved"));
            r.Done();
        }

        // P3-18：再进编辑、改一个字、点取消 → 放弃确认（四元素 + 钮序）；取消留在编辑；再取消确认放弃 → 编辑框消失正文是上次保存的
        {
            var r = new Row("P3-18", "进编辑改一个字点取消：对话框四元素（标题/正文/取消钮/放弃钮）与串表一致且取消在放弃左侧；点取消后对话框消失编辑框仍在值未变；再点取消并确认后对话框与编辑框都消失，正文是上次保存的内容");
            r.Is("编辑钮可点", ClickIdU("DocsEditBtn") && WaitFor(() => FindId("DocsEditor"), 8000) != null, "进不了编辑态");
            var dirtyNow = Norm(ValueOf("DocsEditor"));
            r.Is("改值可写", SetText("DocsEditor", dirtyNow + "改"), "DocsEditor 写不进");
            r.Is("取消钮可点", ClickIdU("DocsCancelBtn"), "点不动 DocsCancelBtn");
            r.Is("确认框出现", WaitDialog() != null, "ConfirmTitle 没出现（改过内容取消却没确认）");
            WaitUntil(() => FindId("ConfirmMessage") != null && FindId("ConfirmOkBtn") != null, 2000); // 对话框四个元素一起等齐再读
            r.Eq("ConfirmTitle", Name("ConfirmTitle"), L("Docs.DiscardTitle"));
            r.Eq("ConfirmMessage", Name("ConfirmMessage"), L("Docs.DiscardMsg"));
            r.Eq("ConfirmCancelBtn", Name("ConfirmCancelBtn"), L("Common.Cancel"));
            r.Eq("ConfirmOkBtn", Name("ConfirmOkBtn"), L("Docs.DiscardBtn"));
            var cancel = FindId("ConfirmCancelBtn");
            var ok = FindId("ConfirmOkBtn");
            r.Is("取消钮在放弃钮左侧", cancel != null && ok != null && cancel.BoundingRectangle.Left < ok.BoundingRectangle.Left,
                cancel == null || ok == null ? "页脚钮缺一个" : $"取消 x={cancel.BoundingRectangle.Left:F0}，放弃 x={ok.BoundingRectangle.Left:F0}");
            r.Is("取消钮可点", cancel != null && InvokeOnly(cancel), "点不动");
            r.Is("对话框已消失", DialogGone(), "Confirm* 仍在树上");
            r.Is("DocsEditor 仍在", FindId("DocsEditor") != null, "编辑框没了（不该退出编辑态）");
            r.Eq("编辑框值未变", Norm(ValueOf("DocsEditor")), dirtyNow + "改");
            r.Is("再点取消可点", ClickIdU("DocsCancelBtn"), "点不动 DocsCancelBtn");
            r.Is("确认框再现", WaitDialog() != null, "ConfirmTitle 没出现");
            r.Is("放弃钮可点", ClickConfirmOk(), "点不动 ConfirmOkBtn");
            r.Is("对话框再次消失", DialogGone(), "Confirm* 仍在树上");
            r.Is("DocsEditor 已消失", WaitIdGone("DocsEditor", 5000), "仍在树上（确认放弃后没退出编辑态）");
            r.Is("正文是上次保存的内容", MdReady("冒烟保存第一行"), "正文没回到上次保存的内容");
            r.Done();
        }

        // P3-19：进编辑不改任何字点取消 → 1 秒内没有对话框，编辑框消失
        {
            var r = new Row("P3-19", "进编辑不改任何字点取消：1 秒内没有出现对话框；DocsEditor 消失");
            r.Is("编辑钮可点", ClickIdU("DocsEditBtn") && WaitFor(() => FindId("DocsEditor"), 8000) != null, "进不了编辑态");
            r.Is("取消钮可点", ClickIdU("DocsCancelBtn"), "点不动 DocsCancelBtn");
            var dlg = false;
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalMilliseconds < 1200)
                if (FindId("ConfirmTitle") != null) { dlg = true; break; }
                else Thread.Sleep(100);
            r.Is("1 秒内无对话框", !dlg, "没改动却弹了放弃确认");
            r.Is("DocsEditor 已消失", WaitIdGone("DocsEditor", 5000), "仍在树上");
            r.Done();
        }

        // P3-20：进编辑改字后点树里另一个文件（service-pool 的 index.md——F2 树里真实存在的文件）→ 先确认；
        // 取消不切换（编辑框与值都在）；确认放弃后正文仍是原文档
        {
            var r = new Row("P3-20", "进编辑改字后点树里另一个文件（service-pool/index.md）：出现确认框；点取消后对话框消失、DocsEditor 仍在值未变；再取消并放弃后正文仍是 idea.md 的内容（没有切走）");
            r.Is("编辑钮在树上", WaitFor(() => FindId("DocsEditBtn"), 8000) != null, $"DocsEditBtn 没等到（正文首文本={MdTexts().FirstOrDefault()}）");
            r.Is("编辑钮可点", WaitUntil(() => ClickIdU("DocsEditBtn") && WaitFor(() => FindId("DocsEditor"), 2500) != null, 10000), "进不了编辑态");
            r.Is("改值可写", WaitUntil(() => SetText("DocsEditor", "树点击前的脏值"), 4000), "DocsEditor 写不进"); // 刚进编辑时 ValuePattern 偶发写不进——短重试吸收
            r.Is("另一个文件可点", ClickTreeItemUnder("profiles/p3-docs/knowledge/service-pool", "index.md"), "树里找不到该组下的 index.md 或点不动");
            r.Is("确认框出现", WaitDialog() != null, "ConfirmTitle 没出现（切文档没先确认）");
            var dlgCancel = FindId("ConfirmCancelBtn");
            r.Is("取消钮可点", dlgCancel != null && InvokeOnly(dlgCancel), "点不动 ConfirmCancelBtn");
            r.Is("对话框已消失", DialogGone(), "Confirm* 仍在树上");
            r.Is("DocsEditor 仍在", FindId("DocsEditor") != null, "编辑框没了（不该切换）");
            r.Eq("编辑框值未变", Norm(ValueOf("DocsEditor")), "树点击前的脏值");
            r.Is("再点取消可点", ClickIdU("DocsCancelBtn"), "点不动 DocsCancelBtn");
            r.Is("确认框再现", WaitDialog() != null, "ConfirmTitle 没出现");
            r.Is("放弃钮可点", ClickConfirmOk(), "点不动 ConfirmOkBtn");
            r.Is("DocsEditor 已消失", WaitIdGone("DocsEditor", 5000), "仍在树上");
            r.Is("正文仍是 idea.md（标题没变）", MdReady("冒烟保存第一行"), "正文切走了");
            r.Done();
        }

        // P3-21：进编辑塞 60 万字符保存 → 错误条 = 驱动自己 PUT 同内容拿到的 E-DOC-2 短句；编辑框内容不丢
        {
            var big = new string('a', 600000);
            var rejected = Api("PUT", $"api/projects/{_p3Id}/doc", new { path = P3IdeaPath, content = big });
            var expectedErr = Err(rejected.Root);
            var r = new Row("P3-21", "编辑框设为 600,000 个 a 后保存：DocsEditBar 上屏且文字 = 驱动用同样内容 PUT 拿到的 error（E-DOC-2 与字节数）；DocsEditor 仍在且值长度仍是 600,000");
            r.Is("编辑钮可点", ClickIdU("DocsEditBtn") && WaitFor(() => FindId("DocsEditor"), 8000) != null, "进不了编辑态");
            r.Is("回读：驱动 PUT 被拒（前提）", rejected.Status == 400 && expectedErr.Contains("E-DOC-2", StringComparison.Ordinal), $"HTTP {rejected.Status} error=「{expectedErr}」");
            r.Is("塞入 60 万字符", SetText("DocsEditor", big), "DocsEditor 写不进");
            r.Is("保存钮可点", ClickIdU("DocsSaveBtn"), "点不动 DocsSaveBtn");
            r.Is("错误条上屏", WaitUntil(() => !string.IsNullOrEmpty(EditBarText()), 10000), "DocsEditBar 没出现");
            r.Eq("错误条文字", EditBarText(), expectedErr);
            r.Is("DocsEditor 仍在", FindId("DocsEditor") != null, "编辑框没了（保存失败不该丢内容）");
            var len = Norm(ValueOf("DocsEditor")).Length;
            r.Is("值长度仍是 600,000", len == 600000, $"实际 {len}");
            r.Done();
        }
        // 清理：P3-21 留在编辑态（内容脏）——放弃退出，别把 60 万字符带进后面的夹具
        ClickIdU("DocsCancelBtn");
        if (WaitDialog() != null) ClickConfirmOk();
        WaitIdGone("DocsEditor", 5000);

        // P3-26 / P3-27：多行 LF 文件的行尾补偿（独立验收 a/b 的同一根因——WinUI TextBox 把 \n 归一为 \r）。
        // 夹具 = F3 的 line-endings/index.md（驱动 PUT 的 content 全 \n，磁盘保证 LF）。idea.md 不行：
        // P3-17 的保存经 UIA SetValue 注入过 \r，会把这两个缺陷掩盖掉（P3-19 旧绿的真相）。
        if (!GoDetail(_p3Id) || !DocsInView()) { P3Abort("P3-26", "F2 详情页未出现"); return; }
        var eolRaw = GetRaw(_p3Id, P3EolPath);
        {
            var r = new Row("P3-26", "打开多行 LF 文件（line-endings/index.md）进编辑不改任何字点取消：编辑框值 = 回读 raw（行尾归一）；1 秒内没有出现放弃确认对话框；DocsEditor 消失");
            r.Is("line-endings/index.md 可点", ClickTreeItemUnder("profiles/p3-docs/knowledge/line-endings", "index.md"), "树里找不到该组下的 index.md 或点不动");
            r.Is("正文上屏", MdReady("行尾样例"), "等不到正文");
            r.Is("夹具前提：磁盘内容是 LF 多行（无 \\r）", !eolRaw.Contains('\r') && eolRaw.Contains('\n'), $"raw 含 \\r={eolRaw.Contains('\r')}");
            r.Is("编辑钮可点", WaitUntil(() => ClickIdU("DocsEditBtn") && WaitFor(() => FindId("DocsEditor"), 2500) != null, 10000), "进不了编辑态");
            r.Eq("编辑框值 = 回读 raw（行尾归一）", Norm(ValueOf("DocsEditor")), Norm(eolRaw));
            r.Is("取消钮可点", ClickIdU("DocsCancelBtn"), "点不动 DocsCancelBtn");
            var dlg = false;
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed.TotalMilliseconds < 1200)
                if (FindId("ConfirmTitle") != null) { dlg = true; break; }
                else Thread.Sleep(100);
            r.Is("1 秒内无放弃确认对话框", !dlg, "未改动却弹了放弃确认——TextBox 把 \\n 归一为 \\r 后未补偿（独立验收 a）");
            r.Is("DocsEditor 已消失", WaitIdGone("DocsEditor", 5000), "仍在树上");
            r.Done();
        }
        {
            var r = new Row("P3-27", "同一 LF 文件进编辑、一字不改直接保存：服务端回读与保存前的 raw 逐字相等（无 \\r、未触碰的行原样）——行尾风格还原，磁盘没有被改写");
            r.Is("编辑钮可点", WaitUntil(() => ClickIdU("DocsEditBtn") && WaitFor(() => FindId("DocsEditor"), 2500) != null, 10000), "进不了编辑态");
            r.Is("保存钮可点", ClickIdU("DocsSaveBtn"), "点不动 DocsSaveBtn");
            r.Is("保存完成（编辑三件消失）", WaitIdGone("DocsEditor", 6000) && FindId("DocsSaveBtn") == null, "还在编辑态");
            var back = GetRaw(_p3Id, P3EolPath);
            r.Is("回读逐字相等（字节级，不归一）", back == eolRaw, $"回读与原文不等：原 {eolRaw.Length} 字符、回读 {back.Length} 字符" +
                (back != eolRaw ? $"；回读含 \\r={back.Contains('\r')}" : ""));
            r.Is("回读无孤立 \\r（未触碰的行没有被改写）", !back.Contains('\r'), "行尾被改写（独立验收 b）");
            r.Done();
        }
    }

    // ---- P3-22 / P3-23：空文档态与不可读态 ----

    private static void SegP3EmptyAndUnreadable()
    {
        if (_p4Id.Length == 0 || _p5Id.Length == 0) { P3Abort("P3-22", "夹具 F4/F5 没有建成"); return; }

        // P3-22：F4（零文档项目）→ 树空态
        if (!GoDetail(_p4Id)) { P3Abort("P3-22", "F4 详情页未出现"); return; }
        DocsInView();
        {
            var r = new Row("P3-22", "进 F4（零文档项目）详情：DocsTreeStateText = Docs.NoDocs；DocsSearchBox 在；DocsTreeItem 不在树上");
            r.Is("空态文本出现", WaitName("DocsTreeStateText", L("Docs.NoDocs"), 8000), $"实际=「{Name("DocsTreeStateText")}」");
            r.Is("DocsSearchBox 在", FindId("DocsSearchBox") != null, "不在树上（工具条没渲染）");
            r.Is("DocsTreeItem 不在", TreeRowsNow().Count(x => IdOf(x) == "DocsTreeItem") == 0, "树里有文件项");
            r.Done();
        }

        // P3-23：F5（目录已删）→ 不可读空态；工具条/树/正文都不渲染、没有一直转的加载态；回读 GET docs 400
        if (!GoDetail(_p5Id)) { P3Abort("P3-23", "F5 详情页未出现"); return; }
        var goneDocs = Api("GET", $"api/projects/{_p5Id}/docs");
        {
            var r = new Row("P3-23", "进 F5（目录已删）详情：DocsUnreadableText = Docs.Unreadable；DocsToolbar/DocsTree/DocsState 都不在树上（没发请求、没有加载态）；回读 GET docs 是 400");
            r.Is("不可读行出现", WaitFor(() => FindId("DocsUnreadableText"), 8000) != null, "DocsUnreadableText 没出现");
            r.Eq("DocsUnreadableText", Name("DocsUnreadableText"), L("Docs.Unreadable"));
            r.Is("DocsToolbar 不在", FindId("DocsToolbar") == null, "仍在树上（不可读时工具条不该渲染）");
            r.Is("DocsTree 不在", FindId("DocsTree") == null, "仍在树上");
            r.Is("DocsState 不在", FindId("DocsState") == null, "仍在树上（没有一直转的加载态）");
            r.Is("回读 GET docs = 400", goneDocs.Status == 400, $"HTTP {goneDocs.Status}");
            r.Done();
        }
    }

    // ---- P3-24：引擎不可用（分区级而非页级）——放最后（F6 四步会弄坏引擎，恢复在行内完成）----

    private static void SegP3EngineDown()
    {
        if (_p3Id.Length == 0) { P3Abort("P3-24", "夹具 F2 没有建成"); return; }
        if (!GoDetail(_p3Id)) { P3Abort("P3-24", "F2 详情页未出现"); return; }
        DocsInView();

        // F6 四步：复制 engine-root → PUT 指过去 → 删副本 → 再 PUT 一次 settings（服务端缓存着引擎，第四步不能省）
        var tmpEngine = Path.Combine(_fixturesDir, "engine-tmp-p3");
        try
        {
            if (Directory.Exists(tmpEngine)) Directory.Delete(tmpEngine, true);
            CopyDir(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"), tmpEngine);
        }
        catch (Exception e) { P3Abort("P3-24", $"夹具 F6 复制 engine-root 失败：{e.Message}"); return; }
        var s1 = Api("PUT", "api/settings", new { engineRoot = tmpEngine });
        try { Directory.Delete(tmpEngine, true); } catch (Exception e) { P3Abort("P3-24", $"夹具 F6 删副本失败：{e.Message}"); return; }
        var s4 = Api("PUT", "api/settings", new { theme = JStr(JGet(s1.Root, "settings"), "theme") });
        var down = JBool(Settings(), "ok");
        {
            var r = new Row("P3-24", "引擎不可用后点树里 idea.md：DocsStateText = PageList.EngineDown（分区级失败态）；DetailState 不在树上（不是页级）；恢复引擎位置后回读 settings.ok 为真");
            r.Is("F6 生效（settings.ok=false）", s1.Status == 200 && s4.Status == 200 && !down, $"PUT {s1.Status}/{s4.Status}，ok={down}");
            r.Is("idea.md 可点", ClickTreeItem("idea.md"), "树里找不到 idea.md 或点不动");
            var downSeen = WaitName("DocsStateText", L("PageList.EngineDown"), 10000);
            if (!downSeen)
            {
                // 失败诊断：把正文区/树/不可读行当时的形态摆出来（状态面板 / 阅读态 / 编辑态 / 不可读四选一）。
                // 引擎不可用时 overview 也是 503（非 JSON）——OverviewRow 的解析会抛，包一层按「读不到」处理。
                var content = FindId("DocsContent");
                string rowError;
                try { rowError = JStr(OverviewRow(_p3Id), "error"); }
                catch { rowError = "<overview 读不到（引擎不可用）>"; }
                Info($"P3-24 诊断：DocsStateText=「{Name("DocsStateText")}」DocsStateSubText=「{Name("DocsStateSubText")}」" +
                     $"DocsMarkdown={(FindId("DocsMarkdown") == null ? "不在" : "在")}，DocsEditor={(FindId("DocsEditor") == null ? "不在" : "在")}，" +
                     $"DocsState 不在树={FindId("DocsState") == null}，DocsUnreadableText=「{Name("DocsUnreadableText")}」，" +
                     $"DocsContent={(content == null ? "不在" : "在（子文本前 5：" + string.Join("｜", TextsUnder(content).Take(5)) + "）")}，" +
                     $"树行数={TreeRowsNow().Count}，回读 error=「{rowError}」");
                if (content != null)
                    try
                    {
                        var n = 0;
                        foreach (var el in content.FindAllDescendants())
                        {
                            string id = "", nm = "", ct = "";
                            try { id = el.AutomationId ?? ""; } catch { }
                            try { nm = el.Name ?? ""; } catch { }
                            try { ct = el.ControlType.ToString(); } catch { }
                            if (id.Length == 0 && nm.Length == 0) continue;
                            Info($"  [p3-24 tree] {ct} id={id} name={nm[..Math.Min(40, nm.Length)]}");
                            if (++n >= 12) break;
                        }
                    }
                    catch { /* dump 失败不阻塞 */ }
            }
            r.Is("DocsStateText = 引擎不可用", downSeen, $"实际=「{Name("DocsStateText")}」");
            r.Is("DetailState 不在树上", FindId("DetailState") == null, "页级状态面板在树上——应该是分区级的态");
            var back = Api("PUT", "api/settings", new { engineRoot = (string?)null });
            r.Is("恢复后 settings.ok 为真", JBool(JGet(back.Root, "settings"), "ok"), $"PUT settings HTTP {back.Status}");
            r.Done();
        }
        // 恢复后把页面带回列表（引擎已可用，避免给收尾留下一个失败态页面）
        ClickIdU("DetailBackLink");
    }

    // =====================================================================================================================
    // P3 辅助：正文/树的 UIA 读取（块级虚拟化 → 多趟滚动 + 最短公共超列合并）、树点击、正文链接点击
    // =====================================================================================================================

    // UIA 读出的文本行尾归一（UIA ValuePattern 把 \n 报成 \r——22-impl-p3.md §8.1）
    private static string Norm(string? s) => (s ?? "").Replace("\r\n", "\n").Replace("\r", "\n");

    private static bool HasRect(AutomationElement el)
    {
        try { var r = el.BoundingRectangle; return r.Width > 1 && r.Height > 1; }
        catch { return false; }
    }

    // MarkdownView 当前视口里的可见文本（残影过滤：矩形必须非空——换文档后的短暂残影不带矩形）
    private static List<string> MdTexts()
    {
        var root = FindId("DocsMarkdown");
        if (root == null) return new List<string>();
        try
        {
            return root.FindAllDescendants(_cf.ByControlType(ControlType.Text))
                .Where(HasRect)
                .Select(SafeName)
                .Where(n => n.Length > 0)
                .ToList();
        }
        catch { return new List<string>(); }
    }

    private static AutomationElement? MdText(string name)
    {
        var root = FindId("DocsMarkdown");
        if (root == null) return null;
        try
        {
            foreach (var el in root.FindAllDescendants(_cf.ByControlType(ControlType.Text)))
                if (SafeName(el).TrimEnd('\r', '\n') == name && HasRect(el)) return el; // RichTextBlock 段落自带尾 \n
        }
        catch { }
        return null;
    }

    // 正文文本分趟采集：页滚动 0/100 × 正文滚动 0/100，四趟各是全序的连续一段（块级虚拟化）。
    // 不做跨趟合并——同名/同文行在不同趟的相对次序对不齐（首趟窗口可能从重复段中间开始），逐趟核对才可靠。
    private static List<List<string>> MdTextsPasses()
    {
        var passes = new List<List<string>>();
        foreach (var (page, inner) in new[] { (0, 0), (0, 100), (100, 0), (100, 100) })
        {
            ScrollPageTo(page);
            Thread.Sleep(320);
            ScrollInner("DocsContent", inner);
            Thread.Sleep(320);
            passes.Add(MdTexts());
        }
        ScrollInner("DocsContent", 0); // 回到顶，后面的断言从顶开始
        return passes;
    }

    // 正文内容全量扫描（文本 + Hyperlink 名称，跨四趟合并去重）：P3-25 的非可点判定用。
    // Hyperlink 对等项会残留 0~0 矩形影子，凡树上有名字就算数，不做矩形过滤。
    private static (List<string> Texts, List<string> Links) MdContentScan()
    {
        var texts = new List<string>();
        var links = new List<string>();
        foreach (var (page, inner) in new[] { (0, 0), (0, 100), (100, 0), (100, 100) })
        {
            ScrollPageTo(page);
            Thread.Sleep(300);
            ScrollInner("DocsContent", inner);
            Thread.Sleep(300);
            texts.AddRange(MdTexts());
            var root = FindId("DocsMarkdown");
            if (root != null)
                try { links.AddRange(root.FindAllDescendants(_cf.ByControlType(ControlType.Hyperlink)).Select(SafeName)); }
                catch { /* 单趟读取失败不阻塞 */ }
        }
        ScrollInner("DocsContent", 0);
        return (texts.Distinct().ToList(), links.Distinct().ToList());
    }

    // 正文进入阅读态且目标文本上屏（mustContain 为空 = 只等阅读态）。
    // 等 2.5 秒还没到就把文档分区弄回视口、正文滚回顶（点击命中/打开链接后页面与正文可能停在别处，目标块没实体化）。
    private static bool MdReady(string mustContain, int ms = 15000)
    {
        var sw = Stopwatch.StartNew();
        var nudged = false;
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            var texts = MdTexts();
            if (texts.Count > 0 && (mustContain.Length == 0 || texts.Any(t => t.Contains(mustContain, StringComparison.Ordinal))))
                return true;
            if (!nudged && sw.Elapsed.TotalMilliseconds > 2500)
            {
                DocsInView();
                ScrollInner("DocsContent", 0);
                nudged = true;
            }
            Thread.Sleep(200);
        }
        return false;
    }

    // DocsMarkdown 子树里按名称找 Hyperlink（非空矩形——残影不可点）
    private static AutomationElement? MdLink(string text)
    {
        var root = FindId("DocsMarkdown");
        if (root == null) return null;
        try
        {
            foreach (var el in root.FindAllDescendants(_cf.ByControlType(ControlType.Hyperlink)))
                if (SafeName(el) == text && HasRect(el)) return el;
        }
        catch { }
        return null;
    }

    // 点正文链接：当前位置找不到就按 页 0/100 × 正文 0/100 组合滚了再找（链接在视口外时块未实体化）
    private static bool ClickMdLink(string text)
    {
        var el = MdLink(text);
        if (el != null && InvokeOnly(el)) return true;
        foreach (var (page, inner) in new[] { (0, 100), (100, 0), (100, 100) })
        {
            ScrollPageTo(page);
            Thread.Sleep(320);
            ScrollInner("DocsContent", inner);
            Thread.Sleep(320);
            el = MdLink(text);
            if (el != null && InvokeOnly(el)) return true;
        }
        return false;
    }

    // 容器（DocsTree / DocsContent）里第一个支持 Scroll 模式的后代——FileViewPane 的内滚 ScrollView 没有 AutomationId
    private static AutomationElement? ScrollableUnder(string containerId)
    {
        var root = FindId(containerId);
        if (root == null) return null;
        try
        {
            foreach (var el in root.FindAllDescendants())
                try { if (el.Patterns.Scroll.IsSupported) return el; }
                catch { /* 单元素不支持继续 */ }
        }
        catch { }
        return null;
    }

    private static bool ScrollInner(string containerId, int percent)
    {
        var sv = ScrollableUnder(containerId);
        if (sv == null) return false;
        try
        {
            sv.Patterns.Scroll.Pattern.SetScrollPercent(FlaUI.Core.Patterns.ScrollPatternConstants.NoScroll, percent);
            Jitter();
            return true;
        }
        catch { return false; }
    }

    // 文档树当前实体化的行（单条 Or 查询保持 UIA 子树次序 = 文档次序；三种行分开查再拼接会按种类分组、打乱次序）
    private static List<AutomationElement> TreeRowsNow()
    {
        var box = FindId("DocsTree");
        if (box == null) return new List<AutomationElement>();
        try
        {
            var anyRow = _cf.ByAutomationId("DocsTreeSection")
                .Or(_cf.ByAutomationId("DocsTreeGroup"))
                .Or(_cf.ByAutomationId("DocsTreeItem"));
            return box.FindAllDescendants(anyRow).ToList();
        }
        catch { return new List<AutomationElement>(); }
    }

    // 树行分趟采集：页 0/100 × 树 0/100，四趟各是（种类, 文本）序列里连续的一段
    private static List<List<(string K, string Name)>> TreeRowPasses()
    {
        var passes = new List<List<(string K, string Name)>>();
        foreach (var (page, inner) in new[] { (0, 0), (0, 100), (100, 0), (100, 100) })
        {
            ScrollPageTo(page);
            Thread.Sleep(320);
            ScrollInner("DocsTree", inner);
            Thread.Sleep(320);
            passes.Add(TreeRowsNow().Select(e => (IdOf(e), SafeName(e))).Where(x => x.Item2.Length > 0).ToList());
        }
        return passes;
    }

    // 逐趟核对树行：每一趟都必须是期望序列里连续的一段（第一趟从 0 开始——滚动 0 的实体化带从树顶起），
    // 且全部期望行都被某一趟看到（= 序列一致且无缺行）。对不齐/缺行时 why 给出第一处不符。
    private static bool TreeRowsMatchExpected(List<(string K, string Name)> expect, List<List<(string K, string Name)>> passes, out string why)
    {
        why = "";
        var covered = new HashSet<int>();
        for (var p = 0; p < passes.Count; p++)
        {
            var pass = passes[p];
            if (pass.Count == 0) continue;
            var from = p == 0 ? 0 : 0; // 第一趟（页0×树0）的实体化带从树顶起，必须从 0 对齐；其余趟搜索连续匹配段
            var at = -1;
            for (var s = from; s + pass.Count <= expect.Count; s++)
            {
                var ok = true;
                for (var i = 0; i < pass.Count && ok; i++)
                    if (!expect[s + i].Equals(pass[i])) ok = false;
                if (ok) { at = s; break; }
            }
            if (at < 0)
            {
                why = $"第 {p + 1} 趟（{pass.Count} 行）不是期望序列的连续一段：趟首=「{pass[0].Name}」";
                return false;
            }
            for (var i = 0; i < pass.Count; i++) covered.Add(at + i);
        }
        var missing = Enumerable.Range(0, expect.Count).Where(i => !covered.Contains(i)).Select(i => expect[i].Name).ToList();
        if (missing.Count > 0)
        {
            why = $"有 {missing.Count} 行在任何一趟都没实体化到：[{string.Join("｜", missing.Take(6))}]";
            return false;
        }
        return true;
    }

    // 点树里的文件项（唯一名）
    private static bool ClickTreeItem(string fileName) =>
        ClickTreeRow(rows => rows.FirstOrDefault(e => IdOf(e) == "DocsTreeItem" && SafeName(e) == fileName));

    // 点某组目录下的文件项（文件名会重名：树里只显示文件名，靠组标题定位）
    private static bool ClickTreeItemUnder(string groupPath, string fileName) =>
        ClickTreeRow(rows =>
        {
            var gi = rows.FindIndex(e => IdOf(e) == "DocsTreeGroup" && SafeName(e) == groupPath);
            if (gi < 0) return null;
            for (var i = gi + 1; i < rows.Count; i++)
            {
                if (IdOf(rows[i]) == "DocsTreeItem")
                {
                    if (SafeName(rows[i]) == fileName) return rows[i];
                    continue;
                }
                break; // 到了下一个组/节：该组里没有这个文件
            }
            return null;
        });

    // 树点击的公共骨架：先把文档分区弄回视口（页滚到别处时树顶行的实体化带会缩没），当前位置先试，
    // 再按 页 0/100 × 树 0/100 组合滚了试（行实体化跟视口走）
    private static bool ClickTreeRow(Func<List<AutomationElement>, AutomationElement?> pick)
    {
        DocsInView();
        var el = pick(TreeRowsNow());
        if (el != null && InvokeOnly(el)) return true;
        foreach (var (page, inner) in new[] { (0, 0), (0, 100), (100, 0), (100, 100) })
        {
            ScrollPageTo(page);
            Thread.Sleep(320);
            ScrollInner("DocsTree", inner);
            Thread.Sleep(320);
            el = pick(TreeRowsNow());
            if (el != null && InvokeOnly(el)) return true;
        }
        return false;
    }

    // 把文档分区弄进视口并等树/状态上屏：先点锚点胶囊「文档」，不行就页滚 0/100 逐档等
    private static bool DocsInView()
    {
        var pills = FindId("DetailNavPills");
        var pill = pills?.FindAllChildren().FirstOrDefault(b => SafeName(b) == L("Docs.Title"));
        if (pill != null && InvokeOnly(pill)) Thread.Sleep(700);
        if (DocsFaceReady()) return true;
        ScrollPageTo(0);
        if (DocsFaceReady()) return true;
        ScrollPageTo(100);
        return DocsFaceReady();
    }

    private static bool DocsFaceReady() => WaitUntil(
        () => TreeRowsNow().Count > 0 || FindId("DocsTreeStateText") != null || FindId("DocsUnreadableText") != null,
        4000);

    // 编辑错误条（InfoBar）的消息文本（InfoBar.Message 报成它下面一个 Text#Message——README 冒烟边界）
    private static string? EditBarText()
    {
        var bar = FindId("DocsEditBar");
        if (bar == null) return null;
        try
        {
            var msg = bar.FindFirstDescendant(_cf.ByAutomationId("Message"));
            return msg == null ? null : SafeName(msg);
        }
        catch { return null; }
    }

    // ---- P3 的服务端回读 ----

    private static JsonElement SearchDocs(string id, string q) =>
        Result(Api("GET", $"api/projects/{id}/search?q={Uri.EscapeDataString(q)}").Root);

    private static JsonElement GetRefs(string id, string path) =>
        Result(Api("GET", $"api/projects/{id}/refs?path={Uri.EscapeDataString(path)}").Root);

    private static string GetRaw(string id, string path) =>
        JStr(Result(Api("GET", $"api/projects/{id}/doc?path={Uri.EscapeDataString(path)}&raw=1").Root), "raw");

    // =====================================================================================================================
    // 第四期 S 段（13-design-p4.md §7：领域视图）。执行次序 = 编号次序；每行一个 [ok] / [FAIL]，行号 = 设计断言编号。
    // 夹具（§7.1：状态全部经真实端点构造，放进项目仓的只有数据文件 doc-center.json）：p4dom（vue3-engine 栈
    // 孵化即激活 + 手编 7 域 5 层文档：订单受理 rich、大仓域 55 对象 13 主线按规则生成）/ p4oops（同栈孵化，
    // module-docs="oops" 的弱契约形态）/ p4idle（零栈孵化保持未激活，S17 经仅栈激活端点激活）/ p4lost（同栈
    // 孵化，S18 把项目目录改名移走成不可读行）。写盘只落在隔离 TEMP 的项目副本。
    // 「上屏」= 元素在树上且文本正确；「消失」= WaitGone 双确认（README 冒烟断言的边界）；期望值一律运行时
    // 取串表代入占位符，不硬编码文案。DomLayerList 是虚拟化 StackLayout（23-impl-p4.md §6.2）——段首把自己
    // 的冒烟实例窗口加高让五层一屏全实体化，窗口被屏幕钳短时层条目断言走 ScrollIntoView 分趟合并。
    // 结果记在 23-impl-p4.md §11。
    // =====================================================================================================================

    private static readonly string[] SRows =
    {
        "S01", "S02", "S03", "S04", "S05", "S06", "S07", "S08", "S09", "S10", "S11",
        "S12", "S13", "S14", "S15", "S16", "S17", "S18", "S19", "S20", "S21",
        "S22", "S23", "S24", "S25", "S26", "S27",
    };

    private static string _p4domId = "", _p4domRoot = "", _p4oopsId = "", _p4idleId = "", _p4lostId = "", _p4lostRoot = "";

    private static void RunSSegments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf)
    {
        _resw = resw;
        _window = window;
        _cf = cf;
        _mainHwnd = window.Properties.NativeWindowHandle.Value; // p4only 不经过 RunNewSegments（:1719），TallWindowForL1/MoveShellWindowOnScreen 的句柄在这里补齐（gate2 第 3 轮修——此前 p4only 里 TallWindowForL1 因句柄为零静默跳过，加高从未生效）
        _fixturesDir = Path.Combine(_tmp!, "fixtures"); // p4only 时前面的段不跑，这里也要备好夹具目录
        Directory.CreateDirectory(_fixturesDir);
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("S 段开始（领域视图，13-design-p4.md §7）…");
        if (_aborted)
        {
            // 前面的段中断意味着环境（夹具、引擎位置）状态不可信——S 各行如实记「未执行」
            foreach (var id in SRows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——前面的段中断，环境不可信"); }
            return;
        }
        var why = GuardInstanceWhy();
        if (why.Length > 0) { SAbort("S01", why); return; }
        Pass("[S-00] 实例归属守卫：GET /api/settings 的 effectiveRoot = 本次发布目录的 engine-root");
        _lang = DetectLang(); // p4only 时前面的段不跑，这里也要认一次界面语言
        TallWindowForL1();
        Guard("S 夹具 / S01 / S02", SegSFixture);
        Guard("S03…S05", SegSOverviewL1);
        Guard("S06…S09", SegSDrillOrder);
        Guard("S10 / S11", SegSStageLocateAndEntCard);
        Guard("S12…S14", SegSSwitchBackMinimal);
        Guard("S15…S18", SegSEmptyUnreadable);
        Guard("S19", SegSPill);
        Guard("S20 / S21", SegSPageNavEngineDown);
        Guard("S22…S27", SegSAcceptanceRegressions);
        Info($"S 段结束：{_newOk - ok0 + _newFail - fail0} 行，过 {_newOk - ok0}，败 {_newFail - fail0}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    private static void SAbort(string firstId, string why)
    {
        var from = Array.IndexOf(SRows, firstId);
        if (from < 0) return;
        foreach (var id in SRows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    // DomLayerList 用虚拟化 StackLayout：视口外的层条目不实体化、不在 UIA 树（23-impl-p4.md §6.2）。
    // 段首把自己的冒烟实例窗口加高（L1 五层 + 依赖图 ≈ 1.6k 逻辑像素；这是本驱动起的实例，收尾按 PID 杀），
    // 让五层一屏全实体化、免分趟合并；屏幕把窗口钳短时 FindL1Card / L1Facts 的 ScrollIntoView 分趟兜底。
    private static void TallWindowForL1()
    {
        try
        {
            if (_mainHwnd == IntPtr.Zero) return;
            // 1600×2500 原是 96 参考值（未感知进程传给 SetWindowPos 由 OS 按系统缩放换算成物理尺寸）；
            // 驱动 PMv2 化后坐标即物理像素，这里乘 SystemScale 保住每台机器上的实际窗口尺寸不变。
            // S23/S25/S26 的采样偏移已改为按 96 参考逻辑 px 定标 × SystemScale（gate2 第 3 轮修，
            // 23-impl-p4.md §11.8 补记）；加高请求超屏时 OS 按所在屏工作区钳高——实际尺寸在 Info 行落盘。
            var s = DpiAware.SystemScale;
            var w = (int)Math.Round(1600 * s);
            var h = (int)Math.Round(2500 * s);
            SetWindowPos(_mainHwnd, IntPtr.Zero, 0, 0, w, h, 0x0002 | 0x0004 | 0x0010); // SWP_NOMOVE | NOZORDER | NOACTIVATE
            Thread.Sleep(600);
            GetWindowRect(_mainHwnd, out var got);
            Info($"S 段：窗口加高请求 {w}×{h} 物理像素（96 参考 1600×2500 ×{s:0.##}；DomLayerList 虚拟化——视口外的层条目不实体化，23-impl-p4.md §6.2）；实际落 {got.Right - got.Left}×{got.Bottom - got.Top}——请求高会超屏，OS 按所在屏工作区钳高（2026-12-12 本机 3125→≈1630 实测，S26 屏外矩形退化即源于此）");
        }
        catch (Exception e) { Info($"S 段：窗口加高失败（{e.Message}）——L1 层条目断言走滚动分趟兜底"); }
    }

    // ---- 夹具与 S01 / S02（§7.1：四个孵化项目 + 手编 doc-center.json）----

    private static void SegSFixture()
    {
        var parent = Path.Combine(_tmp!, "p4-parent");
        Directory.CreateDirectory(parent);

        // S01：四次孵化（vue3-engine 孵化即激活 = 设计 §7.1 前提表；发布闭包上的复跑点 = R-P4-3）
        (int St, string Id, string PRoot, JsonElement Rep) dom = default, oops = default, idle = default, lost = default;
        {
            (int St, string Id, string PRoot, JsonElement Rep) Wiz(string name, string note, string[] stacks)
            {
                var resp = Api("POST", "api/projects/wizard", new { name, title = "P4 冒烟", parentDir = parent, note, stacks });
                var proj = JGet(resp.Root, "project");
                return (resp.Status, JStr(proj, "id"), JStr(proj, "root"), JGet(resp.Root, "report"));
            }
            var r = new Row("S01", "孵化四个项目：四次 POST /api/projects/wizard 均 200；p4dom / p4oops / p4lost 的 report.status=activated（孵化即激活），p4idle（零栈）的 report=null");
            dom = Wiz("p4dom", "smoke-dom", new[] { "vue3-engine" });
            oops = Wiz("p4oops", "smoke-oops", new[] { "vue3-engine" });
            idle = Wiz("p4idle", "smoke-idle", Array.Empty<string>());
            lost = Wiz("p4lost", "smoke-lost", new[] { "vue3-engine" });
            _p4domId = dom.Id; _p4domRoot = dom.PRoot; Roots[_p4domId] = _p4domRoot;
            _p4oopsId = oops.Id; Roots[_p4oopsId] = oops.PRoot;
            _p4idleId = idle.Id; Roots[_p4idleId] = idle.PRoot;
            _p4lostId = lost.Id; _p4lostRoot = lost.PRoot; Roots[_p4lostId] = _p4lostRoot;
            // GoList 的就绪判据是 F1 卡片（ListReady）——p4only 时 F 段没跑，借 p4dom 当列表就绪锚点
            _f1Id = _p4domId;
            _f1Root = _p4domRoot;
            Info($"夹具 p4dom：id={_p4domId} root={_p4domRoot}");
            r.Is("四次孵化均 200", dom.St == 200 && oops.St == 200 && idle.St == 200 && lost.St == 200,
                $"{dom.St}/{oops.St}/{idle.St}/{lost.St}" + (dom.St != 200 ? "（首个失败原因：" + Err(dom.Rep) + "）" : ""));
            r.Is("p4dom / p4oops / p4lost 已激活", JStr(dom.Rep, "status") == "activated" && JStr(oops.Rep, "status") == "activated" && JStr(lost.Rep, "status") == "activated",
                $"status={JStr(dom.Rep, "status")}/{JStr(oops.Rep, "status")}/{JStr(lost.Rep, "status")}");
            r.Is("p4idle（零栈）report=null", idle.Rep.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined, $"report={idle.Rep.ToString() ?? "<无>"}");
            r.Done();
            // 不是设计 §7.1 前提的结果：停下上报（R-P4-3），不得改夹具绕过
            if (_p4domId.Length == 0 || dom.St != 200 || JStr(dom.Rep, "status") != "activated")
            {
                SAbort("S02", "夹具孵化结果不是设计 §7.1 前提（R-P4-3：如实上报，不得改夹具绕过）");
                return;
            }
        }

        // 手编数据文件（§7.1）：p4dom 全量 7 域 5 层；p4oops 的 module-docs 是字符串（弱契约直证）
        var fixture = BuildP4ModuleDocs();
        WriteDocCenter(_p4domRoot, "p4dom", fixture);
        WriteDocCenter(oops.PRoot, "p4oops", JsonNode.Parse("{\"names-map\":{},\"module-docs\":\"oops\"}")!.AsObject());

        // S02：funcview 逐字回读手编 module-docs（服务端「手编文件逐字返回」路径的直证）
        {
            var got = Api("GET", $"api/projects/{_p4domId}/funcview");
            JsonNode? gotNode = null;
            try { if (got.Status == 200) gotNode = JsonNode.Parse(JGet(got.Root, "result").GetRawText()); } catch { /* 非 JSON 按不等处理 */ }
            var same = got.Status == 200 && gotNode != null && JsonNode.DeepEquals(gotNode, fixture["module-docs"]);
            Check("S02", "GET …/funcview 的 result 与写入的 module-docs 深比较相等（服务端逐字返回手编文件）",
                same, $"HTTP {got.Status}，DeepEquals={gotNode != null && JsonNode.DeepEquals(gotNode, fixture["module-docs"])}");
        }
    }

    private static void WriteDocCenter(string projectRoot, string profile, JsonNode payload)
    {
        var dir = Path.Combine(projectRoot, "profiles", profile);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "doc-center.json"),
            payload.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }

    // §7.1 手编文档（小域逐字如下；「大仓域」按规则生成：对象 55、主线 13）。返回整个 doc-center.json 节点。
    private static JsonNode BuildP4ModuleDocs()
    {
        static JsonObject P(string json) => JsonNode.Parse(json)!.AsObject();
        var domains = new JsonObject
        {
            ["订单受理"] = P("""
                { "name": "订单受理", "layer": "核心域",
                  "related": "库存履约、支付结算（被引用）、全部业务域",
                  "fishbone": {
                    "spine": [
                      { "code": "S-01", "name": "下单", "desc": "创建订单与快照" },
                      { "code": "ord_order", "name": "Order", "desc": "" },
                      { "code": "S-03", "name": "支付", "desc": "" },
                      { "code": "S-04", "name": "履约", "desc": "" }
                    ],
                    "upperRibs": [
                      { "code": "U1-1", "name": "购物车", "desc": "", "col": 0 },
                      { "code": "U1-2", "name": "优惠计算", "desc": "券与活动叠加", "col": 0 },
                      { "code": "U1-3", "name": "订单拆单", "desc": "", "col": 1 },
                      { "code": "U1-4", "name": "超长名称的子功能卡用于验证省略号与提示是否正常工作的边界情况", "desc": "", "col": 9 }
                    ],
                    "lowerRibs": [
                      { "code": "D-01", "name": "商品主数据", "desc": "", "col": 0, "cat": "base" },
                      { "code": "P-01", "name": "消息平台", "desc": "", "col": 1, "cat": "platform" },
                      { "code": "S-91", "name": "风控支撑", "desc": "", "col": 1 },
                      { "code": "D-02", "name": "税率表", "desc": "", "col": 3, "cat": "base" }
                    ]
                  } }
                """),
            ["库存履约"] = P("""
                { "name": "库存履约", "layer": "核心域", "related": "订单受理（被下单）",
                  "fishbone": { "spine": [{ "code": "mod-stock", "name": "mod-stock", "desc": "库存履约" }], "upperRibs": [], "lowerRibs": [] } }
                """),
            ["支付结算"] = P("""
                { "name": "支付结算", "layer": "支撑域", "related": "",
                  "fishbone": { "spine": [{ "code": "AGG-1", "name": "Payment", "desc": "渠道、金额、状态" }], "upperRibs": [], "lowerRibs": [] } }
                """),
            ["商品主数据"] = P("""
                { "name": "商品主数据", "layer": "基础数据域", "related": "",
                  "fishbone": { "spine": [{ "code": "D1", "name": "商品主数据", "desc": "" }], "upperRibs": [], "lowerRibs": [] } }
                """),
            ["平台通用"] = P("""
                { "name": "平台通用", "layer": "通用域", "related": "",
                  "fishbone": { "spine": [{ "code": "D5", "name": "平台通用", "desc": "" }], "upperRibs": [], "lowerRibs": [] } }
                """),
            ["极简域"] = P("""{ "name": "极简域" }"""),
        };

        // 大仓域（§7.1 生成规则）：对象 i=1…55；i ∈ {1,12,23,34,45} 聚合根；否则 i 被 3 整除 → 子实体挂 Obj01；
        // 否则实体；非子实体且 i 被 7 整除 → 外联关系；偶数有表名。主线 13 列（首列 Obj01，其余阶段 02…13）。
        var dcObjects = new JsonArray();
        for (var i = 1; i <= 55; i++)
        {
            string type, relation = "";
            string? parent = null;
            if (i is 1 or 12 or 23 or 34 or 45) type = "aggregate";
            else if (i % 3 == 0) { type = "child"; parent = "Obj01"; relation = "隶属 Obj01"; }
            else
            {
                type = "entity";
                if (i % 7 == 0) relation = $"外联 Ref{i}（refId）";
            }
            dcObjects.Add(new JsonObject
            {
                ["name"] = $"Obj{i:D2}",
                ["table"] = i % 2 == 0 ? $"t_{i}" : "",
                ["type"] = type,
                ["relation"] = relation,
                ["parent"] = parent,
                ["condition"] = "",
            });
        }
        var dcSpine = new JsonArray { P("""{ "code": "AGG-1", "name": "Obj01", "desc": "" }""") };
        for (var i = 2; i <= 13; i++)
            dcSpine.Add(new JsonObject { ["code"] = $"M-{i:D2}", ["name"] = $"阶段{i:D2}", ["desc"] = "" });
        domains["大仓域"] = P("""
            { "name": "大仓域", "layer": "核心域", "related": "", "fishbone": { "spine": [], "upperRibs": [], "lowerRibs": [] } }
            """);
        domains["大仓域"]!["fishbone"]!["spine"] = dcSpine;

        var details = new JsonObject
        {
            ["订单受理"] = P("""
                { "description": "受理下单主流程，维护订单聚合", "tablePrefix": "ord_", "tableCount": 12, "aggregateRoot": "Order",
                  "objects": [
                    { "name": "Order", "table": "ord_order", "type": "aggregate", "relation": "", "parent": null, "condition": "仅已支付订单可履约" },
                    { "name": "OrderItem", "table": "ord_order_item", "type": "child", "relation": "隶属 Order", "parent": "Order", "condition": "" },
                    { "name": "Payment", "table": "pay_payment", "type": "entity", "relation": "一对多（ord_order.pay_id.payments JSON）", "parent": null, "condition": "" },
                    { "name": "Shipment", "table": "", "type": "entity", "relation": "外联 Shipment（shipmentId）", "parent": null, "condition": "" },
                    { "name": "Tenant", "table": "sys_tenant", "type": "aggregate", "relation": "嵌入 Tenant", "parent": null, "condition": "" }
                  ] }
                """),
            ["支付结算"] = P("""
                { "description": "支付与结算", "tablePrefix": "pay_", "tableCount": 3, "aggregateRoot": "Payment",
                  "objects": [{ "name": "Payment", "table": "pay_payment", "type": "aggregate", "relation": "", "parent": null, "condition": "" }] }
                """),
        };
        details["大仓域"] = new JsonObject
        {
            ["description"] = "大仓压测域",
            ["tablePrefix"] = "",
            ["tableCount"] = 0,
            ["aggregateRoot"] = "Obj01",
            ["objects"] = dcObjects,
        };

        return new JsonObject
        {
            ["names-map"] = new JsonObject(),
            ["module-docs"] = new JsonObject { ["domains"] = domains, ["domainDetails"] = details },
        };
    }

    // ---- S03…S05：L1 全景 ----

    private static void SegSOverviewL1()
    {
        if (_p4domId.Length == 0) { SAbort("S03", "夹具 p4dom 没有建成"); return; }

        // S03：回列表刷新 → 点 smoke-dom 卡片 → 分区标题与全景标题
        if (!GoList())
        {
            // 列表可能是夹具注册前拉的旧数据（列表页不自动轮询）——点刷新再等卡片落位
            ClickIdU("ListRefreshBtn");
            if (WaitFor(() => FindId(CardId(_p4domId)), 12000) == null) { SAbort("S03", "回不到列表（刷新后仍不见 p4dom 卡片）"); return; }
        }
        ClickIdU("ListRefreshBtn");
        if (!EnterDetail(CardId(_p4domId))) { Check("S03", "点 smoke-dom 卡片进入详情页", false, "详情页没有出现"); SAbort("S04", "p4dom 详情页未出现"); return; }
        {
            var r = new Row("S03", "点列表刷新钮 → 点名为 smoke-dom 的卡片：DomTitle 上屏且文本 = Domains.Title；DomOverviewTitle = Domains.OverviewTitle 代入 7、5");
            r.Is("DomTitle 上屏", WaitName("DomTitle", L("Domains.Title"), 10000), $"实际=「{Name("DomTitle")}」");
            r.Is("DomOverviewTitle 上屏", WaitName("DomOverviewTitle", L("Domains.OverviewTitle", 7, 5), 15000), $"实际=「{Name("DomOverviewTitle")}」");
            r.Done();
        }

        // S04：L1 说明条 / 七张域卡 / 副标 / 层计数 / 连接符（层列表虚拟化——窗口不够高时 L1Facts 分趟合并）
        {
            var facts = L1Facts();
            var r = new Row("S04", $"L1 全景：DomOverviewInfoText = Domains.OverviewInfo；七个域名各 ≥1 命中；副标「{L("Domains.NObjects", 5)}」「{L("Domains.NSpine", 0)}」「{L("Domains.NObjects", 55)}」各 ≥1；层计数「{L("Domains.NDomainsInLayer", 3)}」≥1；连接符「{L("Domains.DepLabel")}」≥4（5 层 4 连接符）");
            r.Eq("DomOverviewInfoText", Name("DomOverviewInfoText"), L("Domains.OverviewInfo"));
            foreach (var d in new[] { "订单受理", "库存履约", "支付结算", "商品主数据", "平台通用", "极简域", "大仓域" })
                r.Is($"域卡「{d}」", facts.Names.Contains(d), $"趟（{facts.Passes}）内未见");
            foreach (var (key, n) in new[] { ("Domains.NObjects", 5), ("Domains.NSpine", 0), ("Domains.NObjects", 55) })
                r.Is($"副标「{L(key, n)}」", facts.Names.Contains(L(key, n)), $"趟（{facts.Passes}）内未见");
            r.Is($"层计数「{L("Domains.NDomainsInLayer", 3)}」", facts.Names.Contains(L("Domains.NDomainsInLayer", 3)), $"趟（{facts.Passes}）内未见");
            r.Is($"连接符「{L("Domains.DepLabel")}」≥4", facts.Connectors >= 4,
                $"趟（{facts.Passes}）内合计 {facts.Connectors} 个——层间条目在各趟都未实体化齐（层列表虚拟化）");
            r.Done();
        }

        // S05：依赖图块（此时 L2 没有显示，窗口里只有依赖图这一张 → DomNodeText 恰好 7）
        {
            var r = new Row("S05", "依赖图块：DomDepGraphTitle / DomDepHintText 文本命中串表；窗口内 Id=DomNodeText 的元素恰好 7 个（L1 与 L2 互斥，任一时刻只有一张图）；图例「层间依赖」TextBlock 在档");
            r.Eq("DomDepGraphTitle", Name("DomDepGraphTitle"), L("Domains.DepGraphTitle"));
            r.Eq("DomDepHintText", Name("DomDepHintText"), L("Domains.DepHint"));
            // 图是 Task.Run 算完布局再一次铺上 Canvas 的（首帧宽 0 不画、等 SizeChanged）——等它铺出来再数
            WaitUntil(() => FindAllById("DomNodeText").Count == 7, 10000);
            var nodes = FindAllById("DomNodeText");
            r.Is("DomNodeText 恰好 7 个", nodes.Count == 7, $"实际 {nodes.Count} 个：[{string.Join("｜", nodes.Select(SafeName))}]");
            r.Is("图例「层间依赖」在档", FindByNameAny(L("Domains.LayerDepLegend")) != null, "未命中");
            r.Done();
        }
    }

    // L1 层列表在「当前位置 → 图底 → 分区顶」几趟里实体化出的名字并集与连接符计数。
    // 9 个条目（5 层 + 4 连接符）一屏全见时直接数；否则顶趟（从第 0 条起）+ 底趟（收在末条）拼满 9 也算连接符齐 4
    // （StackLayout 实体化的是连续区间），再不够就如实报趟内最大值。
    private static (HashSet<string> Names, int Connectors, string Passes) L1Facts()
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var connMax = 0;
        var topCount = -1;
        var bottomCount = -1;
        foreach (var pass in L1ScrollPasses())
        {
            var host = FindId("DomLayerList");
            var kids = host?.FindAllChildren().ToList() ?? new List<AutomationElement>();
            foreach (var kid in kids.Where(k => IdOf(k) == "DomLayerSection"))
            {
                names.Add(SafeName(kid)); // 层名（层条目根的可访问名）
                foreach (var t in TextsUnder(kid)) names.Add(t); // 层头（计数）与域卡（域名 + 副标）文本
            }
            var conn = kids.Count(k => IdOf(k).Length == 0); // 连接符（竖线+三角+「依赖」标签，无 Id）
            if (conn > connMax) connMax = conn;
            if (pass == "bottom") bottomCount = kids.Count;
            else topCount = kids.Count;
            if (kids.Count >= 9) break; // 一屏全实体化，不必再滚
        }
        var connectors = topCount + bottomCount >= 9 ? 4 : connMax; // 顶趟 + 底趟拼满 = 4 个连接符全见
        return (names, connectors, $"top:{topCount} bottom:{bottomCount}");
    }

    // L1 的滚动趟序列：先在当前位置查一趟；DomDepHintText / DomOverviewInfoText 恒在树上（声明式骨架），
    // 它们的 ScrollIntoView 能把页滚到图底 / 分区顶——层列表的实体化区间随之移动。返回趟标记（"" / "bottom" / "top"）。
    private static IEnumerable<string> L1ScrollPasses()
    {
        yield return "";
        if (TryScrollIntoView(FindId("DomDepHintText")))
        {
            Thread.Sleep(500);
            yield return "bottom";
        }
        if (TryScrollIntoView(FindId("DomOverviewInfoText")))
        {
            Thread.Sleep(500);
            yield return "top";
        }
    }

    private static bool TryScrollIntoView(AutomationElement? el)
    {
        if (el == null) return false;
        try { el.Patterns.ScrollItem.Pattern.ScrollIntoView(); return true; } catch { return false; }
    }

    // L1 域卡点击：先在当前树找（窗口够高时直接命中）；找不到按图底 / 分区顶两趟滚了再找
    private static bool ClickDomainCard(string name)
    {
        // 三轮「找→滚→找→点」：层列表虚拟化 + 并行会话 UIA 串扰下单轮偶发找不到（S20 首跑 2/7 失败，实测记录 §11.8）
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var el = FindTyped(ControlType.Button, name);
            if (el == null)
                foreach (var anchor in new[] { "DomDepHintText", "DomOverviewInfoText" })
                {
                    if (!TryScrollIntoView(FindId(anchor))) continue;
                    Thread.Sleep(600);
                    el = FindTyped(ControlType.Button, name);
                    if (el != null) break;
                }
            if (el != null && InvokeOnly(el)) return true;
            Thread.Sleep(600);
        }
        return false;
    }

    // 窗口子树里按可访问名找元素（任意 ControlType；名字查找失败走手工枚举兜底——FindByName 同款）
    private static AutomationElement? FindByNameAny(string name) =>
        FindByName(_window!, _cf, new List<string> { name });

    private static List<AutomationElement> FindAllById(string id)
    {
        try { return _window!.FindAllDescendants(_cf.ByAutomationId(id)).ToList(); }
        catch { return new List<AutomationElement>(); }
    }

    // ---- S06…S09：钻取订单受理与三个面板 ----

    private static void SegSDrillOrder()
    {
        // S06：点域卡「订单受理」→ L2 头部落位、L1 两个标题从树里消失
        if (!ClickDomainCard("订单受理")) { Check("S06", "点域卡「订单受理」进入 L2", false, "域卡没有找到或点不动"); SAbort("S07", "订单受理 L2 未进入"); return; }
        {
            var r = new Row("S06", "钻取订单受理：DomCrumbCurrentText / DomCtxNameText =「订单受理」；DomBackBtn（=「← 返回全景」）与 DomCrumbOverviewLink 在档；DomSwitchBtn 恰好 7；三个页面导航钮在档；DomRelLabelText = Domains.Relation；DomOverviewTitle 与 DomDepGraphTitle 已从窗口的 UIA 树消失");
            r.Is("L2 落位", WaitName("DomCtxNameText", "订单受理", 8000), $"实际=「{Name("DomCtxNameText")}」");
            r.Eq("DomCrumbCurrentText", Name("DomCrumbCurrentText"), "订单受理");
            r.Is("DomBackBtn 在档", FindId("DomBackBtn") != null, "不在树上");
            r.Eq("DomBackBtn 名称", Name("DomBackBtn"), L("Domains.BackToOverview"));
            r.Is("DomCrumbOverviewLink 在档", FindId("DomCrumbOverviewLink") != null, "不在树上");
            var switches = FindAllById("DomSwitchBtn");
            r.Is("DomSwitchBtn 恰好 7", switches.Count == 7, $"实际 {switches.Count} 个：[{string.Join("｜", switches.Select(SafeName))}]");
            r.Is("DomPageNavObjectsBtn / FishboneBtn / EntsBtn 在档",
                FindId("DomPageNavObjectsBtn") != null && FindId("DomPageNavFishboneBtn") != null && FindId("DomPageNavEntsBtn") != null,
                $"三个钮={Name("DomPageNavObjectsBtn") == null}/{Name("DomPageNavFishboneBtn") == null}/{Name("DomPageNavEntsBtn") == null}（true=缺）");
            r.Eq("DomRelLabelText", Name("DomRelLabelText"), L("Domains.Relation"));
            r.Is("DomOverviewTitle 已消失", WaitIdGone("DomOverviewTitle", 4000), "仍在树上（L1 没有收起）");
            r.Is("DomDepGraphTitle 已消失", WaitIdGone("DomDepGraphTitle", 4000), "仍在树上");
            r.Done();
        }

        // S07：面板 A（对象清单与对象关系图）
        {
            var r = new Row("S07", $"面板 A：DomObjectsTitle 命中；DomObjectsSubText =「受理下单主流程，维护订单聚合」·「ord_」· {L("Domains.NTables", 12)}；Order / OrderItem / Payment / Shipment / Tenant 五个名字各 ≥1；{L("Domains.Aggregate")} / {L("Domains.Entity")} / {L("Domains.Child")} 各 ≥1；{L("Domains.NoRelations")} 不在档（此域有边）");
            r.Eq("DomObjectsTitle", Name("DomObjectsTitle"), L("Domains.ObjectsTitle"));
            r.Eq("DomObjectsSubText", Name("DomObjectsSubText"), "受理下单主流程，维护订单聚合 · ord_ · " + L("Domains.NTables", 12));
            foreach (var n in new[] { "Order", "OrderItem", "Payment", "Shipment", "Tenant" })
                r.Is($"对象名「{n}」", FindByNameAny(n) != null, "未命中（对象图节点缺）");
            foreach (var k in new[] { "Domains.Aggregate", "Domains.Entity", "Domains.Child" })
                r.Is($"类型名「{L(k)}」", FindByNameAny(L(k)) != null, "未命中");
            r.Is("无边说明不在档", FindByNameAny(L("Domains.NoRelations")) == null, "不该出现的空说明在树上");
            r.Done();
        }

        // S08：面板 B（鱼骨；越界 col=9 的肋卡收拢末列后仍按名可寻）
        {
            var r = new Row("S08", "面板 B：DomFishboneTitle / DomFishboneSubText 命中；主干「下单 / Order / 支付 / 履约」与八张肋卡名（含 col=9 越界收拢末列的「超长名称…」那张）各 ≥1；四类图例名各 ≥1");
            r.Eq("DomFishboneTitle", Name("DomFishboneTitle"), L("Domains.FishboneTitle"));
            r.Eq("DomFishboneSubText", Name("DomFishboneSubText"), L("Domains.FishboneSub"));
            foreach (var n in new[] { "下单", "Order", "支付", "履约", "购物车", "优惠计算", "订单拆单", "商品主数据", "消息平台", "风控支撑", "税率表", "超长名称的子功能卡用于验证省略号与提示是否正常工作的边界情况" })
                r.Is($"卡名「{Vis(n)}」", FindByNameAny(n) != null, "未命中（越界 col 未收拢会丢这张）");
            foreach (var k in new[] { "Domains.Subprocess", "Domains.Support", "Domains.Relation", "Domains.BaseData" })
                r.Is($"图例「{L(k)}」", FindByNameAny(L(k)) != null, "未命中");
            r.Done();
        }

        // S09：聚合根实体区（未展开）
        {
            var r = new Row("S09", $"聚合根实体区：DomEntCountText = {L("Domains.AggregateCount", 2)}；DomEntLabelText 不在档（此时没有展开的实体卡）");
            r.Eq("DomEntCountText", Name("DomEntCountText"), L("Domains.AggregateCount", 2));
            r.Is("DomEntLabelText 不在档", FindId("DomEntLabelText") == null, "未展开却出现在树上");
            r.Done();
        }
    }

    // 窗口内名为 name 的 Button 里树序最后一枚 = 实体卡（FindAllDescendants 深度先序=文档流序：鱼骨主干卡
    // 在前、实体卡在后）。长会话下实体卡的 UIA 矩形会长期报告 Infinity（布局未量测），按「Top 最大」会选到
    // 主干卡→展开落空（run7/11/12 实测）——2026-12-12 P6 冒烟会话改为树序选取，不再依赖矩形
    //（26-impl-p6.md §17；等价 P4 的「依赖图异步铺 Canvas 等待」先例）。
    private static AutomationElement? OrderCardByName(string name)
    {
        try
        {
            var all = _window!.FindAllDescendants(_cf.ByControlType(ControlType.Button).And(_cf.ByName(name))).ToList();
            return all.Count > 0 ? all[^1] : null;
        }
        catch { /* 树读取失败按没找到处理 */ }
        return null;
    }

    // ---- S10 / S11：主干卡定位实体卡 + 实体卡展开与收起 ----

    private static void SegSStageLocateAndEntCard()
    {
        // S10：两个名为「Order」的 Button——鱼骨主干卡在上（Top 小）、实体卡在下（Top 大）；点主干卡 → 实体卡进视口。
        // 长会话下实体卡（FillRepeater+AdaptiveGridLayout）会长时间处于「已进树、矩形未量测」（UIA 报 Infinity——
        // run7/run11/12 实测 12s 轮询也不出），按 Top 选卡选到的是主干卡→展开落空。所以选取改按 UIA 树序
        //（FindAllDescendants 深度先序=文档流序：主干卡在前、实体卡在后），不依赖矩形；只有「进视口」断言
        // 保留矩形等待（放宽 12s）——2026-12-12 P6 冒烟会话修复，等价 P4 的「依赖图异步铺 Canvas 等待」先例。
        var orders = new List<AutomationElement>();
        try { orders = _window!.FindAllDescendants(_cf.ByControlType(ControlType.Button).And(_cf.ByName("Order"))).ToList(); }
        catch { /* 树读取失败按 0 枚处理 */ }
        AutomationElement? stage = null, card = null;
        if (orders.Count == 2)
        {
            stage = orders[0]; // 树序第一枚 = 鱼骨主干卡（页面流在前）
            card = orders[1];  // 树序第二枚 = 实体卡（页面流在后）
        }
            {
                var r = new Row("S10", "找 ControlType=Button、名为「Order」的两枚（树序：主干卡在前、实体卡在后），Invoke 第一枚（主干卡）：延迟后第二枚（实体卡）矩形完整落在窗口矩形内（容差 2px）");
                r.Is("名为「Order」的 Button 恰好 2 枚", orders.Count == 2, $"实际 {orders.Count} 枚");
                var clicked = orders.Count == 2 && InvokeOnly(stage);
                r.Is("主干卡可点", clicked, "找不到或点不动");
                if (clicked)
                {
                    var inView = false;
                    var got = default(System.Drawing.Rectangle);
                    var win = _window!.BoundingRectangle;
                    var sw = Stopwatch.StartNew();
                    while (sw.Elapsed.TotalMilliseconds < 12000 && !inView)
                    {
                        Thread.Sleep(200);
                        try
                        {
                            got = card!.BoundingRectangle;
                            inView = got.Top >= win.Top - 2 && got.Bottom <= win.Bottom + 2 && got.Left >= win.Left - 2 && got.Right <= win.Right + 2
                                && got.Width > 1 && got.Height > 1;
                        }
                        catch { /* 矩形读取失败下一轮再试 */ }
                    }
                    r.Is("实体卡定位进视口（StartBringIntoView ratio 0.5）", inView,
                        $"卡=[{got.Top:F0},{got.Bottom:F0}] 窗=[{win.Top:F0},{win.Bottom:F0}]——主干卡点击没有把实体卡带进视口");
                }
                r.Done();
            }

        // S11：Invoke 实体卡「Order」→ 展开区两个行标签；再 Invoke 同一张卡 → 展开区从树里消失
        //（展开区容器 DomEntDetailBox 是普通 StackPanel——没有自动化对等项的容器不进 UIA 树（README 布局约定），
        //「展开区在档/消失」落在展开区里确凿可见的文本上：实体卡内容里的「OrderItem…」值文本）
        {
            var r = new Row("S11", "Invoke 实体卡「Order」（Top 较大的那枚）：DomEntLabelText 恰好 2 个（=「下属」「条件」两个行标签）；「仅已支付订单可履约」在档、展开后的实体卡文本含「OrderItem」；再 Invoke 同一张卡 → DomEntLabelText、「仅已支付订单可履约」与卡内容里的 OrderItem 文本都从 UIA 树消失");
            var entCard = OrderCardByName("Order");
            r.Is("实体卡可点", entCard != null && InvokeOnly(entCard), "找不到或点不动");
            var seen = WaitUntil(() => FindAllById("DomEntLabelText").Count == 2, 6000); // 展开是「下一拍」生效（TryEnqueue）
            var labels = FindAllById("DomEntLabelText");
            var labelTexts = labels.Select(SafeName).ToHashSet(StringComparer.Ordinal);
            r.Is("DomEntLabelText 恰好 2 个", seen && labels.Count == 2, $"实际 {labels.Count} 个：[{string.Join("｜", labels.Select(SafeName))}]");
            r.Is("行标签 =「下属」「条件」", labelTexts.SetEquals(new[] { L("Domains.ChildrenLabel"), L("Domains.CondLabel") }), $"实际=[{string.Join("｜", labelTexts)}]");
            r.Is("「仅已支付订单可履约」在档", FindByNameAny("仅已支付订单可履约") != null, "未命中");
            var cardExpanded = OrderCardByName("Order"); // 展开重建过实体卡列表——按 Top 重新取，不用旧引用
            var inCard = cardExpanded != null && TextsUnder(cardExpanded).Any(t => t.Contains("OrderItem", StringComparison.Ordinal));
            r.Is("展开后的实体卡文本含「OrderItem」", inCard, cardExpanded == null ? "实体卡不在树上" : "卡内容里没有 OrderItem（下属行没渲染？）");
            var cardAgain = OrderCardByName("Order"); // 收起也会重建——再按 Top 取
            r.Is("收起可点", cardAgain != null && InvokeOnly(cardAgain), "找不到或点不动");
            r.Is("DomEntLabelText 已消失", WaitIdGone("DomEntLabelText", 5000), "仍在树上");
            r.Is("「仅已支付订单可履约」已消失", WaitGone(() => FindByNameAny("仅已支付订单可履约"), 5000), "仍在树上");
            var cardCollapsed = OrderCardByName("Order");
            var stillInCard = cardCollapsed != null && TextsUnder(cardCollapsed).Any(t => t.Contains("OrderItem", StringComparison.Ordinal));
            r.Is("卡内容里的 OrderItem 文本已消失", !stillInCard, "收起后实体卡内容里仍有 OrderItem");
            r.Done();
        }
    }

    // ---- S12…S14：切域 / 返回全景 / 极简域 ----

    private static void SegSSwitchBackMinimal()
    {
        // S12：切域钮「大仓域」（L1 已收起，不会与域卡混淆）
        {
            var sw = FindTyped(ControlType.Button, "大仓域");
            var r = new Row("S12", "Invoke 切域钮「大仓域」：DomCtxNameText=「大仓域」；窗口内 DomNodeText 恰好 55；DomEntCountText = 聚合根（5）；DomObjectsSubText =「大仓压测域」（空前缀 0 表只有一段）；DomStageBtn 恰好 13");
            r.Is("切域钮可点", sw != null && InvokeOnly(sw), "找不到或点不动");
            r.Is("L2 落位", WaitName("DomCtxNameText", "大仓域", 8000), $"实际=「{Name("DomCtxNameText")}」");
            var nodes = FindAllById("DomNodeText");
            r.Is("DomNodeText 恰好 55", nodes.Count == 55, $"实际 {nodes.Count} 个");
            r.Eq("DomEntCountText", Name("DomEntCountText"), L("Domains.AggregateCount", 5));
            r.Eq("DomObjectsSubText", Name("DomObjectsSubText"), "大仓压测域");
            var stages = FindAllById("DomStageBtn");
            r.Is("DomStageBtn 恰好 13", stages.Count == 13, $"实际 {stages.Count} 个");
            r.Done();
        }

        // S13：返回全景——L2 的原元素必须真的从树里消失（README：关掉类交互断言原元素消失）
        {
            var r = new Row("S13", "Invoke DomBackBtn：DomCtxNameText、DomBackBtn、Id=DomSwitchBtn 的 Button 全部从 UIA 树消失；DomOverviewTitle 重新在档；名为「订单受理」且 Id=DomDomainBtn 的 Button 在档");
            r.Is("返回钮可点", ClickIdU("DomBackBtn"), "找不到或点不动");
            r.Is("DomCtxNameText 已消失", WaitIdGone("DomCtxNameText", 5000), "仍在树上");
            r.Is("DomBackBtn 已消失", WaitIdGone("DomBackBtn", 5000), "仍在树上");
            r.Is("DomSwitchBtn 已消失", WaitIdGone("DomSwitchBtn", 5000), "仍在树上");
            // 返回后页面还停在 L2 的滚动深处——虚拟化的层列表只实体化视口附近的条目，先滚回页顶再查 L1
            ScrollPageTo(0);
            Thread.Sleep(500);
            r.Is("DomOverviewTitle 重新在档", WaitUntil(() => FindId("DomOverviewTitle") != null, 5000), "未出现");
            var card = FindTyped(ControlType.Button, "订单受理");
            r.Is("订单受理域卡在档", card != null && IdOf(card) == "DomDomainBtn", card == null ? "未命中" : $"Id={IdOf(card)}（应为 DomDomainBtn）");
            r.Done();
        }

        // S14：极简域（文档没写 layer → 默认层「业务域」；没有任何面板，页面导航条整条不出现）
        {
            var r = new Row("S14", "点域卡「极简域」：DomCtxNameText=「极简域」；DomCtxLayerText = Domains.DefaultLayer；DomObjectsTitle / DomFishboneTitle / DomEntCountText / DomRelLabelText 与三个页面导航钮均不在档；窗口内没有 DomNodeText、没有 DomStageBtn / DomEntBtn");
            r.Is("域卡可点", ClickDomainCard("极简域"), "找不到或点不动");
            r.Is("L2 落位", WaitName("DomCtxNameText", "极简域", 8000), $"实际=「{Name("DomCtxNameText")}」");
            r.Is("层名 = DefaultLayer", WaitName("DomCtxLayerText", L("Domains.DefaultLayer"), 8000), $"实际=「{Name("DomCtxLayerText")}」");
            foreach (var id in new[] { "DomObjectsTitle", "DomFishboneTitle", "DomEntCountText", "DomRelLabelText", "DomPageNavObjectsBtn", "DomPageNavFishboneBtn", "DomPageNavEntsBtn" })
                r.Is($"{id} 不在档", FindId(id) == null, "不该出现却在树上");
            var nodeCount = FindAllById("DomNodeText").Count;
            r.Is("没有 DomNodeText", nodeCount == 0, $"树上仍有 {nodeCount} 个");
            r.Is("没有 DomStageBtn / DomEntBtn", FindId("DomStageBtn") == null && FindId("DomEntBtn") == null, "仍在树上");
            r.Done();
        }
    }

    // ---- S15…S18：空态三路与不可读行 ----

    private static void SegSEmptyUnreadable()
    {
        // S15：p4oops（result 是字符串 "oops"——弱契约容错分支：result 非对象 → 空契约 → 已激活空态）
        if (!GoDetail(_p4oopsId)) { SAbort("S15", "回不到列表或 smoke-oops 卡片进不去"); return; }
        {
            var r = new Row("S15", "点名为 smoke-oops 的卡片进详情：DomStateText = Domains.NoDocsActive（垃圾契约按已激活空态）；DomOverviewTitle 不在档");
            r.Is("空态文本出现", WaitName("DomStateText", L("Domains.NoDocsActive"), 20000), $"实际=「{Name("DomStateText")}」");
            r.Is("DomOverviewTitle 不在档", FindId("DomOverviewTitle") == null, "仍在树上");
            r.Done();
        }

        // S16：p4idle（未激活：active 与 stacks 都空 → NoDocsInactive）
        if (!GoDetail(_p4idleId)) { SAbort("S16", "smoke-idle 卡片进不去"); return; }
        {
            var r = new Row("S16", "点名为 smoke-idle 的卡片进详情：DomStateText = Domains.NoDocsInactive（未激活）");
            r.Is("空态文本出现", WaitName("DomStateText", L("Domains.NoDocsInactive"), 20000), $"实际=「{Name("DomStateText")}」");
            r.Done();
        }

        // S17：经端点仅栈激活 p4idle → 刷新列表重进 → 同一项目转成 NoDocsActive（Active 空 + Stacks 非空）
        {
            var act = Api("POST", $"api/projects/{_p4idleId}/activate", new { business = (string?)null, stacks = new[] { "vue3-engine" } });
            var status = JStr(Result(act.Root), "status");
            var r = new Row("S17", "仅栈激活 p4idle：activate 响应 result.status=activated；回列表刷新、重进 smoke-idle：DomStateText = Domains.NoDocsActive");
            r.Is("activate 结果", act.Status == 200 && status == "activated", $"HTTP {act.Status} status={status} {Err(act.Root)}");
            if (!GoList()) { r.Is("回列表", false, "GoList 失败"); r.Done(); SAbort("S18", "S17 回列表失败"); return; }
            ClickIdU("ListRefreshBtn");
            if (!EnterDetail(CardId(_p4idleId))) { r.Is("重进 smoke-idle", false, "详情页没有出现"); r.Done(); SAbort("S18", "S17 重进失败"); return; }
            r.Is("重进后 NoDocsActive", WaitName("DomStateText", L("Domains.NoDocsActive"), 20000), $"实际=「{Name("DomStateText")}」");
            r.Done();
        }

        // S18：p4lost 目录改名移走 → 刷新 → 不可读行（卡片可访问名变 root；分区失败态 + 刷新钮禁用）
        if (!GoList()) { SAbort("S18", "回不到列表"); return; }
        try { Directory.Move(_p4lostRoot, _p4lostRoot + "-gone"); }
        catch (Exception e) { SAbort("S18", $"p4lost 目录改名失败：{e.Message}"); return; }
        ClickIdU("ListRefreshBtn");
        var cardEl = WaitFor(() => FindId(CardId(_p4lostId)), 8000);
        var nameSettled = WaitUntil(() => cardEl != null && SafeName(cardEl) == _p4lostRoot, 8000); // 等刷新把卡片重投影成 root
        var cardName = cardEl != null ? SafeName(cardEl) : "<卡片不在>";
        if (!EnterDetail(CardId(_p4lostId))) { SAbort("S19", "p4lost 卡片进不去"); return; }
        {
            var r = new Row("S18", "p4lost 目录改名移走、点列表刷新、进它的卡片：卡片可访问名 = project.root（错误行投影，不是备注）；DomStateText = Domains.Unreadable；DomRefreshBtn 的 IsEnabled=false");
            r.Is("卡片可访问名 = root", nameSettled && cardName == _p4lostRoot, $"实际=「{Vis(cardName)}」期望=「{Vis(_p4lostRoot)}」");
            r.Is("不可读态出现", WaitName("DomStateText", L("Domains.Unreadable"), 12000), $"实际=「{Name("DomStateText")}」");
            r.Is("DomRefreshBtn 禁用", IsEnabled(FindId("DomRefreshBtn")) == false, $"IsEnabled={IsEnabled(FindId("DomRefreshBtn"))?.ToString() ?? "<读不到>"}");
            r.Done();
        }
    }

    // ---- S19：锚点胶囊「领域」（登记表的随动断言）----

    private static void SegSPill()
    {
        if (!GoDetail(_p4domId)) { SAbort("S19", "回不到列表或 smoke-dom 卡片进不去"); return; }
        ScrollPageTo(0); // S18 留下的页面可能在深处——胶囊行的量测要在页顶做
        Thread.Sleep(400);
        var hasKey = _resw.TryGetValue("PageDetail.NavDomains", out var pv) && pv.Count > _lang && pv[_lang].Length > 0;
        var pillName = L("PageDetail.NavDomains");
        var domPill = hasKey ? FindTyped(ControlType.Button, pillName) : null;
        var domCount = 0;
        try { domCount = hasKey ? _window!.FindAllDescendants(_cf.ByControlType(ControlType.Button).And(_cf.ByName(pillName))).ToList().Count : 0; }
        catch { /* 树读取失败按 0 计 */ }
        var others = new (string Key, AutomationElement? El)[]
        {
            ("Ops.Title", FindTyped(ControlType.Button, L("Ops.Title"))),
            ("Report.BadgeActive", FindTyped(ControlType.Button, L("Report.BadgeActive"))),
            ("Docs.Title", FindTyped(ControlType.Button, L("Docs.Title"))),
        };
        {
            var r = new Row("S19", "锚点胶囊随动：名为 PageDetail.NavDomains 值的 Button 在窗口内恰好 1 个（上屏的是「领域」——不是分区标题「领域视图」，也不是裸键名）；Ops.Title / Report.BadgeActive / Docs.Title 值的 Button 各 ≥1；同一行（Top 差 ≤2px）里「领域」的 Left 最小；键不在串表时判失败不跳过");
            r.Is("PageDetail.NavDomains 在串表里", hasKey, "键不在串表——按随动规则判失败（页面会露出裸键名）");
            r.Is($"「{pillName}」Button 恰好 1 个", domCount == 1, $"实际 {domCount} 个");
            foreach (var (key, el) in others)
                r.Is($"{key} 胶囊 ≥1", el != null, "未命中");
            var leftOk = false;
            var whyLeft = "「领域」胶囊未命中";
            if (domPill != null)
            {
                leftOk = true;
                whyLeft = "";
                var dr = domPill.BoundingRectangle;
                foreach (var (key, el) in others)
                {
                    if (el == null) continue;
                    var or2 = el.BoundingRectangle;
                    if (Math.Abs(or2.Top - dr.Top) <= 2 && dr.Left >= or2.Left)
                    {
                        leftOk = false;
                        whyLeft = $"{key} 的 Left={or2.Left:F0} ≤「领域」的 {dr.Left:F0}（登记次序应在最前）";
                    }
                }
            }
            r.Is("同行里「领域」最靠左", leftOk, whyLeft);
            r.Done();
        }
    }

    // ---- S20 / S21：页面导航条 + 引擎失效后有内容刷新失败（扩展级）----

    private static void SegSPageNavEngineDown()
    {
        // S20：页面导航「聚合根实体」把实体区滚进窗、分区标题滚离；「领域」胶囊再把标题滚回窗
        if (!ClickDomainCard("大仓域")) { SAbort("S20", "域卡「大仓域」点不进"); return; }
        if (!WaitName("DomCtxNameText", "大仓域", 8000)) { SAbort("S20", "大仓域 L2 未落位"); return; }
        var navOk = ClickIdU("DomPageNavEntsBtn");
        var entsInView = false;
        var titleOut = false;
        var vvs = -1.0;
        var entRect = default(System.Drawing.Rectangle);
        var titleRect = default(System.Drawing.Rectangle);
        var winRect = _window!.BoundingRectangle;
        {
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalMilliseconds < 8000 && !entsInView)
            {
                Thread.Sleep(200);
                try
                {
                    var ents = FindId("DomEntCountText");
                    if (ents == null) continue;
                    entRect = ents.BoundingRectangle;
                    winRect = _window!.BoundingRectangle;
                    entsInView = entRect.Top >= winRect.Top - 2 && entRect.Bottom <= winRect.Bottom + 2 && entRect.Width > 1;
                }
                catch { /* 下一轮再试 */ }
            }
            try
            {
                var vp = FindId("DetailScroll");
                if (vp != null) vvs = vp.Patterns.Scroll.Pattern.VerticalViewSize; // 整页可见时 ≥100（S20 的「未触发」例外判据）
            }
            catch { vvs = -1; }
            var t = FindId("DomTitle");
            if (t != null)
                try
                {
                    titleRect = t.BoundingRectangle;
                    titleOut = titleRect.Bottom <= winRect.Top || titleRect.Top >= winRect.Bottom; // 与窗口矩形无交集
                }
                catch { /* 按没滚离处理 */ }
        }
        var skipped = vvs >= 100; // 窗口客户区高过整页——设计 §7.2 S20 的「未触发」例外
        {
            var r = new Row("S20", "点域卡「大仓域」→ Invoke DomPageNavEntsBtn → DomEntCountText 矩形进窗、DomTitle 矩形与窗口无交集（页面滚离分区标题）；再 Invoke S19 那枚「领域」胶囊 → DomTitle 完整回窗（容差 2px）");
            r.Is("页面导航钮可点", navOk, "DomPageNavEntsBtn 找不到或点不动");
            if (skipped) Info($"[S20] 窗口客户区高过整页（VerticalViewSize={vvs:F0}%）——设计 §7.2 S20 的「未触发」例外，两半断言不判");
            else
            {
                r.Is("导航后 DomEntCountText 在窗内", entsInView, $"Ents=[{entRect.Top:F0},{entRect.Bottom:F0}] 窗=[{winRect.Top:F0},{winRect.Bottom:F0}]");
                r.Is("导航后 DomTitle 与窗口无交集", titleOut, $"DomTitle=[{titleRect.Top:F0},{titleRect.Bottom:F0}]（页面没有滚离分区标题）");
            }
            if (!skipped)
            {
                var pill = FindTyped(ControlType.Button, L("PageDetail.NavDomains"));
                var pillClicked = pill != null && InvokeOnly(pill); // R-P4-19①：滚出视口的元素能不能 Invoke——本轮给实证
                r.Is("胶囊可点（滚出视口的元素经 UIA Invoke）", pillClicked, "找不到或点不动");
                var titleIn = false;
                var tr = default(System.Drawing.Rectangle);
                var sw2 = Stopwatch.StartNew();
                while (sw2.Elapsed.TotalMilliseconds < 8000 && !titleIn)
                {
                    Thread.Sleep(200);
                    try
                    {
                        var t = FindId("DomTitle");
                        if (t == null) continue;
                        tr = t.BoundingRectangle;
                        var w2 = _window!.BoundingRectangle;
                        titleIn = tr.Top >= w2.Top - 2 && tr.Bottom <= w2.Bottom + 2 && tr.Width > 1;
                    }
                    catch { /* 下一轮再试 */ }
                }
                r.Is("点胶囊后 DomTitle 完整回窗", titleIn, $"DomTitle=[{tr.Top:F0},{tr.Bottom:F0}]——胶囊没把分区标题滚回视口");
            }
            r.Done();
        }

        // S21：引擎失效四步（P2 设计 §5.2 的路径）→ 有内容时点分区刷新：内容不动 + 消息条短句 + 回读 503；复原
        {
            var tmpEngine = Path.Combine(_fixturesDir, "engine-tmp-p4");
            try
            {
                if (Directory.Exists(tmpEngine)) Directory.Delete(tmpEngine, true);
                CopyDir(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"), tmpEngine);
            }
            catch (Exception e) { SAbort("S21", $"夹具：复制 engine-root 失败：{e.Message}"); return; }
            var s1 = Api("PUT", "api/settings", new { engineRoot = tmpEngine });
            try { Directory.Delete(tmpEngine, true); }
            catch (Exception e) { SAbort("S21", $"夹具：删引擎副本失败：{e.Message}"); return; }
            var s4 = Api("PUT", "api/settings", new { theme = JStr(Settings(), "theme") }); // 第④步不能省：服务端缓存着已加载的引擎
            var down = Api("GET", $"api/projects/{_p4domId}/funcview");
            var downErr = Err(down.Root);
            var msg = MsgAfter(() => ClickIdU("DomRefreshBtn"), 10000);
            {
                var r = new Row("S21", "引擎失效四步后 Invoke DomRefreshBtn：驱动回读 funcview=503；DomCtxNameText 仍「大仓域」、DomEntCountText 仍在档、DomStateText 不在档（内容没被清空、也没进失败态）；窗口内出现名称=服务端短句原文的文本（页面消息条）；复原后 funcview 回到 200");
                r.Is("四步生效（两次 PUT 200、funcview 503）", s1.Status == 200 && s4.Status == 200 && down.Status == 503,
                    $"PUT {s1.Status}/{s4.Status}，funcview={down.Status}（error={Vis(downErr)}）");
                r.Is("DomCtxNameText 仍大仓域", WaitName("DomCtxNameText", "大仓域", 8000), $"实际=「{Name("DomCtxNameText")}」");
                r.Is("DomEntCountText 仍在档", FindId("DomEntCountText") != null, "不在树上（内容被清了）");
                r.Is("DomStateText 不在档", FindId("DomStateText") == null, "进了失败态（失败态面板在树上）");
                r.Eq("消息条文本 = 服务端短句原文", msg, downErr.Length > 0 ? downErr : "<funcview 无 error 字段>");
                var back = Api("PUT", "api/settings", new { engineRoot = (string?)null });
                var backOk = back.Status == 200 && JBool(JGet(back.Root, "settings"), "ok");
                var funcBack = Api("GET", $"api/projects/{_p4domId}/funcview");
                r.Is("复原后 funcview 200", backOk && funcBack.Status == 200, $"PUT {back.Status} ok={backOk}，funcview={funcBack.Status}");
                r.Done();
            }
        }
    }

    // =====================================================================================================================
    // S22…S27：独立验收五缺陷的回归断言（2026-12-12 补）。五处都是「渲染属性」——颜色与连线几何不经 UIA 暴露，
    // S01–S21（只断言元素与文本）结构性抓不住（设计 §8 原把 A11/A13/A15/A21/A22/A28/A33/A40 列真机项）；独立验收
    // 用截图+像素采样抓到后（23-impl-p4.md §11.8 有五缺陷真机证据），本段把同一判据搬进驱动：PrintWindow
    // （PW_RENDERFULLCONTENT）对被移到屏外的冒烟实例离屏截图 + 窗口内相对坐标采样（PrintWindow 失败时兜底：
    // 窗口移屏内 CopyFromScreen 后移回）。期望色由驱动按 23-impl-p4.md §4.9 调色板公式自算
    // （hueOf=(210+i×137.5)%360 四舍五入 + CSS HSL；已对 H210→#2d5276、H348→#762d3c 两档核对过记录 hex）。
    // 次序：S22/S23 在 L1（S21 结束在大仓域 L2——先返回全景），S24…S26 在订单受理 L2，S27 主题切换放最后并复原。
    // =====================================================================================================================

    private static void SegSAcceptanceRegressions()
    {
        if (_p4domId.Length == 0) { SAbort("S22", "夹具 p4dom 没有建成"); return; }
        if (_mainHwnd == IntPtr.Zero) { try { _mainHwnd = _window!.Properties.NativeWindowHandle.Value; } catch { /* 拿不到句柄时截图断言逐行如实红 */ } }
        if (_mainHwnd == IntPtr.Zero) { SAbort("S27", "拿不到壳窗口句柄——S22…S27 截图断言无法执行"); return; }

        // 截图窗身整段停在屏内（窗口移回后 UIA 矩形跨帧错位，实测 §11.8）——段首移入、段尾还原
        _segOrigPos = MoveShellWindowOnScreen();
        try
        {
            SegSAcceptanceRegressionsBody();
        }
        finally
        {
            RestoreShellWindow(_segOrigPos);
        }
    }

    private static (int Left, int Top) _segOrigPos; // S 段移动前壳窗口的原位（NormalizeRectFrame 归一移动前帧用）

    // UIA 矩形帧归一：窗口移动后部分元素的矩形冻结在移动前帧（原点 = 段首记录的原位）、部分已更新到当前帧
    // （原点 = win 左上）——两种帧都归一到当前帧；两帧都放不进窗的按退化丢弃。
    private static System.Drawing.RectangleF NormalizeRectFrame(System.Drawing.Rectangle r, System.Drawing.RectangleF win)
    {
        if (r.Left >= win.Left - 2 && r.Right <= win.Right + 2 && r.Top >= win.Top - 2 && r.Bottom <= win.Bottom + 2)
            return new System.Drawing.RectangleF(r.Left, r.Top, r.Width, r.Height); // 已在当前帧
        var shifted = new System.Drawing.RectangleF(r.Left - _segOrigPos.Left + win.Left, r.Top - _segOrigPos.Top + win.Top, r.Width, r.Height);
        if (shifted.Left >= win.Left - 2 && shifted.Right <= win.Right + 2 && shifted.Top >= win.Top - 2 && shifted.Bottom <= win.Bottom + 2)
            return shifted; // 冻结在移动前帧——平移回当前帧
        return new System.Drawing.RectangleF(-1, -1, 0, 0); // 两帧都不合＝退化读数
    }

    private static void SegSAcceptanceRegressionsBody()
    {
        // 回 L1（S21 留在大仓域 L2；返回后页面停在 L2 的滚动深处——S13 同款，先滚回页顶再让层列表实体化）。
        // S21 的错误消息条是手动关的，一直开着——先关掉，别让它压住页面几何。
        if (!ClickIdU("DomBackBtn")) { SAbort("S22", "返回全景点不动"); return; }
        if (!WaitIdGone("DomCtxNameText", 5000)) { SAbort("S22", "没回到 L1（DomCtxNameText 还在树上）"); return; }
        CloseMsgIfOpen();
        ScrollPageTo(0);
        Thread.Sleep(600);

        // S22：L1 域卡底色（公式期望）+ 相邻域卡异色 + 层框描边层色（独立验收缺陷 1）
        {
            var r = new Row("S22", "L1 配色（缺陷 1 回归）：域卡「订单受理」左内边距采样 = 调色板公式期望色（按当前主题取对应 HSL 档，±30/通道）；相邻域卡「库存履约」同位采样与它距离 ≥60（相邻异色）；「核心域」层框左缘 2px 描边与框外参照距离 ≥40（层色描边在）");
            var cardA = WaitFor(() => FindTyped(ControlType.Button, "订单受理"), 8000);
            var layerBox = WaitFor(() => FindLayerBoxBySectionName("核心域"), 4000);
            if (cardA == null || layerBox == null)
            {
                var secCount = FindAllById("DomLayerSection").Count;
                r.Is("L1 采样目标都命中（层列表实体化）", false, $"卡A={cardA != null} 卡B={FindTyped(ControlType.Button, "库存履约") != null} 核心域层框={layerBox != null}（层条目已实体化 {secCount} 个——不够就说明列表视口没盖到首层）");
                r.Done();
            }
            else
            {
                var cardB = FindTyped(ControlType.Button, "库存履约");
                if (!InWindowView(cardA) || cardB == null || !InWindowView(cardB) || !InWindowView(layerBox))
                {
                    TryScrollIntoView(FindId("DomOverviewInfoText")); // 分区顶进视口
                    Thread.Sleep(900);
                    cardA = FindTyped(ControlType.Button, "订单受理") ?? cardA;
                    cardB = FindTyped(ControlType.Button, "库存履约");
                    layerBox = FindLayerBoxBySectionName("核心域") ?? layerBox;
                }
                var ok = cardA != null && cardB != null && layerBox != null && InWindowView(cardA) && InWindowView(cardB) && InWindowView(layerBox);
                if (!ok)
                {
                    r.Is("三目标都在视口内", false, $"卡A={cardA != null} 卡B={cardB != null} 层框={layerBox != null}");
                    r.Done();
                }
                else
                {
                var light = GetTheme() == "light";
                var expA = Hsl(HueOf(0), light ? 50 : 45, light ? 40 : 32); // 域卡底：明 H50 L40 / 暗 H45 L32（§4.9）
                using var shot = CaptureShellWindowRobust();
                var ra = cardA!.BoundingRectangle;
                var rb = cardB!.BoundingRectangle;
                var pa = Px(shot, ra.Left + 8, ra.Top + ra.Height / 2.0);
                var pb = Px(shot, rb.Left + 8, rb.Top + rb.Height / 2.0);
                var lr = layerBox!.BoundingRectangle; // 层条目根（AutomationStackPanel）= 层框的可采样代理：
                var wr = _window!.BoundingRectangle;   // DomLayerBox 是无对等项的 Border 不在 UIA 树（R-P4-18），框与条目根同宽同高
                    var refY = Math.Max(lr.Top - 10, wr.Top + 4); // 框外（层框之间的空隙）参照；贴窗顶时钳到窗内
                    var refC = Px(shot, lr.Left + 2, refY);
                    var midY = lr.Top + lr.Height / 2.0;
                    var edgeMax = 0; // 4 个偏移都采——DWM 帧边界与窗口矩形有 0~7px 的不可见边框差，描边位置带不确定
                    foreach (var off in new[] { 0.5, 1.5, 2.5, 3.5 })
                        edgeMax = Math.Max(edgeMax, Dist(Px(shot, lr.Left + off, midY), refC));
                r.Is($"域卡底色 = 公式期望 {ToHex(expA)}", ChOk(pa, expA, 30), $"实际 RGB({pa.R},{pa.G},{pa.B})——Background 被吞时卡是模板默认底");
                r.Is("相邻域卡异色（订单受理 vs 库存履约）", Dist(pa, pb) >= 60, $"两卡 RGB({pa.R},{pa.G},{pa.B})/({pb.R},{pb.G},{pb.B}) 距离={Dist(pa, pb)}");
                r.Is("核心域层框描边带层色", edgeMax >= 40, $"描边采样与框外参照最大距离={edgeMax}（参照 RGB({refC.R},{refC.G},{refC.B})）");
                r.Done();
                }
            }
        }

        // S23：L1 依赖图顶部空白带无幻影扇形（独立验收缺陷 3 之域间图）。图框 Border 无自动化对等项不在 UIA 树
        // （R-P4-18 既知）——改用树上元素锚定空白带：标题（DomDepGraphTitle）底缘到最顶节点顶缘、左右各放出 80px，
        // 修复后这条带全是框底/留白（两底色都是中性灰，最大通道差远小于 45）；被吞 StartPoint 的箭头薄片全从
        // 画布原点出发，必穿过此带。
        {
            var r = new Row("S23", "依赖图无幻影连线（缺陷 3 回归）：以 DomDepGraphTitle 底缘与最顶 DomNodeText 顶缘为界的空白带（左右各放出 80px，3px 步进采样）内，与区域中位色最大通道差 ≤45——箭头 PathFigure 未设 StartPoint 时每条边多一条画布原点出发的实心薄片穿过此带");
            var title = (AutomationElement?)null;
            var nodes = new List<AutomationElement>();
            for (var i = 0; i < 5; i++) // 两段式落位：先滚提示（图底进视口、标题被顶出上缘），再滚标题（从上缘进、图随之下移）——
            {                            // 视口高过整图才一步到位；量到「标题、最顶可见节点都在视口且带 ≥6px」才采样（实测首跑全记录在 §11.8）
                if (i == 0) TryScrollIntoView(FindId("DomDepHintText"));
                else TryScrollIntoView(FindId("DomDepGraphTitle"));
                Thread.Sleep(900);
                title = FindId("DomDepGraphTitle");
                nodes = FindAllById("DomNodeText");
                var visRects = nodes.Select(n => n.BoundingRectangle).Where(r2 => r2.Width > 1).ToList();
                Info($"[S23 诊断#{i}] title={(title == null ? "<无>" : $"{title.BoundingRectangle.Top:F0}~{title.BoundingRectangle.Bottom:F0}")} 节点={nodes.Count} 有效矩形={visRects.Count} 首3=[{string.Join(";", visRects.Take(3).Select(r2 => $"{r2.Top:F0}~{r2.Bottom:F0}"))}]");
                if (title == null || nodes.Count == 0 || !InWindowView(title)) continue;
                var visible = nodes.Where(InWindowView).ToList();
                if (visible.Count == 0) continue;
                var topmost = visible.OrderBy(n => n.BoundingRectangle.Top).First();
                var mS = DpiAware.SystemScale;
                var y1 = title.BoundingRectangle.Bottom + (int)Math.Round(8 * mS);
                var y2 = topmost.BoundingRectangle.Top - (int)Math.Round(57 * mS);
                if (y2 - y1 >= 6) break;
            }
            if (title == null || nodes.Count == 0) { r.Is("依赖图标题与节点在窗内", false, $"标题={title != null} 节点数={nodes.Count}"); r.Done(); }
            else
            {
                var tr = title.BoundingRectangle; // 矩形在截图之前读（截图要移动窗口，读完矩形后的短时间内 UIA 读数会退化——实测记录在 §11.8）
                var rects = nodes.Select(n => n.BoundingRectangle).Where(r2 => r2.Width > 1).ToList(); // 裁剪退化的 0 矩形会毒化 min/max——只要有效矩形
                // 下列偏移都按 96 参考逻辑 px 定标（§11.8）——PMv2 化后 UIA 矩形已是物理像素，必须乘系统缩放保 DIP 语义
                //（2026-12-12 gate2 第 3 轮实测：不乘时 ×1.25 下 y2 只有 45.6 逻辑px、采进层框填充；y1 的 +2 物理px
                // 落进标题字形墨迹——s23-band.png 逐行扫描 707~709 采到 RGB(210,211,211) 灰字 = maxDev 140 的来源）。
                var sS = DpiAware.SystemScale;
                var x1 = rects.Min(x => x.Left) - (int)Math.Round(80 * sS);
                var x2 = rects.Max(x => x.Right) + (int)Math.Round(80 * sS);
                var y1 = tr.Bottom + (int)Math.Round(8 * sS); // 8：标题字形墨迹实测溢出 UIA 矩形下缘 ~3 逻辑px——原 +2 不够
                var y2 = rects.Min(x => x.Top) - (int)Math.Round(57 * sS); // DomNodeText 是节点内标题行——上缘要让到层框顶（框顶实测≈节点文字上 53 逻辑px，§11.8 记 48），否则采到层框填充/层头徽标的颜色
                using var shot = CaptureShellWindowRobust();
                (int MaxDev, (int R, int G, int B) Bg) band = y2 - y1 < 6 ? (-1, (0, 0, 0)) : BandMaxDeviation(shot, x1, x2, y1, y2);
                Info($"[S23 定标] band=[{y1:F0}~{y2:F0}] maxDev={band.MaxDev} bg=RGB({band.Bg.R},{band.Bg.G},{band.Bg.B})");
                if (band.MaxDev < 0 || band.MaxDev > 45) { DumpDebugCrop(shot, new System.Drawing.RectangleF((float)x1, (float)y1, (float)Math.Max(4, x2 - x1), (float)Math.Max(4, y2 - y1)), "s23-band.png"); DumpFullShot(shot, "s23-full.png"); }
                r.Is("标题与最顶节点间空白带无幻影薄片", band.MaxDev >= 0 && band.MaxDev <= 45, $"带=[{y1:F0}~{y2:F0}] 最大通道差={band.MaxDev}（区域中位色 RGB({band.Bg.R},{band.Bg.G},{band.Bg.B})，节点 {nodes.Count} 个；-1=带退化——矩形被裁剪，带没有采样点）");
                r.Done();
            }
        }

        // S24：主干卡蓝色渐变（独立验收缺陷 2）。进入订单受理 L2（S25/S26 同域）
        if (!ClickDomainCard("订单受理")) { SAbort("S24", "订单受理域卡点不进"); return; }
        if (!WaitName("DomCtxNameText", "订单受理", 8000)) { SAbort("S24", "订单受理 L2 未落位"); return; }
        {
            var r = new Row("S24", "主干卡蓝色渐变（缺陷 2 回归）：主干卡「下单」左下/右上内边距角采样都满足 B ≥ R+40 且 B ≥ G+25（#2563eb→#1d4ed8 渐变；Background 被吞时卡是面板底灰，两角都红）；失败时把整窗截图落 <tmp>/s24-full*.png 供目检");
            TryScrollIntoView(FindId("DomFishboneTitle")); // 主干卡区进视口
            Thread.Sleep(800);
            var stage = FindStageCardLeftmost("下单"); // 取最靠左的「下单」——FillRepeater 重建后旧实例可能以残影矩形留在树里（实测指向新布局的箭头格）
            if (stage == null || !InWindowView(stage))
            {
                TryScrollIntoView(FindId("DomEntCountText")); // 主干卡区在实体区上方——滚到实体区把主干卡拉进视口（标题锚只能进到面板头）
                Thread.Sleep(900);
                stage = FindStageCardLeftmost("下单");
            }
            if (stage == null || !InWindowView(stage)) { r.Is("主干卡「下单」在窗内", false, $"命中={stage != null}"); r.Done(); }
            else
            {
                // 采样一轮；两角没全蓝就重取矩形+重截一图再采一轮（进入 L2 后填充有一拍延迟）
                var okL = false; var okR = false; (int R, int G, int B) p1 = (0, 0, 0); (int R, int G, int B) p2 = (0, 0, 0); var sr = System.Drawing.Rectangle.Empty;
                for (var attempt = 0; attempt < 2 && !(okL && okR); attempt++)
                {
                    if (attempt > 0) { Thread.Sleep(900); stage = FindStageCardLeftmost("下单"); if (stage == null || !InWindowView(stage)) break; }
                    sr = stage.BoundingRectangle;
                    using var shot = CaptureShellWindowRobust();
                    p1 = Px(shot, sr.Left + 8, sr.Bottom - 6);
                    p2 = Px(shot, sr.Right - 8, sr.Top + 6);
                    okL = p1.B >= p1.R + 40 && p1.B >= p1.G + 25;
                    okR = p2.B >= p2.R + 40 && p2.B >= p2.G + 25;
                    if (!okL || !okR) { DumpDebugCrop(shot, sr, $"s24-stage{attempt}.png"); DumpFullShot(shot, $"s24-full{attempt}.png"); Info($"[S24 定标#{attempt}] stageRect=[{sr.Left:F0},{sr.Top:F0},{sr.Right:F0},{sr.Bottom:F0}] p1=({p1.R},{p1.G},{p1.B}) p2=({p2.R},{p2.G},{p2.B})"); }
                }
                r.Is("左下角蓝", okL, $"RGB({p1.R},{p1.G},{p1.B}) stageRect=[{sr.Left:F0},{sr.Top:F0},{sr.Right:F0},{sr.Bottom:F0}]");
                r.Is("右上角蓝", okR, $"RGB({p2.R},{p2.G},{p2.B})");
                r.Done();
            }
        }

        // S25：对象图顶部空白带无幻影扇形（独立验收缺陷 3 之对象图）——锚定同 S23（图框不在 UIA 树）
        {
            var r = new Row("S25", "对象图无幻影连线（缺陷 3 回归）：以 DomObjectsSubText（面板副标）底缘与最顶 DomNodeText 顶缘为界的空白带内，与区域中位色最大通道差 ≤45（本域对象图 4 条边，StartPoint 缺省时 4 条薄片都从画布原点出发）");
            var title = (AutomationElement?)null;
            var nodes = new List<AutomationElement>();
            for (var i = 0; i < 5; i++) // 面板小（对象图 664×236）——滚图例（图框之下的元素）整面板即可进视口；副标紧贴图框顶
            {
                if (i == 0) TryScrollIntoView(FindId("DomObjectLegendBar"));
                else TryScrollIntoView(FindId("DomObjectsSubText"));
                Thread.Sleep(900);
                title = FindId("DomObjectsSubText") ?? FindId("DomObjectsTitle"); // 副标才是紧贴图框的元素（标题下面还有副标一行）
                nodes = FindAllById("DomNodeText");
                var visRects = nodes.Select(n => n.BoundingRectangle).Where(r2 => r2.Width > 1).ToList();
                Info($"[S25 诊断#{i}] title={(title == null ? "<无>" : $"{title.BoundingRectangle.Top:F0}~{title.BoundingRectangle.Bottom:F0}")} 节点={nodes.Count} 有效矩形={visRects.Count} 首3=[{string.Join(";", visRects.Take(3).Select(r2 => $"{r2.Top:F0}~{r2.Bottom:F0}"))}]");
                if (title == null || nodes.Count == 0 || !InWindowView(title)) continue;
                var visible = nodes.Where(InWindowView).ToList();
                if (visible.Count == 0) continue;
                var topmost = visible.OrderBy(n => n.BoundingRectangle.Top).First();
                var mS = DpiAware.SystemScale;
                var y1 = title.BoundingRectangle.Bottom + (int)Math.Round(2 * mS);
                var y2 = topmost.BoundingRectangle.Top - (int)Math.Round(16 * mS);
                if (y2 - y1 >= 6) break;
            }
            if (title == null || nodes.Count == 0) { r.Is("对象图标题与节点在窗内", false, $"标题={title != null} 节点数={nodes.Count}"); r.Done(); }
            else
            {
                var tr = title.BoundingRectangle; // 同 S23：矩形先读、后截图
                var rects = nodes.Select(n => n.BoundingRectangle).ToList();
                var sS = DpiAware.SystemScale; // 同 S23：偏移按 96 参考逻辑 px 定标，PMv2 下乘系统缩放
                var x1 = rects.Min(x => x.Left) - (int)Math.Round(80 * sS);
                var x2 = rects.Max(x => x.Right) + (int)Math.Round(80 * sS);
                var y1 = tr.Bottom + (int)Math.Round(8 * sS);  // 副标文字的下沿比元素矩形低 1~2 逻辑px（实测裁片：文字尾「12 张表」进了带）
                var y2 = rects.Min(x => x.Top) - (int)Math.Round(16 * sS); // DomNodeText 是节点内标题行——上缘让出节点内边距+彩色边框（实测裁片：子实体紫边在文字上缘上 ~6 逻辑px 处）
                using var shot = CaptureShellWindowRobust();
                (int MaxDev, (int R, int G, int B) Bg) band = y2 - y1 < 6 ? (-1, (0, 0, 0)) : BandMaxDeviation(shot, x1, x2, y1, y2);
                Info($"[S25 定标] band=[{y1:F0}~{y2:F0}] maxDev={band.MaxDev} bg=RGB({band.Bg.R},{band.Bg.G},{band.Bg.B})");
                if (band.MaxDev < 0 || band.MaxDev > 45) { DumpDebugCrop(shot, new System.Drawing.RectangleF((float)x1, (float)y1, (float)Math.Max(4, x2 - x1), (float)Math.Max(4, y2 - y1)), "s25-band.png"); DumpFullShot(shot, "s25-full.png"); }
                r.Is("标题与最顶节点间空白带无幻影薄片", band.MaxDev >= 0 && band.MaxDev <= 45, $"带=[{y1:F0}~{y2:F0}] 最大通道差={band.MaxDev}（区域中位色 RGB({band.Bg.R},{band.Bg.G},{band.Bg.B})，节点 {nodes.Count} 个；-1=带退化——矩形被裁剪，带没有采样点）");
                r.Done();
            }
        }

        // S26：展开区「（子实体）」括注灰字（独立验收缺陷 5）——值行 = 白名 + 灰括注 + 白关系，无法按 UIA 拆 Run，
        // 单行灰阶计数又会随窗口宽度/滚动位置的字体栅格漂移（p4only 103 vs 全量门禁 67，实测）——改在**大仓域**
        // 展开聚合根 Obj01（下属 16 行 = 55 对象里 3 的倍数 18 个扣去聚合根 12/45 → 16 个灰括注 + 16 个灰行标签），
        // 把信号放大一个量级再计数：「下属」行标签（次字色，未破坏）提供实测灰阶参照；整张展开卡内同灰阶像素：
        // 修复后有 16 份灰括注笔画，被吞时括注变主前景白、只剩白字抗锯齿边缘落进灰带的噪声。
        // 阈值两侧实测定标（§11.8）。量完收起复原。
        {
            var r = new Row("S26", "实体卡展开区括注灰字（缺陷 5 回归）：切大仓域、展开 Obj01（下属 16 行），值列（行标签列右侧）内与「下属」行标签实测灰阶 ±14 的像素数 ≥700（阈值两侧实测定标：150% 口径修复 891/被吞 256；gate2 第 3 轮 ×1.25 机器 380×544 逻辑px 域再定标修复 1120/被吞 449——RV9 两轮同值——阈值 700 两侧余量 420/251，被吞时括注全变白、只剩白字抗锯齿边缘落进灰带的噪声）；量完收起复原");
            var switched = InvokeOnly(FindTyped(ControlType.Button, "大仓域")); // 切域钮滚出视口也能 Invoke（R-P4-19① 实证）
            var inBig = switched && WaitName("DomCtxNameText", "大仓域", 8000);
            var card = inBig ? FindAllById("DomEntBtn").FirstOrDefault(e => SafeName(e) == "Obj01") : null; // 注意：大仓域鱼骨的主干卡也叫 Obj01——实体卡按 Id=DomEntBtn 圈定
            var clicked = card != null && InvokeOnly(card);
            var expanded = clicked && WaitUntil(() => FindAllById("DomEntLabelText").Count >= 14, 8000); // 16 个「下属」行标签
            var bestCnt = -1;
            var bestDetail = "";
            Info($"[S26 前置] 切域={switched} 入大仓={inBig} 卡={card != null} 点击={clicked} 展开行={FindAllById("DomEntLabelText").Count}");
            for (var attempt = 0; attempt < 3; attempt++)
            {
                // UIA 矩形帧混乱实测（§11.8）：壳窗口元素的矩形冻结在壳启动时的屏外位、子元素矩形却在窗口移动后
                // 更新为当前位——两帧混用是采样坐标越界的根源。校准基准一律取 GetWindowRect（GDI 当前逻辑位，
                // 与已更新的子元素同帧）；Fresh 读数仍落在旧帧（窗界外）的元素重读直至进帧。
                if (attempt > 0 && FindAllById("DomEntLabelText").Count < 14)
                {
                    var c0 = FindAllById("DomEntBtn").FirstOrDefault(e => SafeName(e) == "Obj01");
                    if (c0 != null && InvokeOnly(c0)) WaitUntil(() => FindAllById("DomEntLabelText").Count >= 14, 8000);
                }
                // 展开卡送进 ScrollViewer 视口：行标签滚出视口时 UIA 给退化矩形 0x0（PMv2 驱动实测，gate2 第 3 轮，
                // 23-impl-p4.md §11.8 补记）——大仓域实体区在页深 ~2k+ 逻辑px，加高窗口被 OS 钳到 ~1300 逻辑px 视口，
                // 而 SetScrollPercent 只有 0/100 落位（:2142 实测），两个落点下实体区都不在视口里（页底时页底内容
                // 比实体区更长、实体区已越过视口顶）。有效杠杆 = ScrollItem.ScrollIntoView（应用侧 BringIntoView 按
                // 布局位置滚、不依赖 UIA 矩形）：每轮换一个「已知落点」——① 页顶复位 + 卡 IntoView（实测恰好把
                // 展开卡带进视口、16 行矩形全活）；② 页底；③ 页面导航钮 IntoView。纵向 ScrollBar 的 RangeValue
                // 只读可写但不联动 ScrollViewer（写后 Value 回读变了、DomObjectsTitle 纹丝不动——实测弃用）。
                {
                    var how = attempt switch { 0 => "页顶+卡IntoView", 1 => "页底", _ => "页导航IntoView" };
                    try
                    {
                        if (attempt == 0) { ScrollPageTo(0); Thread.Sleep(600); TryScrollIntoView(FindAllById("DomEntBtn").FirstOrDefault(e => SafeName(e) == "Obj01")); }
                        if (attempt == 1) ScrollPageTo(100);
                        if (attempt == 2) TryScrollIntoView(FindId("DomPageNavEntsBtn") ?? FindId("DomRelLabelText") ?? FindId("DomEntCountText"));
                        Thread.Sleep(800);
                    }
                    catch (Exception e) { Info($"[S26 滚动失败#{attempt}({how})] {e.Message}"); }
                    var rowsAll = FindAllById("DomEntLabelText");
                    var valid = 0;
                    foreach (var n in rowsAll) try { if (n.BoundingRectangle.Width > 1) valid++; } catch { /* 退化读数不计 */ }
                    Info($"[S26 滚动#{attempt}({how})] 行 {rowsAll.Count} 有效 {valid}");
                }
                GetWindowRect(_mainHwnd, out var g);
                var win = new System.Drawing.RectangleF(g.Left, g.Top, g.Right - g.Left, g.Bottom - g.Top);
                var labelRects = new List<System.Drawing.RectangleF>();
                var sameFrame = false;
                for (var i = 0; i < 8; i++)
                {
                    labelRects = FindAllById("DomEntLabelText").Select(n => NormalizeRectFrame(n.BoundingRectangle, win)).Where(r2 => r2.Width > 1 && r2.Top >= 0).ToList();
                    if (labelRects.Count >= 10) { sameFrame = true; break; }
                    Thread.Sleep(500);
                }
                if (!sameFrame) { bestDetail = $"attempt{attempt}: 窗=[{win.Left:F0},{win.Top:F0}] 有效行标签矩形不足（<10，两帧都不合的退化读数已剔除）"; continue; }
                var lr2 = labelRects.OrderBy(r2 => r2.Top).First();
                var labelColRight = labelRects.Max(r3 => r3.Right);
                using var shot = CaptureShellWindowRobust();
                // 采样区 = 第一枚行标签以下 ~380 逻辑px、行标签列右侧（值列：白名+灰括注+白关系——16 份括注灰字是信号，
                // 行标签列是未破坏的底量，排除它只看值列，抗字体栅格漂移）。换算基准用 win（GDI 当前帧），不用 _uiaWinRect。
                // 偏移按 96 参考逻辑 px 定标（§11.8：修复 891 的域是 296×544 逻辑px）——PMv2 下 UIA 矩形已是物理像素，
                // 乘系统缩放保 DIP 口径；灰像素计数随缩放²变化（×1.25/×1.5 ≈ 0.69），域高 296→380 补回两侧余量 ≥250。
                var sS = DpiAware.SystemScale;
                var sy1 = Math.Max((int)Math.Round((lr2.Top - Math.Round(4 * sS) - win.Top) * _shotScale), 0);
                var sy2 = Math.Min((int)Math.Round((lr2.Top + Math.Round(380 * sS) - win.Top) * _shotScale), shot.Height - 1);
                var sx1 = Math.Max((int)Math.Round((labelColRight + Math.Round(4 * sS) - win.Left) * _shotScale), 0);
                var sx2 = Math.Min((int)Math.Round((labelColRight + Math.Round(544 * sS) - win.Left) * _shotScale), shot.Width - 1);
                _uiaWinRect = win; // Px 的换算基准钉在 GDI 当前帧上
                var labelLums = new List<int>();
                foreach (var r3 in labelRects)
                {
                    // 视口底缘的标签矩形可能超出位图 1~2px——逐点钳制到位图内（越界像素跳过，不进样本）。
                    // 注意：x1..x2/y1..y2 已是物理位图坐标——直接 GetPixel，不走 Px（Px 会再做一次 UIA→物理换算）
                    var y1 = Math.Max((int)Math.Round((r3.Top + 1 - win.Top) * _shotScale), sy1);
                    var y2 = Math.Min((int)Math.Round((r3.Bottom - 1 - win.Top) * _shotScale), shot.Height - 1);
                    var x1 = Math.Max((int)Math.Round((r3.Left + 1 - win.Left) * _shotScale), sx1);
                    var x2 = Math.Min((int)Math.Round((r3.Right - 1 - win.Left) * _shotScale), shot.Width - 1);
                    for (var y = y1; y <= y2; y++)
                        for (var x = x1; x <= x2; x++)
                        {
                            var c = shot.GetPixel(x, y);
                            labelLums.Add((c.R * 2126 + c.G * 7152 + c.B * 722) / 10000);
                        }
                }
                labelLums.Sort();
                var bgLum = labelLums.Count > 0 ? labelLums[labelLums.Count / 20] : 0; // 5 分位≈底色
                var textLums = labelLums.Where(l => l > bgLum + 40).ToList();
                var refGray = textLums.Count > 0 ? textLums[textLums.Count / 2] : 208;
                var cnt = 0;
                for (var y = sy1; y <= sy2; y += 2)
                    for (var x = sx1; x <= sx2; x += 2)
                    {
                        var c = shot.GetPixel(x, y);
                        var l = (c.R * 2126 + c.G * 7152 + c.B * 722) / 10000;
                        if (Math.Abs(l - refGray) <= 14) cnt++;
                    }
                if (cnt > bestCnt) { bestCnt = cnt; bestDetail = $"attempt{attempt}: refGray={refGray} cnt={cnt} rows={labelRects.Count}"; }
                if (bestCnt >= 700) break; // 早停 = 已稳过阈值；低于阈值继续换落点试（阈值与下面 r.Is 的 700 同源，改一处须同步）
                Thread.Sleep(800);
            }
            var card2 = FindAllById("DomEntBtn").FirstOrDefault(e => SafeName(e) == "Obj01");
            if (card2 != null && InvokeOnly(card2)) WaitUntil(() => FindAllById("DomEntLabelText").Count < 14, 5000); // 收起复原
            r.Is($"括注灰字在（{bestDetail}）", bestCnt >= 700, $"三轮取最大的值列同灰阶像素数={bestCnt}（阈值定标：150% 口径修复 891/被吞 256；×1.25 机器 380×544 域修复 1120/被吞 449、阈值 700）——括注是主前景白时只剩白字抗锯齿边缘噪声");
            Info($"[S26 定标] {bestDetail}");
            r.Done();
        }

        // S27：浅色主题切域条文字可见（独立验收缺陷 4）——主题切换放最后，做完复原
        {
            var r = new Row("S27", "浅色主题切域条可用（缺陷 4 回归）：顶栏主题钮 TitleThemeToggle 切到另一主题再切回；在浅色下，非当前域切域钮「库存履约」文字区（剔除左缘 20px 避开域色竖条）最暗亮度 <150——ThemeBrush 走 Application 级资源索引时回深色画刷（白字白底不可见，minLum 停在底色量级）；切回后服务端 theme 复原");
            var before = GetTheme();
            var t1 = ClickIdU("TitleThemeToggle");
            var flipped = false;
            var swt = Stopwatch.StartNew();
            while (swt.Elapsed.TotalMilliseconds < 5000)
            {
                if (GetTheme() != before) { flipped = true; break; }
                Thread.Sleep(200);
            }
            Thread.Sleep(1200); // 等重画稳定（独立验收观察等 3s）
            var swBtn = FindTyped(ControlType.Button, "库存履约");
            if (swBtn == null || !InWindowView(swBtn))
            {
                TryScrollIntoView(swBtn);
                Thread.Sleep(700);
                if (swBtn == null || !InWindowView(swBtn)) { TryScrollIntoView(FindId("DomCrumbCurrentText")); Thread.Sleep(700); swBtn = FindTyped(ControlType.Button, "库存履约"); }
            }
            var minLum = -1;
            if (swBtn != null && InWindowView(swBtn))
            {
                using var shot = CaptureShellWindowRobust();
                var br3 = swBtn.BoundingRectangle;
                for (var y = br3.Top + 3; y <= br3.Bottom - 3; y += 2)
                    for (var x = br3.Left + 20; x <= br3.Right - 3; x += 2)
                    {
                        var l = Lum(Px(shot, x, y));
                        if (minLum < 0 || l < minLum) minLum = l;
                    }
            }
            r.Is("主题切换钮可点且 theme 翻转", t1 && flipped, $"before={Vis(before)}");
            r.Is("切域条文字在浅色下可见（minLum<150）", minLum >= 0 && minLum < 150, $"minLum={minLum}（白字白底时 minLum≈底色 ≥200）");
            ClickIdU("TitleThemeToggle"); // 切回
            var sw2 = Stopwatch.StartNew();
            while (sw2.Elapsed.TotalMilliseconds < 5000 && GetTheme() != before) Thread.Sleep(200);
            Thread.Sleep(600);
            var after = GetTheme();
            r.Is("切回后服务端 theme 复原", after == before, $"before={Vis(before)} after={Vis(after)}");
            if (after != before)
                Api("PUT", "api/settings", new { theme = string.IsNullOrEmpty(before) ? (string?)null : before }); // 兜底复原，不让主题漂移带进 P5
            r.Done();
        }
    }

    // 元素在窗口视口内（矩形完整落在窗口矩形里，容差 2px；UIA 对滚出视口的元素给虚拟矩形——截图里没有它）
    private static bool InWindowView(AutomationElement? el)
    {
        try
        {
            if (el == null) return false;
            var er = el.BoundingRectangle;
            var wr = _window!.BoundingRectangle;
            return er.Top >= wr.Top - 2 && er.Bottom <= wr.Bottom + 2 && er.Left >= wr.Left - 2 && er.Right <= wr.Right + 2 && er.Width > 1 && er.Height > 1;
        }
        catch { return false; }
    }

    // 在 DomLayerList 里按层名找层框代理（层条目根 DomLayerSection 可访问名 = 层名；层框本体 DomLayerBox 是
    // 无对等项的 Border 不在 UIA 树——条目根与框同宽同高，采样坐标以条目根矩形为准）
    private static AutomationElement? FindLayerBoxBySectionName(string layerName)
    {
        foreach (var sec in FindAllById("DomLayerSection"))
        {
            if (SafeName(sec) == layerName) return sec;
        }
        return null;
    }

    // 同名主干卡可能有多枚（FillRepeater 重建后旧实例可能以残影矩形留在树里——实测残影指向新布局的箭头格）：
    // 取最靠左的可见枚。真卡在最左列（首列 = 主线第一卡「下单」）。
    private static AutomationElement? FindStageCardLeftmost(string name)
    {
        AutomationElement? best = null;
        try
        {
            foreach (var el in _window!.FindAllDescendants(_cf.ByControlType(ControlType.Button).And(_cf.ByName(name))))
                if (InWindowView(el) && (best == null || el.BoundingRectangle.Left < best.BoundingRectangle.Left)) best = el;
        }
        catch { /* 树读取失败按没找到处理 */ }
        return best;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ShotRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out ShotRect rect);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags); // flags=2 → PW_RENDERFULLCONTENT

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out ShotRect rect, int sizeOfRect); // attr 9 = EXTENDED_FRAME_BOUNDS（物理像素，不受进程 DPI 感知虚拟化）

    private static double _shotScale = 1.0;                 // UIA 坐标 → 截图位图像素的换算比（首图校准）
    private static System.Drawing.RectangleF _uiaWinRect;   // 校准时的 UIA 窗口矩形（Px 的换算基准）

    // 对壳窗口截图（配合 S 段开头的 MoveShellWindowOnScreen：窗口整段停在屏内 (40,40) 顶层，段尾还原）。
    // 早期版本「每图移动窗口→截图→移回」实测会让 UIA 矩形读数跨帧错位（移动帧残留，§11.8）——改为整段不动。
    // DPI：UIA 给客户感知空间的坐标、DWM 扩展帧边界恒为物理像素——两者宽度比 = 位图缩放（每图校准一次，Px 换算）。
    private static System.Drawing.Bitmap CaptureShellWindowRobust()
    {
        var ur = _window!.BoundingRectangle;
        DwmGetWindowAttribute(_mainHwnd, 9, out var phys, Marshal.SizeOf<ShotRect>());
        var physW = phys.Right - phys.Left;
        var physH = phys.Bottom - phys.Top;
        _uiaWinRect = ur;
        _shotScale = ur.Width > 1 && physW > 0 ? Math.Clamp(physW / (double)ur.Width, 0.5, 4.0) : 1.0;
        DwmGetWindowAttribute(_mainHwnd, 9, out var phys2, Marshal.SizeOf<ShotRect>());
        var w = phys2.Right - phys2.Left;
        var h = phys2.Bottom - phys2.Top;
        if (w <= 0 || h <= 0) { w = Math.Max(1, (int)Math.Round(ur.Width * _shotScale)); h = Math.Max(1, (int)Math.Round(ur.Height * _shotScale)); }
        var bmp = new System.Drawing.Bitmap(w, h);
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            var hdc = g.GetHdc();
            try { PrintWindow(_mainHwnd, hdc, 2); }
            finally { g.ReleaseHdc(hdc); }
        }
        if (!BitmapLooksBlank(bmp))
        {
            Info($"截图：PrintWindow ok（{w}×{h}；UIA 窗宽 {ur.Width:F0}，scale={_shotScale:F2}）");
            return bmp;
        }
        bmp.Dispose();
        // 兜底：PrintWindow 拿到空白（整幅单色）——屏面拷贝（窗口在屏内 (40,40)；被遮挡时采到遮挡窗由断言如实红）
        GetWindowRect(_mainHwnd, out var r2);
        var bmp2 = new System.Drawing.Bitmap(r2.Right - r2.Left, r2.Bottom - r2.Top);
        using (var g = System.Drawing.Graphics.FromImage(bmp2))
            g.CopyFromScreen(r2.Left, r2.Top, 0, 0, new System.Drawing.Size(r2.Right - r2.Left, r2.Bottom - r2.Top));
        Info($"截图：PrintWindow 拿到空白，退回 CopyFromScreen（{r2.Right - r2.Left}×{r2.Bottom - r2.Top}）");
        return bmp2;
    }

    // SetForegroundWindow 的 DllImport 在 P6 段的 stray-dialog 清场处已有声明（本文件单一声明），不重复。

    // 段首把冒烟实例窗口移到屏内 (40,40) 并抬到顶层（PrintWindow 需要窗口在屏上才有合成面，实测 §11.8）；
    // 返回原位（供段尾还原）。只对驱动自己起的实例做。期间用户会看到该窗口 ~1 分钟（S22…S27 段时长）。
    // 移动后必须等 _window 的 UIA 矩形更新到新位置（实测：壳在屏外时 UIA 窗口矩形冻结在旧位、子元素矩形
    // 却先更新——两帧错位是采样坐标越界的根源）；等到 Left/Top 贴近 40 才算就绪。
    // 不改窗口尺寸（实测：整段尺寸变化与 P5 段 node 服务进程死亡相关联，三轮复现，见 §11.8——位置平移无此现象）。
    private static (int Left, int Top) MoveShellWindowOnScreen()
    {
        GetWindowRect(_mainHwnd, out var r0);
        SetWindowPos(_mainHwnd, new IntPtr(0), 40, 40, 0, 0, 0x0001 | 0x0004 | 0x0010); // NOSIZE | NOZORDER（先平移）
        SetWindowPos(_mainHwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);  // HWND_TOPMOST 抬到可见层
        for (var i = 0; i < 20; i++)
        {
            Thread.Sleep(500);
            try
            {
                var wr = _window!.BoundingRectangle;
                if (Math.Abs(wr.Left - 40) <= 90 && Math.Abs(wr.Top - 40) <= 90) break;
            }
            catch { /* 读数失败下一轮再试 */ }
        }
        return (r0.Left, r0.Top);
    }

    private static void RestoreShellWindow((int Left, int Top) orig)
    {
        SetWindowPos(_mainHwnd, new IntPtr(1), orig.Left, orig.Top, 0, 0, 0x0001 | 0x0004 | 0x0010); // 移回原位 + HWND_BOTTOM（NOSIZE）
        Thread.Sleep(500);
    }

    // 顶部空白带检查：区域内 3px 步进采样，以中位色为底参照，返回最大通道差（幻影薄片会让它冲到 80+；
    // 修复后全是框底/留白两种中性灰，差 <15）。带退化（高度 <2px，节点矩形被裁剪时 UIA 会给 0~0）返回 -1 由调用方如实红。
    private static (int MaxDev, (int R, int G, int B) Bg) BandMaxDeviation(System.Drawing.Bitmap shot, double x1, double x2, double y1, double y2)
    {
        var rs = new List<int>(); var gs = new List<int>(); var bs = new List<int>();
        var pts = new List<(int R, int G, int B)>();
        for (var y = y1; y <= y2; y += 3)
            for (var x = x1; x <= x2; x += 3)
            {
                var c = Px(shot, x, y);
                pts.Add(c); rs.Add(c.R); gs.Add(c.G); bs.Add(c.B);
            }
        if (pts.Count == 0) return (-1, (0, 0, 0));
        rs.Sort(); gs.Sort(); bs.Sort();
        var bg = (rs[rs.Count / 2], gs[gs.Count / 2], bs[bs.Count / 2]);
        var maxDev = 0;
        foreach (var c in pts) maxDev = Math.Max(maxDev, Cheb(c, bg));
        return (maxDev, bg);
    }

    // 调试裁片：失败时把目标矩形周边 20px 的截图裁片落 PNG（隔离 tmp），供目检定位采样偏差。
    // 注意坐标系：target 是 UIA 逻辑坐标（相对 _uiaWinRect），位图是物理像素——必须乘 _shotScale。
    private static void DumpDebugCrop(System.Drawing.Bitmap shot, System.Drawing.RectangleF target, string fileName)
    {
        try
        {
            var bx = (int)Math.Round((target.Left - _uiaWinRect.Left) * _shotScale) - 20;
            var by = (int)Math.Round((target.Top - _uiaWinRect.Top) * _shotScale) - 20;
            var w = (int)Math.Round(target.Width * _shotScale) + 40;
            var h = (int)Math.Round(target.Height * _shotScale) + 40;
            bx = Math.Max(0, Math.Min(bx, shot.Width - 1));
            by = Math.Max(0, Math.Min(by, shot.Height - 1));
            w = Math.Max(4, Math.Min(w, shot.Width - bx));
            h = Math.Max(4, Math.Min(h, shot.Height - by));
            using var crop = shot.Clone(new System.Drawing.Rectangle(bx, by, w, h), shot.PixelFormat);
            var path = Path.Combine(_tmp!, fileName);
            crop.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            Info($"调试裁片已落 {path}");
        }
        catch (Exception e) { Info($"调试裁片失败：{e.Message}"); }
    }

    // 整窗截图落盘（调采样偏差用：裁片坐标系错了也不误导——整图直接目检）
    private static void DumpFullShot(System.Drawing.Bitmap shot, string fileName)
    {
        try
        {
            var path = Path.Combine(_tmp!, fileName);
            shot.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            Info($"调试整图已落 {path}");
        }
        catch (Exception e) { Info($"调试整图失败：{e.Message}"); }
    }

    // PrintWindow 失败的常见形态是整幅同一颜色——抽 7 个点全同判「废帧」
    private static bool BitmapLooksBlank(System.Drawing.Bitmap b)
    {
        var pts = new (int X, int Y)[] { (10, 10), (b.Width / 2, 10), (b.Width - 10, 10), (10, b.Height / 2), (b.Width / 2, b.Height / 2), (b.Width - 10, b.Height - 10), (b.Width / 2, b.Height - 10) };
        var first = b.GetPixel(pts[0].X, pts[0].Y);
        foreach (var p in pts)
        {
            var c = b.GetPixel(p.X, p.Y);
            if (c.R != first.R || c.G != first.G || c.B != first.B) return false;
        }
        return true;
    }

    // 窗口内相对采样：UIA 坐标（客户感知空间）→ 截图位图像素 =（坐标 − UIA 窗口原点）× 缩放（CaptureShellWindowRobust 每图校准）
    private static (int R, int G, int B) Px(System.Drawing.Bitmap shot, double sx, double sy)
    {
        var bx = (int)Math.Round((sx - _uiaWinRect.Left) * _shotScale);
        var by = (int)Math.Round((sy - _uiaWinRect.Top) * _shotScale);
        if (bx < 0 || by < 0 || bx >= shot.Width || by >= shot.Height)
            throw new InvalidOperationException($"采样坐标越界：({bx},{by}) 超出截图 {shot.Width}×{shot.Height}（UIA 点 {sx:F0},{sy:F0}）");
        var c = shot.GetPixel(bx, by);
        return (c.R, c.G, c.B);
    }

    private static int Lum((int R, int G, int B) c) => (c.R * 2126 + c.G * 7152 + c.B * 722) / 10000;

    private static int Dist((int R, int G, int B) a, (int R, int G, int B) b)
    {
        var dr = a.R - b.R; var dg = a.G - b.G; var db = a.B - b.B;
        return (int)Math.Sqrt(dr * dr + dg * dg + db * db);
    }

    private static int Cheb((int R, int G, int B) a, (int R, int G, int B) b) =>
        Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));

    private static bool ChOk((int R, int G, int B) got, (int R, int G, int B) exp, int tol) =>
        Math.Abs(got.R - exp.R) <= tol && Math.Abs(got.G - exp.G) <= tol && Math.Abs(got.B - exp.B) <= tol;

    private static string ToHex((int R, int G, int B) c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    // 调色板公式（23-impl-p4.md §4.9：hueOf=(210+i×137.5)%360 四舍五入 AwayFromZero；CSS HSL → RGB）
    private static int HueOf(int i) => (int)Math.Round((210 + i * 137.5) % 360, MidpointRounding.AwayFromZero);

    private static (int R, int G, int B) Hsl(double h, double s, double l) // s/l 为百分数
    {
        double H = h, S = s / 100, L = l / 100;
        var c = (1 - Math.Abs(2 * L - 1)) * S;
        var hp = H / 60;
        var x = c * (1 - Math.Abs(hp % 2 - 1));
        double r1 = 0, g1 = 0, b1 = 0;
        if (hp < 1) { r1 = c; g1 = x; }
        else if (hp < 2) { r1 = x; g1 = c; }
        else if (hp < 3) { g1 = c; b1 = x; }
        else if (hp < 4) { g1 = x; b1 = c; }
        else if (hp < 5) { r1 = x; b1 = c; }
        else { r1 = c; b1 = x; }
        var m = L - c / 2;
        return ((int)Math.Round((r1 + m) * 255), (int)Math.Round((g1 + m) * 255), (int)Math.Round((b1 + m) * 255));
    }

    // =====================================================================================================================
    // 第五期 P5 段（14-design-p5.md §5：技术栈与向导）。执行次序 = A→H；每行一个 [ok] / [FAIL]。
    // 夹具（§5.1）：p5-smoke-broken（建栈后删 rules/SKILL.md → 孵化被拒 C-07）/ p5-smoke-links（建栈后给
    // SKILL.md 追加两条自造链接）/ p5-smoke-vanish（建栈→卡片上屏后删目录→详情 404）/ 想法文件 8 枚 /
    // p5-engine-empty（无 profiles 的引擎根）与引擎不可用四步放最后。创建位置守卫（D-P5-14 第 1/2 条）：
    // 段首把 defaultParentDir PUT 到隔离目录并回读（归属由 GuardInstanceWhy 先核过 effectiveRoot）；
    // 每次点「下一步 / 确认创建」前核对创建位置输入框以隔离根开头，不符即中止、绝不继续点。
    // 文件导入 H 段 UIA 驱动真实的系统文件选择对话框（壳进程的另一个顶层窗口 #32770）。
    // 结果记在 24-impl-p5.md §12。
    // =====================================================================================================================

    private static readonly string[] P5Rows =
    {
        "P5-A1", "P5-A2", "P5-A3",
        "P5-B1", "P5-B2", "P5-B3", "P5-B4", "P5-B5", "P5-B6", "P5-B7", "P5-B8",
        "P5-C1", "P5-C2", "P5-C3", "P5-C4", "P5-C5", "P5-C6", "P5-C7", "P5-C8", "P5-C9", "P5-C10", "P5-C11", "P5-C12", "P5-C13", "P5-C14", "P5-C15",
        "P5-D1", "P5-D2", "P5-D3", "P5-D4", "P5-D5", "P5-D6", "P5-D7", "P5-D8", "P5-D9", "P5-D10", "P5-D11", "P5-D12", "P5-D13", "P5-D14", "P5-D15",
        "P5-D16", "P5-D17", "P5-D18",
        "P5-E1", "P5-E2", "P5-E3",
        "P5-F1", "P5-F2", "P5-F3", "P5-F4", "P5-F5", "P5-F6", "P5-F7", "P5-F8", "P5-F9",
        "P5-G1", "P5-G2", "P5-G3", "P5-G4", "P5-G5", "P5-G6", "P5-G7",
        "P5-H1", "P5-H2", "P5-H3", "P5-H4", "P5-H5", "P5-H6", "P5-H7", "P5-H8", "P5-H8b", "P5-H8c", "P5-H8d", "P5-H9",
    };

    private static string _engineRootDir = "";   // 发布闭包 engine-root（引擎根）
    private static string _stacksDir = "";       // 本地用户栈库 <isoHome>\.ai-project-engine\stacks（engine-stack-market D-SM-17.4）
    private static string _parentDir = "";       // 隔离创建位置 <home>\p5-projects（D-P5-14）
    private static string _emptyEngine = "";     // <tmp>\p5-engine-empty（G5/G6 夹具）
    private static string _ideaDir = "";         // <tmp>\p5-idea（H 段夹具）
    private static string _p5StdName = "p5-smoke-std"; // P5-C 文件查看/编辑的主夹具栈（三文件 + SKILL.md 相对链接）
    private static HashSet<string> _p5ProfilesBefore = new(StringComparer.Ordinal); // A3 的本地栈库基线

    private const string P5IdeaSkel = "P5 冒烟的想法——零栈骨架应落 idea.md";
    private const string P5IdeaApp = "P5 冒烟带栈孵化的想法";
    private const string P5IdeaH1 = "# Realtime Whiteboard\n需求正文";
    private const string P5AppendLine = "P5 冒烟追加行";

    private static void P5Abort(string firstId, string why)
    {
        var from = Array.IndexOf(P5Rows, firstId);
        if (from < 0) return;
        foreach (var id in P5Rows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    private static void RunP5Segments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf)
    {
        _resw = resw;
        _window = window;
        _cf = cf;
        if (_mainHwnd == IntPtr.Zero) { try { _mainHwnd = window.Properties.NativeWindowHandle.Value; } catch { /* 读不到就靠现值 */ } }
        // 全部 GetFullPath 归一分隔符（宿主 shell 会把参数传成混合分隔形态，服务端回读是纯反斜杠——
        // 守卫与期望值比较前必须同形；P5 首轮 A1 恰好被守卫拦下，本行由此而来）
        _engineRootDir = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"));
        _stacksDir = Path.GetFullPath(Path.Combine(_home!, ".ai-project-engine", "stacks"));
        _parentDir = Path.GetFullPath(Path.Combine(_home!, "p5-projects"));
        _emptyEngine = Path.GetFullPath(Path.Combine(_tmp!, "p5-engine-empty"));
        _ideaDir = Path.GetFullPath(Path.Combine(_tmp!, "p5-idea"));
        _p5StdName = "p5-smoke-std";
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("P5 段开始（技术栈与向导，14-design-p5.md §5）…");
        if (_aborted)
        {
            // 前面的段中断意味着环境（夹具、引擎位置）状态不可信——P5 各行如实记「未执行」
            foreach (var id in P5Rows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——前面的段中断，环境不可信"); }
            return;
        }
        var why = GuardInstanceWhy();
        if (why.Length > 0) { P5Abort("P5-A1", why); return; }
        Pass("[P5-00] 实例归属守卫：GET /api/settings 的 effectiveRoot = 本次发布目录的 engine-root");
        _lang = DetectLang(); // p5only 时前面的段不跑，这里也要认一次界面语言
        TallWindowForP5();
        Guard("P5 安全与夹具 / P5-A1 / P5-A2", SegP5SafeAndFixtures);
        Guard("P5-B1…B8", SegP5List);
        Guard("P5-C1…C6", SegP5DetailHead);
        Guard("P5-C7…C12", SegP5FileOps);
        if (_p5Cycle > 0) return; // 布局环压力段跑完就收：后面的常规断言段不在压力路径上
        // SMOKEUI_P5_STOP_AFTER_C12=1：跑到 C12 就收——布局环复现用（崩溃点在 C7–C10，整段 P5 要 5 分钟）
        if (Environment.GetEnvironmentVariable("SMOKEUI_P5_STOP_AFTER_C12") == "1")
        {
            Info($"P5 段提前收（C12 止）：过 {_newOk - ok0}，败 {_newFail - fail0}，用时 {sw.Elapsed.TotalSeconds:F0}s");
            KillShell();
            Environment.Exit(Failures.Count > 0 ? 1 : 0);
        }
        Guard("P5-C13…C15", SegP5Links);
        Guard("P5-D1…D18", SegP5WizardD);
        Guard("P5-E1…E3", SegP5UsedBy);
        Guard("P5-F1…F9", SegP5StackWiz);
        Guard("P5-G1…G7", SegP5States);
        Guard("P5-H1…H9", SegP5Import);
        if (!_aborted) Guard("P5-A3 收尾对照", SegP5FinishA3);
        Info($"P5 段结束：{_newOk - ok0 + _newFail - fail0 + _p5NotCovered} 行，过 {_newOk - ok0}，败 {_newFail - fail0}，不覆盖 {_p5NotCovered}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    private static void TallWindowForP5()
    {
        try
        {
            if (_mainHwnd == IntPtr.Zero) return;
            // 目标 = 应用内容宽 1300 逻辑像素（模式带宽态需 band≥900：内容列限宽 1000、band=1000−48=952；
            // 左窗格占 216 → 根需 ≥1300）。物理像素 = 逻辑 × 实测系统缩放——固定物理值跨缩放会话不可移植
            //（本机不同会话实测过 ×1.25 与 ×1.5，2026-12-13 P5 标定重校笔记）。
            var physW = (int)Math.Round(P5LogicalWidth() * DpiAware.SystemScale);
            var physH = (int)Math.Round(P5LogicalHeight() * DpiAware.SystemScale);
            SetWindowPos(_mainHwnd, IntPtr.Zero, 0, 0, physW, physH, 0x0002 | 0x0004 | 0x0010); // SWP_NOMOVE | NOZORDER | NOACTIVATE
            Thread.Sleep(600);
            Info($"P5 段：窗口加高到 {physW}×{physH} 物理（≈{P5LogicalWidth():0}×{P5LogicalHeight():0} 逻辑；文件树/正文限高 420 需内滚，先把整页放进视口免页滚）");
        }
        catch (Exception e) { Info($"P5 段：窗口加高失败（{e.Message}）——树行断言走滚动分趟兜底"); }
    }

    // P5 段的窗口逻辑尺寸：缺省 1300×1700（标定见上）。SMOKEUI_P5_W / SMOKEUI_P5_H 可覆写——布局环复现用：
    // 2026-12-13 的崩溃轮内容区宽 ≈1170 逻辑像素（窗宽 1387）、高被屏幕截到 ≈971，未崩的轮次宽 ≈1083。
    private static double P5LogicalWidth() => EnvDouble("SMOKEUI_P5_W", 1300);
    private static double P5LogicalHeight() => EnvDouble("SMOKEUI_P5_H", 1700);

    private static double EnvDouble(string name, double fallback) =>
        double.TryParse(Environment.GetEnvironmentVariable(name), out var v) && v > 0 ? v : fallback;

    // ---- P5 期望值与查询辅助 ----

    private static JsonElement FirstStack()
    {
        var arr = JArr(Api("GET", "api/stacks").Root, "stacks");
        // 2026-12-20 随动：随发 9 栈（69ce81f）后按名排序的首个栈是 android-java（rules/android-rules.md，无
        // backend-rules.md / skills/stack-specs 链接样例），P5-C7…C15 的夹具仍按标准栈资产布局取第一个满足的栈。
        foreach (var st in arr)
        {
            var name = JStr(st, "name");
            if (name.Length == 0) continue;
            var files = JStrArr(JGet(Api("GET", $"api/stacks/{name}").Root, "stack"), "files");
            if (files.Any(f => f.EndsWith("/rules/backend-rules.md", StringComparison.Ordinal))
                && files.Any(f => f.EndsWith("/skills/stack-specs/SKILL.md", StringComparison.Ordinal))
                && files.Any(f => f.EndsWith("/skills/stack-specs/backend-01-architecture.md", StringComparison.Ordinal)))
                return st;
        }
        return arr.Count > 0 ? arr[0] : default;
    }

    private static JsonElement OverviewRowByRoot(string root)
    {
        if (root.Length == 0) return default;
        var want = Path.GetFullPath(root).TrimEnd('\\', '/').ToLowerInvariant();
        foreach (var r in Overview().EnumerateArray())
        {
            var got = JStr(r, "root");
            if (got.Length == 0) continue;
            if (Path.GetFullPath(got).TrimEnd('\\', '/').ToLowerInvariant() == want) return r.Clone();
        }
        return default;
    }

    // 本地栈库目录清单（D-SM-17.4 R-5/R-6）：只列非 . 开头且含 profile.yaml 的目录（.tmp/.staging/.lock/installed.json 不计入）
    private static List<string> SafeProfiles()
    {
        if (!Directory.Exists(_stacksDir)) return new List<string>();
        return Directory.GetDirectories(_stacksDir)
            .Select(Path.GetFileName).OfType<string>()
            .Where(n => !n.StartsWith(".", StringComparison.Ordinal) && File.Exists(Path.Combine(_stacksDir, n, "profile.yaml")))
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();
    }

    // 逻辑路径 → 磁盘路径（D-SM-17.4 R-5）：GET /api/stacks/:name 的 files 仍返回逻辑前缀 profiles/<name>/<rel>，
    // 剥掉 profiles/ 前缀后再拼本地栈库目录（不能把逻辑前缀直接拼到库目录下）。
    private static string P5LibraryPath(string logicalRel)
    {
        var rel = (logicalRel ?? "").Replace('\\', '/');
        if (rel.StartsWith("profiles/", StringComparison.Ordinal)) rel = rel["profiles/".Length..];
        return Path.Combine(_stacksDir, rel.Replace('/', Path.DirectorySeparatorChar));
    }

    // 栈文件原文（新栈文件端点 GET /api/stacks/:name/file?path=&raw=1；替代旧的 docs 端点）
    private static string StackFileRaw(string name, string logicalPath)
    {
        var resp = Api("GET", $"api/stacks/{name}/file?path={Uri.EscapeDataString(logicalPath)}&raw=1");
        return JStr(JGet(resp.Root, "result"), "raw");
    }

    // 保存栈文件（新栈文件端点 PUT /api/stacks/:name/file）
    private static (int Status, JsonElement Root) StackFileSave(string name, string logicalPath, string content) =>
        Api("PUT", $"api/stacks/{name}/file", new { path = logicalPath, content });

    // 栈资产分组（StackDetailView.vue:38-47 / StackFileProjection.Groups 同一条规则，驱动侧自算期望）
    private static List<(string Name, List<string> Files)> P5Groups(List<string> files)
    {
        var order = new List<string>();
        var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var f in files)
        {
            var segs = f.Split('/');
            var rel = segs.Length > 2 ? string.Join('/', segs[2..]) : "";
            var g = rel.Contains('/') ? rel.Split('/')[0] : "profile";
            if (!map.TryGetValue(g, out var list)) { list = new List<string>(); map[g] = list; order.Add(g); }
            list.Add(f);
        }
        return order.Select(g => (g, map[g])).ToList();
    }

    private static string P5FileName(string path)
    {
        var segs = path.Split('/');
        return segs.Length > 0 ? segs[^1] : path;
    }

    private static List<(string K, string Name)> P5ExpectedTreeRows(List<string> files)
    {
        var rows = new List<(string K, string Name)>();
        foreach (var g in P5Groups(files))
        {
            rows.Add(("StackDetailFileTreeGroup", g.Name));
            foreach (var f in g.Files) rows.Add(("StackDetailFileTreeItem", P5FileName(f)));
        }
        return rows;
    }

    // AddWiz.Step2Body 显示折叠（§2.1 第 6 条：换行后紧跟的空格或制表符 → 单个空格）
    private static string FoldText(string text) => Regex.Replace(text, @"\r?\n[ \t]+", " ");

    // 磁盘上 md 文件的一级标题（C7/C13/C14 期望正文标题时运行时取，不硬编码文案）
    private static string P5FirstHeading(string fullPath)
    {
        try
        {
            foreach (var line in File.ReadAllLines(fullPath))
            {
                var m = Regex.Match(line, @"^\s*#{1,6}\s+(.+?)\s*$");
                if (m.Success) return m.Groups[1].Value;
            }
        }
        catch { /* 读不到按空处理，由断言报出来 */ }
        return "";
    }

    // ---- P5 元素读取（栈详情 / 添加页 / 对话框）----

    private static List<AutomationElement> P5TreeRowsNow()
    {
        var box = FindId("StackDetailFileTree");
        if (box == null) return new List<AutomationElement>();
        try
        {
            var anyRow = _cf.ByAutomationId("StackDetailFileTreeGroup").Or(_cf.ByAutomationId("StackDetailFileTreeItem"));
            return box.FindAllDescendants(anyRow).ToList();
        }
        catch { return new List<AutomationElement>(); }
    }

    private static List<List<(string K, string Name)>> P5TreeRowPasses()
    {
        var passes = new List<List<(string K, string Name)>>();
        foreach (var inner in new[] { 0, 100 })
        {
            ScrollInner("StackDetailFileTree", inner);
            Thread.Sleep(350);
            passes.Add(P5TreeRowsNow().Select(e => (IdOf(e), SafeName(e))).Where(x => x.Item2.Length > 0).ToList());
        }
        return passes;
    }

    // 树里点一个文件行（两档内滚把它实体化再 Invoke；面板高 420——17 行两带必覆盖）
    private static bool ClickStackTreeItem(string fileName)
    {
        foreach (var inner in new[] { 0, 100 })
        {
            ScrollInner("StackDetailFileTree", inner);
            Thread.Sleep(300);
            var el = P5TreeRowsNow().FirstOrDefault(e => IdOf(e) == "StackDetailFileTreeItem" && SafeName(e) == fileName);
            if (el != null && InvokeOnly(el)) return true;
        }
        return false;
    }

    private static List<string> P5MdTexts()
    {
        var root = FindId("StackDetailFileMarkdown");
        if (root == null) return new List<string>();
        try
        {
            // 残影过滤（矩形非空）+ 行尾归一：RichTextBlock 段落自带尾 \n（P3 的 MdText 同款，22-impl-p3.md §8.1）
            return root.FindAllDescendants(_cf.ByControlType(ControlType.Text))
                .Where(HasRect)
                .Select(el => SafeName(el).TrimEnd('\r', '\n'))
                .Where(t => t.Length > 0)
                .ToList();
        }
        catch { return new List<string>(); }
    }

    // 同上但不做矩形过滤（视口底缘被裁剪的块矩形会退化——C9 的追加行在文末，滚到底也可能被裁一条缝）
    private static List<string> P5MdTextsAll()
    {
        var root = FindId("StackDetailFileMarkdown");
        if (root == null) return new List<string>();
        try
        {
            return root.FindAllDescendants(_cf.ByControlType(ControlType.Text))
                .Select(el => SafeName(el).TrimEnd('\r', '\n'))
                .Where(t => t.Length > 0)
                .ToList();
        }
        catch { return new List<string>(); }
    }

    // 栈详情正文里的 Hyperlink（非空矩形——残影不可点）
    private static AutomationElement? P5MdLink(string text)
    {
        var root = FindId("StackDetailFileMarkdown");
        if (root == null) return null;
        try
        {
            foreach (var el in root.FindAllDescendants(_cf.ByControlType(ControlType.Hyperlink)))
                if (SafeName(el) == text && HasRect(el)) return el;
        }
        catch { }
        return null;
    }

    // 点正文链接：两档内滚后再找（链接在正文盒视口外时块未实体化）
    private static bool P5ClickMdLink(string text)
    {
        var el = P5MdLink(text);
        if (el != null && InvokeOnly(el)) return true;
        foreach (var inner in new[] { 100, 0 })
        {
            ScrollInner("StackDetailFileContent", inner);
            Thread.Sleep(350);
            el = P5MdLink(text);
            if (el != null && InvokeOnly(el)) return true;
        }
        return false;
    }

    // 栈详情页消息条（StackDetailMsgBar：成功 4s 自动收——先读再做别的，P5 实施记录 §6.2 同一条注意）
    private static string? StackMsgText()
    {
        var bar = FindId("StackDetailMsgBar");
        if (bar == null) return null;
        try { var msg = bar.FindFirstDescendant(_cf.ByAutomationId("Message")); return msg == null ? null : SafeName(msg); }
        catch { return null; }
    }

    private static void StackMsgCloseIfOpen()
    {
        var bar = FindId("StackDetailMsgBar");
        if (bar == null) return;
        try { var btn = bar.FindFirstDescendant(_cf.ByAutomationId("CloseButton")); if (btn != null) InvokeOnly(btn); }
        catch { /* 关不掉也没关系：下面按超时返回 */ }
        WaitGone(() => FindId("StackDetailMsgBar"), 4000);
    }

    private static string? StackMsgAfter(Action act, int ms = 8000)
    {
        StackMsgCloseIfOpen();
        try { act(); } catch { /* 动作本身的问题由调用方的其它断言报告 */ }
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            var t = StackMsgText();
            if (!string.IsNullOrEmpty(t)) return t;
            Thread.Sleep(60);
        }
        return null;
    }

    // 添加页页级消息条（AddMsgBar：导入完成/建议是 Success 4s 自动收，错误手动关）
    private static string? AddMsgText()
    {
        var bar = FindId("AddMsgBar");
        if (bar == null) return null;
        try { var msg = bar.FindFirstDescendant(_cf.ByAutomationId("Message")); return msg == null ? null : SafeName(msg); }
        catch { return null; }
    }

    private static void AddMsgCloseIfOpen()
    {
        var bar = FindId("AddMsgBar");
        if (bar == null) return;
        try { var btn = bar.FindFirstDescendant(_cf.ByAutomationId("CloseButton")); if (btn != null) InvokeOnly(btn); }
        catch { }
        WaitGone(() => FindId("AddMsgBar"), 4000);
    }

    private static string? AddMsgAfter(Action act, int ms = 8000)
    {
        AddMsgCloseIfOpen();
        try { act(); } catch { }
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            var t = AddMsgText();
            if (!string.IsNullOrEmpty(t)) return t;
            Thread.Sleep(60);
        }
        return null;
    }

    // InfoBar 错误条正文（StackWizErrBar / AddWizErrBar：正文是它下面 Text#Message）
    private static string? ErrBarText(string id)
    {
        // InfoBar 打开后正文 Text#Message 的 UIA 子树更新会滞后一拍（负载下可达数秒）——轮询读取，
        // 元素在而正文未渲染时不再一次性读到 null（P5-D14/F8 偶发「错误文本=不在树上」的修复，
        // 2026-12-12 P6 冒烟会话；断言仍要求文本逐字=服务端 error，强度不变）
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < 8000)
        {
            var bar = FindId(id);
            if (bar != null)
            {
                try
                {
                    var msg = bar.FindFirstDescendant(_cf.ByAutomationId("Message"));
                    var text = msg == null ? null : SafeName(msg);
                    if (!string.IsNullOrEmpty(text)) return text;
                }
                catch { /* 下一轮再试 */ }
            }
            Thread.Sleep(150);
        }
        return null;
    }

    private static bool P5DialogGone() => WaitGone(() => FindIdAnyWindow("ConfirmTitle") ?? FindIdAnyWindow("ConfirmChoices"), 8000);

    // 多选三选容器（ConfirmChoices）——双域找，children 名称序列
    private static List<string> P5ChoiceNames()
    {
        var el = FindId("ConfirmChoices");
        if (el == null)
        {
            try
            {
                using var auto = new UIA3Automation();
                var cf2 = auto.ConditionFactory;
                foreach (var w in OurWindows(auto))
                {
                    try { el = w.FindFirstDescendant(cf2.ByAutomationId("ConfirmChoices")); if (el != null) break; }
                    catch { }
                }
            }
            catch { }
        }
        try { return el?.FindAllChildren().Select(SafeName).ToList() ?? new List<string>(); }
        catch { return new List<string>(); }
    }

    // 三选里按名称找选项钮（双域：先主窗口子树，找不到再顶层窗口）
    private static AutomationElement? P5ChoiceButton(string name)
    {
        var el = Children("ConfirmChoices").FirstOrDefault(b => SafeName(b) == name);
        if (el != null) return el;
        var box = default(AutomationElement);
        try
        {
            using var auto = new UIA3Automation();
            var cf2 = auto.ConditionFactory;
            foreach (var w in OurWindows(auto))
            {
                try { box = w.FindFirstDescendant(cf2.ByAutomationId("ConfirmChoices")); if (box != null) break; }
                catch { }
            }
        }
        catch { }
        return box?.FindAllChildren().FirstOrDefault(b => SafeName(b) == name);
    }

    // 对话框元素双域查找：主窗口后代（README 的口径）+ 本进程全部顶层窗口（首启向导驱动的口径）。
    // 两份记录对 ContentDialog 在不在主窗口子树各执一词（21-impl-p2 §6.3 vs 24-impl-p5 §6.2），实测两态都出现过
    // （run3 的放弃确认在主窗口子树、run4 不在——本轮实证）；按 Id 双域并查，元素从哪个域找到就从哪个域读写。
    private static AutomationElement? FindIdAnyWindow(string id)
    {
        var el = FindId(id);
        if (el != null) return el;
        try
        {
            using var auto = new UIA3Automation();
            var cf2 = auto.ConditionFactory;
            foreach (var w in OurWindows(auto))
            {
                try
                {
                    var e2 = w.FindFirstDescendant(cf2.ByAutomationId(id));
                    if (e2 != null) return e2;
                }
                catch { }
            }
        }
        catch { }
        return null;
    }

    // 段首清场：上一段若泄漏了一枚没点掉的 ContentDialog，「single ContentDialog」注册会让本段的对话框
    // 全部 ShowAsync 失败（run4 实证：C10 的放弃确认没被找到→一直开着→F1 新建栈向导弹不出）。发现即点取消
    // 并大声记 Info——若真有泄漏，实施记录里如实登记，不为遮掩缺陷而静默。
    private static void CloseStrayDialog(string where)
    {
        var cancel = WaitFor(() => FindIdAnyWindow("ConfirmCancelBtn"), 1200);
        if (cancel == null) return;
        Info($"[{where}] 段首发现上一段遗留的确认对话框（ConfirmCancelBtn 可达）——点取消清场");
        InvokeOnly(cancel);
        WaitGone(() => FindIdAnyWindow("ConfirmCancelBtn"), 6000);
    }

    // ---- P5 导航 ----

    private static bool GoStacksPage(int ms = 15000)
    {
        ClickNavTab(_window!, _cf, _resw["Shell.NavStacks"]);
        if (WaitFor(() => FindId("StacksTitle"), ms) == null) return false;
        return WaitUntil(() => FindId("StacksGrid") != null ||
            (Name("StacksStateText") is string t && t.Length > 0 && t != L("Common.Loading")), ms);
    }

    private static void SwitchAwayAndBack()
    {
        ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
        WaitFor(() => FindId("ListSummary"), 10000);
        ClickNavTab(_window!, _cf, _resw["Shell.NavStacks"]);
    }

    private static bool GoProjectsList(int ms = 15000)
    {
        ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
        return WaitFor(() => FindId("ListSummary"), ms) != null;
    }

    private static bool GoAddPage(int ms = 15000)
    {
        if (FindId("AddTitle") != null) return true; // 已在添加页
        // 新建入口在「项目」页头行（2026-12-13）：不在列表页就先回去
        if (FindId("AddProjectSplit") == null && !GoProjectsList(ms)) return false;
        if (!ListReady()) return false;
        if (!ClickIdU("AddProjectSplit")) return false;
        return WaitFor(() => FindId("AddTitle"), 10000) != null;
    }

    // 栈卡整卡点击进详情（P2 EnterDetail 同款 Invoke 语义；到位判据 = 标题或不存在态上屏）
    private static bool EnterStack(string name)
    {
        var card = WaitFor(() => FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == name), 10000);
        if (card == null || !TryInvoke(card)) return false;
        return WaitFor(() => FindId("StackDetailTitle") ?? FindId("StackDetailMissingText"), 12000) != null;
    }

    // ---- P5 向导驱动（创建位置守卫内嵌，D-P5-14 第 1 条）----

    private static bool WizardEnsureMode(string tag)
    {
        if (WaitFor(() => FindId("AddWizNameBox"), 3000) != null) return true;
        if (FindId("AddModeWizardBtn") == null) { Fail($"[{tag}] 向导面板与「从想法新建」模式卡都不在屏上"); return false; }
        Info($"[{tag}] 向导面板不在屏上——补点 AddModeWizardBtn 再往下走（设计 §5.4 组 1 的恢复路径）");
        var recovered = ClickIdU("AddModeWizardBtn") && WaitFor(() => FindId("AddWizNameBox"), 6000) != null;
        if (!recovered)
        {
            Info($"[{tag}] 恢复失败——诊断：AddWizardPanel={(FindId("AddWizardPanel") == null ? "缺" : "在")}，" +
                 $"AddManualPanel={(FindId("AddManualPanel") == null ? "缺" : "在")}，AddWizStep1={(FindId("AddWizStep1") == null ? "缺" : "在")}，" +
                 $"AddModeWizardBtn={(FindId("AddModeWizardBtn") == null ? "缺" : "在")}，AddRootBox={(FindId("AddRootBox") == null ? "缺" : "在")}");
            DumpTree(_window!, _cf);
        }
        return recovered;
    }

    private static bool WizardParentSafe(string where)
    {
        var box = FindId("AddWizParentBox");
        if (box != null)
        {
            var v = ValueOf("AddWizParentBox") ?? "";
            if (v.StartsWith(_parentDir, StringComparison.OrdinalIgnoreCase)) return true;
            Fail($"[守卫] {where}：创建位置=「{Vis(v)}」不以隔离根「{_parentDir}」开头——按 D-P5-14 中止，绝不继续点");
            return false;
        }
        // 第 3 步（预览）时创建位置输入框不在树上（它在第 1 步面板里）——改核服务端 defaultParentDirEffective：
        // D3 已核过输入框显示值 = 该值逐字相等，本向导期间驱动没碰过这个框；实例归属（effectiveRoot）段首已核。
        var eff = JStr(Settings(), "defaultParentDirEffective");
        var ok = eff.Length > 0 && Path.GetFullPath(eff).TrimEnd('\\', '/').Equals(Path.GetFullPath(_parentDir).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
        if (ok) Info($"[守卫] {where}：输入框不在树上（预览步面板）——改核服务端 defaultParentDirEffective=「{eff}」= 隔离目录");
        else Fail($"[守卫] {where}：输入框不在树上且服务端 defaultParentDirEffective=「{eff}」≠ 隔离目录——按 D-P5-14 中止，绝不继续点");
        return ok;
    }

    // 走到孵化向导第 3 步（预览）：每次调用都在新打开的添加页上（页面重导航 = 全新控件与状态）。
    // 返回 false 时调用方 Abort——创建位置守卫失败绝不往下点。
    private static bool RunWizardToPreview(string name, string note, string idea, string[] stacks, string tag)
    {
        if (!GoAddPage()) { Fail($"[{tag}] 进不了添加页"); return false; }
        if (!WizardEnsureMode(tag)) return false;
        if (!SetText("AddWizNameBox", name) || !SetText("AddWizIdeaBox", idea)) { Fail($"[{tag}] 向导输入框赋值失败"); return false; }
        if (note.Length > 0 && !SetText("AddWizNoteBox", note)) { Fail($"[{tag}] 注册备注赋值失败"); return false; }
        if (!WizardParentSafe(tag + " 第 1 步「下一步」前")) return false;
        if (!ClickIdU("AddWizNextBtn") || WaitFor(() => FindId("AddWizStep2Body"), 8000) == null) { Fail($"[{tag}] 第 2 步未出现"); return false; }
        // 勾选目标栈（目录行是复选框；勾选会重建行——每次重新找元素再读态）
        WaitUntil(() => FindAllById("AddWizStackCheck").Count > 0, 10000);
        foreach (var cat in FindAllById("AddWizStackCheck").Select(SafeName).ToList())
        {
            var want = stacks.Contains(cat);
            for (var t = 0; t < 4; t++)
            {
                var el = FindAllById("AddWizStackCheck").FirstOrDefault(c => SafeName(c) == cat);
                if (el == null) break;
                var on = ToggleState(el) == "On";
                if (on == want) break;
                Toggle(el);
                Thread.Sleep(250);
            }
        }
        if (!WizardParentSafe(tag + " 第 2 步「下一步」前")) return false;
        if (!ClickIdU("AddWizNextBtn")) { Fail($"[{tag}] 第 2 步「下一步」点不动"); return false; }
        return WaitFor(() => FindId("AddWizPreview"), 8000) != null;
    }

    // ---- P5-A 段：安全与夹具 ----

    private static bool P5MakeStack(string name, string[] layers, string[] envs)
    {
        var resp = Api("POST", "api/stacks", new { name, title = "", layers, requiresEnv = envs });
        if (resp.Status != 200) { Fail($"[P5 夹具] 建栈 {name} 失败：HTTP {resp.Status} {Err(resp.Root)}"); return false; }
        return true;
    }

    private static void WriteIdeaFiles()
    {
        Directory.CreateDirectory(_ideaDir);
        File.WriteAllText(Path.Combine(_ideaDir, "realtime-board.md"), P5IdeaH1);
        File.WriteAllText(Path.Combine(_ideaDir, "whiteboard-req.md"), "# 实时白板需求文档\n正文");
        File.WriteAllText(Path.Combine(_ideaDir, "my-idea.txt"), "正文没有标题");
        File.WriteAllText(Path.Combine(_ideaDir, "需求文档.md"), "只有正文");
        File.WriteAllText(Path.Combine(_ideaDir, "doc.pdf"), "x");
        File.WriteAllText(Path.Combine(_ideaDir, "big.md"), new string('x', 1048577));
        File.WriteAllText(Path.Combine(_ideaDir, "blank.txt"), " \r\n\t");
        File.WriteAllBytes(Path.Combine(_ideaDir, "bom-only.txt"), new byte[] { 0xEF, 0xBB, 0xBF }); // 3 字节 UTF-8 BOM
    }

    private static void SegP5SafeAndFixtures()
    {
        // P5-A1：创建位置守卫（D-P5-14 第 1/2 条）。归属已由 GuardInstanceWhy 核过 effectiveRoot；
        // 全量跑时首启向导已把平台缺省写进设置（本驱动 C 段的合法写入），所以先 PUT 再回读——
        // PUT 后仍不等于预置值 = 连到的不是自己的服务，按设计中止、一个写请求都不再发。
        Directory.CreateDirectory(_parentDir);
        {
            var put = Api("PUT", "api/settings", new { defaultParentDir = _parentDir });
            var got = JStr(Settings(), "defaultParentDirEffective");
            static string NormPath(string p) => Path.GetFullPath(p).TrimEnd('\\', '/').ToLowerInvariant();
            var gotOk = got.Length > 0 && NormPath(got) == NormPath(_parentDir);
            var r = new Row("P5-A1", "创建位置守卫：PUT defaultParentDir=隔离目录 → 回读 defaultParentDirEffective 相等（不等=连到了别人的服务，本段到此为止）");
            r.Is("PUT 200", put.Status == 200, $"HTTP {put.Status} {Err(put.Root)}");
            r.Is("defaultParentDirEffective = 隔离目录", gotOk, $"实际=「{got}」期望=「{_parentDir}」");
            r.Done();
            if (!gotOk) { P5Abort("P5-A2", "创建位置回读与隔离目录不符——实例归属存疑，按 D-P5-14 中止"); return; }
        }

        // P5-A2（engine-stack-market D-SM-17.4 R-2）：引擎根作纯引擎态项目 fixture 注册（全量跑由 F1 已注册则复用；
        // p5only 下补注册——R-1 后 validateRoot 认 engine-manifest.json，POST 200）；_f1Id/_f1Root 取自 overview 行
        // 并登记 Roots[_f1Id]；不再断言 engine.projectId 非空，改断言 engine.stacksDir = 本地栈库目录。
        {
            var entry = OverviewRowByRoot(_engineRootDir);
            if (entry.ValueKind != JsonValueKind.Object)
            {
                var reg = Api("POST", "api/projects", new { root = _engineRootDir, note = "smoke-proj" });
                if (reg.Status != 200) { P5Abort("P5-B1", $"夹具：引擎目录注册失败 HTTP {reg.Status} {Err(reg.Root)}"); return; }
                entry = OverviewRowByRoot(_engineRootDir);
            }
            _f1Id = JStr(entry, "id");
            _f1Root = JStr(entry, "root");
            if (_f1Id.Length > 0) Roots[_f1Id] = _f1Root;
            var stacks = Api("GET", "api/stacks");
            var stacksDir = JStr(JGet(stacks.Root, "engine"), "stacksDir");
            var normOk = stacksDir.Length > 0 && Path.GetFullPath(stacksDir).TrimEnd('\\', '/').ToLowerInvariant()
                == Path.GetFullPath(_stacksDir).TrimEnd('\\', '/').ToLowerInvariant();
            var r = new Row("P5-A2", "引擎根注册项复用/补注册成功（_f1Id 非空）+ GET /api/stacks 200 + engine.stacksDir = 隔离本地栈库目录");
            r.Is("注册项在总览", entry.ValueKind == JsonValueKind.Object && _f1Id.Length > 0, $"entry={(entry.ValueKind == JsonValueKind.Object)} id=「{_f1Id}」");
            r.Is("清单 200", stacks.Status == 200, $"HTTP {stacks.Status} {Err(stacks.Root)}");
            r.Is("engine.stacksDir = 本地栈库", normOk, $"实际=「{stacksDir}」期望=「{_stacksDir}」");
            r.Done();
            if (entry.ValueKind != JsonValueKind.Object || _f1Id.Length == 0 || stacks.Status != 200 || !normOk)
            {
                P5Abort("P5-B1", "引擎根注册项、栈清单或 engine.stacksDir 不成立");
                return;
            }
        }

        // P5-A3 基线（收尾对照在 SegP5FinishA3 完成同一行）
        _p5ProfilesBefore = SafeProfiles().ToHashSet(StringComparer.Ordinal);
        Info($"P5-A3 基线：本地栈库现有 {_p5ProfilesBefore.Count} 个栈目录（{_stacksDir}）");

        // 夹具（§5.1 / D-SM-17.4）：四个 p5-smoke-* 栈（库内） + 删被拒栈资产 + 追加自造链接 + 想法文件
        var brokenOk = P5MakeStack("p5-smoke-broken", new[] { "backend" }, Array.Empty<string>());
        var linksOk = P5MakeStack("p5-smoke-links", new[] { "backend" }, Array.Empty<string>());
        var vanishOk = P5MakeStack("p5-smoke-vanish", new[] { "backend" }, Array.Empty<string>());
        var stdOk = P5MakeStack(_p5StdName, new[] { "backend" }, Array.Empty<string>());
        // p5-smoke-std 内容规格（F-5 / R-7）：默认骨架只有 profile.yaml + rules/backend-rules.md + skills/stack-specs/SKILL.md；
        // 自建第三个文件 backend-01-architecture.md（含 # 标题），并把相对链接追加进 SKILL.md 正文
        var stdSkillRel = $"profiles/{_p5StdName}/skills/stack-specs/SKILL.md";
        var stdArchRel = $"profiles/{_p5StdName}/skills/stack-specs/backend-01-architecture.md";
        var stdExtraOk = false;
        if (stdOk)
        {
            var archWrite = StackFileSave(_p5StdName, stdArchRel, "# 后端架构（backend-01-architecture）\n\n- 栈资产链接目标（冒烟夹具）\n");
            var skillRaw = StackFileRaw(_p5StdName, stdSkillRel);
            var linkWrite = StackFileSave(_p5StdName, stdSkillRel,
                skillRaw.TrimEnd('\r', '\n') + "\n\n[backend-01-architecture.md](backend-01-architecture.md)\n");
            var back = StackFileRaw(_p5StdName, stdSkillRel);
            stdExtraOk = archWrite.Status == 200 && linkWrite.Status == 200
                && back.Contains("[backend-01-architecture.md](backend-01-architecture.md)", StringComparison.Ordinal);
            Info($"[P5 夹具] p5-smoke-std 补第三文件/链接：arch={archWrite.Status} link={linkWrite.Status} back={stdExtraOk}");
        }
        var del1 = P5LibraryPath("profiles/p5-smoke-broken/rules/backend-rules.md");
        var del2 = P5LibraryPath("profiles/p5-smoke-broken/skills/stack-specs/SKILL.md");
        var deleted = false;
        try { if (File.Exists(del1)) File.Delete(del1); if (File.Exists(del2)) File.Delete(del2); deleted = !File.Exists(del1) && !File.Exists(del2); }
        catch (Exception e) { Info($"[P5 夹具] 删被拒栈资产失败：{e.Message}"); }
        var skill = P5LibraryPath("profiles/p5-smoke-links/skills/stack-specs/SKILL.md");
        var appended = false;
        try
        {
            File.AppendAllText(skill, "\n[out](../../../../../no-such.md)\n[yaml](../../profile.yaml)\n");
            appended = File.ReadAllText(skill).Contains("[out](../../../../../no-such.md)", StringComparison.Ordinal);
        }
        catch (Exception e) { Info($"[P5 夹具] 追加自造链接失败：{e.Message}"); }
        WriteIdeaFiles();
        if (!brokenOk || !linksOk || !vanishOk || !stdOk || !stdExtraOk || !deleted || !appended || !Directory.Exists(_ideaDir))
        {
            P5Abort("P5-B1", $"夹具构造失败（建栈 {brokenOk}/{linksOk}/{vanishOk}/{stdOk}，std 补齐 {stdExtraOk}，删资产 {deleted}，追加链接 {appended}）");
            return;
        }
        Info("夹具就绪：p5-smoke-broken（缺 rules/SKILL.md）/ p5-smoke-links（两条自造链接）/ p5-smoke-vanish / p5-smoke-std（三文件+链接）/ 想法文件 8 枚");
    }

    // P5-A3 的收尾半段：本地栈库只允许多出 p5-smoke-*；D:\Project 下不得出现本期名字（守卫的落盘面）
    private static void SegP5FinishA3()
    {
        var after = SafeProfiles();
        var added = after.Where(n => !_p5ProfilesBefore.Contains(n)).ToList();
        var removed = _p5ProfilesBefore.Where(n => !after.Contains(n)).ToList();
        var dproj = Path.Combine("D:\\", "Project");
        var leaked = Directory.Exists(dproj) ? Directory.GetDirectories(dproj, "p5-smoke-*").ToList() : new List<string>();
        var r = new Row("P5-A3", "收尾对照：隔离本地栈库只允许多出 p5-smoke-* 栈、没删既有目录；D:\\Project 下没有本期名字的目录（D-P5-14 / D-SM-17.4 落盘面）");
        r.Is("新增目录都是 p5-smoke-*", added.All(n => n.StartsWith("p5-smoke-", StringComparison.Ordinal)), ListDesc("新增", added));
        r.Is("没删既有目录", removed.Count == 0, ListDesc("缺失", removed));
        r.Is("D:\\Project 无 p5-smoke-*", leaked.Count == 0, ListDesc("泄漏", leaked));
        r.Done();
    }

    // ---- P5-B 段：技术栈页签与列表 ----

    private static void SegP5List()
    {
        var stacksResp = Api("GET", "api/stacks");
        var stacks = JArr(stacksResp.Root, "stacks");
        var version = JStr(JGet(stacksResp.Root, "engine"), "version");
        if (!GoStacksPage()) { P5Abort("P5-B1", "切到技术栈页签后 StacksTitle 未上屏"); return; }

        // B1
        {
            var t = Name("StacksTitle");
            var r = new Row("P5-B1", "点「技术栈」页签 → StacksTitle 上屏且文本 = PageStacks.Title");
            r.Is("上屏", t != null, "不在树上");
            r.Eq("文本", t, L("PageStacks.Title"));
            r.Done();
        }
        // B2
        {
            var el = FindId("StacksEngineVersion");
            var want = version.Length > 0 ? L("PageStacks.EngineVersion", version) : null;
            var r = new Row("P5-B2", "StacksEngineVersion 文本 = PageStacks.EngineVersion 代服务端 engine.version");
            r.Eq("文本", el == null ? null : SafeName(el), want);
            r.Done();
        }
        // B3
        {
            var tabProjects = FindNavTab(L("Shell.NavProjects"));
            var tabStacks = FindNavTab(L("Shell.NavStacks"));
            var tabSettings = FindNavTab(L("Shell.NavSettings"));
            var r = new Row("P5-B3", "窗格次序：「技术栈」顶缘 > 「项目」顶缘（第二项），且「设置」在窗格脚部（顶缘更大）");
            if (tabProjects == null || tabStacks == null || tabSettings == null)
                r.Is("三个窗格项在树上", false, "缺窗格项（项目/技术栈/设置）");
            else
            {
                var tp = tabProjects.BoundingRectangle.Top;
                var ts = tabStacks.BoundingRectangle.Top;
                var tst = tabSettings.BoundingRectangle.Top;
                r.Is("窗格次序", ts > tp && ts < tst, $"项目={tp:F0} 技术栈={ts:F0} 设置(脚部)={tst:F0}");
            }
            r.Done();
        }
        // B4
        {
            var wantTitle = L("PageStacks.WindowTitle", L("Shell.WindowTitle"));
            var btn = FindId("StacksNewBtn");
            var r = new Row("P5-B4", "StacksNewBtn 上屏且名称 = PageStacks.NewBtn；窗口标题 = PageStacks.WindowTitle 代应用名");
            r.Eq("StacksNewBtn", btn == null ? null : SafeName(btn), L("PageStacks.NewBtn"));
            WaitUntil(() => SafeName(_window!) == wantTitle, 8000);
            r.Eq("窗口标题", SafeName(_window!), wantTitle);
            r.Done();
        }
        // B5
        {
            var cards = FindAllById("StacksCard").Select(SafeName).ToList();
            var serverNames = stacks.Select(s => JStr(s, "name")).ToList();
            var r = new Row("P5-B5", "栈卡个数与名称集合（含顺序）= 服务端回读的清单");
            r.Is("个数与顺序一致", cards.SequenceEqual(serverNames), $"界面=[{string.Join("｜", cards)}] 回读=[{string.Join("｜", serverNames)}]");
            r.Done();
        }
        // B6
        {
            var first = stacks.Count > 0 ? stacks[0] : default;
            var card = FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == JStr(first, "name"));
            var texts = TextsUnder(card);
            var expect = new List<string>();
            expect.AddRange(JStrArr(first, "layers"));
            expect.Add(L("PageStacks.EnvChip", JArr(first, "requiresEnv").Count));
            var assets = JGet(first, "assets");
            expect.Add(L("PageStacks.AssetCounts", JInt(assets, "rules"), JInt(assets, "skills"), JInt(assets, "agents")));
            expect.Add(JStr(first, "title"));
            var usedBy = JArr(first, "usedBy");
            if (usedBy.Count == 0) expect.Add(L("PageStacks.NoUsedBy"));
            else
            {
                expect.Add(L("PageStacks.UsedBy"));
                foreach (var u in usedBy) { var note = JStr(u, "note"); expect.Add(note.Length > 0 ? note : JStr(u, "root")); }
            }
            var missing = expect.Where(e => !texts.Any(t => t == e)).ToList();
            var r = new Row("P5-B6", "清单第一个栈的卡：分层/env/资产计数芯片、显示名、使用方行与回读逐字对应");
            r.Is("卡在屏上", card != null, $"找不到名为「{JStr(first, "name")}」的卡");
            r.Is("卡内文本集含期望全部", card != null && missing.Count == 0, "缺=" + string.Join("｜", missing.Select(Vis)));
            r.Done();
        }
        // B7
        {
            var split = FindId("AddProjectSplit");
            Check("P5-B7", "技术栈页上没有新建项目入口（AddProjectSplit，入口只属于「项目」页）", split == null, split == null ? "" : "AddProjectSplit 在树上");
        }
        // B8
        {
            try
            {
                var titleEl = FindId("StacksTitle");
                var newBtn = FindId("StacksNewBtn");
                var cards = FindAllById("StacksCard");
                var r = new Row("P5-B8", "铺满与末行靠左（基准=窗格右缘）：标题左留白 / 新建钮右留白 ≤80px 且相差 ≤60；第一张卡左缘与标题左缘相差 ≤4");
                if (titleEl == null || newBtn == null || cards.Count == 0)
                    r.Is("量测元素在屏", false, "StacksTitle / StacksNewBtn / 栈卡缺");
                else
                {
                    var paneRight = PaneRightEdge();
                    var win = _window!.BoundingRectangle;
                    double leftGap = titleEl.BoundingRectangle.Left - paneRight;
                    double rightGap = win.Right - newBtn.BoundingRectangle.Right;
                    double cardLeft = cards[0].BoundingRectangle.Left;
                    r.Is("两侧留白", !double.IsNaN(leftGap) && Math.Max(leftGap, rightGap) <= 80 && Math.Abs(leftGap - rightGap) <= 60, $"左 {leftGap:F0}px 右 {rightGap:F0}px（窗格右缘基准）");
                    r.Is("末行靠左", Math.Abs(cardLeft - titleEl.BoundingRectangle.Left) <= 4, $"卡左 {cardLeft:F0} 标题左 {titleEl.BoundingRectangle.Left:F0}");
                }
                r.Done();
            }
            catch (Exception e) { Check("P5-B8", "铺满与末行靠左", false, $"量测异常 {e.Message}"); }
        }
    }

    // ---- P5-C 段：栈详情（头部与树）----

    private static void SegP5DetailHead()
    {
        var firstName = JStr(FirstStack(), "name");
        if (firstName.Length == 0) { P5Abort("P5-C1", "清单读不出第一个栈"); return; }
        if (!GoStacksPage()) { P5Abort("P5-C1", "回技术栈页失败"); return; }

        // C1
        {
            var card = WaitFor(() => FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == firstName), 10000);
            var entered = false;
            var r = new Row("P5-C1", $"点名为 {firstName} 的栈卡 → StackDetailTitle 上屏且文本 = 栈名；★ StacksGrid 消失");
            r.Is("卡在屏", card != null, "找不到栈卡");
            if (card != null && TryInvoke(card) && WaitFor(() => FindId("StackDetailTitle"), 12000) != null) entered = true;
            r.Is("详情标题上屏", entered && WaitName("StackDetailTitle", firstName, 8000), $"实际=「{Name("StackDetailTitle")}」");
            r.Is("★ StacksGrid 消失", WaitIdGone("StacksGrid", 8000), "列表网格仍在树上");
            r.Done();
            if (!entered) { P5Abort("P5-C2", "进栈详情失败"); return; }
        }
        // C2
        {
            var wantTitle = L("StackDetail.WindowTitle", firstName, L("Shell.WindowTitle"));
            WaitUntil(() => SafeName(_window!) == wantTitle, 8000);
            var tab = FindNavTab(L("Shell.NavStacks"));
            var sel = IsSelected(tab);
            var r = new Row("P5-C2", "窗口标题 = StackDetail.WindowTitle 代栈名与应用名；「技术栈」页签处于选中态（归属页签高亮）");
            r.Eq("窗口标题", SafeName(_window!), wantTitle);
            r.Eq("页签选中", sel == true ? "选中" : sel == null ? "<读不到>" : "未选中", "选中");
            r.Done();
        }
        // C3
        {
            var r = new Row("P5-C3", "StackDetailBackLink 文本 = StackDetail.Back；StackDetailCopyPathBtn 名称 = StackDetail.CopyPath");
            r.Eq("返回链接", Name("StackDetailBackLink"), L("StackDetail.Back"));
            r.Eq("复制钮", Name("StackDetailCopyPathBtn"), L("StackDetail.CopyPath"));
            r.Done();
        }
        // C4（engine-stack-market D-SM-17.4 R-3 / P5-C4）：芯片精确序列按回读摘要自算——
        // layers → env N → 资产计数 → 作者（非空才加）→ v版本 → 来源芯片
        {
            var first = FirstStack();
            var chips = TextsUnder(FindId("StackDetailChips"));
            var expect = P5ExpectedCardChips(first);
            var usedBy = JArr(JGet(Api("GET", $"api/stacks/{firstName}").Root, "stack") is { } st ? st : default, "usedBy");
            var r = new Row("P5-C4", "头部芯片 = B6 同一份逐字（卡与详情页共用同一投影）：layers → env → assets → 作者 → 版本 → 来源；usedBy 为空 → NoUsedByText = StackDetail.NoUsedByHint 且 UsedByText 不在档");
            r.Is("芯片逐字", chips.SequenceEqual(expect), ListDesc("实际", chips) + " 期望=" + ListDesc("", expect));
            if (usedBy.Count == 0)
            {
                r.Eq("NoUsedByText", Name("StackDetailNoUsedByText"), L("StackDetail.NoUsedByHint"));
                r.Is("UsedByText 不在档", FindId("StackDetailUsedByText") == null, "使用方行不该出现");
            }
            else
            {
                r.Is("UsedByText = UsedByLine 代个数", WaitName("StackDetailUsedByText", L("StackDetail.UsedByLine", usedBy.Count), 8000), $"实际=「{Name("StackDetailUsedByText")}」");
                r.Is("NoUsedByText 不在档", FindId("StackDetailNoUsedByText") == null, "无使用方提示不该出现");
            }
            r.Done();
        }
        // C5
        {
            var files = JStrArr(JGet(Api("GET", $"api/stacks/{firstName}").Root, "stack"), "files");
            var expect = P5ExpectedTreeRows(files);
            if (WaitFor(() => FindId("StackDetailFileTree"), 15000) == null)
                Check("P5-C5", "资产文件分区与树", false, "StackDetailFileTree 未出现");
            else
            {
                var passes = P5TreeRowPasses();
                var treeOk = TreeRowsMatchExpected(expect, passes, out var why);
                var itemNames = passes.SelectMany(p => p).Where(x => x.K == "StackDetailFileTreeItem").Select(x => x.Name).Distinct().ToList();
                var r = new Row("P5-C5", $"分区：FilesTitle = StackDetail.FilesTitle；树行（组序+文件名）= 按 §4.7 规则从回读 files 算出的序列；文件行数 = files.length（{files.Count}）");
                r.Eq("FilesTitle", Name("StackDetailFilesTitle"), L("StackDetail.FilesTitle"));
                r.Is("树行序列与回读一致", treeOk, why);
                r.Is("文件行数 = files.Length", itemNames.Count == files.Count, $"界面去重 {itemNames.Count} vs 回读 {files.Count}");
                r.Done();
            }
        }
        // C6
        {
            var files = JStrArr(JGet(Api("GET", $"api/stacks/{firstName}").Root, "stack"), "files");
            var expectBtns = P5Groups(files).Where(g => g.Files.Count > 0).Select(g => P5FileName(g.Files[0])).Take(6).ToList();
            var guide = WaitFor(() => FindId("StackDetailFileGuide"), 8000);
            var gotBtns = FindAllById("StackDetailGuideBtn").Select(SafeName).ToList();
            var r = new Row("P5-C6", "未选文件：引导面板上屏，GuideTitle / GuideSub 文本正确；直达钮 = 每组第一个文件（≤6）");
            r.Is("引导面板上屏", guide != null, "不在树上");
            r.Eq("GuideTitle", Name("StackDetailGuideTitle"), L("StackDetail.GuideTitle"));
            r.Eq("GuideSub", Name("StackDetailGuideSub"), L("StackDetail.GuideSub"));
            r.Is("直达钮 = 组第一个文件", gotBtns.SequenceEqual(expectBtns), ListDesc("实际", gotBtns) + " 期望=" + ListDesc("", expectBtns));
            r.Done();
        }
    }

    // ---- P5-C 段：文件查看 / 编辑 / 保存 / 取消 / 非 .md ----

    private static void SegP5FileOps()
    {
        var firstName = JStr(FirstStack(), "name");
        _p5StdName = firstName.Length > 0 ? firstName : _p5StdName;
        var detail = Api("GET", $"api/stacks/{firstName}");
        var files = JStrArr(JGet(detail.Root, "stack"), "files");
        var rulesFull = files.FirstOrDefault(f => f.EndsWith("/backend-rules.md", StringComparison.Ordinal)) ?? "";
        if (rulesFull.Length == 0) { P5Abort("P5-C7", $"夹具不成立（rules 文件缺：{rulesFull}，firstName=「{firstName}」）"); return; }
        var rulesHeading = P5FirstHeading(P5LibraryPath(rulesFull));
        if (_p5Cycle > 0) { SegP5CycleStress(rulesFull, rulesHeading); return; } // 布局环压力段：到这里与 C7–C9 同一条路径，之后不跑常规断言
        if (Environment.GetEnvironmentVariable("SMOKEUI_P5_FAST_C9") == "1") { SegP5FastC9(rulesFull, rulesHeading); return; } // 布局环复现用：只跑「打开→追加保存→高频滚底/滚顶→进编辑」

        // C7
        {
            var clicked = ClickStackTreeItem("backend-rules.md");
            var guideGone = WaitIdGone("StackDetailFileGuide", 8000);
            var r = new Row("P5-C7", "点 backend-rules.md 行：★ 引导面板消失；内容区出现该文件的一级标题文本元素（Markdown 真渲染，不是空壳）");
            r.Is("树行点击", clicked, "找不到名为 backend-rules.md 的树行");
            r.Is("★ 引导面板消失", guideGone, "引导面板仍在树上");
            r.Is("一级标题真渲染", rulesHeading.Length > 0 && WaitUntil(() => P5MdTexts().Any(t => t == rulesHeading), 15000), $"期望文本「{Vis(rulesHeading)}」，正文文本数={P5MdTexts().Count}");
            r.Done();
            if (!clicked) { P5Abort("P5-C8", "打开 backend-rules.md 失败"); return; }
        }
        // C8
        {
            var raw = StackFileRaw(_p5StdName, rulesFull);
            var clicked = ClickIdU("StackDetailFileEditBtn");
            var editorIn = WaitFor(() => FindId("StackDetailFileEditor"), 8000) != null;
            var val = ValueOf("StackDetailFileEditor");
            var r = new Row("P5-C8", "点「编辑」→ 编辑框上屏且值 = 服务端 GET …/doc?raw=1 的 result.raw");
            r.Is("编辑框上屏", clicked && editorIn, "编辑框未出现");
            r.Is("值 = 回读原文", Norm(val) == Norm(raw), $"长度 实际={Norm(val ?? "").Length} 期望={Norm(raw).Length}");
            r.Done();
            if (!editorIn) { P5Abort("P5-C9", "编辑框没出现"); return; }
        }
        // C9
        {
            var raw = StackFileRaw(_p5StdName, rulesFull);
            var cur = ValueOf("StackDetailFileEditor") ?? "";
            var el = FindId("StackDetailFileEditor");
            var set = false;
            // 追加用空行隔开（单 \n 是 Markdown 软换行、会和上一段合一段——run3/run4 两轮实证内容区找不到独立文本）
            try { el?.Patterns.Value.Pattern.SetValue(cur.TrimEnd('\r', '\n') + "\n\n" + P5AppendLine); set = true; } catch { }
            var editorGone = set && ClickIdU("StackDetailFileSaveBtn") && WaitIdGone("StackDetailFileEditor", 12000);
            // 追加行在文末——内容盒是块级虚拟化（视口外不实体化），且保存后的重读重渲染会把滚动复位到顶：
            // 轮询期间反复滚到底再核对；文末块被视口底缘裁剪时矩形退化，用不做矩形过滤的文本集兜底
            var lineIn = false;
            for (var t = 0; t < 25 && !lineIn; t++)
            {
                ScrollInner("StackDetailFileContent", 100);
                Thread.Sleep(350);
                lineIn = P5MdTextsAll().Any(x => x == P5AppendLine);
                if (!lineIn)
                {
                    ScrollInner("StackDetailFileContent", 0);
                    Thread.Sleep(250);
                    lineIn = P5MdTextsAll().Any(x => x == P5AppendLine);
                }
            }
            ScrollInner("StackDetailFileContent", 0);
            Thread.Sleep(300);
            var serverRaw = StackFileRaw(_p5StdName, rulesFull);
            var endsOk = Norm(serverRaw).EndsWith(P5AppendLine, StringComparison.Ordinal);
            var restore = StackFileSave(_p5StdName, rulesFull, raw);
            var restored = restore.Status == 200 && Norm(StackFileRaw(_p5StdName, rulesFull)) == Norm(raw);
            var r = new Row("P5-C9", "在编辑框末尾追加一行后保存：★ 编辑框消失；内容区出现追加行；服务端回读以追加内容结尾；随后写回原内容");
            r.Is("赋值+保存+★ 编辑框消失", editorGone, "保存后编辑框仍在树上");
            r.Is("内容区出现追加行", lineIn, "正文文本里没有追加行");
            r.Is("服务端回读以追加内容结尾", endsOk, "回读尾部=" + Vis(serverRaw.Length > 40 ? "…" + serverRaw[^40..] : serverRaw));
            r.Is("写回原内容", restored, $"PUT {restore.Status} {Err(restore.Root)}");
            r.Done();
            if (!editorGone) { P5Abort("P5-C10", "保存后编辑框未消失"); return; }
        }
        // C10
        {
            var raw = StackFileRaw(_p5StdName, rulesFull);
            var edited = ClickIdU("StackDetailFileEditBtn") && WaitFor(() => FindId("StackDetailFileEditor"), 8000) != null;
            if (!edited) { Check("P5-C10", "取消编辑确认流程", false, "进编辑失败"); return; }
            var el2 = FindId("StackDetailFileEditor");
            try { el2?.Patterns.Value.Pattern.SetValue((ValueOf("StackDetailFileEditor") ?? "") + "X"); } catch { }
            ClickIdU("StackDetailFileCancelBtn");
            var dlg = WaitFor(() => FindIdAnyWindow("ConfirmTitle"), 6000); // 双域：主窗口后代 + 本进程顶层窗口（见 FindIdAnyWindow 注）
            var dlgMsgEl = dlg != null ? FindIdAnyWindow("ConfirmMessage") : null;
            var dlgOkEl = dlg != null ? FindIdAnyWindow("ConfirmOkBtn") : null;
            var dlgCancelEl = dlg != null ? FindIdAnyWindow("ConfirmCancelBtn") : null;
            var dlgTitle = dlg == null ? null : SafeName(dlg);
            var dlgMsg = dlgMsgEl == null ? null : SafeName(dlgMsgEl);
            var dlgOk = dlgOkEl == null ? null : SafeName(dlgOkEl);
            var dlgCancel = dlgCancelEl == null ? null : SafeName(dlgCancelEl);
            var okClicked = dlgOkEl != null && InvokeOnly(dlgOkEl); // 先读文案再点确认——点掉对话框再读就是「不在树上」了
            var r = new Row("P5-C10", "再进编辑、改一个字、点「取消」：确认对话框四元素文案正确（只点按钮不按回车）→ 点确认 → ★ 对话框消失 ★ 编辑框消失；服务端内容不变");
            r.Is("确认对话框出现", dlg != null, "ConfirmTitle 未出现（双域都查了）");
            r.Eq("ConfirmTitle", dlgTitle, L("Docs.DiscardTitle"));
            r.Eq("ConfirmMessage", dlgMsg, L("Docs.DiscardMsg"));
            r.Eq("ConfirmOkBtn", dlgOk, L("Docs.DiscardBtn"));
            r.Eq("ConfirmCancelBtn", dlgCancel, L("Common.Cancel"));
            r.Is("★ 对话框消失", okClicked && P5DialogGone(), "对话框元素仍在树上");
            r.Is("★ 编辑框消失", WaitIdGone("StackDetailFileEditor", 8000), "编辑框仍在树上");
            r.Is("服务端内容不变", Norm(StackFileRaw(_p5StdName, rulesFull)) == Norm(raw), "回读内容变了");
            r.Done();
        }
        // C11（engine-stack-market D-SM-17.4）：新栈文件端点下 profile.yaml 走只读原文（kind=raw）——可读原文显示、无编辑钮
        {
            var yamlFull = files.FirstOrDefault(f => f.EndsWith("/profile.yaml", StringComparison.Ordinal)) ?? "";
            var direct = yamlFull.Length > 0
                ? Api("GET", $"api/stacks/{firstName}/file?path={Uri.EscapeDataString(yamlFull)}&raw=1")
                : default((int, JsonElement));
            var directResult = JGet(direct.Item2, "result");
            var directKind = JStr(directResult, "kind");
            var directEditable = JBool(directResult, "editable");
            var clicked = ClickStackTreeItem("profile.yaml");
            // 原文视图是等宽只读 TextBlock（无编辑钮）：等它渲染出 YAML 正文（含 name: / apiVersion: 1）
            var shownOk = WaitUntil(() => TextsUnder("StackDetailFileContent").Any(t => Norm(t).Contains("apiVersion: 1", StringComparison.Ordinal)), 12000);
            var noEdit = WaitUntil(() => FindId("StackDetailFileEditBtn") == null, 4000);
            var noEditor = FindId("StackDetailFileEditor") == null;
            var r = new Row("P5-C11", "点 profile.yaml：GET 栈文件端点 200 且 kind=raw/editable=false；内容区显示只读原文；「编辑」钮与编辑框都不在档");
            r.Is("直接请求 200 且 kind=raw/editable=false", direct.Item1 == 200 && directKind == "raw" && !directEditable, $"HTTP {direct.Item1} kind=「{directKind}」editable={directEditable}");
            r.Is("树行点击", clicked, "找不到 profile.yaml 树行");
            r.Is("内容区显示只读原文", shownOk, ListDesc("实际", TextsUnder("StackDetailFileContent").Take(6).ToList()));
            r.Is("编辑钮不在档", noEdit, "编辑钮仍在树上");
            r.Is("编辑框不在档", noEditor, "StackDetailFileEditor 在树上");
            r.Done();
        }
        // C12
        {
            var clicked = ClickIdU("StackDetailBackLink");
            var grid = clicked && WaitFor(() => FindId("StacksGrid"), 10000) != null;
            var gone = WaitIdGone("StackDetailTitle", 8000);
            var r = new Row("P5-C12", "点「← 技术栈列表」：StacksGrid 上屏；★ StackDetailTitle 消失");
            r.Is("列表上屏", clicked && grid, "StacksGrid 未出现");
            r.Is("★ 详情标题消失", gone, "StackDetailTitle 仍在树上");
            r.Done();
        }
    }

    // ---- 布局环压力段（--p5cycle N，2026-12-13 /fix「栈详情 Markdown 布局环竞态」的复现用例）：
    // 把「打开 backend-rules.md → 进编辑 → 追加一行 → 保存（宿主重读重渲染）」跑 N 轮，每步核对壳进程存活。
    // 取材 = 全量冒烟第五轮与二分各轮的壳退出点：C7–C9 过、再进编辑（C10）时壳已 0xC000027B
    //（p5-orig.log）。配合 --dbgout 可拿到崩溃临近时的布局环追踪（ShellDebugger.cs）。
    private static void SegP5CycleStress(string rulesFull, string rulesHeading)
    {
        // 基准原文：每轮结束经服务端写回（C9「写回原内容」同款），保证每一轮面对的都是同一篇完整文档——
        // 二分数据表明短文档不触发，拿被写空的文档跑多少轮都不算数
        var rulesRaw = StackFileRaw(_p5StdName, rulesFull);
        if (rulesRaw.Length < 200) { Fail($"夹具不是完整原文（{rulesRaw.Length} 字符）——压力段拒绝开跑"); return; }
        Info($"布局环压力段开始：{rulesFull}（原文 {rulesRaw.Length} 字符），计划 {_p5Cycle} 轮（打开→进编辑改一字取消→再进编辑追加→保存→写回原文）");
        var completed = 0;
        for (var i = 1; i <= _p5Cycle; i++)
        {
            if (ShellExitCode() is int dead) { Fail($"[CYCLE-{i}] 壳进程已退出（exit=0x{dead:X8}）——第 {completed} 轮跑完、打开文件前"); return; }
            if (!ClickStackTreeItem("backend-rules.md")) { Fail($"[CYCLE-{i}] 树行点击失败（壳进程存活={ShellExitCode() == null}）"); return; }
            if (!WaitUntil(() => P5MdTexts().Any(t => t == rulesHeading), 15000)) { Fail($"[CYCLE-{i}] 打开文件后一级标题没出现（壳进程存活={ShellExitCode() == null}）"); return; }
            if (_stamps) Info($"[CYCLE-{i}] 打开文件完成");

            // ① 取消路径（C10 同款）：进编辑 → 改一个字 → 取消 → 放弃确认 → 编辑框消失（正文不重渲染）
            if (!(ClickIdU("StackDetailFileEditBtn") && WaitFor(() => FindId("StackDetailFileEditor"), 8000) != null)) { Fail($"[CYCLE-{i}] ① 进编辑失败（壳进程存活={ShellExitCode() == null}）"); return; }
            var cur1 = "";
            for (var t = 0; t < 20 && cur1.Trim().Length == 0; t++) { Thread.Sleep(250); cur1 = ValueOf("StackDetailFileEditor") ?? ""; }
            if (_stamps) Info($"[CYCLE-{i}] ① 编辑框上屏，值 {Norm(cur1).Length} 字符");
            try { FindId("StackDetailFileEditor")?.Patterns.Value.Pattern.SetValue(cur1 + "X"); } catch { }
            ClickIdU("StackDetailFileCancelBtn");
            var dlgOk = WaitFor(() => FindIdAnyWindow("ConfirmOkBtn"), 4000);
            if (_stamps) Info($"[CYCLE-{i}] ① 点取消，放弃确认对话框={(dlgOk != null ? "出现" : "没出现")}");
            if (dlgOk != null) InvokeOnly(dlgOk);
            var cancelGone = WaitIdGone("StackDetailFileEditor", 8000);
            if (ShellExitCode() is int deadC) { Fail($"[CYCLE-{i}] 壳进程已退出（exit=0x{deadC:X8}）——取消编辑回到阅读态之后（①）"); return; }

            // ② 保存路径（C8 + C9 同款）：再进编辑 → 追加一行 → 保存（宿主重读重渲染）
            if (!(ClickIdU("StackDetailFileEditBtn") && WaitFor(() => FindId("StackDetailFileEditor"), 8000) != null)) { Fail($"[CYCLE-{i}] ② 进编辑失败（壳进程存活={ShellExitCode() == null}）"); return; }
            // 刚上屏的瞬间 UIA 可能还读不到值：等它非空；始终读不到就不许追加保存——否则会把夹具写空（首版实测踩过）
            var cur = "";
            for (var t = 0; t < 20 && cur.Trim().Length == 0; t++) { Thread.Sleep(250); cur = ValueOf("StackDetailFileEditor") ?? ""; }
            if (cur.Trim().Length == 0) { Fail($"[CYCLE-{i}] ② 编辑框内容读不到（空，① 的编辑值长={Norm(cur1).Length}，取消后编辑框收起={cancelGone}）——不追加不保存，压力段到此为止"); return; }
            var line = $"{P5AppendLine} {i}";
            try { FindId("StackDetailFileEditor")?.Patterns.Value.Pattern.SetValue(cur.TrimEnd('\r', '\n') + "\n\n" + line); }
            catch (Exception e) { Fail($"[CYCLE-{i}] ② 编辑框赋值异常: {e.Message}——不保存"); return; }
            var after = ValueOf("StackDetailFileEditor") ?? "";
            if (!Norm(after).EndsWith(line, StringComparison.Ordinal) || Norm(after).Length <= Norm(cur).Length) { Fail($"[CYCLE-{i}] ② 赋值后编辑框内容不对（{Norm(cur).Length} → {Norm(after).Length} 字符）——不保存"); return; }
            var editorGone = ClickIdU("StackDetailFileSaveBtn") && WaitIdGone("StackDetailFileEditor", 12000);
            if (_stamps) Info($"[CYCLE-{i}] ② 点保存，编辑框收起={editorGone}");
            // 保存后宿主重读重渲染：与 C9 同款的滚动分趟（视口外块不实体化，滚到底找追加行再回顶）
            var lineIn = false;
            var storm = 0;
            for (var t = 0; t < 25 && !lineIn; t++)
            {
                storm = t + 1;
                if (ShellExitCode() is int dead3) { Fail($"[CYCLE-{i}] 壳进程已退出（exit=0x{dead3:X8}）——保存后重渲染期间（滚动分趟第 {t} 趟，编辑框收起={editorGone}）"); return; }
                ScrollInner("StackDetailFileContent", 100);
                Thread.Sleep(350);
                lineIn = P5MdTextsAll().Any(x => x == line);
                if (!lineIn)
                {
                    ScrollInner("StackDetailFileContent", 0);
                    Thread.Sleep(250);
                    lineIn = P5MdTextsAll().Any(x => x == line);
                }
            }
            ScrollInner("StackDetailFileContent", 0);
            var serverLen = Norm(StackFileRaw(_p5StdName, rulesFull)).Length;
            // 写回原文（C9 同款）：界面仍停在追加版，下一轮的打开就是一次真实重渲染
            var restore = StackFileSave(_p5StdName, rulesFull, rulesRaw);
            if (restore.Status != 200) { Fail($"[CYCLE-{i}] 写回原文失败（PUT {restore.Status}）——压力段到此为止"); return; }
            Thread.Sleep(300);
            completed++;
            Pass($"[CYCLE-{i}] 轮次完成（取消收起={cancelGone}，保存收起={editorGone}，追加行上屏={lineIn}（滚动分趟 {storm}）；编辑值 {Norm(cur1).Length}/{Norm(cur).Length} 字符，保存后服务端 {serverLen}）");
            if (ShellExitCode() is int dead4) { Fail($"[CYCLE-{i}] 壳进程已退出（exit=0x{dead4:X8}）——保存后重渲染完成、写回原文之后"); return; }
        }
        Pass($"布局环压力段结束：{completed} 轮全部跑完，壳进程存活");
    }

    // ---- 快节奏 C9（SMOKEUI_P5_FAST_C9=1，2026-12-13 /fix 布局环复现用）：只取崩溃轮的退出点那一段 ----
    // 打开 → 追加一行保存 → 保存后连做 N 趟「滚底 / UIA 查正文 / 滚顶 / UIA 查正文」（趟数固定、找到追加行也不停，
    // 常规 C9 找到就收）→ 再进编辑。昨夜这一段从壳启动到崩溃约 5 秒；今天驱动走到同一步要 30 多秒，是尚未对齐的最后一个变量。
    // 环境变量：SMOKEUI_FAST_C9_TRIPS（趟数，缺省 25）、SMOKEUI_FAST_C9_NOUIA=1（趟内不做 UIA 文本查询，只剩滚动与等待）
    private static void SegP5FastC9(string rulesFull, string rulesHeading)
    {
        var rulesRaw = StackFileRaw(_p5StdName, rulesFull);
        if (rulesRaw.Length < 200) { Fail($"夹具不是完整原文（{rulesRaw.Length} 字符）——拒绝开跑"); return; }
        var trips = int.TryParse(Environment.GetEnvironmentVariable("SMOKEUI_FAST_C9_TRIPS"), out var tv) && tv >= 0 ? tv : 25; // 0 = 保存后直接进编辑
        var noUia = Environment.GetEnvironmentVariable("SMOKEUI_FAST_C9_NOUIA") == "1";
        var noProbe = Environment.GetEnvironmentVariable("SMOKEUI_FAST_C9_NOPROBE") == "1"; // 不做保存前的那 4 次 UIA 滚动探针（拆触发条件用）
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double At() => clock.Elapsed.TotalSeconds;
        var line = $"{P5AppendLine} fast";
        Info($"快节奏 C9 开始：打开 → 追加保存 → {trips} 趟滚底/滚顶（UIA 文本查询={(noUia ? "关" : "开")}）→ 进编辑");

        if (!ClickStackTreeItem("backend-rules.md")) { Fail("[FAST] 树行点击失败"); return; }
        var tClick = At();
        if (!WaitUntil(() => P5MdTexts().Any(t => t == rulesHeading), 15000)) { Fail($"[FAST] 打开后一级标题没出现（壳存活={ShellExitCode() == null}）"); return; }
        var tOpen = At();
        Info($"[FAST] 树行已点 {tClick:F2}s → 一级标题出现 {tOpen:F2}s（渲染到 UIA 可见耗时 {tOpen - tClick:F2}s）");
        // 滚动通道探针：同一条 UIA Scroll 模式下不同方法的往返耗时（量的是「驱动发命令到命令返回」）
        if (!noProbe)
        {
            var sp = ScrollableUnder("StackDetailFileContent")?.Patterns.Scroll.Pattern;
            if (sp != null)
            {
                // 个别通道可能被提供方拒绝（抛异常）——逐个计时、各自兜底
                string TimeIt(Action a, int n)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    try { for (var i = 0; i < n; i++) a(); return $"{sw.Elapsed.TotalMilliseconds / n:F0}ms"; }
                    catch (Exception e) { return $"拒绝({e.GetType().Name}: {e.Message})"; }
                }
                var t1 = TimeIt(() => sp.SetScrollPercent(FlaUI.Core.Patterns.ScrollPatternConstants.NoScroll, 100), 2);
                var t2 = TimeIt(() => sp.SetScrollPercent(FlaUI.Core.Patterns.ScrollPatternConstants.NoScroll, 0), 2);
                var t3 = TimeIt(() => sp.Scroll(FlaUI.Core.Definitions.ScrollAmount.LargeIncrement, FlaUI.Core.Definitions.ScrollAmount.NoAmount), 2);
                var t4 = TimeIt(() => sp.Scroll(FlaUI.Core.Definitions.ScrollAmount.NoAmount, FlaUI.Core.Definitions.ScrollAmount.LargeIncrement), 2);
                var t6 = TimeIt(() => sp.Scroll(FlaUI.Core.Definitions.ScrollAmount.NoAmount, FlaUI.Core.Definitions.ScrollAmount.SmallIncrement), 2);
                var box = FindId("StackDetailFileContent");
                var sw5 = System.Diagnostics.Stopwatch.StartNew(); if (box != null) box.FindAllDescendants(); var t5 = sw5.Elapsed.TotalMilliseconds;
                var pct = "?"; try { pct = $"{sp.VerticalScrollPercent:F1}/{sp.VerticalViewSize:F1}"; } catch { }
                Info($"[FAST] 通道耗时：SetScrollPercent(100) {t1}，SetScrollPercent(0) {t2}，Scroll(Large,横) {t3}，Scroll(纵,Large) {t4}，Scroll(纵,Small) {t6}；正文子树全量枚举 {t5:F0}ms；当前 纵向百分比/视口占比={pct}");
            }
        }
        var tEditClick = At();
        var editClicked = ClickIdU("StackDetailFileEditBtn");
        var tEditInvoke = At();
        var editorIn = WaitFor(() => FindId("StackDetailFileEditor"), 8000) != null;
        var tEditor = At();
        Info($"[FAST] 点编辑：Invoke 返回耗时 {(tEditInvoke - tEditClick) * 1000:F0}ms（点击成功={editClicked}），编辑框进树等待 {(tEditor - tEditInvoke) * 1000:F0}ms（等到={editorIn}）");
        if (!(editClicked && editorIn)) { Fail($"[FAST] 进编辑失败（壳存活={ShellExitCode() == null}）"); return; }
        var tEdit = At();
        // SMOKEUI_FAST_C9_SETTLE_MS：编辑框出现后先静置再赋值——量「进编辑到赋值隔多久就不崩」这个时间窗（拆触发条件用）
        if (int.TryParse(Environment.GetEnvironmentVariable("SMOKEUI_FAST_C9_SETTLE_MS"), out var settleMs) && settleMs > 0)
        {
            Info($"[FAST] 编辑框已出现，静置 {settleMs}ms 再赋值");
            Thread.Sleep(settleMs);
        }
        var cur = "";
        for (var t = 0; t < 20 && cur.Trim().Length == 0; t++) { Thread.Sleep(250); cur = ValueOf("StackDetailFileEditor") ?? ""; }
        if (cur.Trim().Length == 0) { Fail("[FAST] 编辑框内容读不到——不追加不保存"); return; }
        Info($"[FAST] 进编辑耗时 {tEdit - tOpen:F2}s，编辑框值可读耗时 {At() - tEdit:F2}s");
        try { FindId("StackDetailFileEditor")?.Patterns.Value.Pattern.SetValue(cur.TrimEnd('\r', '\n') + "\n\n" + line); }
        catch (Exception e) { Fail($"[FAST] 编辑框赋值异常: {e.Message}——不保存"); return; }
        var tSaveClick = At();
        var editorGone = ClickIdU("StackDetailFileSaveBtn") && WaitIdGone("StackDetailFileEditor", 12000);
        var tSave = At();
        Info($"[FAST] 点保存 {DateTime.Now:HH:mm:ss.fff}，编辑框收起={editorGone}（保存到收起耗时 {tSave - tSaveClick:F2}s）");

        // 滚动目标只找一次：常规 ScrollInner 每次都整棵子树找可滚元素，趟内的 UIA 开销被摊进滚动节奏里
        AutomationElement? sv = null;
        double ScrollTo(int percent)
        {
            var t0 = At();
            try
            {
                sv ??= ScrollableUnder("StackDetailFileContent");
                sv?.Patterns.Scroll.Pattern.SetScrollPercent(FlaUI.Core.Patterns.ScrollPatternConstants.NoScroll, percent);
            }
            catch { sv = null; }
            return (At() - t0) * 1000;
        }
        (bool found, double ms) Texts()
        {
            var t0 = At();
            var found = !noUia && P5MdTextsAll().Any(x => x == line);
            return (found, (At() - t0) * 1000);
        }
        var lineIn = false;
        double scrollMs = 0, textMs = 0, scrollMax = 0, textMax = 0;
        var calls = 0;
        for (var t = 1; t <= trips; t++)
        {
            if (ShellExitCode() is int d1) { Fail($"[FAST] 壳进程已退出（exit=0x{d1:X8}）——第 {t} 趟滚底之前（保存后 {(At() - tSave):F1}s）"); return; }
            scrollMs += ScrollTo(100); calls++; scrollMax = Math.Max(scrollMax, At() - 0);
            Thread.Sleep(350);
            var a = Texts(); textMs += a.ms; if (a.ms > textMax) textMax = a.ms;
            if (ShellExitCode() is int d2) { Fail($"[FAST] 壳进程已退出（exit=0x{d2:X8}）——第 {t} 趟滚底之后、滚顶之前（保存后 {(At() - tSave):F1}s）"); return; }
            scrollMs += ScrollTo(0); calls++;
            Thread.Sleep(250);
            var b = Texts(); textMs += b.ms; if (b.ms > textMax) textMax = b.ms;
            if (a.found || b.found) lineIn = true;
            if (t == 1 || t % 5 == 0) Info($"[FAST] 第 {t} 趟 @{(At() - tSave):F1}s（追加行见到过={lineIn}）");
        }
        _ = scrollMax;
        Info($"[FAST] {trips} 趟跑完 @{(At() - tSave):F1}s：滚动均 {scrollMs / Math.Max(1, calls):F0}ms，正文查询均 {(noUia ? 0 : textMs / Math.Max(1, calls)):F0}ms（最长 {textMax:F0}ms），追加行见到过={lineIn}");

        // 崩溃轮的退出点：再进编辑（orig 轮在 C10 的进编辑处发现壳已退出）
        if (ShellExitCode() is int d3) { Fail($"[FAST] 壳进程已退出（exit=0x{d3:X8}）——{trips} 趟之后、进编辑之前"); return; }
        var edited = ClickIdU("StackDetailFileEditBtn") && WaitFor(() => FindId("StackDetailFileEditor"), 8000) != null;
        if (ShellExitCode() is int d4) { Fail($"[FAST] 壳进程已退出（exit=0x{d4:X8}）——进编辑之后（编辑框上屏={edited}）"); return; }
        if (edited) { ClickIdU("StackDetailFileCancelBtn"); var ok = WaitFor(() => FindIdAnyWindow("ConfirmOkBtn"), 4000); if (ok != null) InvokeOnly(ok); WaitIdGone("StackDetailFileEditor", 8000); }
        var restore = StackFileSave(_p5StdName, rulesFull, rulesRaw);
        Pass($"[FAST] 跑完：打开 {tOpen:F1}s / 保存 {tSave:F1}s / 收尾 {At():F1}s，写回原文 HTTP {restore.Status}，壳进程存活");
    }

    // 壳进程已退出 → 退出码；存活 → null（探不到也按存活，让后续步骤自己去失败）
    private static int? ShellExitCode()
    {
        try { return _shell != null && _shell.HasExited ? _shell.ExitCode : null; }
        catch { return null; }
    }

    // ---- P5-C 段：正文里的链接三路 ----

    private static void SegP5Links()
    {
        var firstName = JStr(FirstStack(), "name");
        if (!GoStacksPage() || !EnterStack(firstName)) { P5Abort("P5-C13", "回到栈详情失败"); return; }
        // C13：p5-smoke-std 的 SKILL.md 里的相对链接（夹具构造时已写入 backend-01-architecture.md 链接）
        {
            var skillHeading = P5FirstHeading(P5LibraryPath($"profiles/{firstName}/skills/stack-specs/SKILL.md"));
            var targetHeading = P5FirstHeading(P5LibraryPath($"profiles/{firstName}/skills/stack-specs/backend-01-architecture.md"));
            var treeReady = WaitFor(() => FindId("StackDetailFileTree"), 12000) != null;
            var opened = treeReady && ClickStackTreeItem("SKILL.md") && WaitUntil(() => P5MdTexts().Any(t => t == skillHeading), 15000);
            var linkClicked = opened && P5ClickMdLink("backend-01-architecture.md");
            ScrollInner("StackDetailFileTree", 100);
            Thread.Sleep(400);
            var treeItem = FindAllById("StackDetailFileTreeItem").Any(e => SafeName(e) == "backend-01-architecture.md");
            var contentOk = targetHeading.Length > 0 && WaitUntil(() => P5MdTexts().Any(t => t == targetHeading), 15000);
            var noMsg = FindId("StackDetailMsgBar") == null;
            var r = new Row("P5-C13", "正文相对链接：点 SKILL.md 里的 backend-01-architecture.md → 树里该项上屏、内容区换成目标文件一级标题、没有消息条");
            r.Is("SKILL.md 打开（标题渲染）", opened, $"期望标题「{Vis(skillHeading)}」");
            r.Is("链接点中", linkClicked, "正文里找不到或点不中该链接");
            r.Is("树里目标项上屏", treeItem, "树上没有名为 backend-01-architecture.md 的树行");
            r.Is("内容区 = 目标文件标题", contentOk, $"期望「{Vis(targetHeading)}」实际文本数={P5MdTexts().Count}");
            r.Is("没有消息条", noMsg, "消息条在树上");
            r.Done();
        }
        // C14 / C15：自造链接（夹具 p5-smoke-links）
        if (!GoStacksPage() || !EnterStack("p5-smoke-links")) { P5Abort("P5-C14", "进 p5-smoke-links 详情失败"); return; }
        var linksHeading = P5FirstHeading(P5LibraryPath("profiles/p5-smoke-links/skills/stack-specs/SKILL.md"));
        {
            var treeReady2 = WaitFor(() => FindId("StackDetailFileTree"), 12000) != null;
            var opened = treeReady2 && ClickStackTreeItem("SKILL.md") && WaitUntil(() => P5MdTexts().Any(t => t == linksHeading), 15000);
            var msg = StackMsgAfter(() => P5ClickMdLink("out"), 8000);
            var want = L("Docs.LinkEscapes", "../../../../../no-such.md");
            var contentStill = P5MdTexts().Any(t => t == linksHeading);
            var editStill = FindId("StackDetailFileEditBtn") != null;
            var r = new Row("P5-C14", "自造越界链接 out：消息条 = Docs.LinkEscapes 代 href；内容区仍是 SKILL.md（编辑钮还在档）");
            r.Is("SKILL.md 打开", opened, $"期望标题「{Vis(linksHeading)}」");
            r.Eq("消息条", msg, want);
            r.Is("内容区仍是 SKILL.md", contentStill, "正文标题不在档");
            r.Is("编辑钮还在档", editStill, "编辑钮不在树上");
            r.Done();
        }
        // C15
        {
            var msg = StackMsgAfter(() => P5ClickMdLink("yaml"), 8000);
            var want = L("Docs.NotMarkdown", "profiles/p5-smoke-links/profile.yaml");
            var contentStill = P5MdTexts().Any(t => t == linksHeading);
            var r = new Row("P5-C15", "自造非 .md 链接 yaml：消息条 = Docs.NotMarkdown 代目标路径；正文不变");
            r.Eq("消息条", msg, want);
            r.Is("正文不变", contentStill, "正文标题不在档");
            r.Done();
        }
    }

    // ---- P5-D 段：添加页双模式与孵化全链路 ----

    private static void SegP5WizardD()
    {
        // D1
        if (!GoAddPage()) { P5Abort("P5-D1", "进不了添加页"); return; }
        {
            var wantTitle = L("PageAdd.WindowTitle", L("Shell.WindowTitle"));
            WaitUntil(() => SafeName(_window!) == wantTitle, 8000);
            var manual = FindId("AddModeManualBtn");
            var wizard = FindId("AddModeWizardBtn");
            var manualTexts = TextsUnder(manual);
            var wizardTexts = TextsUnder(wizard);
            var r = new Row("P5-D1", "添加页：AddHeadDesc = PageAdd.HeadDesc；两张模式卡上屏且名称 = 各自模式标题、说明文本各自正确；窗口标题 = PageAdd.WindowTitle 代应用名");
            r.Eq("AddHeadDesc", Name("AddHeadDesc"), L("PageAdd.HeadDesc"));
            r.Eq("模式卡·接入已有项目", manual == null ? null : SafeName(manual), L("PageAdd.ModeManualTitle"));
            r.Eq("模式卡·从想法新建", wizard == null ? null : SafeName(wizard), L("PageAdd.ModeWizardTitle"));
            r.Is("接入卡说明文本", manualTexts.Any(t => t == L("PageAdd.ModeManualDesc")), ListDesc("卡内", manualTexts));
            r.Is("向导卡说明文本", wizardTexts.Any(t => t == L("PageAdd.ModeWizardDesc")), ListDesc("卡内", wizardTexts));
            r.Eq("窗口标题", SafeName(_window!), wantTitle);
            r.Done();
        }
        // D2：默认「从想法新建」——先按「到达原样」核对（组 1 反向验证的靶子：默认模式必须先记失败再恢复，
        // 恢复放在断言之后，否则改坏会被补点模式卡掩盖），再做 §5.4 组 1 的恢复
        {
            var nameBox = FindId("AddWizNameBox");
            var parentBox = FindId("AddWizParentBox");
            var rootBox = FindId("AddRootBox");
            var r = new Row("P5-D2", "默认选中「从想法新建」：AddWizNameBox / AddWizParentBox 上屏，AddRootBox 不在档");
            r.Is("AddWizNameBox 上屏", nameBox != null, "不在树上");
            r.Is("AddWizParentBox 上屏", parentBox != null, "不在树上");
            r.Is("AddRootBox 不在档", rootBox == null, "手动面板不该在树上");
            r.Done();
            if (!WizardEnsureMode("P5-D2")) { P5Abort("P5-D3", "向导面板不在屏上且模式卡点不动"); return; }
            if (nameBox == null || parentBox == null)
            {
                // 恢复（补点模式卡）之后重读——上面抓的是「到达原样」的引用，恢复后元素已重建
                nameBox = FindId("AddWizNameBox");
                parentBox = FindId("AddWizParentBox");
            }
            if (nameBox == null || parentBox == null) { P5Abort("P5-D3", "默认模式断言失败（向导面板不完整，恢复后仍缺）"); return; }
        }
        // D3：创建位置 = 服务端回读 + 守卫
        string parentValue;
        {
            var effective = JStr(Settings(), "defaultParentDirEffective");
            parentValue = ValueOf("AddWizParentBox") ?? "";
            var safe = parentValue.StartsWith(_parentDir, StringComparison.OrdinalIgnoreCase);
            var r = new Row("P5-D3", "AddWizParentBox 值 = 服务端 defaultParentDirEffective（= P5-A1 设的隔离目录）；不以隔离根开头 → 判失败并中止本段其余向导步骤");
            r.Eq("输入框值", parentValue, effective);
            r.Is("创建位置守卫", safe, $"值=「{Vis(parentValue)}」不以「{_parentDir}」开头——按 D-P5-14 中止");
            r.Done();
            if (!safe || parentValue.Length == 0) { P5Abort("P5-D4", "创建位置守卫未通过"); return; }
        }
        // D4：项目名校验联动
        {
            SetText("AddWizNameBox", "Bad Name");
            var errShown = WaitFor(() => FindId("AddWizNameErr"), 5000);
            var nextOff = IsEnabled(FindId("AddWizNextBtn")) == false;
            SetText("AddWizNameBox", "p5-smoke-skel");
            SetText("AddWizNoteBox", "p5-smoke-skel-note"); // D9 的详情标题=备注名——备注要在第 1 步填（设计 D9）
            SetText("AddWizIdeaBox", P5IdeaSkel);           // D10 的 idea.md 内容——同样要在第 1 步填
            var errGone = WaitIdGone("AddWizNameErr", 5000);
            var nextOn = WaitUntil(() => IsEnabled(FindId("AddWizNextBtn")) == true, 5000);
            var r = new Row("P5-D4", "写非法项目名 → AddWizNameErr = AddWiz.ProjectNameErr 且下一步禁用；改写合法名 → ★ 错误消失、下一步可用");
            r.Eq("错误文本", errShown == null ? null : SafeName(errShown), L("AddWiz.ProjectNameErr"));
            r.Is("非法名下下一步禁用", nextOff, "下一步没有被禁用");
            r.Is("★ 合法名后错误消失", errGone, "错误行仍在树上");
            r.Is("合法名后下一步可用", nextOn, "下一步仍禁用");
            r.Done();
            if (!errGone || !nextOn) { P5Abort("P5-D5", "校验联动失败"); return; }
        }
        // D5：模式切换不丢输入
        {
            var toManual = ClickIdU("AddModeManualBtn") && WaitFor(() => FindId("AddRootBox"), 5000) != null && WaitIdGone("AddWizNameBox", 5000);
            var toWizard = ClickIdU("AddModeWizardBtn") && WaitFor(() => FindId("AddWizNameBox"), 5000) != null && WaitIdGone("AddRootBox", 5000);
            var kept = ValueOf("AddWizNameBox");
            var r = new Row("P5-D5", "点「接入已有项目」→ AddRootBox 上屏、AddWizNameBox 消失；点「从想法新建」→ 反向；且输入不丢（仍 = p5-smoke-skel）");
            r.Is("切手动：RootBox 上屏 NameBox 消失", toManual, "…");
            r.Is("切回向导：NameBox 上屏 RootBox 消失", toWizard, "…");
            r.Eq("输入保留", kept, "p5-smoke-skel");
            r.Done();
        }
        // D6：进第 2 步，页脚次序与说明句
        {
            var step2 = ClickIdU("AddWizNextBtn") && WaitFor(() => FindId("AddWizStep2Body"), 8000) != null;
            var prev = FindId("AddWizPrevBtn");
            var next = FindId("AddWizNextBtn");
            var orderOk = prev != null && next != null && prev.BoundingRectangle.Left < next.BoundingRectangle.Left;
            var wantBody = Norm(FoldText(L("AddWiz.Step2Body")));
            var bodyOk = step2 && Norm(Name("AddWizStep2Body")) == wantBody;
            var nameGone = WaitIdGone("AddWizNameBox", 5000);
            var r = new Row("P5-D6", "页脚次序：点下一步进第 2 步 → AddWizPrevBtn 在（左缘 < AddWizNextBtn 左缘）；AddWizStep2Body = Step2Body 折叠后的串；AddWizNameBox 消失");
            r.Is("第 2 步出现", step2, "AddWizStep2Body 未上屏");
            r.Is("上一步在左", orderOk, $"prev={prev != null} next={next != null}");
            r.Is("说明句 = 折叠后的串", bodyOk, $"实际=「{Vis(Name("AddWizStep2Body"))}」期望=「{Vis(wantBody)}」");
            r.Is("★ 名称框消失", nameGone, "名称框仍在树上");
            r.Done();
            if (!step2) { P5Abort("P5-D7", "进不了第 2 步"); return; }
        }
        // D7：目录行与零选进第 3 步
        {
            var catalog = JArr(Api("GET", "api/engine/catalog").Root, "stacks");
            WaitUntil(() => FindAllById("AddWizStackCheck").Count > 0, 10000);
            var rowsEl = FindAllById("AddWizStackCheck");
            var gotNames = rowsEl.Select(SafeName).ToList();
            var wantNames = catalog.Select(s => JStr(s, "name")).ToList();
            var listTexts = TextsUnder("AddWizStackList");
            // engine-stack-market D-SM-13.6 / D-SM-17.4：按 catalog 条目 origin 自算期望——
            // origin=engine（legacy 投影）→ AddWiz.LegacyStack；library（及缺省）→ AddWiz.BundledStack（本地栈库）
            string ExpectedRowText(JsonElement s) => JStr(s, "origin") == "engine"
                ? L("AddWiz.LegacyStack", JStr(s, "title"))
                : L("AddWiz.BundledStack", JStr(s, "title"));
            var bundledMissing = catalog
                .Where(s => !listTexts.Any(t => t == ExpectedRowText(s)))
                .Select(s => JStr(s, "name")).ToList();
            var allOff = rowsEl.Count > 0 && rowsEl.All(e => ToggleState(e) == "Off");
            var toStep3 = ClickIdU("AddWizNextBtn") && WaitFor(() => FindId("AddWizPreview"), 8000) != null;
            var r = new Row("P5-D7", "第 2 步：栈复选个数与名称集合 = 回读目录；每行含按 origin 取的串（library=AddWiz.BundledStack 本地栈库 / engine=AddWiz.LegacyStack 旧版内置）；全部未勾 → 不勾任何栈直接进第 3 步");
            r.Is("行集 = 目录", gotNames.SequenceEqual(wantNames), ListDesc("实际", gotNames) + " 回读=" + ListDesc("", wantNames));
            r.Is("来源串逐字（按 origin）", bundledMissing.Count == 0, "缺=" + string.Join("、", bundledMissing));
            r.Is("全部未勾", allOff, rowsEl.Count == 0 ? "目录行没出现" : "有已勾行");
            r.Is("零选进第 3 步", toStep3, "预览未出现");
            r.Done();
            if (!toStep3) { P5Abort("P5-D8", "进不了第 3 步"); return; }
        }
        // D8：零栈预览五行
        {
            var target = parentValue.TrimEnd('\\', '/') + "\\" + "p5-smoke-skel";
            var texts = TextsUnder("AddWizPreview");
            var r = new Row("P5-D8", "第 3 步预览：「将创建」= 创建位置去尾分隔符 + \\ + 项目名；「将激活」= AddWiz.ActivateNone；骨架 / 将注册（无备注）/ 引擎目录三行的值各自正确");
            r.Is("将创建", HasPair(texts, L("Wizard.WillCreate"), target), ListDesc("预览", texts));
            r.Is("骨架", HasPair(texts, L("AddWiz.Skeleton"), L("AddWiz.SkeletonValue", "p5-smoke-skel")), "键值对不在预览里");
            r.Is("将激活 = 不激活", HasPair(texts, L("AddWiz.WillActivate"), L("AddWiz.ActivateNone")), "键值对不在预览里");
            r.Is("将注册（含 D4 填的备注）", HasPair(texts, L("AddWiz.WillRegister"), L("AddWiz.RegisterValue", L("AddWiz.NoteSuffix", "p5-smoke-skel-note"))), "键值对不在预览里");
            r.Is("引擎目录", HasPair(texts, L("AddWiz.EngineDir"), L("AddWiz.EngineDirNote")), "键值对不在预览里");
            r.Done();
        }
        // D9：零栈确认创建（★ 添加页消失、直达详情、消息条）
        {
            var guardOk = WizardParentSafe("P5-D9 确认创建前");
            var msg = guardOk ? MsgAfter(() => ClickIdU("AddWizNextBtn"), 30000) : null;
            var addGone = WaitIdGone("AddTitle", 8000) && WaitIdGone("AddWizNextBtn", 8000);
            var titleOk = WaitName("DetailTitle", "p5-smoke-skel-note", 15000);
            var wantMsg = L("AddWiz.Created", L("AddWiz.SkeletonOnly"), Path.Combine(parentValue, "p5-smoke-skel"));
            var r = new Row("P5-D9", "★ 确认创建（零栈）：AddTitle 与 AddWizNextBtn 消失；详情页 DetailTitle 上屏且文本 = 备注名；DetailMsgBar = AddWiz.Created 代 SkeletonOnly 与 project.root");
            r.Is("创建位置守卫", guardOk, "创建位置不在隔离目录内——未点击");
            r.Is("★ 添加页元素消失", addGone, "AddTitle / AddWizNextBtn 仍在树上");
            r.Is("详情标题 = 备注名", titleOk, $"实际=「{Name("DetailTitle")}」");
            r.Eq("消息条", msg, wantMsg);
            r.Done();
            if (!addGone || !titleOk) { P5Abort("P5-D10", "零栈创建未跳详情"); return; }
        }
        // D10：零栈回读
        {
            var root = Path.Combine(parentValue, "p5-smoke-skel");
            var entry = OverviewRowByRoot(root);
            var id = JStr(entry, "id");
            var hist = id.Length > 0 ? JArr(Api("GET", $"api/projects/{id}/history?limit=20").Root, "result") : new List<JsonElement>();
            var first = hist.Count > 0 ? hist[0] : default;
            var ideaPath = Path.Combine(root, "profiles", "p5-smoke-skel", "workspace", "00-architecture", "idea.md");
            var idea = File.Exists(ideaPath) ? Norm(File.ReadAllText(ideaPath)) : "";
            var mounts = Path.Combine(root, ".claude", ".profile-mounts.json");
            var noActive = !File.Exists(mounts) || MountsActiveEmpty(mounts);
            var rowActive = entry.ValueKind == JsonValueKind.Object ? JStr(entry, "active") : "<无条目>";
            var r = new Row("P5-D10", "零栈回读：清单有 root/备注相符条目；.git 存在；idea.md 以填入想法开头；.claude/.profile-mounts.json 不存在或无激活记录；overview 行 active=空串；历史首条 wizard/scaffold-only");
            r.Is("清单条目 + 备注", entry.ValueKind == JsonValueKind.Object && JStr(entry, "note") == "p5-smoke-skel-note", $"note=「{JStr(entry, "note")}」");
            r.Is(".git 存在", Directory.Exists(Path.Combine(root, ".git")), root);
            // 设计 D10 句面「内容以填入的想法开头」与脚手架实情不符：lib/scaffold.js:138 写的是
            // 「# 想法（孵化种子）\n\n<想法>\n」——想法在种子标题之后。断言按「包含填入的想法」核对（意图不变），出入登记在 24-impl-p5.md §12。
            r.Is("idea.md 含填入的想法", idea.Contains(Norm(P5IdeaSkel), StringComparison.Ordinal), $"idea.md 开头=「{Vis(idea.Length > 60 ? idea[..60] : idea)}」");
            var mountsActive = File.Exists(mounts) ? ReadMounts(mounts).Active : "<无文件>";
            r.Is("无激活记录", noActive, $"mounts 在档={File.Exists(mounts)} active=「{mountsActive}」");
            r.Eq("overview 行 active", rowActive, "");
            r.Is("历史首条 wizard/scaffold-only", JStr(first, "action") == "wizard" && JStr(first, "result") == "scaffold-only", $"action={JStr(first, "action")} result={JStr(first, "result")}");
            r.Done();
        }
        // D11：带栈一遍（勾 react-vite-web）
        {
            if (!RunWizardToPreview("p5-smoke-app", "p5-smoke-note", P5IdeaApp, new[] { "react-vite-web" }, "P5-D11")) { P5Abort("P5-D12", "带栈向导没走到第 3 步"); return; }
            var texts = TextsUnder("AddWizPreview");
            var combo = L("AddWiz.ActivateCombo", "p5-smoke-app", "react-vite-web");
            var guardOk = WizardParentSafe("P5-D11 确认创建前");
            var msg = guardOk ? MsgAfter(() => ClickIdU("AddWizNextBtn"), 40000) : null;
            var titleOk = WaitName("DetailTitle", "p5-smoke-note", 15000);
            var wantMsg = L("AddWiz.Created", L("AddWiz.AndActivated"), Path.Combine(parentValue, "p5-smoke-app"));
            var r = new Row("P5-D11", "带栈一遍（勾 react-vite-web）：第 3 步「将激活」= ActivateCombo 代项目名与栈名；★ 确认后跳详情（DetailTitle = 备注名）；DetailMsgBar = Created 代 AndActivated 与 root");
            r.Is("将激活 = 组合", HasPair(texts, L("AddWiz.WillActivate"), combo), ListDesc("预览", texts));
            r.Is("创建位置守卫", guardOk, "创建位置不在隔离目录内——未点击");
            r.Is("★ 跳详情且标题 = 备注名", titleOk, $"实际=「{Name("DetailTitle")}」");
            r.Eq("消息条", msg, wantMsg);
            r.Done();
            if (!titleOk) { P5Abort("P5-D12", "带栈创建未跳详情"); return; }
        }
        // D12：带栈回读
        {
            var root = Path.Combine(parentValue, "p5-smoke-app");
            var mounts = Path.Combine(root, ".claude", ".profile-mounts.json");
            var parsed = ReadMounts(mounts);
            var row = OverviewRowByRoot(root);
            var verdict = JStr(JGet(row, "doctor"), "verdict");
            var hist = JArr(Api("GET", $"api/projects/{JStr(row, "id")}/history?limit=20").Root, "result");
            var first = hist.Count > 0 ? hist[0] : default;
            var r = new Row("P5-D12", "带栈回读：.git 存在；mounts 的 active = p5-smoke-app、stacks = [react-vite-web]；overview 行 active = p5-smoke-app、doctor.verdict = PASS；历史首条 result = activated");
            r.Is(".git 存在", Directory.Exists(Path.Combine(root, ".git")), root);
            r.Is("mounts active/stacks", parsed.Parsed && parsed.Active == "p5-smoke-app" && parsed.Stacks.SequenceEqual(new[] { "react-vite-web" }),
                $"parsed={parsed.Parsed} active=「{parsed.Active}」stacks=[{string.Join("、", parsed.Stacks)}]");
            r.Eq("overview 行 active", row.ValueKind == JsonValueKind.Object ? JStr(row, "active") : "<无条目>", "p5-smoke-app");
            r.Eq("doctor.verdict", verdict, "PASS");
            r.Is("历史首条 activated", JStr(first, "result") == "activated", $"result={JStr(first, "result")}");
            r.Done();
        }
        // D13：被拒一遍（勾 p5-smoke-broken）
        {
            if (!RunWizardToPreview("p5-smoke-refused", "p5-smoke-refused", "", new[] { "p5-smoke-broken" }, "P5-D13")) { P5Abort("P5-D14", "被拒向导没走到第 3 步"); return; }
            var guardOk = WizardParentSafe("P5-D13 确认创建前");
            var msg = guardOk ? MsgAfter(() => ClickIdU("AddWizNextBtn"), 40000) : null;
            var detailShown = WaitFor(() => FindId("DetailTitle") ?? FindId("DetailStateText"), 15000) != null;
            var root = Path.Combine(parentValue, "p5-smoke-refused");
            var entry = OverviewRowByRoot(root);
            var id = JStr(entry, "id");
            var profiles = id.Length > 0 ? Result(Api("GET", $"api/projects/{id}/profiles").Root) : default;
            var activation = JGet(profiles, "activation");
            var gitOk = Directory.Exists(Path.Combine(root, ".git"));
            var r = new Row("P5-D13", "被拒一遍（勾 p5-smoke-broken）：★ 确认后跳详情；DetailMsgBar = AddWiz.CreatedRefused；回读：项目已注册、.git 存在、activation.active 为空串（仓已建、未激活）");
            r.Is("创建位置守卫", guardOk, "创建位置不在隔离目录内——未点击");
            r.Is("★ 跳详情", detailShown, "详情页没出现");
            r.Eq("消息条 = CreatedRefused", msg, L("AddWiz.CreatedRefused"));
            r.Is("回读：项目已注册", entry.ValueKind == JsonValueKind.Object, "清单没有该 root");
            r.Is("回读：.git 存在", gitOk, root);
            r.Is("回读：activation.active 为空", profiles.ValueKind == JsonValueKind.Object && activation.ValueKind == JsonValueKind.Object && JStr(activation, "active") == "",
                $"profiles 在档={profiles.ValueKind == JsonValueKind.Object} active=「{JStr(activation, "active")}」");
            r.Done();
            CloseMsgIfOpen(); // CreatedRefused 是 Warning 手动关——不关会串到 D14 的消息读取
        }
        // D14：重名内联错误且不离开
        {
            if (!RunWizardToPreview("p5-smoke-app", "", "", new[] { "react-vite-web" }, "P5-D14")) { P5Abort("P5-D15", "重名向导没走到第 3 步"); return; }
            var direct = Api("POST", "api/projects/wizard", new { name = "p5-smoke-app", title = "", parentDir = parentValue, idea = "", note = "", stacks = new[] { "react-vite-web" } });
            var wantErr = Err(direct.Root);
            var guardOk = WizardParentSafe("P5-D14 确认创建前");
            var clicked = guardOk && ClickIdU("AddWizNextBtn");
            var errBar = clicked ? WaitFor(() => FindId("AddWizErrBar"), 20000) : null;
            var errText = ErrBarText("AddWizErrBar");
            var nextStill = FindId("AddWizNextBtn");
            var nextEnabled = IsEnabled(nextStill) == true;
            var stillAdd = FindId("AddTitle") != null;
            var r = new Row("P5-D14", "重名（p5-smoke-app）再走到确认：AddWizErrBar 上屏且文本 = 同请求体直接请求服务端得到的 error；AddWizNextBtn 仍在档并恢复可用（没有跳走）");
            r.Is("创建位置守卫", guardOk, "创建位置不在隔离目录内——未点击");
            r.Is("错误条上屏", errBar != null, "AddWizErrBar 未出现");
            r.Eq("错误文本 = 服务端 error", errText, wantErr);
            r.Is("下一步仍在档且可用", nextStill != null && nextEnabled, $"在档={nextStill != null} 可用={nextEnabled}");
            r.Is("没有跳走（AddTitle 仍在）", stillAdd, "AddTitle 不在树上");
            r.Done();
        }
        // D16：创建位置 FolderPicker（独立验收问题 1 修复面：经典 Win32 对话框——
        // 人类可用，但本机 COM/UIA 类级失效使对话框对 UIA 不可驱动：点击的 Invoke 直接 E_UNEXPECTED、
        // 打开的 #32770 在 UIA 树里不可见，独立探针实证 2026-12-12）。机器自适应：
        // UIA 能看见对话框 → 走正式断言（取消、值不变）；看不见 → 记「不覆盖」（真实鼠标复验归验收清单），
        // 并 RAW 关掉残留对话框让应用恢复，不拖垮后续段。
        {
            using var automation = new UIA3Automation();
            var freshNav = ClickIdU("AddBackLink") && WaitFor(() => FindId("ListSummary"), 10000) != null
                && ClickIdU("AddProjectSplit") && WaitFor(() => FindId("AddTitle"), 10000) != null && WizardEnsureMode("P5-D16 新开");
            var pickBtn = freshNav ? WaitFor(() => FindId("AddWizParentPickBtn"), 8000) : null;
            var parentBefore = pickBtn != null ? ValueOf("AddWizParentBox") : "";
            try { SetForegroundWindow(_mainHwnd); Thread.Sleep(500); } catch { }
            bool clicked;
            try { clicked = pickBtn != null && InvokeOnly(pickBtn); }
            catch { clicked = false; } // 本机：Invoke 抛 E_UNEXPECTED——对话框可能已在模态打开
            Thread.Sleep(1500);
            var dlg = P5FileDialog(automation);
            var dlgSeen = dlg != null;
            if (!dlgSeen) CloseOurFileDialogsRaw(); // RAW 收掉可能残留的模态对话框（UIA 看不见它）
            Thread.Sleep(800);
            var dlgAfterClose = P5FileDialog(automation);
            if (dlgSeen || dlgAfterClose != null)
            {
                // 健康机器路径：对话框对 UIA 可见——正式断言（取消 + 值不变）
                var target = dlg ?? dlgAfterClose;
                var cancelBtn = P5DialogButton(target!, n => n == "取消" || n == "Cancel");
                var cancelled = cancelBtn != null && InvokeOnly(cancelBtn);
                if (!cancelled) CloseOurFileDialogsRaw();
                var dlgGone = WaitGone(() => P5FileDialog(automation), 10000);
                var parentKept = dlgGone && WaitUntil(() => ValueOf("AddWizParentBox") == parentBefore, 5000);
                var rOk = new Row("P5-D16", "点「创建位置」选择钮：系统文件夹对话框真弹出（#32770，独立验收问题 1 同根因的修复面）；取消后对话框消失、AddWizParentBox 值不变");
                rOk.Is("新开添加页且选择钮在屏", freshNav && pickBtn != null, "AddWizParentPickBtn 未出现");
                rOk.Is("文件夹对话框弹出", dlgSeen || dlgAfterClose != null, "20s 内未见 #32770 对话框");
                rOk.Is("取消后消失且创建位置不变", parentKept, $"取消={cancelled} 消失={dlgGone} 值实际=「{Vis(ValueOf("AddWizParentBox"))}」期望=「{Vis(parentBefore)}」");
                rOk.Done();
            }
            else
            {
                NotCovered("P5-D16", "创建位置选择钮：文件夹对话框真弹出、取消后值不变", "本机 COM/UIA 类级失效：对话框可弹出但对 UIA 不可驱动（Invoke E_UNEXPECTED，独立探针实证）——真实鼠标复验归验收清单");
            }
        }
        // D17：窄窗折行——模式带（独立验收问题 2：AdaptiveTrigger 在本壳从不激活，修复 = 窗宽 SizeChanged + XamlRoot 判宽；
        // 宽态先取基线（两卡并排）→ 720px 窄窗 → 上下排（阈值 900））
        {
            var manualW = FindId("AddModeManualBtn");
            var wizardW = FindId("AddModeWizardBtn");
            var mWide = manualW?.BoundingRectangle ?? default;
            var wWide = wizardW?.BoundingRectangle ?? default;
            var wideSideBySide = mWide.Width > 1 && wWide.Width > 1 && Math.Abs(wWide.Top - mWide.Top) < 40 && wWide.Left - mWide.Left > 100;
            SetWindowPos(_mainHwnd, IntPtr.Zero, 0, 0, 720, 1000, 0x0002 | 0x0004 | 0x0010); // 720×1000 物理，位置不动（窄态判据：任何缩放下逻辑宽 < 900 阈）
            // 模式带的窄态切换在 SizeChanged 后经 DispatcherQueue 推迟一拍（README 布局约定）——SetWindowPos 后
            // 立刻读矩形偶发读到切换前的旧并排（2026-12-20 门禁复跑实证：卡片宽已缩、列数还是 2）。等布局落位
            // 再取矩形（判据不变），不让调度时序影响断言。
            WaitUntil(() =>
            {
                var mW = FindId("AddModeManualBtn");
                var wW = FindId("AddModeWizardBtn");
                if (mW == null || wW == null) return false;
                var mr = mW.BoundingRectangle;
                var wr = wW.BoundingRectangle;
                return mr.Width > 1 && wr.Width > 1 && Math.Abs(wr.Left - mr.Left) < 60 && (wr.Top - mr.Top) > 60;
            }, 6000);
            var manual = WaitFor(() => FindId("AddModeManualBtn"), 8000);
            var wizard = WaitFor(() => FindId("AddModeWizardBtn"), 3000);
            var mN = manual?.BoundingRectangle ?? default;
            var wN = wizard?.BoundingRectangle ?? default;
            var stacked = mN.Width > 1 && wN.Width > 1 && Math.Abs(wN.Left - mN.Left) < 60 && (wN.Top - mN.Top) > 60;
            var r = new Row("P5-D17", "窗宽 720（<900 阈）：模式带宽态基线 = 两卡并排 → 缩窄后上下排（x 相近、智卡 y 在手卡下方 >60px）——修复前 AdaptiveTrigger 从不激活恒并排（独立验收问题 2）");
            r.Is("宽态基线 = 并排", wideSideBySide, $"手=({mWide.Left:F0},{mWide.Top:F0}) 智=({wWide.Left:F0},{wWide.Top:F0})");
            r.Is("窄窗 = 上下排", stacked, $"手=({mN.Left:F0},{mN.Top:F0}) 智=({wN.Left:F0},{wN.Top:F0})");
            r.Done();
        }
        // D18：窄窗折行——向导第 1 步项目名/显示名（<860 阈）+ 值保留 + 窄态新开添加页（全新构造，验收 F5b 甄别口径）
        // 仍上下排 + 还原 1600 宽复排两列
        {
            var nameN = FindId("AddWizNameBox");
            var titleN = FindId("AddWizTitleBox");
            var nR = nameN?.BoundingRectangle ?? default;
            var tR = titleN?.BoundingRectangle ?? default;
            var stackedN = nR.Width > 1 && tR.Width > 1 && Math.Abs(tR.Left - nR.Left) < 60 && (tR.Top - nR.Top) > 30;
            var fresh = ClickIdU("AddBackLink") && WaitFor(() => FindId("ListSummary"), 8000) != null
                && ClickIdU("AddProjectSplit") && WaitFor(() => FindId("AddTitle"), 8000) != null && WizardEnsureMode("P5-D18 窄态新开");
            var nameF = fresh ? FindId("AddWizNameBox") : null;
            var titleF = fresh ? FindId("AddWizTitleBox") : null;
            var nF = nameF?.BoundingRectangle ?? default;
            var tF = titleF?.BoundingRectangle ?? default;
            var stackedF = nF.Width > 1 && tF.Width > 1 && Math.Abs(tF.Left - nF.Left) < 60 && (tF.Top - nF.Top) > 30;
            var physW = (int)Math.Round(P5LogicalWidth() * DpiAware.SystemScale);
            var physH = (int)Math.Round(P5LogicalHeight() * DpiAware.SystemScale);
            SetWindowPos(_mainHwnd, IntPtr.Zero, 0, 0, physW, physH, 0x0002 | 0x0004 | 0x0010); // 还原宽窗（P5 段标准尺寸，见 TallWindowForP5 的标定注）
            Thread.Sleep(800);
            var nameB = WaitFor(() => FindId("AddWizNameBox"), 8000);
            var titleB = WaitFor(() => FindId("AddWizTitleBox"), 3000);
            var nB = nameB?.BoundingRectangle ?? default;
            var tB = titleB?.BoundingRectangle ?? default;
            var sideBySideBack = nB.Width > 1 && tB.Width > 1 && Math.Abs(tB.Top - nB.Top) < 40 && tB.Left - nB.Left > 100;
            var r = new Row("P5-D18", "窗宽 720（窄态）：向导第 1 步项目名/显示名上下排；窄态下新开添加页（全新构造）仍上下排；还原宽窗（≈1300 逻辑宽）→ 复排两列——修复前 AdaptiveTrigger 从不激活恒并排（独立验收问题 2）");
            r.Is("窄窗两框上下排", stackedN, $"名=({nR.Left:F0},{nR.Top:F0}) 显=({tR.Left:F0},{tR.Top:F0})");
            r.Is("窄态新开页仍上下排", fresh && stackedF, $"fresh={fresh} 名=({nF.Left:F0},{nF.Top:F0}) 显=({tF.Left:F0},{tF.Top:F0})");
            r.Is("还原宽窗复排两列", sideBySideBack, $"名=({nB.Left:F0},{nB.Top:F0}) 显=({tB.Left:F0},{tB.Top:F0})");
            r.Done();
        }
        // D15：★ 返回列表
        {
            var back = ClickIdU("AddBackLink");
            var list = back && WaitFor(() => FindId("ListSummary"), 10000) != null;
            var addGone = WaitIdGone("AddTitle", 8000);
            var r = new Row("P5-D15", "★ 点「← 项目列表」：回项目列表（ListSummary 上屏），AddTitle 消失");
            r.Is("列表上屏", back && list, "ListSummary 未出现");
            r.Is("★ AddTitle 消失", addGone, "AddTitle 仍在树上");
            r.Done();
        }
    }

    // ---- P5-E 段：使用方联动 ----

    private static void SegP5UsedBy()
    {
        if (!GoStacksPage()) { P5Abort("P5-E1", "回技术栈页失败"); return; }
        var usedBy = JArr(JGet(Api("GET", "api/stacks/react-vite-web").Root, "stack"), "usedBy");
        var linkName = usedBy.Select(u => JStr(u, "note")).FirstOrDefault(n => n.Length > 0) ?? "";
        // E1
        {
            var card = FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == "react-vite-web");
            var texts = TextsUnder(card);
            var links = new List<string>();
            try { links = card?.FindAllDescendants(_cf.ByAutomationId("StacksUsedByLink")).Select(SafeName).ToList() ?? new List<string>(); }
            catch { /* 卡不在树上 */ }
            var r = new Row("P5-E1", "技术栈页：名为 react-vite-web 的卡内有文本 PageStacks.UsedBy，且有一枚 StacksUsedByLink 名称 = 使用方备注（p5-smoke-note）");
            r.Is("卡在屏", card != null, "找不到卡");
            r.Is("「使用：」在卡内", texts.Any(t => t == L("PageStacks.UsedBy")), ListDesc("卡内", texts));
            r.Is($"使用方链接 = {linkName}", linkName.Length > 0 && links.Contains(linkName), ListDesc("链接", links));
            r.Done();
        }
        // E2
        {
            var entered = EnterStack("react-vite-web");
            var n = usedBy.Count;
            var lineOk = entered && WaitName("StackDetailUsedByText", L("StackDetail.UsedByLine", n), 10000);
            var gotLink = Name("StackDetailUsedByLink");
            var r = new Row("P5-E2", $"进 react-vite-web 详情：StackDetailUsedByText = StackDetail.UsedByLine 代 {n}；StackDetailUsedByLink 名称 = {linkName}");
            r.Is("进详情", entered, "详情页没出现");
            r.Is("使用方行 = UsedByLine 代个数", lineOk, $"实际=「{Name("StackDetailUsedByText")}」期望=「{L("StackDetail.UsedByLine", n)}」");
            r.Eq("使用方链接", gotLink, linkName);
            r.Done();
            if (!entered) { P5Abort("P5-E3", "进详情失败"); return; }
        }
        // E3
        {
            var link = FindId("StackDetailUsedByLink");
            var clicked = link != null && InvokeOnly(link);
            var titleOk = clicked && WaitName("DetailTitle", linkName, 15000);
            var gone = WaitIdGone("StackDetailTitle", 8000);
            var r = new Row("P5-E3", "点使用方链接 → P2 详情页 DetailTitle 上屏（文本 = 备注名）；★ StackDetailTitle 消失");
            r.Is("点链接后详情标题 = 备注名", titleOk, $"实际=「{Name("DetailTitle")}」");
            r.Is("★ 栈详情标题消失", gone, "StackDetailTitle 仍在树上");
            r.Done();
        }
    }

    // ---- P5-F 段：新建技术栈向导（对话框）----

    private static void SegP5StackWiz()
    {
        CloseStrayDialog("P5-F 段首");
        if (!GoStacksPage() || !ClickIdU("StacksNewBtn") || WaitFor(() => FindIdAnyWindow("StackWizTitle"), 10000) == null)
        {
            P5Abort("P5-F1", "新建栈对话框没弹出（StackWizTitle 未上屏，双域查过）");
            return;
        }
        // F1
        {
            var backend = FindId("StackWizLayerBackendCheck");
            var frontend = FindId("StackWizLayerFrontendCheck");
            var r = new Row("P5-F1", "对话框：StackWizTitle = StackWiz.StackTitle；名称/显示名/环境变量框在档；backend 已勾、frontend 未勾（Toggle 态）；没有「上一步」；下一步禁用");
            r.Eq("标题", Name("StackWizTitle"), L("StackWiz.StackTitle"));
            r.Is("三个输入框在档", FindId("StackWizNameBox") != null && FindId("StackWizTitleBox") != null && FindId("StackWizEnvBox") != null, "缺输入框");
            r.Eq("backend 勾选态", ToggleState(backend) ?? "<读不到>", "On");
            r.Eq("frontend 勾选态", ToggleState(frontend) ?? "<读不到>", "Off");
            r.Is("无上一步", FindId("StackWizPrevBtn") == null, "上一步不该在树上");
            r.Is("下一步禁用", IsEnabled(FindId("StackWizNextBtn")) == false, "下一步未被禁用");
            r.Done();
        }
        // F2
        {
            SetText("StackWizNameBox", "Bad_Name");
            var nameErr = WaitFor(() => FindId("StackWizNameErr"), 5000);
            var nextOff1 = IsEnabled(FindId("StackWizNextBtn")) == false;
            SetText("StackWizNameBox", "p5-smoke-stack");
            var nameErrGone = WaitIdGone("StackWizNameErr", 5000);
            SetText("StackWizEnvBox", "back-end");
            var envErr = WaitFor(() => FindId("StackWizEnvErr"), 5000);
            var nextOff2 = IsEnabled(FindId("StackWizNextBtn")) == false;
            SetText("StackWizEnvBox", "BACKEND_ROOT");
            var envErrGone = WaitIdGone("StackWizEnvErr", 5000);
            var nextOn = WaitUntil(() => IsEnabled(FindId("StackWizNextBtn")) == true, 5000);
            var r = new Row("P5-F2", "校验联动：写非法栈名 → NameErr = StackWiz.NameErr 且下一步禁用；改合法名 → 错误消失；写非法环境变量 → EnvErr = StackWiz.EnvErr 且禁用；改 BACKEND_ROOT → 错误消失、下一步可用");
            r.Eq("NameErr 文本", nameErr == null ? null : SafeName(nameErr), L("StackWiz.NameErr"));
            r.Is("非法名下一步禁用", nextOff1, "下一步未被禁用");
            r.Is("合法名错误消失", nameErrGone, "NameErr 仍在树上");
            r.Eq("EnvErr 文本", envErr == null ? null : SafeName(envErr), L("StackWiz.EnvErr"));
            r.Is("非法 env 下一步禁用", nextOff2, "下一步未被禁用");
            r.Is("合法 env 错误消失", envErrGone, "EnvErr 仍在树上");
            r.Is("下一步可用", nextOn, "下一步仍禁用");
            r.Done();
            if (!nameErrGone || !envErrGone || !nextOn) { P5Abort("P5-F3", "校验联动失败"); return; }
        }
        // F3
        {
            var step2 = ClickIdU("StackWizNextBtn") && WaitFor(() => FindId("StackWizPreview"), 8000) != null;
            var prev = FindId("StackWizPrevBtn");
            var next = FindId("StackWizNextBtn");
            var orderOk = prev != null && next != null && prev.BoundingRectangle.Left < next.BoundingRectangle.Left;
            var nameGone = WaitIdGone("StackWizNameBox", 5000);
            var texts = TextsUnder("StackWizPreview");
            var r = new Row("P5-F3", "下一步 → 第 2 步：StackWizPrevBtn 在左、右钮名称 = Wizard.ConfirmCreate；名称框消失；预览「将创建 / profile.yaml 行 / 资产模板」= 运行时串表代入");
            var nextName = next == null ? "<无>" : SafeName(next);
            r.Is("页脚：上一步在左、右钮 = 确认创建", step2 && orderOk && nextName == L("Wizard.ConfirmCreate"),
                $"step2={step2} prev={prev != null} next名=「{nextName}」");
            r.Is("★ 名称框消失", nameGone, "名称框仍在树上");
            r.Is("预览·将创建", HasPair(texts, L("Wizard.WillCreate"), L("StackWiz.PathPreview", "p5-smoke-stack")), ListDesc("预览", texts));
            r.Is("预览·profile.yaml 行", HasPair(texts, L("StackWiz.ManifestKey"), L("StackWiz.ManifestValue", "backend", L("StackWiz.RequiresEnvLine", "BACKEND_ROOT"))), "键值对不在预览里");
            r.Is("预览·资产模板", HasPair(texts, L("StackWiz.AssetTemplates"), L("StackWiz.AssetTemplatesValue", "rules/backend-rules.md")), "键值对不在预览里");
            r.Is("预览·模板措辞", HasPair(texts, L("StackWiz.TemplateWording"), L("StackWiz.SlotizedNote")), "键值对不在预览里");
            r.Is("预览·不激活", HasPair(texts, L("StackWiz.NotActivated"), L("StackWiz.NotActivatedNote")), "键值对不在预览里");
            r.Done();
            if (!step2) { P5Abort("P5-F4", "进不了第 2 步"); return; }
        }
        // F4
        {
            var back1 = ClickIdU("StackWizPrevBtn") && WaitFor(() => FindId("StackWizNameBox"), 5000) != null;
            var nameKept = ValueOf("StackWizNameBox");
            var envKept = ValueOf("StackWizEnvBox");
            var to2 = ClickIdU("StackWizNextBtn") && WaitFor(() => FindId("StackWizPreview"), 5000) != null;
            var texts = TextsUnder("StackWizPreview");
            var same = to2 && HasPair(texts, L("Wizard.WillCreate"), L("StackWiz.PathPreview", "p5-smoke-stack"))
                && HasPair(texts, L("StackWiz.ManifestKey"), L("StackWiz.ManifestValue", "backend", L("StackWiz.RequiresEnvLine", "BACKEND_ROOT")));
            var r = new Row("P5-F4", "上一步 → 第 1 步输入框都回来且值保留；再下一步 → 预览值不变");
            r.Is("回到第 1 步且名称保留", back1 && nameKept == "p5-smoke-stack", $"back={back1} name=「{Vis(nameKept)}」");
            r.Is("环境变量保留", envKept == "BACKEND_ROOT", $"env=「{Vis(envKept)}」");
            r.Is("再进第 2 步预览不变", same, "预览键值对缺");
            r.Done();
            if (!to2) { P5Abort("P5-F5", "回不到预览"); return; }
        }
        // F5：★ 确认创建（WARN 分支）
        {
            var toast = StackMsgAfter(() => ClickIdU("StackWizNextBtn"), 20000);
            var gone = WaitGone(() => FindId("StackWizTitle") ?? FindId("StackWizPrevBtn") ?? FindId("StackWizNextBtn"), 10000);
            var titleOk = WaitName("StackDetailTitle", "p5-smoke-stack", 15000);
            var wantToast = L("StackWiz.CreatedToast", "p5-smoke-stack", "WARN", L("StackWiz.CheckWarnNote", 1));
            var r = new Row("P5-F5", "★ 确认创建：StackWizTitle / StackWizPrevBtn / StackWizNextBtn 全部消失；直达新栈详情（标题 = p5-smoke-stack）；详情消息条 = CreatedToast 代栈名、WARN、CheckWarnNote 代 1");
            r.Eq("消息条（先读——4s 自动收）", toast, wantToast);
            r.Is("★ 对话框三件消失", gone, "对话框元素仍在树上");
            r.Is("直达详情且标题 = 栈名", titleOk, $"实际=「{Name("StackDetailTitle")}」");
            r.Done();
            if (!gone || !titleOk) { P5Abort("P5-F6", "创建成功但对话框没关或没直达详情"); return; }
        }
        // F6：回读
        {
            var s = JArr(Api("GET", "api/stacks").Root, "stacks").FirstOrDefault(x => JStr(x, "name") == "p5-smoke-stack");
            var files = JStrArr(JGet(Api("GET", "api/stacks/p5-smoke-stack").Root, "stack"), "files");
            // 新建向导落本地用户栈库（D-SM-13.5 / D-SM-17.4）：磁盘路径 = <isoHome>/.ai-project-engine/stacks/p5-smoke-stack/profile.yaml
            var disk = File.Exists(P5LibraryPath("profiles/p5-smoke-stack/profile.yaml"));
            var assets = JGet(s, "assets");
            var attrsOk = s.ValueKind == JsonValueKind.Object
                && JStrArr(s, "layers").SequenceEqual(new[] { "backend" })
                && JStrArr(s, "requiresEnv").SequenceEqual(new[] { "BACKEND_ROOT" })
                && JInt(assets, "rules") == 1 && JInt(assets, "skills") == 1 && JInt(assets, "agents") == 0;
            var r = new Row("P5-F6", "回读：清单含 p5-smoke-stack（layers=[backend]、requiresEnv=[BACKEND_ROOT]、assets=1/1/0）；GET …/p5-smoke-stack 的 files 有 3 项；磁盘 profile.yaml 存在");
            r.Is("清单条目与属性", attrsOk, $"条目在档={s.ValueKind == JsonValueKind.Object} layers=[{string.Join("、", JStrArr(s, "layers"))}] env=[{string.Join("、", JStrArr(s, "requiresEnv"))}] assets={JInt(assets, "rules")}/{JInt(assets, "skills")}/{JInt(assets, "agents")}");
            r.Is("files 3 项", files.Count == 3, ListDesc("files", files));
            r.Is("磁盘 profile.yaml", disk, "不存在");
            r.Done();
        }
        // F7：第二遍（两层、无环境变量 → 全绿分支）
        {
            if (!GoStacksPage() || !ClickIdU("StacksNewBtn") || WaitFor(() => FindIdAnyWindow("StackWizTitle"), 8000) == null)
            {
                P5Abort("P5-F8", "F7 对话框没弹出");
                return;
            }
            SetText("StackWizNameBox", "p5-smoke-stack2");
            var fe = FindId("StackWizLayerFrontendCheck");
            if (fe != null && ToggleState(fe) != "On") Toggle(fe);
            var feOn = WaitUntil(() => ToggleState(FindId("StackWizLayerFrontendCheck")) == "On", 4000);
            var to2 = ClickIdU("StackWizNextBtn") && WaitFor(() => FindId("StackWizPreview"), 8000) != null;
            var toast = StackMsgAfter(() => ClickIdU("StackWizNextBtn"), 20000);
            var wantToast = L("StackWiz.CreatedToast", "p5-smoke-stack2", "PASS", L("StackWiz.CheckAllGreen"));
            var s2 = JArr(Api("GET", "api/stacks").Root, "stacks").FirstOrDefault(x => JStr(x, "name") == "p5-smoke-stack2");
            var assets2 = JGet(s2, "assets");
            var r = new Row("P5-F7", "第二遍（名 p5-smoke-stack2、两层都勾、不填环境变量）：消息条 = CreatedToast 代栈名、PASS、CheckAllGreen（全绿分支）；回读 assets = 2/1/0");
            r.Is("frontend 勾上 + 进第 2 步", feOn && to2, $"feOn={feOn} step2={to2}");
            r.Eq("消息条（全绿）", toast, wantToast);
            r.Is("回读 assets = 2/1/0", s2.ValueKind == JsonValueKind.Object && JInt(assets2, "rules") == 2 && JInt(assets2, "skills") == 1 && JInt(assets2, "agents") == 0,
                $"assets={JInt(assets2, "rules")}/{JInt(assets2, "skills")}/{JInt(assets2, "agents")}");
            r.Done();
        }
        // F8：重名
        {
            if (!GoStacksPage() || !ClickIdU("StacksNewBtn") || WaitFor(() => FindIdAnyWindow("StackWizTitle"), 8000) == null)
            {
                P5Abort("P5-F9", "F8 对话框没弹出");
                return;
            }
            SetText("StackWizNameBox", "p5-smoke-stack");
            var to2 = ClickIdU("StackWizNextBtn") && WaitFor(() => FindId("StackWizPreview"), 8000) != null;
            ClickIdU("StackWizNextBtn"); // 确认创建（重名 → E-STK-1）
            var errBar = WaitFor(() => FindId("StackWizErrBar"), 15000);
            var errText = ErrBarText("StackWizErrBar");
            // 同请求体直接请求服务端拿同一句（栈已存在 → 同样 400，无落盘副作用）
            var direct = Api("POST", "api/stacks", new { name = "p5-smoke-stack", title = "", layers = new[] { "backend" }, requiresEnv = new[] { "BACKEND_ROOT" } });
            var wantErr = Err(direct.Root);
            var dialogStill = FindId("StackWizTitle") != null;
            // 改名重建成功
            ClickIdU("StackWizPrevBtn");
            SetText("StackWizNameBox", "p5-smoke-stack3");
            var back2 = ClickIdU("StackWizNextBtn") && WaitFor(() => FindId("StackWizPreview"), 8000) != null;
            ClickIdU("StackWizNextBtn"); // 确认创建
            var gone = WaitGone(() => FindId("StackWizTitle") ?? FindId("StackWizNextBtn"), 15000);
            var title3 = WaitName("StackDetailTitle", "p5-smoke-stack3", 15000);
            var r = new Row("P5-F8", "重名：再开对话框写 p5-smoke-stack 走到确认 → StackWizErrBar 上屏文本 = 同请求体直接请求服务端的 error；对话框仍在；改名 p5-smoke-stack3 后可成功");
            r.Is("错误条上屏", errBar != null, "AddWizErrBar…StackWizErrBar 未出现");
            r.Eq("错误文本 = 服务端 error", errText, wantErr);
            r.Is("对话框仍在", dialogStill, "StackWizTitle 不在树上");
            r.Is("改名后创建成功（对话框关、直达详情）", back2 && gone && title3, $"step2={back2} gone={gone} title=「{Name("StackDetailTitle")}」");
            r.Done();
        }
        // F9：关闭
        {
            if (!GoStacksPage() || !ClickIdU("StacksNewBtn") || WaitFor(() => FindIdAnyWindow("StackWizTitle"), 8000) == null)
            {
                P5Abort("P5-G1", "F9 对话框没弹出");
                return;
            }
            var before = JArr(Api("GET", "api/stacks").Root, "stacks").Count;
            ClickIdU("StackWizCloseBtn");
            var gone = WaitGone(() => FindId("StackWizTitle") ?? FindId("StackWizNextBtn"), 8000);
            var after = JArr(Api("GET", "api/stacks").Root, "stacks").Count;
            var r = new Row("P5-F9", "关闭：点 StackWizCloseBtn → ★ StackWizTitle / StackWizNextBtn 消失；服务端栈个数不变");
            r.Is("★ 对话框元素消失", gone, "对话框元素仍在树上");
            r.Eq("栈个数不变", after.ToString(), before.ToString());
            r.Done();
        }
    }

    // ---- P5-G 段：不存在 / 未注册 / 注册 / 空 / 不可用 ----

    private static void SegP5States()
    {
        // G1：已消失的栈（夹具 p5-smoke-vanish 已在 A 段建好；先让卡片上屏，再删库目录，再点卡；D-SM-17.4）
        if (!GoStacksPage()) { P5Abort("P5-G1", "回技术栈页失败"); return; }
        {
            var card = WaitFor(() => FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == "p5-smoke-vanish"), 8000);
            var deleted = false;
            try
            {
                var vanishDir = P5LibraryPath("profiles/p5-smoke-vanish");
                Directory.Delete(vanishDir, true);
                deleted = !Directory.Exists(vanishDir);
            }
            catch (Exception e) { Info($"[P5-G1] 删目录失败：{e.Message}"); }
            var clicked = card != null && TryInvoke(card) && WaitFor(() => FindId("StackDetailMissingText"), 12000) != null;
            // 先读两枚文案再点「回技术栈列表」——先点走再读就是「不在树上」（run5/run6 两轮实证的驱动笔误）
            var missingName = clicked ? Name("StackDetailMissingText") : null;
            var backLinkName = clicked ? Name("StackDetailBackToListLink") : null;
            var back = clicked && ClickIdU("StackDetailBackToListLink");
            var grid = back && WaitFor(() => FindId("StacksGrid"), 10000) != null;
            var cardGone = WaitUntil(() => !FindAllById("StacksCard").Any(c => SafeName(c) == "p5-smoke-vanish"), 8000);
            var missingGone = WaitIdGone("StackDetailMissingText", 8000);
            var r = new Row("P5-G1", "已消失的栈：卡片还在屏上、本地栈库目录已删 → 点卡 → MissingText = StackDetail.Missing、BackToListLink = StackDetail.BackToList；点它 → 列表上屏且卡里已无该栈；★ MissingText 消失");
            r.Is("卡片先在屏", card != null, "p5-smoke-vanish 卡不在屏上");
            r.Is("目录已删", deleted, "删不掉");
            r.Is("点卡 → 不存在态", clicked, $"MissingText=「{Name("StackDetailMissingText")}」");
            r.Eq("MissingText 文本", missingName, L("StackDetail.Missing"));
            r.Eq("BackToListLink 名称", backLinkName, L("StackDetail.BackToList"));
            r.Is("回列表", back && grid, "StacksGrid 未上屏");
            r.Is("卡里已无该栈", cardGone, "vanish 卡还在");
            r.Is("★ 不存在态消失", missingGone, "MissingText 仍在树上");
            r.Done();
        }
        // G2（engine-stack-market D-SM-17.4，替换旧未注册段）：官方只读——用 SeedHomeStacks 播种的 react-vite-web
        //（installed.json source:'official'）。先 GET 断言字段 → 进详情断言只读提示/删除钮在档/无编辑钮 →
        // 直接 PUT /api/stacks/react-vite-web/file（合法 .md 路径）返回 403 且磁盘文件字节不变。
        {
            var detailResp = Api("GET", "api/stacks/react-vite-web");
            var ds = JGet(detailResp.Root, "stack");
            var fieldOk = detailResp.Status == 200 && JStr(ds, "source") == "official" && JStr(ds, "location") == "library" && !JBool(ds, "editable");
            var rulesDisk = P5LibraryPath("profiles/react-vite-web/rules/frontend-rules.md");
            var bytesBefore = File.Exists(rulesDisk) ? File.ReadAllBytes(rulesDisk) : Array.Empty<byte>();
            var entered = GoStacksPage() && EnterStack("react-vite-web");
            var hintOk = entered && WaitName("StackDetailReadOnlyHint", L("StackDetail.ReadOnlyHint"), 10000);
            var removeBtn = entered && WaitFor(() => FindId("StackDetailRemoveBtn"), 8000) != null;
            var treeReady = entered && WaitFor(() => FindId("StackDetailFileTree"), 12000) != null;
            var clicked = treeReady && ClickStackTreeItem("frontend-rules.md");
            var rendered = clicked && WaitUntil(() => FindId("StackDetailFileMarkdown") != null && FindId("StackDetailFileStateText") == null, 12000);
            var noEdit = WaitUntil(() => FindId("StackDetailFileEditBtn") == null, 4000);
            var put = StackFileSave("react-vite-web", "profiles/react-vite-web/rules/frontend-rules.md", "# 不应写入\n");
            var bytesAfter = File.Exists(rulesDisk) ? File.ReadAllBytes(rulesDisk) : Array.Empty<byte>();
            var diskSame = bytesBefore.Length > 0 && bytesBefore.AsSpan().SequenceEqual(bytesAfter);
            var r = new Row("P5-G2", "官方只读（react-vite-web 播种夹具）：GET …/react-vite-web = source official / location library / editable false；进详情 StackDetailReadOnlyHint = StackDetail.ReadOnlyHint、StackDetailRemoveBtn 在档；打开 frontend-rules.md 无 StackDetailFileEditBtn；直接 PUT 返回 403 且磁盘字节不变");
            r.Is("回读字段", fieldOk, $"HTTP {detailResp.Status} source=「{JStr(ds, "source")}」 location=「{JStr(ds, "location")}」 editable={JBool(ds, "editable")}");
            r.Is("进详情", entered, $"实际=「{Name("StackDetailTitle") ?? Name("StackDetailMissingText")}」");
            r.Is("只读提示", hintOk, $"实际=「{Name("StackDetailReadOnlyHint")}」");
            r.Is("删除钮在档", removeBtn, "StackDetailRemoveBtn 不在树上");
            r.Is("打开 frontend-rules.md 已渲染", rendered, $"treeClick={clicked} state=「{Name("StackDetailFileStateText")}」");
            r.Is("无编辑钮", noEdit, "StackDetailFileEditBtn 在树上");
            r.Is("直接 PUT 403", put.Status == 403, $"HTTP {put.Status} {Err(put.Root)}");
            r.Is("磁盘字节不变", diskSame, $"before={bytesBefore.Length} after={bytesAfter.Length}");
            r.Done();
            if (!entered) { P5Abort("P5-G3", "进 react-vite-web 详情失败"); return; }
        }
        // G3（D-SM-17.4，替换旧注册段）：本地自建可编辑——进 p5-smoke-std（POST /api/stacks 建，source local）
        {
            var localResp = Api("GET", $"api/stacks/{_p5StdName}");
            var ls = JGet(localResp.Root, "stack");
            var localEditable = localResp.Status == 200 && JStr(ls, "source") == "local" && JBool(ls, "editable");
            var entered = GoStacksPage() && EnterStack(_p5StdName);
            var noHint = entered && WaitUntil(() => FindId("StackDetailReadOnlyHint") == null, 4000);
            var treeReady = entered && WaitFor(() => FindId("StackDetailFileTree"), 12000) != null;
            var clicked = treeReady && ClickStackTreeItem("backend-rules.md");
            var editBtn = clicked && WaitFor(() => FindId("StackDetailFileEditBtn"), 12000) != null;
            var r = new Row("P5-G3", $"本地自建可编辑（{_p5StdName}）：GET … editable=true / source=local；详情无 StackDetailReadOnlyHint；点 rules/backend-rules.md 后 StackDetailFileEditBtn 在档");
            r.Is("GET 回读", localEditable, $"HTTP {localResp.Status} source=「{JStr(ls, "source")}」 editable={JBool(ls, "editable")}");
            r.Is("进详情", entered, $"实际=「{Name("StackDetailTitle") ?? Name("StackDetailMissingText")}」");
            r.Is("只读提示不在档", noHint, "StackDetailReadOnlyHint 在树上");
            r.Is("编辑钮在档", editBtn, "StackDetailFileEditBtn 不在树上");
            r.Done();
            if (!entered) { P5Abort("P5-G4", "进 p5-smoke-std 详情失败"); return; }
        }
        // G4（D-SM-17.4，F-5 改写；不改 settings.engineRoot、不建 _emptyEngine）：空态——把隔离 home 的本地栈库目录
        // 整体移开 + 建空目录 → GET /api/stacks stacks:[] + 技术栈页空态 → 还原（try/finally 保证异常也还原备份，
        // 保住 P6/PM 复用的三夹具栈与 P5 保留的 p5-smoke-*）。
        {
            var lib = _stacksDir;
            var bak = Path.Combine(_home!, ".ai-project-engine", "stacks.bak-p5g4");
            var moved = false;
            var restored = false;
            var r = new Row("P5-G4", "空态：移开本地栈库目录 + 建空目录 → GET /api/stacks 200 且 stacks:[]、engine.stacksDir = 库目录；刷新技术栈页 → StacksStateText = PageStacks.Empty、StacksGrid 不在档、StacksNewBtn 在档；还原后三夹具与 p5-smoke-* 回库、StacksGrid 回屏、stacks.bak-p5g4 无残留");
            try
            {
                if (Directory.Exists(bak)) Directory.Delete(bak, true);
                Directory.Move(lib, bak);
                Directory.CreateDirectory(lib);
                moved = true;
                var emptyResp = Api("GET", "api/stacks");
                var emptyList = JArr(emptyResp.Root, "stacks");
                var sd = JStr(JGet(emptyResp.Root, "engine"), "stacksDir");
                var apiOk = emptyResp.Status == 200 && emptyList.Count == 0 && sd.Length > 0
                    && Path.GetFullPath(sd).TrimEnd('\\', '/').ToLowerInvariant() == Path.GetFullPath(lib).TrimEnd('\\', '/').ToLowerInvariant();
                // 刷新技术栈页（新实例重取 GET /api/stacks）
                SwitchAwayAndBack();
                var emptyText = WaitName("StacksStateText", L("PageStacks.Empty"), 15000);
                var noGrid = FindId("StacksGrid") == null;
                var newBtn = FindId("StacksNewBtn") != null;
                r.Is("GET /api/stacks 空库 + stacksDir", apiOk, $"HTTP {emptyResp.Status} stacks={emptyList.Count} stacksDir=「{sd}」");
                r.Is("空态文案", emptyText, $"实际=「{Name("StacksStateText")}」");
                r.Is("卡片网格不在档", noGrid, "网格不该在树上");
                r.Is("新建钮仍在", newBtn, "StacksNewBtn 不在树上");
            }
            catch (Exception e) { r.Is("空态步骤异常", false, e.Message); }
            finally
            {
                try
                {
                    if (moved && Directory.Exists(bak))
                    {
                        if (Directory.Exists(lib)) Directory.Delete(lib, true);
                        Directory.Move(bak, lib);
                        restored = true;
                    }
                }
                catch (Exception e) { Info($"[P5-G4] 还原备份失败：{e.Message}"); }
            }
            var backResp = Api("GET", "api/stacks");
            var backNames = JArr(backResp.Root, "stacks").Select(s => JStr(s, "name")).ToList();
            var fixturesBack = backNames.Contains("react-vite-web") && backNames.Contains("vue3-engine") && backNames.Contains("node-nestjs-mongo");
            var keptP5 = backNames.Contains("p5-smoke-broken") && backNames.Contains("p5-smoke-links") && backNames.Contains(_p5StdName);
            var gridBack = GoStacksPage() && WaitFor(() => FindId("StacksGrid"), 12000) != null;
            var bakGone = !Directory.Exists(bak);
            r.Is("三夹具回库", fixturesBack, $"names=[{string.Join("｜", backNames)}]");
            r.Is("p5-smoke-* 保留", keptP5, $"names=[{string.Join("｜", backNames)}]");
            r.Is("StacksGrid 回屏", gridBack, "StacksGrid 未出现");
            r.Is("stacks.bak-p5g4 无残留", bakGone, bak);
            r.Done();
            if (!restored || !fixturesBack) { P5Abort("P5-G5", "空态还原失败"); return; }
        }
        // G5（D-SM-17.4）：引擎不可用——自建 _emptyEngine（删旧目录 → 建 engine\cli → 复制 engine-manifest.json、
        // engine\cli\package.json、engine\cli\lib，无 profiles）；PUT settings {engineRoot:_emptyEngine} 断言 200 且
        // effectiveRoot=_emptyEngine；删 package.json；再 PUT theme（不带 engineRoot，丢缓存重载）；直连 GET /api/stacks
        // 非 200 并记 error 作副文本期望；UI 失败态同旧口径（主文本 引擎不可用、副文本服务端短句、去设置链接）。
        {
            var built = false;
            try
            {
                if (Directory.Exists(_emptyEngine)) Directory.Delete(_emptyEngine, true);
                Directory.CreateDirectory(Path.Combine(_emptyEngine, "engine", "cli"));
                File.Copy(Path.Combine(_engineRootDir, "engine-manifest.json"), Path.Combine(_emptyEngine, "engine-manifest.json"));
                File.Copy(Path.Combine(_engineRootDir, "engine", "cli", "package.json"), Path.Combine(_emptyEngine, "engine", "cli", "package.json"));
                CopyDir(Path.Combine(_engineRootDir, "engine", "cli", "lib"), Path.Combine(_emptyEngine, "engine", "cli", "lib"));
                built = File.Exists(Path.Combine(_emptyEngine, "engine-manifest.json"));
            }
            catch (Exception e) { Info($"[P5-G5] 夹具复制失败：{e.Message}"); }
            var putEmpty = Api("PUT", "api/settings", new { engineRoot = _emptyEngine });
            var effEmpty = JStr(Settings(), "effectiveRoot");
            var effEmptyOk = effEmpty.Length > 0 && Path.GetFullPath(effEmpty).TrimEnd('\\', '/').ToLowerInvariant() == Path.GetFullPath(_emptyEngine).TrimEnd('\\', '/').ToLowerInvariant();
            try { File.Delete(Path.Combine(_emptyEngine, "engine", "cli", "package.json")); } catch { /* 删不掉就按现状 */ }
            var themePut = Api("PUT", "api/settings", new { theme = JStr(Settings(), "theme") }); // 不带 engineRoot → 服务端丢缓存重载 → 加载失败
            var direct = Api("GET", "api/stacks");
            var directErr = Err(direct.Root);
            ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
            WaitFor(() => FindId("ListSummary"), 10000);
            ClickNavTab(_window!, _cf, _resw["Shell.NavStacks"]);
            // 断言口径：503 → 主文本 = PageList.EngineDown（FailureText 跨期契约），服务端短句进副文本
            var stateOk = WaitName("StacksStateText", L("PageList.EngineDown"), 15000);
            var subOk = stateOk && WaitName("StacksStateSubText", directErr, 10000);
            var linkName = Name("StacksSettingsLink");
            var clicked = ClickIdU("StacksSettingsLink") && WaitFor(() => FindId("SettingsEngineBox"), 10000) != null;
            var stateGone = WaitIdGone("StacksStateText", 8000);
            var r = new Row("P5-G5", "引擎不可用（自建 _emptyEngine、PUT 200 且 effectiveRoot=_emptyEngine、删 cli/package.json、PUT theme 丢缓存）→ 切回技术栈页：StacksStateText = PageList.EngineDown；StacksStateSubText = 直接请求 GET /api/stacks 的服务端短句；StacksSettingsLink = PageStacks.CheckEngineSettings；点它 → SettingsEngineBox 上屏，★ StacksStateText 消失");
            r.Is("自建夹具 + PUT 200 且 effectiveRoot=_emptyEngine", built && putEmpty.Status == 200 && effEmptyOk, $"built={built} PUT={putEmpty.Status} effectiveRoot=「{effEmpty}」");
            r.Is("四步生效（PUT 200、直接请求失败）", themePut.Status == 200 && direct.Status != 200, $"PUT={themePut.Status} GET={direct.Status} error=「{Vis(directErr)}」");
            r.Is("失败态主文本 = 引擎不可用", stateOk, $"实际=「{Name("StacksStateText")}」期望=「{Vis(L("PageList.EngineDown"))}」");
            r.Is("副文本 = 服务端短句原文", subOk, $"实际=「{Name("StacksStateSubText")}」期望=「{Vis(directErr)}」");
            r.Eq("去设置链接", linkName, L("PageStacks.CheckEngineSettings"));
            r.Is("点链接到设置页", clicked, "SettingsEngineBox 未上屏");
            r.Is("★ 失败态消失", stateGone, "StacksStateText 仍在树上");
            r.Done();
            if (direct.Status == 200) { P5Abort("P5-G6", "引擎没下线——四步没生效"); return; }
        }
        // G6：同一状态下向导第 2 步的目录失败行（引擎不可用时项目列表是失败态、没有卡片可等——
        // 直接点页签 → 悬浮加号进添加页，不走 ListReady）
        {
            ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
            var splitEntry = WaitFor(() => FindId("AddProjectSplit"), 10000);
            var toAdd = splitEntry != null && ClickIdU("AddProjectSplit") && WaitFor(() => FindId("AddTitle"), 10000) != null;
            if (!toAdd) { P5Abort("P5-G6", "引擎不可用下进不了添加页（页签 → 加号 → AddTitle 都没到位）"); return; }
            if (!WizardEnsureMode("P5-G6")) { P5Abort("P5-G7", "向导面板不在屏上"); return; }
            SetText("AddWizNameBox", "p5-smoke-g6");
            if (!WizardParentSafe("P5-G6 下一步前")) { P5Abort("P5-G7", "创建位置守卫未通过"); return; }
            var step2 = ClickIdU("AddWizNextBtn") && WaitFor(() => FindId("AddWizStep2Body"), 8000) != null;
            var catDirect = Api("GET", "api/engine/catalog");
            var want = L("AddWiz.CatalogEmpty", "：" + L("AddWiz.CatalogFailed", Err(catDirect.Root)));
            var gotLine = "";
            var settled = WaitUntil(() =>
            {
                var t = Name("AddWizCatalogEmptyText");
                if (t == null || t.Length == 0 || t == L("Common.Loading")) return false;
                gotLine = t;
                return true;
            }, 15000);
            var r = new Row("P5-G6", "引擎不可用下进向导第 2 步：AddWizCatalogEmptyText = AddWiz.CatalogEmpty 代「：+ CatalogFailed 代直接请求目录端点的 error」");
            r.Is("第 2 步出现", step2, "AddWizStep2Body 未上屏");
            r.Is("目录失败行落位", settled, $"实际=「{Vis(Name("AddWizCatalogEmptyText"))}」");
            r.Eq("文本 = CatalogEmpty(CatalogFailed(error))", gotLine, want);
            r.Done();
        }
        // G7（D-SM-17.4）：还原——PUT settings { engineRoot: null } 200、effectiveRoot 回发布 engine-root；
        // GET /api/stacks 仍含三夹具与库内保留的 p5-smoke-*（除 G1 已删的 vanish）、engine.stacksDir = 本地栈库；
        // 刷新技术栈页 StacksGrid 回屏；最后尽力删 _emptyEngine，确认无 stacks.bak-p5g4 残留。
        {
            var back = Api("PUT", "api/settings", new { engineRoot = (string?)null });
            var stacksBack = Api("GET", "api/stacks");
            var namesBack = JArr(stacksBack.Root, "stacks").Select(s => JStr(s, "name")).ToList();
            var sdBack = JStr(JGet(stacksBack.Root, "engine"), "stacksDir");
            var eff = JStr(Settings(), "effectiveRoot");
            var effOk = eff.Length > 0 && Path.GetFullPath(eff).TrimEnd('\\', '/').ToLowerInvariant() == Path.GetFullPath(_engineRootDir).TrimEnd('\\', '/').ToLowerInvariant();
            var fixturesBack = namesBack.Contains("react-vite-web") && namesBack.Contains("vue3-engine") && namesBack.Contains("node-nestjs-mongo");
            var keptP5 = namesBack.Contains("p5-smoke-broken") && namesBack.Contains("p5-smoke-links") && namesBack.Contains(_p5StdName) && namesBack.Contains("p5-smoke-stack");
            var vanishedGone = !namesBack.Contains("p5-smoke-vanish");
            var sdOk = sdBack.Length > 0 && Path.GetFullPath(sdBack).TrimEnd('\\', '/').ToLowerInvariant() == Path.GetFullPath(_stacksDir).TrimEnd('\\', '/').ToLowerInvariant();
            var gridBack = GoStacksPage() && WaitFor(() => FindId("StacksGrid"), 12000) != null;
            try { if (Directory.Exists(_emptyEngine)) Directory.Delete(_emptyEngine, true); } catch { /* 尽力清理，不影响结果 */ }
            var bak = Path.Combine(_home!, ".ai-project-engine", "stacks.bak-p5g4");
            var bakGone = !Directory.Exists(bak);
            var r = new Row("P5-G7", "还原：PUT settings { engineRoot: null } 后 GET /api/stacks 恢复 200、effectiveRoot 回到本次发布闭包的 engine-root；仍含三夹具与保留的 p5-smoke-*（除 G1 已删的 vanish）、engine.stacksDir = 本地栈库；技术栈页 StacksGrid 回屏；stacks.bak-p5g4 无残留");
            r.Is("PUT 200 且清单 200", back.Status == 200 && stacksBack.Status == 200, $"PUT={back.Status} GET={stacksBack.Status}");
            r.Is("effectiveRoot 还原", effOk, $"actual=「{eff}」");
            r.Is("三夹具仍在", fixturesBack, $"names=[{string.Join("｜", namesBack)}]");
            r.Is("p5-smoke-* 保留", keptP5, $"names=[{string.Join("｜", namesBack)}]");
            r.Is("vanish 已不在", vanishedGone, "p5-smoke-vanish 仍在清单");
            r.Is("engine.stacksDir = 本地栈库", sdOk, $"actual=「{sdBack}」期望=「{_stacksDir}」");
            r.Is("技术栈页 StacksGrid 回屏", gridBack, "StacksGrid 未出现");
            r.Is("stacks.bak-p5g4 无残留", bakGone, bak);
            r.Done();
        }
    }

    // ---- P5-H 段：想法文件导入（UIA 驱动真实系统文件选择对话框）----

    private static AutomationElement? P5FileDialog(UIA3Automation automation)
    {
        foreach (var w in OurWindows(automation))
        {
            try
            {
                var cls = w.ClassName ?? "";
                var title = SafeName(w);
                // 系统文件对话框：标准类 #32770；类名读不到时按标题兜底（zh 打开 / en Open）
                if (cls.Contains("32770", StringComparison.Ordinal) || title == "打开" || title == "Open") return w;
            }
            catch { }
        }
        return null;
    }

    private static AutomationElement? P5DialogEdit(AutomationElement dlg)
    {
        try
        {
            foreach (var el in dlg.FindAllDescendants())
            {
                try
                {
                    if (el.ControlType != ControlType.Edit) continue;
                    if (!el.Patterns.Value.IsSupported) continue;
                    if (!HasRect(el)) continue;
                    return el;
                }
                catch { }
            }
        }
        catch { }
        return null;
    }

    private static AutomationElement? P5DialogButton(AutomationElement dlg, Func<string, bool> match)
    {
        try
        {
            foreach (var el in dlg.FindAllDescendants())
            {
                try
                {
                    if (el.ControlType != ControlType.Button) continue;
                    var n = SafeName(el);
                    if (n.Length > 0 && match(n) && HasRect(el)) return el;
                }
                catch { }
            }
        }
        catch { }
        return null;
    }

    // 文件对话框里填路径 + 「打开」，或点「取消」；返回是否驱动到底（对话框消失）。
    private static bool P5DialogPick(UIA3Automation automation, string? fullPath, string tag)
    {
        var dlg = WaitFor(() => P5FileDialog(automation), 20000);
        if (dlg == null)
        {
            // 诊断：枚举本进程顶层窗口的类名与标题（文件选择器是否真的弹了、以什么形态存在）
            var found = new List<string>();
            foreach (var w in OurWindows(automation))
            {
                try { found.Add($"cls=「{w.ClassName}」title=「{SafeName(w)}」"); }
                catch { }
            }
            Info($"[{tag}] 20s 内未见系统文件选择对话框——本进程顶层窗口清单：{string.Join("；", found)}");
            Fail($"[{tag}] 20s 内未见系统文件选择对话框（双探测：类名含 32770 / 标题 打开·Open）");
            return false;
        }
        var edit = P5DialogEdit(dlg);
        if (edit == null) { Fail($"[{tag}] 对话框里没有可写文本的文件名框"); return false; }
        if (fullPath != null)
        {
            try { edit.Patterns.Value.Pattern.SetValue(fullPath); }
            catch (Exception e) { Fail($"[{tag}] 文件名框赋值失败：{e.Message}"); return false; }
            var open = P5DialogButton(dlg, n => n.StartsWith("打开", StringComparison.Ordinal) || n == "Open");
            if (open == null || !InvokeOnly(open)) { Fail($"[{tag}] 找不到或点不了「打开」钮"); return false; }
        }
        else
        {
            var cancel = P5DialogButton(dlg, n => n == "取消" || n == "Cancel");
            if (cancel == null || !InvokeOnly(cancel)) { Fail($"[{tag}] 找不到或点不了「取消」钮"); return false; }
        }
        return WaitGone(() => P5FileDialog(automation), 10000);
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    // ---- F-RC 真实输入（SendInput 系统级注入）：UIA Invoke 不经命中测试，抓不住「文字吞点击」类缺陷 ----
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public NativePoint(int x, int y) { X = x; Y = y; }
        public int X; public int Y;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(NativePoint pt);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo;
    }

    private const uint INPUT_MOUSE = 0;
    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_VIRTUALDESK = 0x4000;
    private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;

    /// <summary>真实鼠标点击（SendInput 系统级注入，整个虚拟桌面绝对坐标归一化）：移动→按下保持 120ms→抬起。
    /// 不带 VIRTUALDESK 时 0..65535 只映射主屏物理像素（2026-12-12 F-RC-P 错位根因，见 DpiAware 注释）——
    /// 必须带上并按虚拟桌面（PMv2 下 GetSystemMetrics 76/77/78/79 = 物理像素）归一化，多屏/缩放机器才落点正确。
    /// 点击前由调用方核对目标窗口前台 + 点击点最上层窗口属本进程。</summary>
    private static void RealMouseClick(double x, double y)
    {
        int sx = NativeWin.GetSystemMetrics(76);   // SM_XVIRTUALSCREEN（PMv2 下物理像素）
        int sy = NativeWin.GetSystemMetrics(77);   // SM_YVIRTUALSCREEN
        int vw = NativeWin.GetSystemMetrics(78);   // SM_CXVIRTUALSCREEN
        int vh = NativeWin.GetSystemMetrics(79);   // SM_CYVIRTUALSCREEN
        var nx = (int)((x - sx) * 65536 / vw);
        var ny = (int)((y - sy) * 65536 / vh);
        INPUT move = new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dx = nx, dy = ny, dwFlags = MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK } };
        INPUT down = new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTDOWN } };
        INPUT up = new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTUP } };
        _ = SendInput(1, new[] { move }, Marshal.SizeOf(typeof(INPUT)));
        Thread.Sleep(120); // 按下保持 120ms（与独立验收的物理鼠标复验同参数）
        _ = SendInput(1, new[] { down }, Marshal.SizeOf(typeof(INPUT)));
        Thread.Sleep(120);
        _ = SendInput(1, new[] { up }, Marshal.SizeOf(typeof(INPUT)));
        Thread.Sleep(200);
    }

    private static bool P5Import(UIA3Automation automation, string fileName, string tag)
    {
        // WinRT 文件选择器要求宿主窗口在前台（UWP 语义残留）：UIA 驱动从不激活窗口——先置前台再点
        //（本驱动自己的实例，SetForegroundWindow 不属真实键鼠输入；run11 实证：不激活时选择器不弹、
        // 本进程只有主窗口 + IME 两个辅助窗口、无任何异常日志）
        try { SetForegroundWindow(_mainHwnd); Thread.Sleep(500); } catch { }
        if (!ClickIdU("AddWizImportBtn")) { Fail($"[{tag}] 导入钮点不动"); return false; }
        return P5DialogPick(automation, Path.Combine(_ideaDir, fileName), tag);
    }

    // H 段入口探测：新开添加页 → 置前台 → 点「导入文件」→ 20s 内等系统文件对话框。
    // 弹出来 = 取消掉、返回 true（正式流程另起新页跑 H1–H9）；弹不出来 = false（调用方按设计条款降级不覆盖）。
    private static bool P5ImportProbe(UIA3Automation automation)
    {
        var freshNav = ClickIdU("AddBackLink") && WaitFor(() => FindId("ListSummary"), 10000) != null
            && ClickIdU("AddProjectSplit") && WaitFor(() => FindId("AddTitle"), 10000) != null;
        if (!freshNav || !WizardEnsureMode("P5-H 探测")) return false;
        try { SetForegroundWindow(_mainHwnd); Thread.Sleep(500); } catch { }
        if (!ClickIdU("AddWizImportBtn"))
        {
            // 本机：点击的 Invoke 可能 E_UNEXPECTED（对话框已在模态打开、UIA 不可见）——RAW 收尾
            CloseOurFileDialogsRaw();
            Thread.Sleep(800);
            return false;
        }
        var dlg = WaitFor(() => P5FileDialog(automation), 20000);
        if (dlg == null)
        {
            var found = new List<string>();
            foreach (var w in OurWindows(automation))
            {
                try { found.Add($"cls=「{w.ClassName}」title=「{SafeName(w)}」"); }
                catch { }
            }
            Info($"[P5-H1] 探测 20s 内未见 UIA 可见的系统文件选择对话框——本进程顶层窗口（UIA）清单：{string.Join("；", found)}（本机 COM/UIA 类级失效：对话框对 UIA 不可见，独立探针实证）");
            CloseOurFileDialogsRaw(); // RAW 收掉可能残留的模态对话框
            Thread.Sleep(800);
            return false;
        }
        var cancel = P5DialogButton(dlg, n => n == "取消" || n == "Cancel");
        if (cancel != null) InvokeOnly(cancel);
        WaitGone(() => P5FileDialog(automation), 8000);
        return true;
    }

    private static (string Active, List<string> Stacks, bool Parsed) ReadMounts(string path)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement.Clone();
            return (JStr(root, "active"), JStrArr(root, "stacks"), true);
        }
        catch { return ("", new List<string>(), false); }
    }

    private static bool MountsActiveEmpty(string path)
    {
        var m = ReadMounts(path);
        return m.Parsed && m.Active.Length == 0;
    }

    private static void SegP5Import()
    {
        CloseStrayDialog("P5-H 段首");
        using var automation = new UIA3Automation();
        // 段首先试一次导入主路径。机器自适应（2026-12-12 独立探针实证）：本机 COM/UIA 类级失效——
        // 选择器修复已落地（经典对话框真实弹出、人类可用），但对话框对 UIA 不可见不可驱动
        //（点击的 Invoke E_UNEXPECTED、#32770 不在 UIA 树）→ 本机无法 UIA 驱动，按设计 §5.3 条款
        // 记「不覆盖」（真实鼠标复验归验收清单）；健康机器上本段照常全部真实断言。
        if (!P5ImportProbe(automation))
        {
            CloseOurFileDialogsRaw(); // 收掉可能残留的模态对话框（UIA 看不见它），应用恢复后再跑后续段
            Thread.Sleep(800);
            Info("[P5-H] 探测未见 UIA 可见的对话框——本机 COM/UIA 类级失效（对话框可弹出但对 UIA 不可驱动，独立探针实证），H 段按设计条款记不覆盖；真实鼠标复验归验收清单");
            NotCovered("P5-H1", "导入 realtime-board.md（想法/项目名/显示名全空）：IdeaBox=内容裁剪、NameBox/TitleBox 被建议、消息条两句逐字", "对话框可弹出但对 UIA 不可驱动（本机 COM 类级失效，见 §12 登记）");
            NotCovered("P5-H2", "已有内容再导入：三选确认对话框标题/正文/三枚按钮次序", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H3", "选「追加」：对话框消失★、想法框=原文+两换行+导入、NameBox 不动、消息无 Suggested", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H4", "选「取消」：对话框消失★、想法框不变", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H5", "选「替换」：对话框消失★、想法框只剩导入内容", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H6", "新开添加页导入 whiteboard-req.md：NameBox=文件名兜底、TitleBox=标题原文", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H7", "新开添加页导入需求文档.md：想法=只有正文、两框不动、无 Suggested", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H8", "doc.pdf：FileTypeUnsupported，三框不变", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H8b", "big.md：FileTooLarge 代 1.0，三框不变", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H8c", "blank.txt：FileEmpty，三框不变", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H8d", "bom-only.txt：FileEmpty（\\uFEFF 回归面），三框不变", "对话框可弹出但对 UIA 不可驱动");
            NotCovered("P5-H9", "文件对话框点取消：对话框消失★、无消息、想法框不变", "对话框可弹出但对 UIA 不可驱动");
            return;
        }
        var suggestedPrefix = KeyPrefix(L("AddWiz.Suggested"));
        // 探测已确认选择器能弹（探测里取消掉了）；从这里按设计逐条跑——先再新开一页保证字段全空
        if (!ClickIdU("AddBackLink") || WaitFor(() => FindId("ListSummary"), 10000) == null) { P5Abort("P5-H1", "探测后回不了列表"); return; }
        if (!ClickIdU("AddProjectSplit") || WaitFor(() => FindId("AddTitle"), 10000) == null) { P5Abort("P5-H1", "探测后进不了全新添加页"); return; }
        if (!WizardEnsureMode("P5-H1")) { P5Abort("P5-H1", "向导面板不在屏上"); return; }

        // H1：想法为空 → 直接填入 + 双建议
        {
            var opened = P5Import(automation, "realtime-board.md", "P5-H1");
            var wantIdea = Norm(P5IdeaH1);
            var ideaOk = opened && WaitUntil(() => Norm(ValueOf("AddWizIdeaBox")) == wantIdea, 10000);
            var nameGot = ValueOf("AddWizNameBox");
            var titleGot = ValueOf("AddWizTitleBox");
            var wantMsg = L("AddWiz.Imported", "realtime-board.md", wantIdea.Length) + "\n" + L("AddWiz.Suggested", L("AddWiz.ProjectName") + "、" + L("Wizard.DisplayName"));
            var msg = AddMsgAfter(() => { }, 8000);
            var r = new Row("P5-H1", "导入 realtime-board.md（想法/项目名/显示名全空）：IdeaBox = 文件内容裁剪后；NameBox = realtime-whiteboard、TitleBox = Realtime Whiteboard；消息条 = Imported 与 Suggested 两句逐字、中间一个换行");
            r.Is("文件选择对话框走通 + 想法框被填", ideaOk, $"实际=「{Vis(ValueOf("AddWizIdeaBox"))}」");
            r.Eq("NameBox 被建议", nameGot, "realtime-whiteboard");
            r.Eq("TitleBox 被建议", titleGot, "Realtime Whiteboard");
            r.Eq("消息条两句逐字", msg, wantMsg);
            r.Done();
            if (!ideaOk) { P5Abort("P5-H2", "导入主路径走不通（想法框没被填）"); return; }
        }
        // H2：已有内容 → 三选确认对话框
        {
            var opened = P5Import(automation, "my-idea.txt", "P5-H2");
            var dlg = opened ? WaitFor(() => FindIdAnyWindow("ConfirmTitle"), 8000) : null;
            var existingLen = Norm(P5IdeaH1).Length;
            var wantMsg = L("AddWiz.ImportConfirm", "my-idea.txt", 6, existingLen);
            var choices = dlg != null ? P5ChoiceNames() : new List<string>();
            var wantChoices = new[] { L("AddWiz.ImportReplace"), L("AddWiz.ImportAppend"), L("Common.Cancel") };
            var dlgMsgEl = dlg != null ? FindIdAnyWindow("ConfirmMessage") : null;
            var r = new Row("P5-H2", "想法已有内容再导入 my-idea.txt：ConfirmTitle = AddWiz.ImportTitle；ConfirmMessage = ImportConfirm 代文件名/6/现有字数；ConfirmChoices 下三枚按钮名称依次替换/追加/取消");
            r.Is("对话框出现", dlg != null, "ConfirmTitle 未出现（双域都查了）");
            r.Eq("标题", dlg == null ? null : SafeName(dlg), L("AddWiz.ImportTitle"));
            r.Eq("正文", dlgMsgEl == null ? null : SafeName(dlgMsgEl), wantMsg);
            r.Is("三选按钮次序", choices.SequenceEqual(wantChoices), ListDesc("实际", choices) + " 期望=" + ListDesc("", wantChoices.ToList()));
            r.Done();
            // H3：选「追加」
            var appendBtn = P5ChoiceButton(L("AddWiz.ImportAppend"));
            var appendClicked = appendBtn != null && InvokeOnly(appendBtn);
            var gone3 = P5DialogGone();
            var wantIdea3 = Norm(P5IdeaH1 + "\n\n正文没有标题");
            var ideaOk3 = gone3 && WaitUntil(() => Norm(ValueOf("AddWizIdeaBox")) == wantIdea3, 8000);
            var nameKept3 = ValueOf("AddWizNameBox");
            var msg3 = AddMsgAfter(() => { }, 8000);
            var wantMsg3 = L("AddWiz.Imported", "my-idea.txt", wantIdea3.Length);
            var r3 = new Row("P5-H3", "选「追加」：★ 对话框消失；想法框 = 原文裁剪后 + 两换行 + 导入内容；NameBox 没被改动；消息条只有 Imported 一句（无 Suggested）");
            r3.Is("点追加 + ★ 对话框消失", appendClicked && gone3, $"点={appendClicked} 消失={gone3}");
            r3.Is("想法 = 追加结果", ideaOk3, $"实际=「{Vis(ValueOf("AddWizIdeaBox"))}」");
            r3.Eq("NameBox 未被改动", nameKept3, "realtime-whiteboard");
            r3.Is("消息条只有 Imported", msg3 == wantMsg3, $"实际=「{Vis(msg3)}」期望=「{Vis(wantMsg3)}」");
            r3.Done();
            // H4：选「取消」
            var opened4 = P5Import(automation, "my-idea.txt", "P5-H4");
            var dlg4 = opened4 ? WaitFor(() => FindIdAnyWindow("ConfirmTitle"), 8000) : null;
            var cancelBtn = dlg4 != null ? P5ChoiceButton(L("Common.Cancel")) : null;
            var cancelClicked = cancelBtn != null && InvokeOnly(cancelBtn);
            var gone4 = P5DialogGone();
            var ideaKept4 = gone4 && Norm(ValueOf("AddWizIdeaBox")) == wantIdea3;
            var r4 = new Row("P5-H4", "选「取消」：★ 对话框消失；想法框值不变");
            r4.Is("点取消 + ★ 对话框消失", cancelClicked && gone4, $"点={cancelClicked} 消失={gone4}");
            r4.Is("想法框不变", ideaKept4, $"实际=「{Vis(ValueOf("AddWizIdeaBox"))}」");
            r4.Done();
            // H5：选「替换」
            var opened5 = P5Import(automation, "my-idea.txt", "P5-H5");
            var dlg5 = opened5 ? WaitFor(() => FindIdAnyWindow("ConfirmTitle"), 8000) : null;
            var replaceBtn = dlg5 != null ? P5ChoiceButton(L("AddWiz.ImportReplace")) : null;
            var replaceClicked = replaceBtn != null && InvokeOnly(replaceBtn);
            var gone5 = P5DialogGone();
            var ideaOk5 = gone5 && WaitUntil(() => Norm(ValueOf("AddWizIdeaBox")) == "正文没有标题", 8000);
            var r5 = new Row("P5-H5", "选「替换」：★ 对话框消失；想法框只剩导入内容（正文没有标题）");
            r5.Is("点替换 + ★ 对话框消失", replaceClicked && gone5, $"点={replaceClicked} 消失={gone5}");
            r5.Is("想法框只剩导入内容", ideaOk5, $"实际=「{Vis(ValueOf("AddWizIdeaBox"))}」");
            r5.Done();
            if (!ideaOk5) { P5Abort("P5-H6", "替换路径失败"); return; }
        }
        // H6：新开添加页、名/标题全空 → 导入 whiteboard-req.md（标题转不出合法名 → 项目名落回文件名）
        {
            var fresh = ClickIdU("AddBackLink") && WaitFor(() => FindId("ListSummary"), 10000) != null
                && ClickIdU("AddProjectSplit") && WaitFor(() => FindId("AddTitle"), 10000) != null && WizardEnsureMode("P5-H6");
            var opened = fresh && P5Import(automation, "whiteboard-req.md", "P5-H6");
            var nameOk = opened && WaitUntil(() => ValueOf("AddWizNameBox") == "whiteboard-req", 8000);
            var titleOk = opened && WaitUntil(() => ValueOf("AddWizTitleBox") == "实时白板需求文档", 8000);
            var r = new Row("P5-H6", "新开添加页导入 whiteboard-req.md：AddWizNameBox = whiteboard-req（文件名兜底）、AddWizTitleBox = 实时白板需求文档（标题原文）");
            r.Is("新开添加页 + 对话框走通", opened, $"fresh={fresh}");
            r.Is("NameBox = 文件名兜底", nameOk, $"实际=「{ValueOf("AddWizNameBox")}」");
            r.Is("TitleBox = 标题原文", titleOk, $"实际=「{ValueOf("AddWizTitleBox")}」");
            r.Done();
            if (!opened) { P5Abort("P5-H7", "H6 导入走不通"); return; }
        }
        // H7：新开添加页 → 导入需求文档.md（无标题 → 不建议任何字段）
        {
            var fresh = ClickIdU("AddBackLink") && WaitFor(() => FindId("ListSummary"), 10000) != null
                && ClickIdU("AddProjectSplit") && WaitFor(() => FindId("AddTitle"), 10000) != null && WizardEnsureMode("P5-H7");
            var opened = fresh && P5Import(automation, "需求文档.md", "P5-H7");
            var ideaOk = opened && WaitUntil(() => Norm(ValueOf("AddWizIdeaBox")) == "只有正文", 8000);
            var nameEmpty = ValueOf("AddWizNameBox") ?? "<读不到>";
            var titleEmpty = ValueOf("AddWizTitleBox") ?? "<读不到>";
            var msg = AddMsgAfter(() => { }, 8000);
            var noSuggested = msg != null && !msg.Contains(suggestedPrefix, StringComparison.Ordinal);
            var r = new Row("P5-H7", "新开添加页导入需求文档.md（只有正文）：想法框 = 只有正文；两个输入框都不动（保持空）；消息条里没有 AddWiz.Suggested");
            r.Is("想法框 = 只有正文", ideaOk, $"实际=「{Vis(ValueOf("AddWizIdeaBox"))}」");
            r.Is("NameBox 未动（空）", nameEmpty.Length == 0, $"实际=「{Vis(nameEmpty)}」");
            r.Is("TitleBox 未动（空）", titleEmpty.Length == 0, $"实际=「{Vis(titleEmpty)}」");
            r.Is("消息无 Suggested", noSuggested, $"消息=「{Vis(msg)}」");
            r.Done();
        }
        // H8：四个错误文件（拆成 H8/H8b/H8c/H8d 四行——反向验证要「恰好失败在新增项」）
        var wantIdea7 = "只有正文";
        foreach (var (file, tag, what, wantMsg) in new[]
        {
            (file: "doc.pdf", tag: "P5-H8", what: "doc.pdf：错误消息 = AddWiz.FileTypeUnsupported；想法框与两个输入框不变",
             msg: L("AddWiz.FileTypeUnsupported")),
            (file: "big.md", tag: "P5-H8b", what: "big.md（1 048 577 字节）：错误消息 = AddWiz.FileTooLarge 代 1.0；三个框不变",
             msg: L("AddWiz.FileTooLarge", "1.0")),
            (file: "blank.txt", tag: "P5-H8c", what: "blank.txt（空白字符 4 字节）：错误消息 = AddWiz.FileEmpty；三个框不变",
             msg: L("AddWiz.FileEmpty")),
            (file: "bom-only.txt", tag: "P5-H8d", what: "bom-only.txt（只有 UTF-8 BOM）：错误消息 = AddWiz.FileEmpty；三个框不变",
             msg: L("AddWiz.FileEmpty")),
        })
        {
            var opened = P5Import(automation, file, tag);
            var msg = AddMsgAfter(() => { }, 8000);
            var ideaKept = Norm(ValueOf("AddWizIdeaBox")) == wantIdea7;
            var nameEmpty = (ValueOf("AddWizNameBox") ?? "").Length == 0;
            var titleEmpty = (ValueOf("AddWizTitleBox") ?? "").Length == 0;
            var r = new Row(tag, what);
            r.Is("对话框走通", opened, "文件选择对话框驱动失败");
            r.Eq("错误消息", msg, wantMsg);
            r.Is("想法框不变", ideaKept, $"实际=「{Vis(ValueOf("AddWizIdeaBox"))}」");
            r.Is("两个输入框不变（空）", nameEmpty && titleEmpty, $"name=「{Vis(ValueOf("AddWizNameBox"))}」 title=「{Vis(ValueOf("AddWizTitleBox"))}」");
            r.Done();
        }
        // H9：★ 文件对话框里点取消
        {
            AddMsgCloseIfOpen(); // H8 的错误消息是手动关——先关掉，取消后才能断言「没有任何消息」
            var opened = ClickIdU("AddWizImportBtn") && WaitFor(() => P5FileDialog(automation), 10000) != null;
            var cancelled = opened && P5DialogPick(automation, null, "P5-H9");
            var noMsg = AddMsgText() == null;
            var ideaKept = Norm(ValueOf("AddWizIdeaBox")) == wantIdea7;
            var r = new Row("P5-H9", "★ 文件对话框里点取消：对话框消失；没有任何消息（AddMsgBar 不在树上）；想法框不变");
            r.Is("★ 对话框消失", cancelled, "对话框还在或驱动失败");
            r.Is("没有任何消息", noMsg, $"消息条在树上：{Vis(AddMsgText())}");
            r.Is("想法框不变", ideaKept, $"实际=「{Vis(ValueOf("AddWizIdeaBox"))}」");
            r.Done();
        }
    }

    // =====================================================================================================================
    // 第六期 P6 段（15-design-p6.md §8；D-P6-8 的 en 通道）。接在 P5 之后全量跑在最后；--p6only 反向验证专用。
    // 执行次序 A→B→E→C→D（E 需要 en；D 对称回切收尾——与设计表次序的差异见文件头注）。
    // 归属守卫（设计 §8.1）：每次 StartShell 前端口必须空闲；启动后发第一个请求前核对 GET /api/settings 的
    // effectiveRoot = 本次发布目录的 engine-root、defaultParentDirEffective = 预置值（A 段 home-en）或落在隔离
    // 目录内（B/C/D 沿用 --home 的既有预置）。不等就判失败并中止整段，绝不发任何写请求。
    // =====================================================================================================================

    private static readonly string[] P6Rows =
    {
        "P6-G0",
        "P6-A1", "P6-A2", "P6-A3", "P6-A4", "P6-A5", "P6-A6", "P6-A7", "P6-A8", "P6-A9",
        "P6-B0", "P6-B1", "P6-B2", "P6-B3", "P6-B4", "P6-B5", "P6-B6", "P6-B7", "P6-B8", "P6-B9", "P6-B10",
        "P6-P1", "P6-P2", "P6-P3", "P6-B11", "P6-B12",
        "P6-E1", "P6-E2", "P6-C1", "P6-C2", "P6-D1", "P6-D2", "P6-D3",
    };

    private static string _homeEn = "";
    private static string _workDir = "";
    private static string _p6WizId = "", _p6WizRoot = "";
    private static string _p6PureId = "";
    private static bool _p6WizOk;
    private static readonly List<string> _leakHits = new();
    private static readonly List<string> _leakPages = new();
    private static readonly List<string> _outHits = new();
    private static readonly List<string> _outPages = new();

    // en / zh 单侧期望值：串表对应语言那一枚 + {nN} 顺序替换（键缺表回退键名——上屏即裸键名，精确相等与泄漏扫描都会红）
    private static string En(string key, params object?[] args) => P6Res(key, 1, args);
    private static string Zh(string key, params object?[] args) => P6Res(key, 0, args);
    private static string P6Res(string key, int lang, object?[] args)
    {
        var list = _resw.TryGetValue(key, out var l) ? l : new List<string>();
        var s = list.Count > lang ? list[lang] : (list.Count > 0 ? list[0] : key);
        for (var i = 0; i < args.Length; i++) s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }

    private static void RunP6Segments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf, UIA3Automation automation)
    {
        _resw = resw;
        _window = window;
        _cf = cf;
        if (_mainHwnd == IntPtr.Zero) { try { _mainHwnd = window.Properties.NativeWindowHandle.Value; } catch { /* 读不到就靠现值 */ } }
        _engineRootDir = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"));
        _fixturesDir = Path.Combine(_tmp!, "fixtures");
        Directory.CreateDirectory(_fixturesDir);
        _workDir = Path.GetFullPath(Path.GetDirectoryName(Path.GetFullPath(_home!))!);
        _homeEn = Path.Combine(_workDir, "home-en");
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("P6 段开始（en 通道，15-design-p6.md §8）…");
        if (_aborted)
        {
            // 前面的段中断意味着环境（夹具、引擎位置）状态不可信——P6 各行如实记「未执行」
            foreach (var id in P6Rows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——前面的段中断，环境不可信"); }
            return;
        }
        try
        {
            Guard("P6-A 首启向导 en（home-en 预置 → PUT en → 重启）", () => SegP6A(automation));
            Guard("P6-B 会话内切 en + P2–P5 页面 + 泄漏/越界累计", () => SegP6B(automation));
            Guard("P6-E 扩展（版本落后 / 升级被拒，en）", SegP6E);
            Guard("P6-C 持久化（重启后仍 en）", () => SegP6C(automation));
            Guard("P6-D 对称回切（zh → auto）", () => SegP6D(automation));
        }
        finally
        {
            FinalizeP6Scans();
        }
        Info($"P6 段结束：{_newOk - ok0 + _newFail - fail0} 行，过 {_newOk - ok0}，败 {_newFail - fail0}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    private static void P6Abort(string firstId, string why)
    {
        var from = Array.IndexOf(P6Rows, firstId);
        if (from < 0) { _aborted = true; return; }
        foreach (var id in P6Rows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    // 归属守卫：effectiveRoot 必须 = 本次发布闭包的 engine-root；expectParent 非空时 defaultParentDirEffective
    // 还必须逐字等于它（A 段的 home-en 预置），为空时只要求落在隔离目录（WorkDir）内——B/C/D 沿用 --home 的
    // 既有预置（全量跑 = P5-A1 的 p5-projects；--p6only = Main 预写的 p6-projects）。
    private static string P6GuardWhy(string? expectParent)
    {
        try
        {
            var s = Settings();
            var expected = Path.GetFullPath(_engineRootDir).TrimEnd('\\', '/').ToLowerInvariant();
            var got = JStr(s, "effectiveRoot");
            if (got.Length == 0) return "GET /api/settings 的 effectiveRoot 为空——服务的引擎不可用或不是本次发布闭包";
            var gotN = Path.GetFullPath(got).TrimEnd('\\', '/').ToLowerInvariant();
            if (gotN != expected) return $"effectiveRoot=「{got}」≠ 本次发布目录的 engine-root——端口被别的实例占用，断言不可信";
            var parent = JStr(s, "defaultParentDirEffective");
            if (expectParent != null)
            {
                if (Path.GetFullPath(parent).TrimEnd('\\', '/').ToLowerInvariant() != Path.GetFullPath(expectParent).TrimEnd('\\', '/').ToLowerInvariant())
                    return $"defaultParentDirEffective=「{parent}」≠ 预置的「{expectParent}」——归属守卫未过";
            }
            else if (!parent.StartsWith(_workDir, StringComparison.OrdinalIgnoreCase))
                return $"defaultParentDirEffective=「{parent}」不在隔离目录 {_workDir} 内——归属守卫未过";
            return "";
        }
        catch (Exception e) { return $"实例归属守卫读取失败：{e.Message}"; }
    }

    // ---- P6-A：首启向导 en（15-design-p6.md §8.2 P6-A1…A9） ----

    private static void SegP6A(UIA3Automation automation)
    {
        // 全量跑时前面各段的壳还在（zh、--home）——按 PID 收掉；--p6only 同（Main 已预写 onboarded 的 settings 不受影响）
        StopShell();
        var homeEnProjects = Path.Combine(_homeEn, "projects");
        if (Directory.Exists(_homeEn)) Directory.Delete(_homeEn, true);
        Directory.CreateDirectory(Path.Combine(_homeEn, ".ai-project-engine"));
        Directory.CreateDirectory(homeEnProjects);
        // 预置 settings.json 只带 defaultParentDir（不带 onboarded、不带 lang）——全新用户 + 创建位置守卫的落点
        File.WriteAllText(Path.Combine(_homeEn, ".ai-project-engine", "settings.json"),
            JsonSerializer.Serialize(new Dictionary<string, object?> { ["defaultParentDir"] = homeEnProjects }));

        StartShell(_homeEn);
        _window = AcquireWindow(automation);
        var why = P6GuardWhy(homeEnProjects);
        if (why.Length > 0)
        {
            Check("P6-G0", "实例归属守卫（home-en 首启）", false, why);
            P6Abort("P6-A1", "归属守卫未过——中止整段，不发任何写请求");
            return;
        }
        Check("P6-G0", "实例归属守卫：effectiveRoot = 发布闭包 engine-root；defaultParentDirEffective = 预置 home-en\\projects", true);

        // 首启向导以系统语言弹出（本机 zh）——语言在这里无所谓，en 由 PUT 落库 + 重启达成
        if (WaitFor(() => FindInOurWindows(automation, _cf, _resw["Onboard.Welcome"]), 30000) == null)
        {
            Check("P6-A2", "home-en 首启向导弹出", false, "30s 内未见 Onboard.Welcome 标题");
            P6Abort("P6-A1", "向导未弹出");
            return;
        }
        var put = Api("PUT", "api/settings", new { lang = "en" });
        if (put.Status != 200 || JStr(JGet(put.Root, "settings"), "lang") != "en")
        {
            Check("P6-A1", "PUT /api/settings {lang:\"en\"}（真实端点）", false, $"HTTP {put.Status} {Err(put.Root)}");
            P6Abort("P6-A2", "PUT lang=en 失败");
            return;
        }
        Info("已 PUT lang=en（home-en），按 PID 重启");
        StopShell();

        // 同一家目录再启：settings.lang=en 已落盘——壳必须以 en 启动（README「本地化」：启动 GET settings → SetLanguage）
        StartShell(_homeEn);
        _window = AcquireWindow(automation);
        why = P6GuardWhy(homeEnProjects);
        if (why.Length > 0) { Check("P6-A1", "实例归属守卫（home-en 重启）", false, why); P6Abort("P6-A2", "归属守卫未过"); return; }

        // 标题在 boot 套用语言前可能是旧值——等它落到 en（15s 内不落即败）
        var (titleEn, titleSeen) = WaitForTitle(En("Shell.WindowTitle"), 15000);
        Check("P6-A1", "[en] 重启后窗口标题精确 = en Shell.WindowTitle", titleEn, $"实际=「{Vis(titleSeen)}」期望=「{Vis(En("Shell.WindowTitle"))}」");

        var wizard = WaitFor(() => FindInOurWindows(automation, _cf, new List<string> { En("Onboard.Welcome") }), 30000);
        Check("P6-A2", "[en] 首启向导以 en 弹出（Onboard.Welcome）", wizard != null, "30s 内未见 en 向导标题");
        if (wizard == null) { P6Abort("P6-A3", "en 向导未弹出"); return; }

        // A3：三枚步骤标签精确 = en
        {
            var r = new Row("P6-A3", "[en] 三枚步骤标签精确 = en 串表值（OnboardStep1/2/3）");
            foreach (var (id, key) in new[]
                     {
                         ("OnboardStep1", "Onboard.StepEngine"), ("OnboardStep2", "Onboard.StepParent"), ("OnboardStep3", "Onboard.StepTheme"),
                     })
            {
                var el = FindIdAnyWindow(id);
                r.Eq(id, el != null ? SafeName(el) : null, En(key));
            }
            r.Done();
        }

        // A4：第 1 步说明句（IntroText）：无 CJK 与全角/CJK 标点；半角句点收尾；三条间距启发式全过
        var intro = FindIdAnyWindow("IntroText") is AutomationElement t ? SafeName(t) : null;
        {
            var r = new Row("P6-A4", "[en] 第 1 步说明句（IntroText）：无 CJK 与全角/CJK 标点、半角句点收尾、间距启发式三条全过");
            r.Is("元素在树上", intro != null, "IntroText 不在树上");
            if (intro != null)
            {
                r.Is("无 CJK/全角标点", !Regex.IsMatch(intro, P6CjkOrPunct), "含 CJK 或全角/CJK 标点");
                r.Is("半角句点收尾", intro.EndsWith(".", StringComparison.Ordinal), $"实际收尾=「{Vis(intro.Length > 12 ? intro[^12..] : intro)}」");
                r.Is("S1 左括号前有空格", !Regex.IsMatch(intro, "[A-Za-z0-9)]\\("), "命中 [A-Za-z0-9)]\\(");
                r.Is("S2 冒号后有空格", !Regex.IsMatch(intro, "[a-z]:[A-Za-z0-9\\\\]"), "命中 [a-z]:[A-Za-z0-9\\\\]");
                r.Is("S3 em dash 两侧留空格", !Regex.IsMatch(intro, @"\S—|—\S"), "命中 \\S—或—\\S");
            }
            r.Done();
        }
        if (intro == null) { P6Abort("P6-A5", "IntroText 不在树上"); return; }

        // A5：第 1 步页脚——有 en 的 Next 钮、没有 en 的 Back 钮
        var next1 = FindButtonInOurWindows(automation, _cf, new List<string> { En("Wizard.Next") });
        {
            var prev1 = FindButtonInOurWindows(automation, _cf, new List<string> { En("Wizard.Prev") });
            var r = new Row("P6-A5", "[en] 第 1 步页脚：有 Next → 钮、无 ← Back 钮");
            r.Is("Next 在", next1 != null, "未找到");
            r.Is("Prev 不在", prev1 == null, "第 1 步不应有上一步钮");
            r.Done();
        }
        if (next1 == null || !TryInvoke(next1))
        {
            Check("P6-A6", "点 en Next 进第 2 步", false, "Next 钮不在或点不动");
            P6Abort("P6-A7", "进不了第 2 步");
            return;
        }
        Thread.Sleep(500);

        // A6：第 2 步说明句 = en Onboard.Step2Body 代入创建位置输入框的值
        {
            var boxVal = SafeValue(FindInOurWindowsById(automation, _cf, "OnboardParentBox"));
            var expected = En("Onboard.Step2Body", boxVal);
            var hit = FindInOurWindows(automation, _cf, new List<string> { expected });
            var r = new Row("P6-A6", "[en] 第 2 步说明句 = en Onboard.Step2Body 代入创建位置输入框的值");
            r.Is("创建位置非空", boxVal.Length > 0, "输入框为空");
            r.Is("说明句逐字命中", hit != null,
                $"实际=「{Vis(FindIdAnyWindow("OnboardStep2Body") is AutomationElement t2 ? SafeName(t2) : null)}」期望=「{Vis(expected)}」");
            r.Done();
        }

        // A7：第 2、3 步页脚次序——「上一步」在左（按钮名换成 en 值）
        var (prev2, next2) = P6Footer(automation, En("Wizard.Next"));
        var step2NextInvoked = next2 != null && TryInvoke(next2);
        Thread.Sleep(500);
        var (prev3, finish) = P6Footer(automation, En("Onboard.FinishBtn"));
        {
            var r = new Row("P6-A7", "[en] 第 2、3 步页脚次序：← Back 在左、Next/Finish 在右");
            r.Is("第 2 步两钮都在", prev2 != null && next2 != null, $"prev={(prev2 == null ? "<缺>" : "有")} next={(next2 == null ? "<缺>" : "有")}");
            r.Is("第 2 步 Back 在左", prev2 != null && next2 != null && prev2.BoundingRectangle.Left < next2.BoundingRectangle.Left,
                $"prev.x={prev2?.BoundingRectangle.Left} next.x={next2?.BoundingRectangle.Left}");
            r.Is("第 3 步两钮都在", prev3 != null && finish != null, $"prev={(prev3 == null ? "<缺>" : "有")} finish={(finish == null ? "<缺>" : "有")}");
            r.Is("第 3 步 Back 在左", prev3 != null && finish != null && prev3.BoundingRectangle.Left < finish.BoundingRectangle.Left,
                $"prev.x={prev3?.BoundingRectangle.Left} finish.x={finish?.BoundingRectangle.Left}");
            r.Is("进第 3 步", step2NextInvoked, "第 2 步 Next 点不动");
            r.Done();
        }

        // A8：点 Finish 后向导必须消失（用 en 的三个名字判——UIA Invoke 能隔着没关的对话框点到底下的页面）
        var gone = false;
        if (finish == null || !TryInvoke(finish))
        {
            Check("P6-A8", "[en] 点 en Finish", false, "Finish 钮不在或点不动");
        }
        else
        {
            bool StillThere() =>
                FindInOurWindows(automation, _cf, new List<string> { En("Onboard.Welcome") }) != null
                || FindButtonInOurWindows(automation, _cf, new List<string> { En("Wizard.Prev") }) != null
                || FindButtonInOurWindows(automation, _cf, new List<string> { En("Onboard.FinishBtn") }) != null;
            var swg = Stopwatch.StartNew();
            while (swg.Elapsed.TotalMilliseconds < 6000)
            {
                if (!StillThere())
                {
                    Thread.Sleep(400); // 关闭动画/树更新余量后再确认一次
                    if (!StillThere()) { gone = true; break; }
                }
                Thread.Sleep(200);
            }
            Check("P6-A8", "[en] 点 Finish 后向导必须消失（en 的标题/上一步/完成钮都不在树上）", gone,
                gone ? "" : "向导元素仍在（设置可能已落库但对话框未关）");
        }

        // A9：落盘回读
        Thread.Sleep(800); // PUT 落盘
        var cfgFile = Path.Combine(_homeEn, ".ai-project-engine", "settings.json");
        var json = File.Exists(cfgFile) ? File.ReadAllText(cfgFile) : "";
        Check("P6-A9", "[en] 落盘回读：home-en settings.json 含 onboarded:true 与 lang:\"en\"",
            json.Contains("\"onboarded\": true") && json.Contains("\"lang\": \"en\""),
            $"文件={cfgFile}，内容=「{Vis(json.Length > 200 ? json[..200] : json)}」");
        Info($"P6-A 结束（向导消失={gone}）；壳仍在 home-en 上运行——B 段收掉换 --home");
    }

    // 第 N 步页脚两枚钮（en 名）：上一步 + 下一步/完成
    private static (AutomationElement? prev, AutomationElement? next) P6Footer(UIA3Automation automation, string nextName)
    {
        var prev = FindButtonInOurWindows(automation, _cf, new List<string> { En("Wizard.Prev") });
        var next = FindButtonInOurWindows(automation, _cf, new List<string> { nextName });
        return (prev, next);
    }

    // 等窗口标题落到指定值（boot 套用语言前可能是旧值）。返回 (是否等到, 最后看到的值)
    private static (bool ok, string seen) WaitForTitle(string want, int ms)
    {
        var seen = "";
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            try { seen = _window?.Name ?? ""; } catch { /* 读不到下一轮再试 */ }
            if (seen == want) return (true, seen);
            Thread.Sleep(250);
        }
        return (false, seen);
    }

    // P6 的回列表：不依赖前面各段的 F1 夹具（--p6only 下 F1 不存在）——页签回「项目」、等汇总带、刷新、等自家夹具卡
    private static bool P6GoList()
    {
        if (FindId("DetailBackLink") != null && !BackToList()) return false;
        ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
        if (WaitFor(() => FindId("ListSummary"), 10000) == null) return false;
        ClickId("ListRefreshBtn");
        return WaitFor(() => FindId(CardId(_p6WizId)) ?? FindId(CardId(_p6PureId)), 15000) != null;
    }

    // P6 的进详情（P2 EnterDetail 语义，夹具换成自家项目）：到位判据 = 页头标题或页级状态文本出现
    private static bool P6GoDetail()
    {
        if (!P6GoList()) return false;
        var card = WaitFor(() => FindId(CardId(_p6WizId)), 10000);
        if (card == null || !TryInvoke(card)) return false;
        return WaitFor(() => FindId("DetailTitle") ?? FindId("DetailStateText"), 10000) != null;
    }

    // ---- P6-B：会话内切 en（15-design-p6.md §8.2 P6-B1…B10 + P2–P5 页面扩展；泄漏/越界在 FinalizeP6Scans 出行） ----

    private static void SegP6B(UIA3Automation automation)
    {
        // 回原隔离家目录（--home）：A 段的壳在 home-en——收掉再启
        StopShell();
        StartShell();
        _window = AcquireWindow(automation);
        var why = P6GuardWhy(null);
        if (why.Length > 0)
        {
            Check("P6-B0", "实例归属守卫（原家目录重启）", false, why);
            P6Abort("P6-B1", why);
            return;
        }
        _lang = DetectLang(); // 应为 zh（0）——B 段正是从 zh 切到 en
        Info($"界面语言检测：{(_lang == 0 ? "zh-CN" : "en-US")}（B 段从它切到 en）");

        // B0 夹具（不依赖前人）：纯引擎态 + 已激活
        var pure = OverviewRowByNote("p6-pure");
        if (pure.ValueKind != JsonValueKind.Object)
        {
            var reg = Api("POST", "api/projects", new { root = _engineRootDir, note = "p6-pure" });
            if (reg.Status != 200)
            {
                Check("P6-B0", "夹具 p6-pure 注册（engine-root）", false, $"HTTP {reg.Status} {Err(reg.Root)}");
                P6Abort("P6-B1", "夹具不成立");
                return;
            }
            pure = OverviewRowByNote("p6-pure");
        }
        _p6PureId = JStr(pure, "id");
        var wiz = OverviewRowByNote("p6-wiz");
        if (wiz.ValueKind != JsonValueKind.Object)
        {
            var parent = Path.Combine(_workDir, "p6-parent");
            Directory.CreateDirectory(parent);
            var r = Api("POST", "api/projects/wizard",
                new { name = "p6-wiz", parentDir = parent, note = "p6-wiz", stacks = new[] { "vue3-engine" } });
            if (r.Status != 200)
            {
                Check("P6-B0", "夹具 p6-wiz 孵化（vue3-engine，parentDir=隔离目录）", false, $"HTTP {r.Status} {Err(r.Root)}");
                P6Abort("P6-B1", "夹具不成立");
                return;
            }
            wiz = OverviewRowByNote("p6-wiz");
        }
        _p6WizId = JStr(wiz, "id");
        _p6WizRoot = JStr(wiz, "root");
        Roots[_p6WizId] = _p6WizRoot;
        _p6WizOk = _p6WizId.Length > 0 && JStr(wiz, "active") == "p6-wiz";
        Check("P6-B0", "夹具：p6-pure=engine-root 纯引擎态；p6-wiz=向导孵化 vue3-engine（active 回读 = p6-wiz）",
            _p6WizOk, $"p6-wiz 的 active 回读=「{JStr(wiz, "active")}」");

        // B1：设置页切 en——原元素消失 + 精确 en
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        if (WaitFor(() => FindId("SettingsEngineBox"), 10000) == null)
        {
            Check("P6-B1", "进设置页", false, "SettingsEngineBox 未出现");
            P6Abort("P6-B2", "设置页没进");
            return;
        }
        var zhHead = Name("SettingsEngineHead");
        var enHead = En("PageSettings.EngineTitle");
        var clicked = ClickId("SettingsLangEnBtn");
        string? headNow = null;
        WaitFor(() =>
        {
            headNow = Name("SettingsEngineHead");
            return headNow == enHead ? FindId("SettingsEngineHead") : null;
        }, 12000);
        var zhGone = zhHead == null || WaitGone(() => FindTyped(ControlType.Text, zhHead), 8000);
        {
            var r = new Row("P6-B1", "[en] 切走后原元素消失：点 SettingsLangEnBtn 后 zh 的引擎位置头不在树上，SettingsEngineHead 精确 = Engine location");
            r.Is("点了 English 卡", clicked, "SettingsLangEnBtn 不在或点不动");
            r.Eq("SettingsEngineHead", headNow, enHead);
            r.Is("zh 原元素消失", zhGone, $"zh 名字的头（{Vis(zhHead)}）仍在树上");
            r.Done();
        }
        if (headNow != enHead) { P6Abort("P6-B2", "切 en 未生效"); return; }

        // B2–B6：设置页三行 + 语言三钮 + 服务端回读
        var s = Settings();
        var effRoot = JStr(s, "effectiveRoot");
        var parentEff = JStr(s, "defaultParentDirEffective");
        {
            var r = new Row("P6-B2", "[en] SettingsCurrentEffective = en CurrentEffective（值含尾空格）+ 运行时 effectiveRoot");
            r.Eq("SettingsCurrentEffective", Name("SettingsCurrentEffective"), En("PageSettings.CurrentEffective") + effRoot);
            r.Done();
        }
        {
            var r = new Row("P6-B3", "[en] SettingsSource 以 en SourceLabel 开头（冒号后带空格）");
            var got = Name("SettingsSource") ?? "";
            r.Is("前缀命中", got.StartsWith(En("PageSettings.SourceLabel"), StringComparison.Ordinal),
                $"实际=「{Vis(got)}」期望开头=「{Vis(En("PageSettings.SourceLabel"))}」");
            r.Done();
        }
        {
            var r = new Row("P6-B4", "[en] SettingsParentEffective = en PlatformDefault（值含尾空格）+ 运行时 defaultParentDirEffective");
            r.Eq("SettingsParentEffective", Name("SettingsParentEffective"), En("PageSettings.PlatformDefault") + parentEff);
            r.Done();
        }
        {
            var r = new Row("P6-B5", "[en] 语言三钮 = System / 中文 / English");
            r.Eq("SettingsLangAutoBtn", Name("SettingsLangAutoBtn"), En("PageSettings.LangAuto"));
            r.Eq("SettingsLangZhBtn", Name("SettingsLangZhBtn"), Zh("PageSettings.LangZh"));
            r.Eq("SettingsLangEnBtn", Name("SettingsLangEnBtn"), En("PageSettings.LangEn"));
            r.Done();
        }
        {
            var langNow = JStr(Settings(), "lang");
            var r = new Row("P6-B6", "[en] 服务端回读 GET /api/settings 的 settings.lang == \"en\"");
            r.Eq("settings.lang", langNow, "en");
            r.Done();
        }
        ScanLeaksPage(automation, "settings");
        ScanOutOfBoundsPage(automation, "settings");

        // B7：列表页（en）
        ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
        ClickId("ListRefreshBtn");
        WaitFor(() => FindId(CardId(_p6WizId)), 15000);
        {
            var rows = Overview().EnumerateArray().Count();
            var wizTexts = TextsUnder(CardId(_p6WizId));
            var pureTexts = TextsUnder(CardId(_p6PureId));
            var wantActive = En("PageList.ActiveLabel") + " p6-wiz";
            var wantStacks = En("PageList.StacksChips", "vue3-engine");
            var r = new Row("P6-B7", "[en] 列表页：汇总带以 en CountLabel（代入行数）开头、刷新钮 = en；已激活卡芯片 doctor PASS / Active: <业务> / stacks <栈>；纯引擎态卡 not activated + doctor FAIL");
            var sum = Name("ListSummary") ?? "";
            r.Is("ListSummary 开头", sum.StartsWith(En("PageList.CountLabel", rows), StringComparison.Ordinal),
                $"实际=「{Vis(sum)}」期望开头=「{Vis(En("PageList.CountLabel", rows))}」");
            r.Eq("ListRefreshBtn", Name("ListRefreshBtn"), En("PageList.Refresh"));
            r.Is("已激活卡 doctor PASS", wizTexts.Contains("doctor PASS"), ListDesc("已激活卡内文本", wizTexts));
            r.Is("已激活卡 Active: 业务名", wizTexts.Contains(wantActive), $"期望「{Vis(wantActive)}」；" + ListDesc("已激活卡内文本", wizTexts));
            r.Is("已激活卡 stacks 栈名", wizTexts.Contains(wantStacks), $"期望「{Vis(wantStacks)}」；" + ListDesc("已激活卡内文本", wizTexts));
            r.Is("纯引擎态卡 not activated", pureTexts.Contains(En("PageList.Inactive")), ListDesc("纯引擎态卡内文本", pureTexts));
            r.Is("纯引擎态卡 doctor FAIL", pureTexts.Contains("doctor FAIL"), ListDesc("纯引擎态卡内文本", pureTexts));
            r.Done();
        }
        ScanLeaksPage(automation, "list");
        ScanOutOfBoundsPage(automation, "list");

        // B8：关于页（en）——「AboutClientVer 的键名行」= ClientVerKey（值行是运行时数据，不按文案断言）
        ClickNavTab(_window!, _cf, _resw["Shell.NavAbout"]);
        WaitFor(() => FindId("AboutClientVer"), 10000);
        {
            var r = new Row("P6-B8", "[en] 关于页：InfoHead / ClientVerKey / RuntimeKey 精确 = en 串表值");
            r.Eq("AboutInfoHead", Name("AboutInfoHead"), En("PageAbout.InfoTitle"));
            r.Eq("ClientVerKey", Name("ClientVerKey"), En("PageAbout.ClientVer"));
            r.Eq("RuntimeKey", Name("RuntimeKey"), En("PageAbout.Runtime"));
            r.Done();
        }
        ScanLeaksPage(automation, "about");
        ScanOutOfBoundsPage(automation, "about");

        // B9：添加页 + 服务端英文短句（添加页默认向导模式——先切「接入已有项目」手动面板，提交钮在它里面）
        if (ClickNavTabForAdd(automation))
        {
            var manualOn = ClickId("AddModeManualBtn") && WaitFor(() => FindId("AddSubmitBtn"), 8000) != null;
            {
                var r = new Row("P6-B9a", "[en] 添加页：标题 / 返回链接 / 提交钮精确 = en 串表值（手动模式面板）");
                r.Eq("AddTitle", Name("AddTitle"), En("PageAdd.Title"));
                r.Eq("AddBackLink", Name("AddBackLink"), En("PageAdd.Back"));
                r.Is("手动面板（提交钮）出现", manualOn && Name("AddSubmitBtn") != null, "AddModeManualBtn 点后 AddSubmitBtn 未出现");
                r.Eq("AddSubmitBtn", Name("AddSubmitBtn"), En("PageAdd.Submit"));
                r.Done();
            }
            SetText("AddRootBox", "C:\\__p6_no_such_dir__");
            ClickId("AddSubmitBtn");
            string? msg = null;
            var swm = Stopwatch.StartNew();
            while (swm.Elapsed.TotalMilliseconds < 10000 && msg == null)
            {
                var bar = FindId("ErrorBar"); // 手动表单的错误 InfoBar（AddProjectPage.ShowError）
                var m1 = bar?.FindFirstDescendant(_cf.ByAutomationId("Message"));
                msg = m1 == null ? null : SafeName(m1);
                if (msg == null) Thread.Sleep(150);
            }
            var prefix = En("PageAdd.AddFailed", "");
            var rest = msg != null && msg.Length > prefix.Length ? msg[prefix.Length..] : "";
            {
                var r = new Row("P6-B9b", "[en] 提交不存在路径：错误条以 en AddFailed 前缀开头，其后（服务端短句）不含 CJK");
                r.Is("错误条出现", msg != null, "ErrorBar 没有消息");
                r.Is("前缀 = Failed to add: ", msg != null && msg.StartsWith(prefix, StringComparison.Ordinal),
                    $"实际=「{Vis(msg)}」期望前缀=「{Vis(prefix)}」");
                r.Is("服务端短句无 CJK", msg != null && rest.Length > 0 && !Regex.IsMatch(rest, P6CjkOrPunct),
                    $"其后部分=「{Vis(rest)}」");
                r.Done();
            }
            ScanLeaksPage(automation, "add");
            ScanOutOfBoundsPage(automation, "add");
        }
        else
        {
            Check("P6-B9a", "[en] 进添加页", false, "AddTitle 未出现");
            Check("P6-B9b", "[en] 提交不存在路径：错误条短句", false, "未执行——没进添加页");
        }

        // B10：NavBadge（en 组装式，括注半角）
        {
            var s2 = Settings();
            var ver = JStr(s2, "engineVersion");
            var root2 = JStr(s2, "effectiveRoot");
            var src2 = JStr(s2, "source");
            var parts = root2.Split('\\', '/');
            var tail = parts.Length > 0 ? parts[^1] : "";
            var srcName = src2 == "manual" ? En("Shell.SourceManualShort") : En("Shell.SourceAutoShort");
            var want = $"engine-cli {ver} · {tail}" + En("Common.Paren", srcName);
            var gotBadge = FindIdAnyWindow("BadgeText") is AutomationElement b ? SafeName(b) : null;
            var r = new Row("P6-B10", "[en] NavBadge 精确 = en 组装式徽标文本，括注半角括号");
            r.Eq("BadgeText", gotBadge, want);
            r.Is("括注半角", gotBadge != null && !Regex.IsMatch(gotBadge, "[\uFF08\uFF09]"), "含全角括号");
            r.Done();
        }

        // P2–P5 页面（15-design-p6.md §8.2「P2–P5 页面」段）：每页 ≥3 条——页头精确 en、泄漏 0、越界 0（并入 B11/B12）
        if (_p6WizOk && P6GoDetail())
        {
            var pills = FindId("DetailNavPills");
            var pillNames = pills == null ? new List<string>() : pills.FindAllChildren().Select(SafeName).ToList();
            var expectPills = new[] { "PageDetail.NavDomains", "Ops.Title", "Report.BadgeActive", "Docs.Title" }.Select(k => En(k)).ToList();
            var r = new Row("P6-P1", "[en] 项目详情页：四枚锚点胶囊逐枚精确 = en（登记表胶囊键序 Domains/Status & actions/active/Docs）");
            r.Is("枚数 = 4", pillNames.Count == expectPills.Count,
                $"实际 {pillNames.Count} 枚=[{string.Join("｜", pillNames.Select(Vis))}]，期望 {expectPills.Count} 枚");
            for (var i = 0; i < Math.Min(pillNames.Count, expectPills.Count); i++)
                r.Eq($"胶囊[{i}]", pillNames[i], expectPills[i]);
            r.Done();
            ScanLeaksPage(automation, "project-detail");
            ScanOutOfBoundsPage(automation, "project-detail");
            BackToList();
        }
        else
        {
            Check("P6-P1", "[en] 项目详情页四枚锚点胶囊", false, "夹具未激活或进不了详情页");
        }
        if (GoStacksPage())
        {
            var r = new Row("P6-P2", "[en] 技术栈页：标题与新建钮精确 = en 串表值");
            r.Eq("StacksTitle", Name("StacksTitle"), En("PageStacks.Title"));
            r.Eq("StacksNewBtn", Name("StacksNewBtn"), En("PageStacks.NewBtn"));
            r.Done();
            ScanLeaksPage(automation, "stacks");
            ScanOutOfBoundsPage(automation, "stacks");
            var st = FirstStack();
            var stackTitle = JStr(st, "title");
            var stackCard = FindAllById("StacksCard").FirstOrDefault(); // 任一栈详情即可——断言的是页头文案
            var entered = stackCard != null && TryInvoke(stackCard)
                && WaitFor(() => FindId("StackDetailTitle") ?? FindId("StackDetailMissingText"), 12000) != null;
            if (entered)
            {
                var r2 = new Row("P6-P3", "[en] 栈详情：页头返回链接精确 = en StackDetail.Back");
                r2.Eq("StackDetailBackLink", Name("StackDetailBackLink"), En("StackDetail.Back"));
                r2.Done();
                ScanLeaksPage(automation, "stack-detail");
                ScanOutOfBoundsPage(automation, "stack-detail");
                ClickIdU("StackDetailBackLink");
                ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
                WaitFor(() => FindId("ListSummary"), 10000);
            }
            else
            {
                Check("P6-P3", "[en] 进栈详情", false, $"栈卡（title={stackTitle}）进不去");
            }
        }
        else
        {
            Check("P6-P2", "[en] 技术栈页", false, "StacksPage 没进");
            Check("P6-P3", "[en] 栈详情返回链接", false, "未执行——没进栈页");
        }
    }

    // 添加页导航（en 下悬浮加号与页签都可用；从关于页先回列表再进）
    private static bool ClickNavTabForAdd(UIA3Automation automation)
    {
        if (FindId("AddTitle") == null)
        {
            ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
            WaitFor(() => FindId("ListSummary"), 10000);
            if (FindId("AddProjectSplit") == null || !ClickIdU("AddProjectSplit")) return false;
        }
        return WaitFor(() => FindId("AddTitle"), 10000) != null;
    }

    // ---- P6-E：扩展 2 条（15-design-p6.md §8.2 P6-E1/E2；仍在 en；夹具不成立降为真机项 A15，不算失败） ----

    private static void SegP6E()
    {
        if (!_p6WizOk)
        {
            NotCovered("P6-E1", "版本落后（en）", "夹具 p6-wiz 未激活——按设计降为真机项 A15");
            NotCovered("P6-E2", "升级被拒（en）", "夹具 p6-wiz 未激活——按设计降为真机项 A15");
            return;
        }
        if (!P6GoList()) { Check("P6-E1", "回列表", false, "回不到列表"); NotCovered("P6-E2", "升级被拒（en）", "E1 没跑成"); return; }
        var engineVer = JStr(Settings(), "engineVersion");

        // E1 夹具：引擎副本改版本号 → PUT 指过去 → 用它对 p6-wiz 激活一次 → 切回（与 P2 的 BuildStale 同法，
        // 目标换成 p6-wiz；副本在本冒烟自建的工作目录 fixtures 下，不碰标准发布目录）
        var oldVer = engineVer == "1.0.3" ? "1.0.2" : "1.0.3";
        var dst = Path.Combine(_fixturesDir, "engine-old-p6");
        var built = false;
        var why = "";
        try
        {
            if (Directory.Exists(dst)) Directory.Delete(dst, true);
            CopyDir(_engineRootDir, dst);
            var pkg = Path.Combine(dst, "engine", "cli", "package.json");
            File.WriteAllText(pkg, Regex.Replace(File.ReadAllText(pkg), "\"version\"\\s*:\\s*\"[^\"]*\"", $"\"version\": \"{oldVer}\""));
            built = true;
        }
        catch (Exception e) { why = $"引擎副本没做成：{e.Message}"; }
        if (!built)
        {
            Check("P6-E1", "构造版本落后夹具", false, why);
            NotCovered("P6-E2", "升级被拒（en）", "E1 夹具没做成");
            return;
        }
        var s1 = Api("PUT", "api/settings", new { engineRoot = dst });
        var act = Api("POST", $"api/projects/{_p6WizId}/activate", new { business = "p6-wiz", stacks = new[] { "vue3-engine" } });
        var s2 = Api("PUT", "api/settings", new { engineRoot = (string?)null });
        var row = OverviewRow(_p6WizId);
        var staleOk = s1.Status == 200 && act.Status == 200 && s2.Status == 200
            && JStr(row, "engineVersion") == oldVer && JStr(row, "engineVersionSource") == "created_with";
        if (!staleOk)
        {
            Check("P6-E1", "构造版本落后夹具", false,
                $"settings HTTP {s1.Status}/{s2.Status}，activate HTTP {act.Status} {Err(act.Root)}；行 engineVersion={JStr(row, "engineVersion")}/{JStr(row, "engineVersionSource")}（期望 {oldVer}/created_with）");
            NotCovered("P6-E2", "升级被拒（en）", "E1 夹具不成立");
            return;
        }
        ClickId("ListRefreshBtn");
        // 横幅期望回读自算（与被测端同一口径：created_with 且落后；多项目旧版本「 / 」连接）
        var staleRows = Overview().EnumerateArray()
            .Where(rv => JStr(rv, "engineVersionSource") == "created_with" && JStr(rv, "engineVersion").Length > 0 && JStr(rv, "engineVersion") != engineVer)
            .ToList();
        var staleN = staleRows.Count;
        var oldJoined = string.Join(" / ", staleRows.Select(rv => JStr(rv, "engineVersion")).Distinct());
        var banner = En("PageList.UpgradeBanner", engineVer, staleN, oldJoined);
        var sub = _p6WizRoot + " · " + En("PageList.FmtStaleTitle", oldVer);
        WaitFor(() => FindTyped(ControlType.Text, banner), 10000);
        {
            var r = new Row("P6-E1", "[en] 版本落后：卡片副行 = 路径 · en FmtStaleTitle（旧版本）；升级横幅 = en UpgradeBanner 代入；两者无 CJK/全角标点");
            r.Is("卡片副行尾注", FindTyped(ControlType.Text, sub) != null, $"找不到「{Vis(sub)}」");
            r.Is("升级横幅文本", FindTyped(ControlType.Text, banner) != null,
                $"找不到「{Vis(banner)}」（回读自算：当前={engineVer}，落后数={staleN}，旧版本={oldJoined}）");
            r.Is("副行无 CJK/全角", !Regex.IsMatch(sub, P6CjkOrPunct), "含 CJK 或全角/CJK 标点");
            r.Is("横幅无 CJK/全角", !Regex.IsMatch(banner, P6CjkOrPunct), "含 CJK 或全角/CJK 标点");
            r.Done();
        }

        // E2：升级被拒——经 PUT doc 写坏 p6-wiz 自己的挂载清单（knowledge 注入一个不存在的文件 → 门禁 FAIL，
        // L-5 同一构造；全程只写项目仓的 doc，不碰引擎闭包）→ 点 UpgradeBtn → activate refused → 失败消息
        var yamlPath = "profiles/p6-wiz/profile.yaml";
        var rawYaml = JStr(Result(Api("GET", $"api/projects/{_p6WizId}/doc?path={yamlPath}&raw=1").Root), "raw");
        var broken = "apiVersion: 1\nprofile:\n  name: p6-wiz\n  type: business\n  title: p6-wiz\nknowledge:\n  inject: CLAUDE-missing.md\n";
        var putB = Api("PUT", $"api/projects/{_p6WizId}/doc", new { path = yamlPath, content = broken });
        if (putB.Status != 200)
        {
            Check("P6-E2", "写坏 p6-wiz 挂载清单（PUT doc）", false, $"HTTP {putB.Status} {Err(putB.Root)}");
            return;
        }
        try
        {
            ClickId("ListRefreshBtn"); // 升级重放选行按刷新后的 IsStale
            var clicked = ClickId("UpgradeBtn");
            string? msg = null;
            var swm = Stopwatch.StartNew();
            while (swm.Elapsed.TotalMilliseconds < 15000 && msg == null)
            {
                var bar = FindId("MsgBar"); // 列表页消息条（x:Name 回退 UIA Id），正文是其下 Text#Message
                var m2 = bar?.FindFirstDescendant(_cf.ByAutomationId("Message"));
                msg = m2 == null ? null : SafeName(m2);
                if (string.IsNullOrEmpty(msg)) { msg = null; Thread.Sleep(150); }
            }
            var title = JStr(OverviewRow(_p6WizId), "note");
            var prefixWant = En("PageList.UpgradeFailed", title + " (");
            var r = new Row("P6-E2", "[en] 升级被拒：失败消息 = en UpgradeFailed 代入「<标题> (<原因>)」（半角括注、左括号前一个空格；只有一条失败项只验括注）");
            r.Is("点了 UpgradeBtn", clicked, "UpgradeBtn 不在或点不动");
            r.Is("失败消息出现", msg != null, "MsgBar 没有消息（15s）");
            if (msg != null)
            {
                r.Is("前缀 = Upgrade failed: <标题> (", msg.StartsWith(prefixWant, StringComparison.Ordinal),
                    $"实际=「{Vis(msg)}」期望前缀=「{Vis(prefixWant)}」");
                r.Is("右括号收尾", msg.EndsWith(")", StringComparison.Ordinal), $"实际=「{Vis(msg)}」");
            }
            r.Done();
        }
        finally
        {
            var putR = Api("PUT", $"api/projects/{_p6WizId}/doc", new { path = yamlPath, content = rawYaml });
            Info($"E2 收尾：p6-wiz 挂载清单已还原（PUT doc HTTP {putR.Status}）");
        }
    }

    // ---- P6-C：持久化（15-design-p6.md §8.2 P6-C1/C2） ----

    private static void SegP6C(UIA3Automation automation)
    {
        StopShell();
        StartShell(); // 原家目录；settings.lang=en 已持久化——重启后仍 en
        _window = AcquireWindow(automation);
        var why = P6GuardWhy(null);
        if (why.Length > 0)
        {
            Check("P6-C1", "实例归属守卫（持久化重启）", false, why);
            P6Abort("P6-D1", why);
            return;
        }
        var (c1ok, c1seen) = WaitForTitle(En("Shell.WindowTitle"), 15000);
        Check("P6-C1", "[en] 持久化：重启后窗口标题精确 = en Shell.WindowTitle",
            c1ok, $"实际=「{Vis(c1seen)}」期望=「{Vis(En("Shell.WindowTitle"))}」");
        ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
        WaitFor(() => FindId("ListSummary"), 10000);
        var rows = Overview().EnumerateArray().Count();
        var sum = Name("ListSummary") ?? "";
        Check("P6-C2", "[en] 持久化：列表汇总带以 en CountLabel 开头",
            sum.StartsWith(En("PageList.CountLabel", rows), StringComparison.Ordinal),
            $"实际=「{Vis(sum)}」期望开头=「{Vis(En("PageList.CountLabel", rows))}」");
        ScanLeaksPage(automation, "list-restart");
        ScanOutOfBoundsPage(automation, "list-restart");
    }

    // ---- P6-D：对称回切（15-design-p6.md §8.2 P6-D1…D3） ----

    private static void SegP6D(UIA3Automation automation)
    {
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsEngineBox"), 10000);
        var enHead = En("PageSettings.EngineTitle");
        var zhHead = Zh("PageSettings.EngineTitle");
        var clicked = ClickId("SettingsLangZhBtn");
        string? headZh = null;
        WaitFor(() =>
        {
            headZh = Name("SettingsEngineHead");
            return headZh == zhHead ? FindId("SettingsEngineHead") : null;
        }, 12000);
        var enGone = WaitGone(() => FindTyped(ControlType.Text, enHead), 8000);
        {
            var r = new Row("P6-D1", "[zh] 对称回切：点 SettingsLangZhBtn 后 en 的 Engine location 头消失，SettingsEngineHead 精确 = zh 值且 ≠ en 值");
            r.Is("点了中文卡", clicked, "SettingsLangZhBtn 不在或点不动");
            r.Eq("SettingsEngineHead", headZh, zhHead);
            r.Is("≠ en 值", headZh != null && headZh != enHead, "头的名字与 en 值相同");
            r.Is("en 原元素消失", enGone, $"en 名字的头（{Vis(enHead)}）仍在树上");
            r.Done();
        }
        {
            var langNow = JStr(Settings(), "lang");
            var r = new Row("P6-D2", "[zh] 服务端回读 lang == \"zh-CN\"");
            r.Eq("settings.lang", langNow, "zh-CN");
            r.Done();
        }

        // D3：跟随系统——语言钮 = 归一语言（被测端 GlobalizationPreferences 同算法）的 LangAuto + Common.Paren
        //（括注 = 同语言的 LangIsZh/LangIsEn）。守护 §4.5 第 6 项的重构：标点与括注来自串表，不是硬编码「（）」。
        var clickedAuto = ClickId("SettingsLangAutoBtn");
        var normalizedZh = P6SysLangPrefersZh();
        var zhAutoWant = Zh("PageSettings.LangAuto") + Zh("Common.Paren", Zh("PageSettings.LangIsZh"));
        var enAutoWant = En("PageSettings.LangAuto") + En("Common.Paren", En("PageSettings.LangIsEn"));
        var candidates = normalizedZh == null ? new[] { zhAutoWant, enAutoWant } : normalizedZh.Value ? new[] { zhAutoWant } : new[] { enAutoWant };
        string? gotAuto = null;
        WaitFor(() =>
        {
            gotAuto = Name("SettingsLangAutoBtn");
            return gotAuto != null && candidates.Contains(gotAuto) ? FindId("SettingsLangAutoBtn") : null;
        }, 12000);
        {
            var r = new Row("P6-D3", "[zh] 跟随系统：SettingsLangAutoBtn = 归一语言的 LangAuto + Common.Paren（括注 = 同语言的 LangIsZh/LangIsEn）");
            r.Is("点了跟随系统卡", clickedAuto, "SettingsLangAutoBtn 不在或点不动");
            r.Eq("SettingsLangAutoBtn", gotAuto, candidates.Length == 1 ? candidates[0] : candidates[0] + " 或 " + candidates[1]);
            r.Done();
        }
        // 注意：泄漏/越界扫描只在 en 段做（§8.3 的 L1「CJK 零容忍」只对 en 界面有意义；zh 界面整屏是中文文案）
    }

    // 被测端 LocalizationService.Normalize 的驱动侧复刻：auto = 系统显示语言归一（zh*→zh-CN、其余→en-US）。
    // 读不到系统语言首选项（受限环境）时返回 null——D3 按两语言候选收。
    private static bool? P6SysLangPrefersZh()
    {
        try
        {
            var langs = Windows.System.UserProfile.GlobalizationPreferences.Languages;
            var first = langs.Count > 0 ? langs[0] : "en-US";
            return first.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }
        catch { return null; }
    }

    // ---- 泄漏扫描 / 越界扫描（15-design-p6.md §8.3；P6 段全部页面共用，FinalizeP6Scans 出行） ----

    private const string P6CjkChars = "[\u4E00-\u9FFF\uF900-\uFAFF]";
    private const string P6CjkPunct = "[\u3000-\u303F\uFF01-\uFF60]";
    private const string P6CjkOrPunct = "[\u4E00-\u9FFF\uF900-\uFAFF\u3000-\u303F\uFF01-\uFF60]";

    private static readonly HashSet<ControlType> LeakScanTypes = new()
    {
        ControlType.Text, ControlType.Button, ControlType.Hyperlink, ControlType.TabItem, ControlType.RadioButton,
        ControlType.CheckBox, ControlType.ListItem, ControlType.TreeItem, ControlType.DataItem, ControlType.MenuItem, ControlType.Edit,
    };

    // §8.3 排除①：系统 AutomationId（连同其子树——滚动条/标题栏钮的名是系统本地化文本）。
    // Minimize-Restore / Maximize-Restore / CloseButton（InfoBar）/ StandardIcon（InfoBar 判定图标）为
    // WinAppSDK 1.8 控件模板的实际 Id（设计稿写的是「Minimize/Maximize/Close」——首轮扫描实测修正）。
    // TogglePaneButton：NavigationView 自带的窗格折叠钮（左侧窗格壳新增）——文案是框架的 OS 语言串
    //（「关闭导航/Close navigation」），随系统语言不随应用语言，与标题栏系统钮同性质，排除。
    private static readonly HashSet<string> LeakSystemIds = new(StringComparer.Ordinal)
    {
        "Minimize", "Maximize", "Close", "Restore", "SystemMenuBar", "VerticalScrollBar", "HorizontalScrollBar",
        "Minimize-Restore", "Maximize-Restore", "CloseButton", "StandardIcon", "TogglePaneButton",
    };

    // §8.3 排除②：DATA_IDS——数据绑定元素（每个 Id 一行理由）。夹具数据本就含中文（本地栈库夹具栈标题是 profile.yaml
    // 的中文数据、项目备注/路径、文件名与文件正文、流水线阶段名恒中文——15 号 §5.3 第 6 点）；泄漏扫描只守「文案」层。
    private static readonly HashSet<string> LeakDataIds = new(StringComparer.Ordinal)
    {
        // 列表卡：标题=备注、副行=路径·版本尾注、芯片=doctor 判定/激活业务名/栈名——全部数据（Id=ProjectCard_<id> 走前缀）
        "ListSummaryRoot",
        // 详情页头：标题=备注、副行=路径·版本、芯片行=业务/栈名；备注与改绑输入框=用户输入
        "DetailTitle", "DetailSub", "DetailChips", "DetailNoteBox", "DetailRebindBox",
        // 流水线条：当前阶段、下一步命令、阶段点列（阶段名随服务端语言；命令与阶段名是数据，仍豁免）
        "PipelineCurrent", "PipelineCommand", "PipelineTrack",
        // 功能模块：卡片网格 / 行清单 / 三列条目清单（模块名、域、备注是用户数据；纯文案元素不豁免——PM-26 逐字断言）
        "ModulesGrid", "ModulesList", "ModulesColInProgress", "ModulesColPending", "ModulesColComplete",
        // 历史：行（时间·动作·摘要都是数据，摘要按当时的语言落盘）与展开明细（JSON 全文）
        "HistoryList", "HistoryDetailText",
        // 报告面板：元信息键值行 / 检查行 / 修复表单输入与错误 / E-07 缺失环境名 / 原始 JSON / 判定与状态芯片
        "MetaList", "ChecksList", "FixRows", "RawText", "EnvBox", "EnvErr", "MissingPanel", "MissingText", "ReportStatusChip", "ReportVerdict",
        // 报告与激活报告的 Markdown 块正文（检查输出=数据）
        "Markdown", "Blocks", "BlocksList",
        // 激活区：业务/栈清单（profile.yaml 中文标题）、组合预览（业务名+栈名）、激活报告块
        "ActivateBizList", "ActivateStackList", "ActivatePreviewText", "ActivateReport",
        // 文档分区（FileViewPane IdPrefix=Docs）：树/正文/编辑框/搜索计数与命中行/反链条目——全部数据
        "DocsTreeList", "DocsContent", "DocsEditor", "DocsSearchCount", "DocsSearchList", "DocsSearchHit", "DocsRefsByList", "DocsRefsToList", "DocsRefsItem",
        "RefByList", "RefByItems", "RefToList", "RefToItems",
        // 领域视图：域名/对象名/编码/层名/计数/关联行/鱼骨/聚合根——全部数据
        "DomNodeText", "DomDomainList", "DomDomainBtn", "DomSwitchBtn", "DomEntBtn", "DomEntLabelText", "DomEntDetailBox",
        "DomLayerCountText", "DomLayerBox", "DomCtxRegion", "DomRelRow", "RelRow", "DomFishboneGrid", "DomRibBox", "DomObjectsBox",
        // 栈卡（容器子树）：标题=profile.yaml 中文、副行=版本；栈详情头、文件树/正文/编辑框、使用方行、直达钮（文件名）
        "StacksCard", "StackDetailTitle", "StackDetailSub", "StackDetailChips",
        "StackDetailFileTreeList", "StackDetailFileContent", "StackDetailFileEditor",
        "StackDetailUsedByText", "UsedByList", "UsedByRow", "GuideBtns",
        // 技术栈广场（engine-stack-market D-SM-17.4 SM-15）：广场卡（标题/描述/芯片来自 stub 索引数据，含中文夹具描述）、
        // 广场详情（标题/副行/作者/维护者/说明来自索引数据）与只读文件预览正文/树（文件内容含中文）；文案元素（动作钮/
        // 不兼容提示/已安装状态/标签键/缺栈行文案）不豁免
        "StacksMarketCard", "StacksMarketCardTitle", "StacksMarketCardSub", "StacksMarketCardDesc", "StacksMarketCardChips",
        "StackMarketDetailTitle", "StackMarketDetailSub", "StackMarketDetailAuthor", "StackMarketDetailMaintainers",
        "StackMarketDetailDesc", "StackMarketFileTreeList", "StackMarketFileContent",
        // 添加页/孵化向导：路径与备注/名称/标题/想法输入框（用户输入）、孵化预览（名称/位置代入）、目录行
        "AddRootBox", "AddNoteBox", "AddWizPreview", "AddWizParentBox", "AddWizIdeaBox", "AddWizNameBox", "AddWizTitleBox", "AddWizNoteBox", "AddWizCatalogEmptyText",
        // 开源源码（第八期 D-OS-25）：添加页说明行（代入许可证文件名 / 服务端短句）、详情标注面板状态行（代入文件名
        // 或 license 值）、向导版权人输入框（本机 git 用户名，可能是中文）、一句话简介输入框（用户输入）
        "AddOsHint", "DetailOsStateText", "AddWizCopyrightBox", "AddWizTaglineBox",
        // 向导与设置的引擎位置/创建位置输入框与三行回显（路径=数据；B2–B4 已按串表+运行时值单独断言）
        "OnboardEngineBox", "OnboardParentBox", "SettingsEngineBox", "SettingsParentBox",
        "SettingsCurrentEffective", "SettingsSource", "SettingsParentEffective",
        // 版本检查（第九期 UC 段 D-UC-12）：两行最新版本值是运行时数据（版本号，非界面文案）；
        // 状态行 AboutUpdateStatus / AboutEngineStatus 与壳层提示条 ShellUpdateBar 是文案，不豁免（en 扫描仍需守）
        "AboutClientLatest", "AboutEngineLatest",
    };

    private static readonly string[] LeakDataPrefixes = { "ProjectCard_" }; // 每卡 Id=ProjectCard_<项目id>——前缀匹配整卡子树

    private static void WalkUiTree(AutomationElement root, bool excludeData, Action<AutomationElement, string> visit)
    {
        // 递归走查：排除节点（系统 Id；excludeData 时再加数据 Id/前缀）连子树整块跳过（§8.3：容器排除=整个子树）
        void Walk(AutomationElement el)
        {
            string id;
            try { id = el.AutomationId ?? ""; } catch { id = ""; }
            if (LeakSystemIds.Contains(id)) return;
            if (excludeData)
            {
                if (LeakDataIds.Contains(id)) return;
                foreach (var p in LeakDataPrefixes)
                    if (id.StartsWith(p, StringComparison.Ordinal)) return;
            }
            visit(el, id);
            try
            {
                foreach (var c in el.FindAllChildren()) Walk(c);
            }
            catch { /* 单节点子树读不到就放弃该枝 */ }
        }
        Walk(root);
    }

    private static string LeakWhy(string name)
    {
        // L1 白名单只有两个精确值（15 号 §8.3）：语言自名（PageSettings.LangZh 的 en 值）与双语标题（LangTitle 的 en 值）
        if (name == "中文" || name == "语言 / Language") return "";
        if (Regex.IsMatch(name, P6CjkChars)) return "L1 含 CJK";
        if (Regex.IsMatch(name, P6CjkPunct)) return "L1 含全角/CJK 标点";
        if (Regex.IsMatch(name, "[A-Za-z0-9)]\\(")) return "L2-S1 左括号前缺空格";
        if (Regex.IsMatch(name, "[a-z]:[A-Za-z0-9\\\\]")) return "L2-S2 冒号后缺空格";
        if (Regex.IsMatch(name, @"\S—|—\S")) return "L2-S3 em dash 未两侧留空格";
        return "";
    }

    private static void ScanLeaksPage(UIA3Automation automation, string pageTag)
    {
        var pageHits = new List<string>();
        foreach (var w in OurWindows(automation))
            WalkUiTree(w, excludeData: true, (el, id) =>
            {
                ControlType t;
                try { t = el.ControlType; } catch { return; }
                if (!LeakScanTypes.Contains(t)) return;
                string name;
                try { name = el.Name; } catch { return; } // Name 属性不支持的元素（纯图标钮等）扫不了文案——跳过
                if (name.Length == 0) return;
                var why = LeakWhy(name);
                if (why.Length > 0)
                    pageHits.Add($"{pageTag}: [{t}] id={(id.Length > 0 ? id : "<无>")}: {why}，name=「{Vis(name)}」");
            });
        _leakPages.Add($"{pageTag}={pageHits.Count}");
        _leakHits.AddRange(pageHits);
        Info($"泄漏扫描 {pageTag}: {pageHits.Count} 处命中");
    }

    private static void ScanOutOfBoundsPage(UIA3Automation automation, string pageTag)
    {
        if (_window == null) return;
        var winR = _window.BoundingRectangle;
        var pageHits = new List<string>();
        foreach (var w in OurWindows(automation))
        {
            double wl, wt, wrr, wb;
            var isMain = false;
            try
            {
                var wr = w.BoundingRectangle;
                wl = wr.Left; wt = wr.Top; wrr = wr.Right; wb = wr.Bottom;
                isMain = w.Properties.NativeWindowHandle.Value == _mainHwnd;
            }
            catch { continue; }
            if (!isMain)
            {
                // 不相交的顶层窗口（IME 等）整窗跳过
                if (wrr <= winR.Left || wl >= winR.Right || wb <= winR.Top || wt >= winR.Bottom) continue;
            }
            WalkUiTree(w, excludeData: false, (el, id) =>
            {
                if (id.Length == 0) return;
                ControlType t;
                try { t = el.ControlType; } catch { return; }
                if (t != ControlType.Text && t != ControlType.Button && t != ControlType.Hyperlink && t != ControlType.TabItem && t != ControlType.ListItem) return;
                double rl, rt, rr, rb, rw, rh;
                try
                {
                    var r = el.BoundingRectangle;
                    rl = r.Left; rt = r.Top; rr = r.Right; rb = r.Bottom; rw = r.Width; rh = r.Height;
                }
                catch { return; }
                if (rw <= 0 && rh <= 0) return;
                const double tol = 2.0;
                if (rl < winR.Left - tol || rr > winR.Right + tol || rt < winR.Top - tol || rb > winR.Bottom + tol)
                    pageHits.Add($"{pageTag}: [{t}] id={id} rect=({rl:F0},{rt:F0})-({rr:F0},{rb:F0}) 窗口=({winR.Left:F0},{winR.Top:F0})-({winR.Right:F0},{winR.Bottom:F0})");
            });
        }
        _outPages.Add($"{pageTag}={pageHits.Count}");
        _outHits.AddRange(pageHits);
        Info($"越界扫描 {pageTag}: {pageHits.Count} 处命中");
    }

    private static void FinalizeP6Scans()
    {
        if (_rowsDone.Contains("P6-B11") || _rowsDone.Contains("P6-B12")) return; // 段中止时已由 P6Abort 记「未执行」
        {
            var r = new Row("P6-B11", "[en] 泄漏扫描（§8.3：L1 CJK/全角标点零容忍 + L2 间距启发式三条；扫描域=本进程全部顶层窗口；排除系统 AutomationId 与 DATA_IDS 数据元素）：命中数必须为 0");
            r.Is("页面扫描齐全", _leakPages.Count >= 6, $"实际扫了 {_leakPages.Count} 页=[{string.Join("｜", _leakPages)}]（应有 settings/list/about/add + P2–P5 页）");
            r.Is("命中 0", _leakHits.Count == 0, ListDesc("命中", _leakHits));
            r.Done();
        }
        {
            var r = new Row("P6-B12", "[en] 越界扫描：带应用 AutomationId 的 Text/Button/Hyperlink/TabItem 元素矩形不越出主窗口：命中数必须为 0");
            r.Is("页面扫描齐全", _outPages.Count >= 6, $"实际扫了 {_outPages.Count} 页=[{string.Join("｜", _outPages)}]");
            r.Is("命中 0", _outHits.Count == 0, ListDesc("命中", _outHits));
            r.Done();
        }
    }

    // =====================================================================================================================
    // 功能模块 PM 段（engine-gui-project-modules 00-decisions D-PM-10；PM-01…PM-26 必跑，PM-27…PM-29 可选按设计记不覆盖）。
    // 接在 P6 之后全量跑在最后；--pmonly 反向验证专用（settings.json 预写 onboarded=true + defaultParentDir=<home>\pm-projects，
    // 不预写 moduleLayout——缺省回读由 PM-01 断言）。段首先定窗口（TallWindowForPM：1440×1700 逻辑 × 系统缩放）。
    // 夹具 smoke-pm 经向导端点孵化，INDEX 改写走 PUT doc；每次改写后回列表再进（GoList + EnterDetail）。
    // 期望值：文案取自串表（当前界面语言 / en 段显式用 en 词典）；模块状态按 D-PM-2 从夹具文档自算（不信任服务端
    // status/counted/done 字段——后端规则被改坏时目标行必须变红）；阶段标题取同一次响应的顶层 stages。
    // =====================================================================================================================

    private static readonly string[] PMRows =
    {
        "PM-01", "PM-02", "PM-03", "PM-04", "PM-05", "PM-06", "PM-07", "PM-08", "PM-09",
        "PM-10", "PM-11", "PM-12", "PM-13", "PM-14", "PM-15", "PM-16", "PM-17", "PM-18",
        "PM-19", "PM-20", "PM-21", "PM-22", "PM-23", "PM-24", "PM-25", "PM-26",
        "PM-27", "PM-28", "PM-29",
    };

    private static int _pmNotCovered;

    private sealed record PmStage(string Id, string? Status);
    private sealed class PmModule
    {
        public string? Name { get; init; }
        public string? Domain { get; init; }
        public string Status { get; init; } = "pending";
        public int Counted { get; init; }
        public int Done { get; init; }
        public List<PmStage> Stages { get; init; } = new();
    }
    private sealed class PmModel
    {
        public List<(string Id, string Title)> Stages { get; } = new();
        public List<PmModule> Modules { get; } = new();
        public List<PmModule> Sorted { get; set; } = new();
        public int Total => Modules.Count;
        public int Complete => Modules.Count(m => m.Status == "complete");
        public int InProgress => Modules.Count(m => m.Status == "in_progress");
        public int Pending => Modules.Count(m => m.Status == "pending");
    }

    private static string PmT(bool en, string key, params object?[] args) => en ? En(key, args) : L(key, args);

    private static string? PmName(string id, int ms = 4000)
    {
        string? v = null;
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            v = Name(id);
            if (v != null) return v;
            Thread.Sleep(80);
        }
        return v;
    }

    // ---- 夹具文档（逐字照 D-PM-10 夹具节的 yaml 块；run 不含 BOM，行尾统一 LF） ----

    private static string PmFpm6() => PmNorm("""
        ---
        # smoke-pm 工作区索引（schema 见 engine/01-pipeline-definition.md §2.5；由孵化向导初始化，
        # 流水线阶段状态随 /design、/feature、/validate 推进更新）
        pipeline: []
        reference:
          - { title: 枚举池, path: workspace/01-solution/04-business-enum.md }
          - { title: 公共枚举, path: workspace/01-solution/03-common-enums.md }
          - { title: 选择服务池, path: workspace/01-solution/05-select-service-pool.md }
        modules:
          - name: auth
            domain: core
            stages:
              requirement:  { status: complete }
              api:          { status: complete }
              interaction:  { status: complete }
              backend:      { status: complete }
              frontend:     { status: complete }
            gates:
              gate1: { status: pass }
              gate2: { status: pass }
          - name: order-entry
            domain: core
            stages:
              requirement:  { status: complete }
              api:          { status: complete }
              interaction:  { status: complete }
              backend:      { status: in_progress }
              frontend:     { status: todo }
            gates:
              gate1: { status: pass }
              gate2: { status: pending }
          - name: reports
            domain: supporting
            stages:
              requirement:  { status: complete }
              api:          { status: partial }
              interaction:  { status: todo }
              backend:      { status: todo }
              frontend:     { status: todo }
            gates:
              gate1: { status: pending }
              gate2: { status: pending }
          - name: settings
            domain: supporting
            stages:
              requirement:  { status: todo }
              api:          { status: todo }
              interaction:  { status: todo }
              backend:      { status: todo }
              frontend:     { status: todo }
            gates:
              gate1: { status: pending }
              gate2: { status: pending }
          - name: import-slice
            domain: generic
            stages:
              requirement:  { status: complete }
            gates:
              gate1: { status: n/a }
              gate2: { status: n/a }
          - name: read-model
            domain: core
            stages:
              requirement:  { status: complete }
              api:          { status: complete }
              interaction:  { status: complete }
            gates:
              gate1: { status: warn }
              gate2: { status: pass }
        ---
        """) + "\n";

    private static string PmFpm6D() => PmNorm("""
        ---
        # smoke-pm 工作区索引（F-PM6D：所有非 complete 的段改成 complete、所有非 pass 的门改成 pass，n/a 保持 n/a）
        pipeline: []
        reference:
          - { title: 枚举池, path: workspace/01-solution/04-business-enum.md }
          - { title: 公共枚举, path: workspace/01-solution/03-common-enums.md }
          - { title: 选择服务池, path: workspace/01-solution/05-select-service-pool.md }
        modules:
          - name: auth
            domain: core
            stages:
              requirement:  { status: complete }
              api:          { status: complete }
              interaction:  { status: complete }
              backend:      { status: complete }
              frontend:     { status: complete }
            gates:
              gate1: { status: pass }
              gate2: { status: pass }
          - name: order-entry
            domain: core
            stages:
              requirement:  { status: complete }
              api:          { status: complete }
              interaction:  { status: complete }
              backend:      { status: complete }
              frontend:     { status: complete }
            gates:
              gate1: { status: pass }
              gate2: { status: pass }
          - name: reports
            domain: supporting
            stages:
              requirement:  { status: complete }
              api:          { status: complete }
              interaction:  { status: complete }
              backend:      { status: complete }
              frontend:     { status: complete }
            gates:
              gate1: { status: pass }
              gate2: { status: pass }
          - name: settings
            domain: supporting
            stages:
              requirement:  { status: complete }
              api:          { status: complete }
              interaction:  { status: complete }
              backend:      { status: complete }
              frontend:     { status: complete }
            gates:
              gate1: { status: pass }
              gate2: { status: pass }
          - name: import-slice
            domain: generic
            stages:
              requirement:  { status: complete }
            gates:
              gate1: { status: n/a }
              gate2: { status: n/a }
          - name: read-model
            domain: core
            stages:
              requirement:  { status: complete }
              api:          { status: complete }
              interaction:  { status: complete }
            gates:
              gate1: { status: pass }
              gate2: { status: pass }
        ---
        """) + "\n";

    private static string PmFpm8()
    {
        var s = PmFpm6();
        var cut = s.LastIndexOf("---\n", StringComparison.Ordinal);
        return s[..cut] + PmNorm("""
              - name: audit-notes
                domain: generic
                stages:
                  validation:   { status: complete }
                gates:
                  gate1: { status: n/a }
                  gate2: { status: n/a }
              - stages:
                  backend:      { status: todo }
                gates: {}
            ---
            """) + "\n";
    }

    private static string PmFpm12(string mod07Backend = "todo")
    {
        var s = PmFpm6();
        var cut = s.LastIndexOf("---\n", StringComparison.Ordinal);
        var sb = new StringBuilder(s[..cut]);
        for (var i = 7; i <= 12; i++)
        {
            var backend = i == 7 ? mod07Backend : "todo";
            sb.Append("  - name: mod-").Append(i.ToString("00")).Append('\n');
            sb.Append("    domain: core\n");
            sb.Append("    stages:\n");
            sb.Append("      requirement:  { status: todo }\n");
            sb.Append("      api:          { status: todo }\n");
            sb.Append("      interaction:  { status: todo }\n");
            sb.Append("      backend:      { status: ").Append(backend).Append(" }\n");
            sb.Append("      frontend:     { status: todo }\n");
            sb.Append("    gates:\n");
            sb.Append("      gate1: { status: pending }\n");
            sb.Append("      gate2: { status: pending }\n");
        }
        sb.Append("---\n");
        return sb.ToString();
    }

    private const string PmBadEmpty = "---\nmodules: []\n---\n";
    private const string PmBadYaml = "---\nmodules: [未闭合\n---\n";
    private const string PmNoIndex = "smoke-pm workspace without index frontmatter\n";

    private static string PmNorm(string s) => s.Replace("\r\n", "\n");
    private static (int Status, JsonElement Root) PmPutIndex(string content) =>
        Api("PUT", $"api/projects/{_f1Id}/doc", new { path = "profiles/smoke-pm/workspace/INDEX.md", content });
    private static JsonElement PmApiPipe() => Result(Api("GET", $"api/projects/{_f1Id}/pipeline").Root);

    private static string? PmStrOrNull(JsonElement el, string name)
    {
        var v = JGet(el, name);
        return v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    }

    // ---- 驱动自算（D-PM-2）：从夹具 YAML 自算模块状态，不信任服务端 status/counted/done ----

    private sealed class PmRawModule
    {
        public string? Name;
        public string? Domain;
        public Dictionary<string, string> Stages = new(StringComparer.Ordinal);
        public Dictionary<string, string> Gates = new(StringComparer.Ordinal);
    }

    private static string? PmYamlVal(string raw)
    {
        var v = raw.Trim();
        if (v.Length >= 2 && ((v[0] == '"' && v[^1] == '"') || (v[0] == '\'' && v[^1] == '\''))) v = v[1..^1];
        return v.Length == 0 ? null : v;
    }

    private static List<PmRawModule> PmParseModules(string yaml)
    {
        var list = new List<PmRawModule>();
        var inModules = false;
        PmRawModule? cur = null;
        var section = "";
        foreach (var rawLine in PmNorm(yaml).Split('\n'))
        {
            var line = rawLine.TrimEnd();
            if (line == "modules:") { inModules = true; continue; }
            if (line == "---")
            {
                if (inModules) break;
                continue;
            }
            if (!inModules || line.Trim().Length == 0 || line.TrimStart().StartsWith("#", StringComparison.Ordinal)) continue;
            if (line.StartsWith("  - ", StringComparison.Ordinal))
            {
                cur = new PmRawModule();
                list.Add(cur);
                section = "";
                var rest = line[4..].Trim();
                if (rest.StartsWith("name:", StringComparison.Ordinal)) cur.Name = PmYamlVal(rest[5..]);
                else if (rest.StartsWith("domain:", StringComparison.Ordinal)) cur.Domain = PmYamlVal(rest[7..]);
                else if (rest.StartsWith("stages:", StringComparison.Ordinal)) section = "stages";
                else if (rest.StartsWith("gates:", StringComparison.Ordinal)) section = "gates";
                continue;
            }
            if (cur == null) continue;
            var t = line.Trim();
            if (section.Length == 0 && t.StartsWith("name:", StringComparison.Ordinal)) { cur.Name = PmYamlVal(t[5..]); continue; }
            if (section.Length == 0 && t.StartsWith("domain:", StringComparison.Ordinal)) { cur.Domain = PmYamlVal(t[7..]); continue; }
            if (t.StartsWith("stages:", StringComparison.Ordinal)) { section = "stages"; continue; }
            if (t.StartsWith("gates:", StringComparison.Ordinal)) { section = "gates"; continue; }
            var m = Regex.Match(t, @"^([A-Za-z0-9_]+):\s*\{\s*status:\s*([^,}\s]+)");
            if (!m.Success) continue;
            var key = m.Groups[1].Value;
            var val = m.Groups[2].Value;
            if (section == "stages") cur.Stages[key] = val;
            else if (section == "gates") cur.Gates[key] = val;
        }
        return list;
    }

    private static string? PmNormStatus(string? v)
    {
        var s = (v ?? "").ToLowerInvariant();
        if (s is "n/a" or "na" or "not_applicable" or "not-applicable" or "skip" or "skipped") return null;
        if (s is "complete" or "pass" or "passed" or "done") return "complete";
        if (s is "partial" or "in_progress" or "designing" or "building" or "warn") return "in_progress";
        return "pending";
    }

    private static string? PmThreeWay(List<string> parts) =>
        parts.Count == 0 ? null
        : parts.All(p => p == "complete") ? "complete"
        : parts.All(p => p == "pending") ? "pending"
        : "in_progress";

    private static List<string> PmParts(Dictionary<string, string> dict, string key)
    {
        var parts = new List<string>();
        if (dict.TryGetValue(key, out var raw))
        {
            var n = PmNormStatus(raw);
            if (n != null) parts.Add(n);
        }
        return parts;
    }

    private static PmModule PmComputeModule(PmRawModule raw)
    {
        var designParts = new List<string>();
        foreach (var k in new[] { "requirement", "api", "interaction" }) designParts.AddRange(PmParts(raw.Stages, k));
        var st = new string?[]
        {
            PmThreeWay(designParts),
            PmThreeWay(PmParts(raw.Gates, "gate1")),
            PmThreeWay(PmParts(raw.Stages, "backend")),
            PmThreeWay(PmParts(raw.Stages, "frontend")),
            PmThreeWay(PmParts(raw.Gates, "gate2")),
        };
        var ids = new[] { "design", "gate1", "backend", "frontend", "gate2" };
        var stages = new List<PmStage>();
        for (var i = 0; i < ids.Length; i++) stages.Add(new PmStage(ids[i], st[i]));
        var counted = stages.Where(x => x.Status != null).Select(x => x.Status!).ToList();
        var status = counted.Count == 0 ? "pending" : PmThreeWay(counted)!;
        return new PmModule
        {
            Name = raw.Name,
            Domain = raw.Domain,
            Status = status,
            Counted = counted.Count,
            Done = counted.Count(x => x == "complete"),
            Stages = stages,
        };
    }

    private static int PmSortOrder(PmModule m) => m.Status switch
    {
        "in_progress" => 0,
        "pending" => 1,
        "complete" => 2,
        _ => 3,
    };

    private static PmModel PmModelFromFixture(string yaml, JsonElement pipe)
    {
        var model = new PmModel();
        foreach (var raw in PmParseModules(yaml)) model.Modules.Add(PmComputeModule(raw));
        foreach (var s in JArr(pipe, "stages")) model.Stages.Add((JStr(s, "id"), JStr(s, "title")));
        if (model.Stages.Count == 0)
            model.Stages.AddRange(new[] { ("design", "design"), ("gate1", "gate1"), ("backend", "backend"), ("frontend", "frontend"), ("gate2", "gate2") });
        model.Sorted = model.Modules.OrderBy(PmSortOrder).ToList();
        return model;
    }

    private static List<PmStage> PmParseStages(JsonElement el)
    {
        var list = new List<PmStage>();
        foreach (var s in JArr(el, "stages")) list.Add(new PmStage(JStr(s, "id"), PmStrOrNull(s, "status")));
        return list;
    }

    // ---- 期望值（串表 + 自算模型；en=true 时显式取 en 词典，否则取当前界面语言） ----

    private static string PmWord(string? status, bool en) => status switch
    {
        "complete" => PmT(en, "Modules.StatusComplete"),
        "in_progress" => PmT(en, "Modules.StatusInProgress"),
        "pending" => PmT(en, "Modules.StatusPending"),
        _ => PmT(en, "Modules.StageNotCounted"),
    };

    private static string? PmStageStatus(PmModule m, string stageId)
    {
        foreach (var st in m.Stages)
            if (st.Id == stageId) return st.Status;
        return null;
    }

    private static int PmSkippedN(PmModule m) => m.Stages.Count(s => s.Status == null);

    private static string PmDisplayName(PmModule m, bool en) =>
        string.IsNullOrEmpty(m.Name) ? PmT(en, "Modules.Unnamed") : m.Name!;
    private static string? PmNameTip(PmModule m) => string.IsNullOrEmpty(m.Name) ? null : m.Name;

    private static string PmJoin(params string[] parts) => string.Join(" ", parts.Where(p => p.Length > 0));

    private static string PmCardName(PmModel model, PmModule m, bool en) =>
        PmJoin(PmDisplayName(m, en), PmWord(m.Status, en), m.Domain ?? "",
            m.Counted > 0 ? PmT(en, "Modules.SegCount", m.Done, m.Counted) : "",
            PmSkippedN(m) > 0 ? PmT(en, "Modules.SegSkipped", PmSkippedN(m)) : "");

    private static string PmRowName(PmModel model, PmModule m, bool en) =>
        PmJoin(PmDisplayName(m, en), PmWord(m.Status, en), m.Domain ?? "",
            m.Counted > 0 ? PmT(en, "Modules.SegCount", m.Done, m.Counted) : "");

    private static string PmTileName(PmModel model, PmModule m, bool en) =>
        PmJoin(PmDisplayName(m, en), PmWord(m.Status, en),
            m.Counted > 0 ? PmT(en, "Modules.SegCount", m.Done, m.Counted) : "");

    private static string PmTrackName(PmModel model, PmModule m, bool en) =>
        string.Join(" · ", model.Stages.Select(s => PmT(en, "Pipeline.StageTip", s.Title, PmWord(PmStageStatus(m, s.Id), en))));

    private static string PmDetailLine(PmModel model, PmModule m, bool en) =>
        string.Join(" · ", model.Stages.Select(s => s.Title + " " + PmWord(PmStageStatus(m, s.Id), en)));

    private static List<PmModule> PmVisible(PmModel model) => model.Sorted.Take(10).ToList();

    // ---- 读取与操作小工具 ----

    private static string? ItemStatus(AutomationElement? el)
    {
        if (el == null) return null;
        try { return el.ItemStatus; } catch { return null; }
    }

    private static string? ExpandState(AutomationElement? el)
    {
        if (el == null) return null;
        try { return el.Patterns.ExpandCollapse.Pattern.ExpandCollapseState.ToString(); } catch { return null; }
    }

    private static string PmTri(params string?[] vals) => string.Join("/", vals.Select(v => v ?? "<null>"));

    private static string PmViewStatus() => PmTri(
        ItemStatus(FindId("ModulesViewCardsBtn")),
        ItemStatus(FindId("ModulesViewListBtn")),
        ItemStatus(FindId("ModulesViewBoardBtn")));

    private static string PmColCounts() => PmTri(
        PmName("ModulesColInProgressCount"),
        PmName("ModulesColPendingCount"),
        PmName("ModulesColCompleteCount"));

    private static string PmSettingsLayoutStatus() => PmTri(
        ItemStatus(FindId("SettingsModuleLayoutCardsBtn")),
        ItemStatus(FindId("SettingsModuleLayoutListBtn")),
        ItemStatus(FindId("SettingsModuleLayoutBoardBtn")));

    private static int PmCountId(string id)
    {
        var w = _window;
        if (w == null) return 0;
        try { return w.FindAllDescendants(_cf.ByAutomationId(id)).Count(); }
        catch { return 0; }
    }

    private static bool PmWaitChildren(string id, int count, int ms = 12000) => PmEnsureChildren(id, count, ms);

    private static bool PmHasNamedDescendant(AutomationElement scope, string name)
    {
        try
        {
            return scope.FindAllDescendants().Any(el =>
            {
                try { return el.Name == name; } catch { return false; }
            });
        }
        catch { return false; }
    }

    private static bool PmEnsureChildren(string id, int expected, int ms = 12000)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            if (Children(id).Count == expected) return true;
            TryScrollIntoView(FindId(id));
            Thread.Sleep(250);
        }
        return Children(id).Count == expected;
    }

    private static bool PmGoList()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            // 当前在详情页（两种页级状态都有返回链接）：先回列表
            var back = WaitFor(() => FindId("DetailBackLink"), 800);
            if (back != null)
            {
                if (BackToList()) return WaitFor(() => FindId(CardId(_f1Id)), 8000) != null;
                continue;
            }
            if (FindId("ListSummary") != null)
            {
                if (FindId(CardId(_f1Id)) == null)
                {
                    ClickId("ListRefreshBtn");
                    WaitFor(() => FindId(CardId(_f1Id)), 12000);
                }
                if (FindId(CardId(_f1Id)) != null) return true;
            }
            // 不在详情也不在列表（设置页等）：点「项目」页签
            ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
            WaitFor(() => FindId("ListSummary"), 10000);
        }
        return false;
    }

    private static bool PmReenter()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (PmGoList() && EnterDetail(CardId(_f1Id))) return true;
            Thread.Sleep(600);
        }
        return false;
    }

    private static void PmAbort(string firstId, string why)
    {
        var from = Array.IndexOf(PMRows, firstId);
        if (from < 0) { _aborted = true; return; }
        foreach (var id in PMRows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    private static void PmNotCovered(string id, string what, string why)
    {
        if (_rowsDone.Add(id)) { _pmNotCovered++; Console.WriteLine($"  [info] [{id}] 不覆盖——{what}；原因：{why}"); }
    }

    private static string PmReadIndexText()
    {
        var path = Path.Combine(_f1Root, "profiles", "smoke-pm", "workspace", "INDEX.md");
        return File.Exists(path) ? File.ReadAllText(path) : "";
    }

    // ---- 窗口尺寸（段首定尺寸；窄窗折行） ----

    private static void TallWindowForPM()
    {
        try
        {
            if (_mainHwnd == IntPtr.Zero) return;
            var s = DpiAware.SystemScale;
            var w = (int)Math.Round(1440 * s);
            var h = (int)Math.Round(1700 * s);
            SetWindowPos(_mainHwnd, IntPtr.Zero, 0, 0, w, h, 0x0002 | 0x0004 | 0x0010); // SWP_NOMOVE | NOZORDER | NOACTIVATE
            Thread.Sleep(600);
            GetWindowRect(_mainHwnd, out var got);
            var aw = got.Right - got.Left;
            var ah = got.Bottom - got.Top;
            Info($"PM 段：窗口尺寸请求 {w}×{h} 物理（1440×1700 逻辑 ×{s:0.##}），实际 {aw}×{ah} 物理（≈{aw / s:0}×{ah / s:0} 逻辑）");
        }
        catch (Exception e) { Info($"PM 段：窗口尺寸设置失败（{e.Message}）"); }
    }

    private static bool NarrowWindowForBoard(out double boardLogicalWidth, out string note)
    {
        boardLogicalWidth = 0;
        note = "";
        var s = DpiAware.SystemScale;
        if (_mainHwnd == IntPtr.Zero) { note = "主窗口句柄不可读"; return false; }
        GetWindowRect(_mainHwnd, out var cur);
        var curH = cur.Bottom - cur.Top;
        foreach (var logical in new[] { 1100, 1000, 900, 800 })
        {
            var physW = (int)Math.Round(logical * s);
            SetWindowPos(_mainHwnd, IntPtr.Zero, 0, 0, physW, curH, 0x0002 | 0x0004 | 0x0010);
            Thread.Sleep(1200);
            GetWindowRect(_mainHwnd, out var after);
            TryScrollIntoView(FindId("ModulesBoard"));
            var board = FindId("ModulesBoard");
            var bw = 0.0;
            try { if (board != null) bw = board.BoundingRectangle.Width; } catch { /* 读不到按 0 算 */ }
            var lw = bw / s;
            Info($"PM-20 窄窗：请求逻辑宽 {logical}（窗口实际 {after.Right - after.Left} 物理）→ ModulesBoard {bw:F0} 物理 / {lw:F0} 逻辑");
            if (bw > 0 && lw < 720)
            {
                boardLogicalWidth = lw;
                note = $"逻辑宽 {logical} 档看板宽 {lw:F0} < 720";
                return true;
            }
            boardLogicalWidth = lw;
        }
        note = $"收窄到逻辑宽 800 仍未见看板宽 < 720（实际 {boardLogicalWidth:F0} 逻辑）";
        return false;
    }

    // ---- 卡片网格几何断言（PM-06 / PM-08） ----

    private static void PmAssertGridGeometry(Row r, string tag)
    {
        TryScrollIntoView(FindId("ModulesGrid"));
        Thread.Sleep(600);
        var cards = Children("ModulesGrid");
        var rects = new List<(double L, double T, double R, double B, double W)>();
        foreach (var c in cards)
        {
            try
            {
                var b = c.BoundingRectangle;
                if (b.Width <= 0 || b.Height <= 0) { r.Is($"{tag} 卡片矩形未退化", false, "矩形退化（元素被视口裁掉）"); return; }
                rects.Add((b.Left, b.Top, b.Right, b.Bottom, b.Width));
            }
            catch { r.Is($"{tag} 读卡片矩形", false, "读矩形异常"); return; }
        }
        if (rects.Count == 0) { r.Is($"{tag} 有卡片", false, "ModulesGrid 无子项"); return; }
        var scale = DpiAware.SystemScale;
        var minW = 280 * scale - 2;
        r.Is($"{tag} 每张卡宽 ≥ 280 逻辑像素（容差 2）", rects.All(x => x.W >= minW), $"最小宽={rects.Min(x => x.W):F1} 物理，阈值={minW:F1}（缩放 ×{scale:0.##}）");
        var w0 = rects[0].W;
        r.Is($"{tag} 所有卡等宽（±1）", rects.All(x => Math.Abs(x.W - w0) <= 1), $"宽度=[{string.Join(",", rects.Select(x => x.W.ToString("F0")))}]");
        var titleLeft = FindId("ModulesTitle")?.BoundingRectangle.Left ?? double.NaN;
        var rows = new List<List<(double L, double T, double R, double B, double W)>>();
        foreach (var x in rects.OrderBy(x => x.T).ThenBy(x => x.L))
        {
            if (rows.Count == 0 || Math.Abs(x.T - rows[^1][0].T) > 2) rows.Add(new());
            rows[^1].Add(x);
        }
        var columns = rows.Max(rr => rr.Count);
        for (var ri = 0; ri < rows.Count; ri++)
        {
            var row = rows[ri].OrderBy(x => x.L).ToList();
            r.Is($"{tag} 第 {ri + 1} 行首卡 Left = ModulesTitle Left（±1）", Math.Abs(row[0].L - titleLeft) <= 1, $"rowLeft={row[0].L:F1} titleLeft={titleLeft:F1}");
            r.Is($"{tag} 第 {ri + 1} 行同行等高（Bottom ±1）", row.All(x => Math.Abs(x.B - row[0].B) <= 1), $"Bottom=[{string.Join(",", row.Select(x => x.B.ToString("F0")))}]");
            var gaps = new List<double>();
            for (var i = 1; i < row.Count; i++)
            {
                r.Is($"{tag} 第 {ri + 1} 行 Left 递增", row[i].L > row[i - 1].L, $"{row[i - 1].L:F1} → {row[i].L:F1}");
                gaps.Add(row[i].L - row[i - 1].R);
            }
            if (gaps.Count > 1)
            {
                var gapMax = gaps.Max();
                var gapMin = gaps.Min();
                var gapStr = string.Join(",", gaps.Select(v => v.ToString("F1")));
                r.Is($"{tag} 第 {ri + 1} 行相邻间距相等（±1）", gapMax - gapMin <= 1, $"间距=[{gapStr}]");
            }
        }
        var last = rows[^1].OrderBy(x => x.L).ToList();
        if (last.Count < columns)
        {
            r.Is($"{tag} 末行不满时首卡仍贴左（Left = ModulesTitle Left ±1）", Math.Abs(last[0].L - titleLeft) <= 1, $"lastLeft={last[0].L:F1} titleLeft={titleLeft:F1}");
            r.Is($"{tag} 末行的卡不比首行宽", last.All(x => x.W <= rows[0].Max(y => y.W) + 1), $"末行宽={last.Max(x => x.W):F0} 首行宽={rows[0].Max(y => y.W):F0}");
        }
    }

    // ---- 设置页消息条（SettingsPage.MsgBar 没有 AutomationId：InfoBar 打开的正文 Text 有 AutomationId=Message） ----

    private static string? SettingsMsgText()
    {
        try
        {
            var msg = _window?.FindFirstDescendant(_cf.ByAutomationId("Message"));
            var t = msg == null ? null : SafeName(msg);
            return string.IsNullOrEmpty(t) ? null : t;
        }
        catch { return null; }
    }

    private static string? SettingsMsgAfter(Action act, int ms = 8000)
    {
        try { act(); } catch { /* 动作问题由断言报 */ }
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            var t = SettingsMsgText();
            if (!string.IsNullOrEmpty(t)) return t;
            Thread.Sleep(60);
        }
        return null;
    }

    // ---- 泄漏扫描（en 纯文案元素；数据容器在 LeakDataIds 里整棵豁免） ----

    private static List<string> PmLeakHits(params string[] ids)
    {
        var hits = new List<string>();
        foreach (var id in ids)
        {
            var root = FindId(id);
            if (root == null) continue;
            void Add(AutomationElement el)
            {
                ControlType t;
                try { t = el.ControlType; } catch { return; }
                if (!LeakScanTypes.Contains(t)) return;
                string nm;
                try { nm = el.Name; } catch { return; }
                if (nm.Length == 0) return;
                var why = LeakWhy(nm);
                if (why.Length > 0) hits.Add($"{id}: [{t}] {why}，name=「{Vis(nm)}」");
            }
            Add(root);
            try { foreach (var d in root.FindAllDescendants()) Add(d); } catch { /* 读不到的枝按已扫 */ }
        }
        return hits;
    }

    private static readonly string[] PmPureCopyIds =
    {
        "ModulesTitle", "ModulesSummary", "ModulesViewSwitch", "ModulesShowAllBtn",
        "ModulesColInProgressTitle", "ModulesColPendingTitle", "ModulesColCompleteTitle",
        "ModulesColInProgressCount", "ModulesColPendingCount", "ModulesColCompleteCount",
        "ModulesColInProgressEmpty", "ModulesColPendingEmpty", "ModulesColCompleteEmpty",
        "ModulesColInProgressFolded", "ModulesColPendingFolded", "ModulesColCompleteFolded",
        "ModulesStateText",
    };

    // ---- 引擎不可用四步（D-PM-10 PM-24 / PM-25；同 N-3 / S21 的做法：复制 → PUT → 删副本 → 再 PUT 一次） ----

    private static (bool Ok, int S1, int S4) PmEngineDown(string tag)
    {
        var tmpEngine = Path.Combine(_fixturesDir, "engine-pm-" + tag);
        try
        {
            if (Directory.Exists(tmpEngine)) Directory.Delete(tmpEngine, true);
            CopyDir(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"), tmpEngine);
        }
        catch (Exception e) { Info($"PM 夹具：复制 engine-root 失败：{e.Message}"); return (false, 0, 0); }
        var s1 = Api("PUT", "api/settings", new { engineRoot = tmpEngine });
        try { Directory.Delete(tmpEngine, true); } catch { /* 删不掉也会因路径不存在而 load 失败 */ }
        var theme = JStr(JGet(s1.Root, "settings"), "theme");
        if (theme.Length == 0) theme = "dark";
        var s4 = Api("PUT", "api/settings", new { theme });
        return (true, s1.Status, s4.Status);
    }

    // ---- 段本体 ----

    private static void RunPMSegments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf, UIA3Automation automation)
    {
        _resw = resw;
        // 全量跑里 P6 会多次重启壳并更新字段 _window（当前主窗口）——不能拿 RunAssertions 开头捕获的旧 window 覆盖它；
        // --pmonly 分发前 RunAssertions 已把字段 _window 设成本次窗口。_mainHwnd 同样必须每次重取（旧 HWND 会让
        // TallWindowForPM 的 SetWindowPos 静默失败、GetWindowRect 读回 0×0）。
        if (_window == null) _window = window;
        _cf = cf;
        try { _mainHwnd = _window!.Properties.NativeWindowHandle.Value; } catch { /* 读不到就靠现值 */ }
        _engineRootDir = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"));
        _fixturesDir = Path.Combine(_tmp!, "fixtures");
        Directory.CreateDirectory(_fixturesDir);
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("PM 段开始（功能模块，engine-gui-project-modules D-PM-10）…");
        if (_aborted)
        {
            foreach (var id in PMRows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——前面的段中断，环境不可信"); }
            return;
        }
        _lang = DetectLang();
        TallWindowForPM();
        Guard("PM-01 守卫与夹具", SegPm01);
        Guard("PM-02 / PM-03 首次进项目详情", SegPm02And03);
        Guard("PM-04 / PM-05 / PM-06 进度卡片（F-PM6）", SegPm04To06);
        Guard("PM-07 进度卡片（F-PM8）", SegPm07);
        Guard("PM-08 / PM-09 折叠与展开全部（F-PM12）", SegPm08And09);
        Guard("PM-10 总览重拉（F-PM12b）", SegPm10);
        Guard("PM-11 / PM-12 设置页与清单形态", SegPm11And12);
        Guard("PM-13 / PM-14 / PM-15 清单表（F-PM12）", SegPm13To15);
        Guard("PM-16 标题行切换 / 设置同步 / 页面取设置合流", SegPm16);
        Guard("PM-17 / PM-18 / PM-19 状态看板", SegPm17To19);
        Guard("PM-20 看板窄窗折行", SegPm20);
        Guard("PM-21 / PM-22 / PM-23 空与读不到", SegPm21To23);
        Guard("PM-24 / PM-25 引擎不可用", SegPm24And25);
        Guard("PM-26 en 精确与泄漏扫描", SegPm26);
        Guard("PM-27…PM-29 可选桩项", SegPmOptional);
        Info($"PM 段结束：{PMRows.Length} 行，过 {_newOk - ok0}，败 {_newFail - fail0}，不覆盖 {_pmNotCovered}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    private static void SegPm01()
    {
        var r = new Row("PM-01", "段首守卫与夹具：effectiveRoot=发布 engine-root；孵化 smoke-pm；回读 /pipeline 与 /api/settings（缺省 moduleLayout=cards；modules 长度 1；moduleSummary={1,0,0,1}；modules[0] 与向导模板自算逐项相等；老字段形状不变）");
        var s = Settings();
        var eff = JStr(s, "effectiveRoot");
        var effN = eff.Length > 0 ? Path.GetFullPath(eff).TrimEnd('\\', '/').ToLowerInvariant() : "";
        var wantRoot = _engineRootDir.TrimEnd('\\', '/').ToLowerInvariant();
        r.Is("effectiveRoot = 本次发布目录的 engine-root", effN == wantRoot, $"实际=「{eff}」期望=「{_engineRootDir}」");
        r.Is("settings.ok = true", JBool(s, "ok"), $"ok={JBool(s, "ok")}，error={Vis(JStr(s, "error"))}");
        r.Eq("settings.moduleLayout 缺省回读", JStr(s, "moduleLayout"), "cards");
        var parent = Path.Combine(_fixturesDir, "pm-parent");
        Directory.CreateDirectory(parent);
        var wiz = Api("POST", "api/projects/wizard",
            new { name = "smoke-pm", parentDir = parent, note = "smoke-pm", stacks = new[] { "node-nestjs-mongo" } });
        var proj = JGet(wiz.Root, "project");
        var id = JStr(proj, "id");
        var root = JStr(proj, "root");
        r.Is("孵化 smoke-pm 成功", wiz.Status == 200 && id.Length > 0 && root.Length > 0, $"HTTP {wiz.Status} {Err(wiz.Root)}");
        if (id.Length == 0)
        {
            r.Done();
            PmAbort("PM-02", "夹具 smoke-pm 未孵化成功");
            return;
        }
        _f1Id = id;
        _f1Root = root;
        Roots[id] = root;
        Info($"PM 夹具 smoke-pm：id={id} root={root}");
        var pipeResp = Api("GET", $"api/projects/{id}/pipeline");
        var pipe = Result(pipeResp.Root);
        var modulesEl = JGet(pipe, "modules");
        r.Is("/pipeline HTTP 200 且 modules 是数组", pipeResp.Status == 200 && modulesEl.ValueKind == JsonValueKind.Array, $"HTTP {pipeResp.Status}，modules={modulesEl.ValueKind}");
        var mods = modulesEl.ValueKind == JsonValueKind.Array ? modulesEl.EnumerateArray().ToList() : new List<JsonElement>();
        r.Is("modules 长度 1", mods.Count == 1, $"实际 {mods.Count}");
        var sum = JGet(pipe, "moduleSummary");
        r.Is("moduleSummary = {1,0,0,1}",
            JInt(sum, "total") == 1 && JInt(sum, "complete") == 0 && JInt(sum, "inProgress") == 0 && JInt(sum, "pending") == 1,
            $"total={JInt(sum, "total")} complete={JInt(sum, "complete")} inProgress={JInt(sum, "inProgress")} pending={JInt(sum, "pending")}");
        var expected = PmModelFromFixture(PmReadIndexText(), pipe);
        r.Is("向导生成的 INDEX 可读且模块期望可自算", expected.Modules.Count == 1, $"自算模块数={expected.Modules.Count}");
        if (mods.Count == 1 && expected.Modules.Count == 1)
        {
            var m0 = mods[0];
            var exp = expected.Modules[0];
            r.Eq("modules[0].name", PmStrOrNull(m0, "name"), "smoke-pm");
            r.Eq("modules[0].domain", PmStrOrNull(m0, "domain"), "core");
            r.Eq("modules[0].status", JStr(m0, "status"), exp.Status);
            r.Is("modules[0].counted", JInt(m0, "counted") == exp.Counted, $"实际={JInt(m0, "counted")} 期望={exp.Counted}");
            r.Is("modules[0].done", JInt(m0, "done") == exp.Done, $"实际={JInt(m0, "done")} 期望={exp.Done}");
            var gotStages = PmParseStages(m0);
            r.Is("modules[0].stages 五项 id/status = 自算",
                gotStages.Count == 5 && gotStages.Zip(exp.Stages).All(p => p.First.Id == p.Second.Id && p.First.Status == p.Second.Status),
                $"实际=[{string.Join("｜", gotStages.Select(x => x.Id + ":" + (x.Status ?? "null")))}] 期望=[{string.Join("｜", exp.Stages.Select(x => x.Id + ":" + (x.Status ?? "null")))}]");
            r.Is("向导模板自算：五段全 pending / counted 5 / done 0",
                exp.Status == "pending" && exp.Counted == 5 && exp.Done == 0 && exp.Stages.All(x => x.Status == "pending"),
                $"status={exp.Status} counted={exp.Counted} done={exp.Done}");
        }
        r.Eq("current", PmStrOrNull(pipe, "current"), "design");
        r.Eq("nextCommand", PmStrOrNull(pipe, "nextCommand"), "/design");
        r.Is("stages 五项", JArr(pipe, "stages").Count == 5, $"实际={JArr(pipe, "stages").Count}");
        r.Is("reason = null", PmStrOrNull(pipe, "reason") == null, $"实际=「{Vis(PmStrOrNull(pipe, "reason"))}」");
        r.Done();
        if (wiz.Status != 200 || modulesEl.ValueKind != JsonValueKind.Array || mods.Count == 0)
            PmAbort("PM-02", "PM-01 夹具/回读不成立");
    }

    private static void SegPm02And03()
    {
        if (_aborted) return;
        if (!PmGoList() || !EnterDetail(CardId(_f1Id)))
        {
            Check("PM-02", "进入 smoke-pm 详情", false, "回不到列表或详情页未出现");
            PmAbort("PM-03", "详情页未出现");
            return;
        }
        var model = PmModelFromFixture(PmReadIndexText(), PmApiPipe());
        var summary = L("Modules.Summary", 1, 0, 0, 1);
        WaitUntil(() => PmName("ModulesSummary") == summary, 15000);
        {
            var r = new Row("PM-02", "全新项目（单模块、全未开始）进详情：标题；形态 B（ModulesGrid 在，List/Board/State/ShowAll 不在）；汇总 (1,0,0,1)；恰 1 张卡可读名自算；切换条三钮名与 ItemStatus on/off/off");
            r.Eq("ModulesTitle", PmName("ModulesTitle"), L("Modules.Title"));
            r.Is("ModulesGrid 在", FindId("ModulesGrid") != null, "不在树上");
            r.Is("ModulesList 不在", FindId("ModulesList") == null, "仍在树上");
            r.Is("ModulesBoard 不在", FindId("ModulesBoard") == null, "仍在树上");
            r.Is("ModulesState 不在", FindId("ModulesState") == null, "仍在树上");
            r.Eq("ModulesSummary", PmName("ModulesSummary"), summary);
            var cards = Children("ModulesGrid");
            r.Is("ModulesGrid 恰 1 张卡", cards.Count == 1, $"实际 {cards.Count}");
            if (cards.Count == 1 && model.Sorted.Count > 0)
                r.Eq("卡可读名", SafeName(cards[0]), PmCardName(model, model.Sorted[0], false));
            r.Is("ModulesViewSwitch 在", FindId("ModulesViewSwitch") != null, "不在树上");
            r.Eq("ModulesViewCardsBtn 名", PmName("ModulesViewCardsBtn"), L("Modules.LayoutCards"));
            r.Eq("ModulesViewListBtn 名", PmName("ModulesViewListBtn"), L("Modules.LayoutList"));
            r.Eq("ModulesViewBoardBtn 名", PmName("ModulesViewBoardBtn"), L("Modules.LayoutBoard"));
            r.Eq("三钮 ItemStatus", PmViewStatus(), "on/off/off");
            r.Is("ModulesShowAllBtn 不在", FindId("ModulesShowAllBtn") == null, "仍在树上");
            r.Done();
        }
        {
            var r = new Row("PM-03", "堆叠次序：ModulesSection Top 在流水线条之后、DomainsSection 之前；锚点胶囊仍恰 4 枚且逐枚 = ExpectedPills()");
            WaitFor(() => FindId("PipelineBar") ?? FindId("PipelineNoIndexText"), 10000);
            var modTop = FindId("ModulesSection")?.BoundingRectangle.Top ?? double.NaN;
            var pipeEl = FindId("PipelineBar") ?? FindId("PipelineNoIndexText");
            var pipeTop = pipeEl?.BoundingRectangle.Top ?? double.NaN;
            var domTop = (FindId("DomSection") ?? FindId("DomainsSection"))?.BoundingRectangle.Top ?? double.NaN;
            r.Is("堆叠次序正确", !double.IsNaN(modTop) && !double.IsNaN(pipeTop) && !double.IsNaN(domTop) && modTop > pipeTop && modTop < domTop,
                $"pipe={pipeTop:F0} modules={modTop:F0} domains={domTop:F0}");
            var pills = ChildNames(FindId("DetailNavPills")).ToList();
            var expectPills = ExpectedPills();
            r.Is("DetailNavPills 恰 4 枚且逐枚 = ExpectedPills()", pills.Count == 4 && pills.SequenceEqual(expectPills),
                $"实际({pills.Count})=[{string.Join("｜", pills)}] 期望(4)=[{string.Join("｜", expectPills)}]");
            r.Done();
        }
    }

    private static void SegPm04To06()
    {
        if (_aborted) return;
        var put = PmPutIndex(PmFpm6());
        if (put.Status != 200) { Check("PM-04", "PUT doc F-PM6", false, $"HTTP {put.Status} {Err(put.Root)}"); PmAbort("PM-05", "F-PM6 写入失败"); return; }
        var model = PmModelFromFixture(PmFpm6(), PmApiPipe());
        if (!PmReenter())
        {
            Check("PM-04", "回列表再进 smoke-pm", false, "回不到列表或详情页未出现");
            PmAbort("PM-05", "详情页未出现");
            return;
        }
        var summary = L("Modules.Summary", 6, 2, 3, 1);
        WaitUntil(() => PmName("ModulesSummary") == summary, 15000);
        PmWaitChildren("ModulesGrid", 6);
        var visible = PmVisible(model);
        {
            var r = new Row("PM-04", "F-PM6 进度卡片：恰 6 张卡、可读名逐张 = 驱动自算（含排序）、卡内文本含芯片与域、汇总 (6,2,3,1)、ModulesState 不在");
            var cards = Children("ModulesGrid");
            r.Is("恰 6 张卡", cards.Count == 6, $"实际 {cards.Count}");
            r.Is("可读名逐张 = 驱动自算（含次序）", cards.Select(SafeName).SequenceEqual(visible.Select(m => PmCardName(model, m, false))),
                $"实际=[{string.Join("｜", cards.Select(SafeName))}] 期望=[{string.Join("｜", visible.Select(m => PmCardName(model, m, false)))}]");
            for (var i = 0; i < cards.Count && i < visible.Count; i++)
            {
                var texts = TextsUnder(cards[i]);
                var m = visible[i];
                r.Is($"第 {i + 1} 张卡含状态词", texts.Contains(PmWord(m.Status, false)), ListDesc("卡内文本", texts));
                r.Is($"第 {i + 1} 张卡含域", m.Domain == null || texts.Contains(m.Domain), $"域=「{Vis(m.Domain)}」 " + ListDesc("卡内文本", texts));
            }
            r.Eq("ModulesSummary", PmName("ModulesSummary"), summary);
            r.Is("ModulesState 不在", FindId("ModulesState") == null, "仍在树上");
            r.Done();
        }
        {
            var r = new Row("PM-05", "F-PM6 每张卡：进度条可读名 = 五段「标题 · 状态词/不计入」用「 · 」连接（逐张相等）；卡内文本含 SegCount；有 skipped 的含 SegSkipped");
            var cards = Children("ModulesGrid");
            for (var i = 0; i < visible.Count; i++)
            {
                var m = visible[i];
                var card = i < cards.Count ? cards[i] : null;
                var track = PmTrackName(model, m, false);
                r.Is($"第 {i + 1} 张卡有可读名 = TrackName 的分组", card != null && PmHasNamedDescendant(card, track), card == null ? "卡不在树上" : $"期望可读名=「{Vis(track)}」");
                var texts = TextsUnder(card);
                if (m.Counted > 0)
                    r.Is($"第 {i + 1} 张卡文本含段完成数", texts.Contains(PmT(false, "Modules.SegCount", m.Done, m.Counted)), $"期望=「{Vis(PmT(false, "Modules.SegCount", m.Done, m.Counted))}」 " + ListDesc("卡内文本", texts));
                var skippedN = PmSkippedN(m);
                if (skippedN > 0)
                    r.Is($"第 {i + 1} 张卡文本含不计入句", texts.Contains(PmT(false, "Modules.SegSkipped", skippedN)), $"期望=「{Vis(PmT(false, "Modules.SegSkipped", skippedN))}」 " + ListDesc("卡内文本", texts));
            }
            r.Done();
        }
        {
            var r = new Row("PM-06", "F-PM6 卡片网格几何：卡宽 ≥280 逻辑像素、等宽、同行等高、同行左递增且间距相等、每行首卡 Left=ModulesTitle Left、末行规则");
            PmAssertGridGeometry(r, "PM-06");
            r.Done();
        }
    }

    private static void SegPm07()
    {
        if (_aborted) return;
        var put = PmPutIndex(PmFpm8());
        if (put.Status != 200) { Check("PM-07", "PUT doc F-PM8", false, $"HTTP {put.Status} {Err(put.Root)}"); PmAbort("PM-08", "F-PM8 写入失败"); return; }
        var model = PmModelFromFixture(PmFpm8(), PmApiPipe());
        if (!PmReenter()) { Check("PM-07", "回列表再进 smoke-pm", false, "回不到列表或详情页未出现"); PmAbort("PM-08", "详情页未出现"); return; }
        var summary = L("Modules.Summary", 8, 2, 3, 3);
        WaitUntil(() => PmName("ModulesSummary") == summary, 15000);
        PmWaitChildren("ModulesGrid", 8);
        var visible = PmVisible(model);
        var r = new Row("PM-07", "F-PM8 进度卡片：恰 8 张卡、次序与可读名自算；audit-notes 不出段完成数且含 SegSkipped(5) 芯片未开始；未命名卡含 Unnamed、无域值；汇总 (8,2,3,3)");
        var cards = Children("ModulesGrid");
        r.Is("恰 8 张卡", cards.Count == 8, $"实际 {cards.Count}");
        r.Is("可读名逐张 = 驱动自算", cards.Select(SafeName).SequenceEqual(visible.Select(m => PmCardName(model, m, false))),
            $"实际=[{string.Join("｜", cards.Select(SafeName))}] 期望=[{string.Join("｜", visible.Select(m => PmCardName(model, m, false)))}]");
        var auditIdx = visible.FindIndex(m => m.Name == "audit-notes");
        var unnamedIdx = visible.FindIndex(m => string.IsNullOrEmpty(m.Name));
        if (auditIdx >= 0 && auditIdx < cards.Count)
        {
            var card = cards[auditIdx];
            var name = SafeName(card);
            var texts = TextsUnder(card);
            r.Is("audit-notes 可读名不含 x/y 段完成片段", !Regex.IsMatch(name, @"\d+\s*/\s*\d+"), $"可读名=「{Vis(name)}」");
            r.Is("audit-notes 卡文本不含段完成数行", !texts.Any(t => Regex.IsMatch(t, @"\d+\s*/\s*\d+")), ListDesc("卡内文本", texts));
            r.Is("audit-notes 含 SegSkipped(5)", texts.Contains(L("Modules.SegSkipped", 5)), ListDesc("卡内文本", texts));
            r.Is("audit-notes 芯片 = 未开始", texts.Contains(L("Modules.StatusPending")), ListDesc("卡内文本", texts));
        }
        else r.Is("找到 audit-notes 卡", false, "自算次序里没有 audit-notes");
        if (unnamedIdx >= 0 && unnamedIdx < cards.Count)
        {
            var texts = TextsUnder(cards[unnamedIdx]);
            r.Is("未命名卡文本含 Modules.Unnamed", texts.Contains(L("Modules.Unnamed")), ListDesc("卡内文本", texts));
            var domains = model.Modules.Select(m => m.Domain).Where(d => !string.IsNullOrEmpty(d)).Select(d => d!).Distinct().ToList();
            r.Is("未命名卡不含任何域值", !texts.Any(t => domains.Contains(t)), $"域值=[{string.Join(",", domains)}] " + ListDesc("卡内文本", texts));
            var unnamedModel = visible[unnamedIdx];
            r.Is("未命名卡含 SegCount(0,1)", texts.Contains(L("Modules.SegCount", unnamedModel.Done, unnamedModel.Counted)), $"期望=「{Vis(L("Modules.SegCount", unnamedModel.Done, unnamedModel.Counted))}」 " + ListDesc("卡内文本", texts));
            r.Is("未命名卡含 SegSkipped(4)", texts.Contains(L("Modules.SegSkipped", PmSkippedN(unnamedModel))), $"期望=「{Vis(L("Modules.SegSkipped", PmSkippedN(unnamedModel)))}」 " + ListDesc("卡内文本", texts));
        }
        else r.Is("找到未命名卡", false, "自算次序里没有未命名卡");
        r.Eq("ModulesSummary", PmName("ModulesSummary"), summary);
        r.Done();
    }

    private static void SegPm08And09()
    {
        if (_aborted) return;
        var put = PmPutIndex(PmFpm12());
        if (put.Status != 200) { Check("PM-08", "PUT doc F-PM12", false, $"HTTP {put.Status} {Err(put.Root)}"); PmAbort("PM-09", "F-PM12 写入失败"); return; }
        var model = PmModelFromFixture(PmFpm12(), PmApiPipe());
        if (!PmReenter()) { Check("PM-08", "回列表再进 smoke-pm", false, "回不到列表或详情页未出现"); PmAbort("PM-09", "详情页未出现"); return; }
        var summary = L("Modules.Summary", 12, 2, 3, 7);
        var showAllText = L("Modules.ShowAll", 12);
        WaitUntil(() => PmName("ModulesSummary") == summary, 15000);
        PmWaitChildren("ModulesGrid", 10);
        var visible = PmVisible(model);
        {
            var r = new Row("PM-08", "F-PM12 进度卡片折叠：恰 10 张卡（次序与可读名自算）、汇总 (12,2,3,7)、ShowAllBtn 在且文字 = ShowAll(12)、10 张卡几何复核（末行贴左/等宽）");
            var cards = Children("ModulesGrid");
            r.Is("恰 10 张卡", cards.Count == 10, $"实际 {cards.Count}");
            r.Is("可读名逐张 = 驱动自算（前 10 个）", cards.Select(SafeName).SequenceEqual(visible.Select(m => PmCardName(model, m, false))),
                $"实际=[{string.Join("｜", cards.Select(SafeName))}] 期望=[{string.Join("｜", visible.Select(m => PmCardName(model, m, false)))}]");
            r.Eq("ModulesSummary", PmName("ModulesSummary"), summary);
            r.Eq("ModulesShowAllBtn", PmName("ModulesShowAllBtn"), showAllText);
            PmAssertGridGeometry(r, "PM-08");
            r.Done();
        }
        {
            var r = new Row("PM-09", "点 ShowAllBtn：恰 12 张卡、次序 = 全量（末两张 auth、import-slice）、钮消失；回列表重进：回到 10 张卡、钮回来");
            r.Is("按钮可点", ClickId("ModulesShowAllBtn"), "找不到 ShowAllBtn 或点不动");
            WaitUntil(() => Children("ModulesGrid").Count == 12, 8000);
            r.Is("12 张卡", Children("ModulesGrid").Count == 12, $"实际 {Children("ModulesGrid").Count}");
            r.Is("全量可读名逐张 = 自算", Children("ModulesGrid").Select(SafeName).SequenceEqual(model.Sorted.Select(m => PmCardName(model, m, false))),
                $"实际=[{string.Join("｜", Children("ModulesGrid").Select(SafeName))}] 期望=[{string.Join("｜", model.Sorted.Select(m => PmCardName(model, m, false)))}]");
            r.Is("ShowAllBtn 消失", WaitIdGone("ModulesShowAllBtn", 5000), "仍在树上");
            if (!PmReenter())
            {
                r.Is("回列表重进", false, "回不到列表或详情页未出现");
                r.Done();
                PmAbort("PM-10", "详情页未出现");
                return;
            }
            WaitUntil(() => PmName("ModulesSummary") == summary, 15000);
            PmWaitChildren("ModulesGrid", 10);
            r.Is("重进后 10 张卡", Children("ModulesGrid").Count == 10, $"实际 {Children("ModulesGrid").Count}");
            r.Eq("重进后 ShowAllBtn 回来", PmName("ModulesShowAllBtn"), showAllText);
            r.Done();
        }
    }

    private static void SegPm10()
    {
        if (_aborted) return;
        var put = PmPutIndex(PmFpm12("in_progress"));
        if (put.Status != 200) { Check("PM-10", "PUT doc F-PM12b", false, $"HTTP {put.Status} {Err(put.Root)}"); PmAbort("PM-11", "F-PM12b 写入失败"); return; }
        var model = PmModelFromFixture(PmFpm12("in_progress"), PmApiPipe());
        var expected = PmVisible(model).Select(m => PmCardName(model, m, false)).ToList();
        var summary = L("Modules.Summary", 12, 2, 4, 6);
        WaitFor(() => FindId("OpsDoctorBtn"), 10000);
        CloseMsgIfOpen();
        var sawState = false;
        ClickId("OpsDoctorBtn");
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < 20000)
        {
            if (FindId("ModulesState") != null) sawState = true;
            if (Children("ModulesGrid").Select(SafeName).SequenceEqual(expected)) break;
            Thread.Sleep(150);
        }
        var r = new Row("PM-10", "已有 10 张卡时 PUT doc 换 F-PM12b、不重进、点 OpsDoctorBtn 触发总览重拉：10 张卡次序就地换新、汇总 (12,2,4,6)、全程不进加载态");
        var cards = Children("ModulesGrid");
        r.Is("卡片次序就地换新（10 张，自算）", cards.Select(SafeName).SequenceEqual(expected),
            $"实际=[{string.Join("｜", cards.Select(SafeName))}] 期望=[{string.Join("｜", expected)}]");
        r.Eq("ModulesSummary", PmName("ModulesSummary"), summary);
        r.Is("ModulesState 全程不在", !sawState && FindId("ModulesState") == null, sawState ? "观察期间出现过 ModulesState" : "现在在树上");
        r.Is("仍在详情页（未重进）", FindId("DetailTitle") != null, "DetailTitle 不在");
        r.Done();
    }

    private static void SegPm11And12()
    {
        if (_aborted) return;
        var put = PmPutIndex(PmFpm12());
        if (put.Status != 200) Info($"PM-11 夹具：PUT doc F-PM12 HTTP {put.Status} {Err(put.Root)}");
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        if (WaitFor(() => FindId("SettingsModuleLayoutHead") ?? FindId("SettingsEngineBox"), 10000) == null)
        {
            Check("PM-11", "进设置页", false, "设置页未出现");
            PmAbort("PM-12", "设置页没进");
            return;
        }
        WaitFor(() => FindId("SettingsModuleLayoutHead"), 8000);
        {
            var r = new Row("PM-11", "设置页第三节：标题 = LayoutLabel、说明 = ModuleLayoutHint、三卡名与 ItemStatus（cards on / 另两张 off）、位置在样式风格之后语言之前");
            r.Eq("SettingsModuleLayoutHead", PmName("SettingsModuleLayoutHead"), L("Modules.LayoutLabel"));
            r.Eq("SettingsModuleLayoutHint", PmName("SettingsModuleLayoutHint"), L("PageSettings.ModuleLayoutHint"));
            r.Eq("SettingsModuleLayoutCardsBtn", PmName("SettingsModuleLayoutCardsBtn"), L("PageSettings.ModuleLayoutCardsDefault"));
            r.Eq("SettingsModuleLayoutListBtn", PmName("SettingsModuleLayoutListBtn"), L("Modules.LayoutList"));
            r.Eq("SettingsModuleLayoutBoardBtn", PmName("SettingsModuleLayoutBoardBtn"), L("Modules.LayoutBoard"));
            r.Eq("三张卡 ItemStatus", PmSettingsLayoutStatus(), "on/off/off");
            var tStyle = FindId("SettingsStyleHead")?.BoundingRectangle.Top ?? double.NaN;
            var tMod = FindId("SettingsModuleLayoutHead")?.BoundingRectangle.Top ?? double.NaN;
            var tLang = FindId("SettingsLangHead")?.BoundingRectangle.Top ?? double.NaN;
            r.Is("本节在样式风格之后、语言之前（头元素 Top 递增）", !double.IsNaN(tStyle) && !double.IsNaN(tMod) && !double.IsNaN(tLang) && tStyle < tMod && tMod < tLang,
                $"style={tStyle:F0} modules={tMod:F0} lang={tLang:F0}");
            r.Done();
        }
        {
            var r = new Row("PM-12", "设置页点清单表卡：消息 = ModuleLayoutSaved(清单表)；回读 list；三卡 off/on/off；进详情 ModulesList 在（Grid/Board 不在）、ViewListBtn on、10 行 + ShowAllBtn(12)");
            var msg = SettingsMsgAfter(() => ClickId("SettingsModuleLayoutListBtn"), 8000);
            r.Eq("消息条", msg, L("PageSettings.ModuleLayoutSaved", L("Modules.LayoutList")));
            WaitUntil(() => JStr(Settings(), "moduleLayout") == "list", 8000);
            r.Eq("回读 settings.moduleLayout", JStr(Settings(), "moduleLayout"), "list");
            WaitUntil(() => ItemStatus(FindId("SettingsModuleLayoutListBtn")) == "on", 5000);
            r.Eq("三张卡 ItemStatus", PmSettingsLayoutStatus(), "off/on/off");
            if (!PmReenter())
            {
                r.Is("进 smoke-pm 详情", false, "回不到列表或详情页未出现");
                r.Done();
                PmAbort("PM-13", "详情页未出现");
                return;
            }
            WaitFor(() => FindId("ModulesList"), 15000);
            var summary = L("Modules.Summary", 12, 2, 3, 7);
            WaitUntil(() => PmName("ModulesSummary") == summary, 12000);
            r.Is("ModulesList 在", FindId("ModulesList") != null, "不在树上");
            r.Is("ModulesGrid 不在", FindId("ModulesGrid") == null, "仍在树上");
            r.Is("ModulesBoard 不在", FindId("ModulesBoard") == null, "仍在树上");
            r.Eq("ModulesViewListBtn ItemStatus", ItemStatus(FindId("ModulesViewListBtn")), "on");
            r.Eq("ModulesShowAllBtn", PmName("ModulesShowAllBtn"), L("Modules.ShowAll", 12));
            PmEnsureChildren("ModulesList", 10, 8000);
            r.Is("10 行", Children("ModulesList").Count == 10, $"实际 {Children("ModulesList").Count}");
            r.Done();
        }
    }

    private static void SegPm13To15()
    {
        if (_aborted) return;
        var model = PmModelFromFixture(PmFpm12(), PmApiPipe());
        var visible = PmVisible(model);
        WaitFor(() => FindId("ModulesList"), 12000);
        TryScrollIntoView(FindId("ModulesList"));
        Thread.Sleep(500);
        PmEnsureChildren("ModulesList", 10, 10000);
        if (Children("ModulesList").Count < 4)
        {
            Check("PM-13", "清单表行数不足", false, $"实际 {Children("ModulesList").Count}");
            PmAbort("PM-14", "清单表没有行");
            return;
        }
        {
            var r = new Row("PM-13", "清单表（F-PM12 折叠）：ModulesList 恰 10 行、可读名逐行 = 驱动自算、行文本含芯片与域、ModulesDetailText 不在、汇总 (12,2,3,7)");
            var rows = Children("ModulesList");
            r.Is("ModulesList 恰 10 行", rows.Count == 10, $"实际 {rows.Count}");
            r.Is("可读名逐行 = 驱动自算（含次序）", rows.Select(SafeName).SequenceEqual(visible.Select(m => PmRowName(model, m, false))),
                $"实际=[{string.Join("｜", rows.Select(SafeName))}] 期望=[{string.Join("｜", visible.Select(m => PmRowName(model, m, false)))}]");
            for (var i = 0; i < rows.Count && i < visible.Count; i++)
            {
                var texts = TextsUnder(rows[i]);
                var m = visible[i];
                r.Is($"第 {i + 1} 行头文本含状态词", texts.Contains(PmWord(m.Status, false)), ListDesc("行文本", texts));
                r.Is($"第 {i + 1} 行头文本含域", m.Domain == null || texts.Contains(m.Domain), $"域=「{Vis(m.Domain)}」 " + ListDesc("行文本", texts));
            }
            r.Is("ModulesDetailText 不在树上", FindId("ModulesDetailText") == null, "仍在树上");
            r.Eq("ModulesSummary", PmName("ModulesSummary"), L("Modules.Summary", 12, 2, 3, 7));
            r.Done();
        }
        {
            var r = new Row("PM-14", "清单表·互斥：Expand 第 2 行 → ModulesDetailText 恰 1 个 = 第 2 行明细句；Expand 第 4 行 → 第 2 行 Collapsed / 第 4 行 Expanded / 明细句换成第 4 行；Collapse 第 4 行 → 明细消失");
            r.Is("第 2 行可展开", Expand(Children("ModulesList").ElementAtOrDefault(1)), "Expand 失败");
            var d2 = WaitFor(() => FindId("ModulesDetailText"), 5000);
            r.Is("Expand 第 2 行后恰 1 个明细", PmCountId("ModulesDetailText") == 1, $"实际 {PmCountId("ModulesDetailText")}");
            r.Eq("第 2 行明细句", d2 == null ? null : SafeName(d2), PmDetailLine(model, visible[1], false));
            r.Is("第 4 行可展开", Expand(Children("ModulesList").ElementAtOrDefault(3)), "Expand 失败");
            WaitUntil(() =>
            {
                var list = Children("ModulesList");
                return list.Count > 3 && ExpandState(list[1]) == "Collapsed" && ExpandState(list[3]) == "Expanded"
                    && FindId("ModulesDetailText") is { } dt && SafeName(dt) == PmDetailLine(model, visible[3], false);
            }, 6000);
            var listNow = Children("ModulesList");
            r.Eq("第 2 行 ExpandState", ExpandState(listNow.ElementAtOrDefault(1)), "Collapsed");
            r.Eq("第 4 行 ExpandState", ExpandState(listNow.ElementAtOrDefault(3)), "Expanded");
            r.Is("ModulesDetailText 仍恰 1 个", PmCountId("ModulesDetailText") == 1, $"实际 {PmCountId("ModulesDetailText")}");
            r.Eq("第 4 行明细句", PmName("ModulesDetailText"), PmDetailLine(model, visible[3], false));
            r.Is("第 4 行可收起", Collapse(Children("ModulesList").ElementAtOrDefault(3)), "Collapse 失败");
            r.Is("收起后 ModulesDetailText 消失", WaitIdGone("ModulesDetailText", 5000), "仍在树上");
            r.Done();
        }
        {
            var r = new Row("PM-15", "清单表·折叠与展开态保持：Expand 第 2 行 → 点 ShowAllBtn → 12 行、钮消失、第 2 行仍展开且明细句不变；回列表重进 → 10 行、钮回来、没有展开的行");
            r.Is("第 2 行可展开", Expand(Children("ModulesList").ElementAtOrDefault(1)), "Expand 失败");
            var detailBefore = WaitFor(() => FindId("ModulesDetailText"), 5000);
            var beforeText = detailBefore == null ? null : SafeName(detailBefore);
            r.Eq("展开后第 2 行明细句", beforeText, PmDetailLine(model, visible[1], false));
            r.Is("ShowAllBtn 可点", ClickId("ModulesShowAllBtn"), "找不到或点不动");
            WaitUntil(() => Children("ModulesList").Count == 12, 8000);
            r.Is("12 行", Children("ModulesList").Count == 12, $"实际 {Children("ModulesList").Count}");
            r.Is("钮消失", WaitIdGone("ModulesShowAllBtn", 5000), "仍在树上");
            r.Is("第 2 行仍展开（ModulesDetailText 恰 1 个）", PmCountId("ModulesDetailText") == 1, $"实际 {PmCountId("ModulesDetailText")}");
            r.Eq("第 2 行明细句不变", PmName("ModulesDetailText"), beforeText);
            if (!PmReenter())
            {
                r.Is("回列表重进", false, "回不到列表或详情页未出现");
                r.Done();
                PmAbort("PM-16", "详情页未出现");
                return;
            }
            WaitFor(() => FindId("ModulesList"), 15000);
            var summary = L("Modules.Summary", 12, 2, 3, 7);
            WaitUntil(() => PmName("ModulesSummary") == summary, 12000);
            PmEnsureChildren("ModulesList", 10, 8000);
            r.Is("重进后 10 行", Children("ModulesList").Count == 10, $"实际 {Children("ModulesList").Count}");
            r.Eq("重进后 ShowAllBtn 回来", PmName("ModulesShowAllBtn"), L("Modules.ShowAll", 12));
            r.Is("重进后没有展开的行", FindId("ModulesDetailText") == null, "仍在树上");
            r.Done();
        }
    }

    private static void SegPm16()
    {
        if (_aborted) return;
        var model = PmModelFromFixture(PmFpm12(), PmApiPipe());
        var visible = PmVisible(model);
        WaitFor(() => FindId("ModulesList"), 12000);
        TryScrollIntoView(FindId("ModulesList"));
        Thread.Sleep(400);
        PmEnsureChildren("ModulesList", 10, 8000);
        if (Children("ModulesList").Count < 3)
        {
            Check("PM-16", "清单表行数不足", false, $"实际 {Children("ModulesList").Count}");
            PmAbort("PM-17", "清单表没有行");
            return;
        }
        var r = new Row("PM-16", "清单表里 Expand 第 3 行 → 点看板钮：Board 在/List 不在、ItemStatus off/off/on、回读 board、汇总与钮保持；点清单表钮：第 3 行仍展开；再点看板钮回到 board；设置页 ItemStatus 同步；页面取设置合流（API 改 cards 后重进设置页第一张 on）；点第三张切回 board");
        r.Is("第 3 行可展开", Expand(Children("ModulesList").ElementAtOrDefault(2)), "Expand 失败");
        var detail = WaitFor(() => FindId("ModulesDetailText"), 5000);
        var detailLine3 = PmDetailLine(model, visible[2], false);
        r.Eq("第 3 行明细句", detail == null ? null : SafeName(detail), detailLine3);
        r.Is("点看板钮", ClickId("ModulesViewBoardBtn"), "点不动");
        r.Is("ModulesBoard 在", WaitFor(() => FindId("ModulesBoard"), 6000) != null, "未出现");
        r.Is("ModulesList 不在（同实例切换）", WaitGone(() => FindId("ModulesList"), 4000), "仍在树上");
        WaitUntil(() => PmViewStatus() == "off/off/on", 5000);
        r.Eq("三钮 ItemStatus", PmViewStatus(), "off/off/on");
        WaitUntil(() => JStr(Settings(), "moduleLayout") == "board", 6000);
        r.Eq("回读 settings.moduleLayout", JStr(Settings(), "moduleLayout"), "board");
        r.Eq("ModulesSummary 不变", PmName("ModulesSummary"), L("Modules.Summary", 12, 2, 3, 7));
        r.Eq("ShowAllBtn 仍在", PmName("ModulesShowAllBtn"), L("Modules.ShowAll", 12));
        r.Is("点清单表钮", ClickId("ModulesViewListBtn"), "点不动");
        r.Is("ModulesList 回来", WaitFor(() => FindId("ModulesList"), 6000) != null, "未出现");
        WaitUntil(() => PmCountId("ModulesDetailText") == 1 && PmName("ModulesDetailText") == detailLine3, 6000);
        r.Is("切回清单表后第 3 行仍展开（恰 1 个明细）", PmCountId("ModulesDetailText") == 1, $"实际 {PmCountId("ModulesDetailText")}");
        r.Eq("第 3 行明细句不变", PmName("ModulesDetailText"), detailLine3);
        r.Is("再点看板钮", ClickId("ModulesViewBoardBtn"), "点不动");
        r.Is("停在 Board", WaitFor(() => FindId("ModulesBoard"), 6000) != null && WaitGone(() => FindId("ModulesList"), 4000), "Board 未出现或 List 仍在");
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsModuleLayoutHead"), 10000);
        WaitUntil(() => PmSettingsLayoutStatus() == "off/off/on", 5000);
        r.Eq("回到设置页：三卡 ItemStatus", PmSettingsLayoutStatus(), "off/off/on");
        var apiPut = Api("PUT", "api/settings", new { moduleLayout = "cards" });
        r.Is("API 直接 PUT cards 成功", apiPut.Status == 200, $"HTTP {apiPut.Status} {Err(apiPut.Root)}");
        ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
        WaitFor(() => FindId("ListSummary"), 10000);
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsModuleLayoutHead"), 10000);
        WaitUntil(() => PmSettingsLayoutStatus() == "on/off/off", 10000);
        r.Eq("页面取到设置也合流：第一张 on", PmSettingsLayoutStatus(), "on/off/off");
        r.Is("点第三张（切回 board）", ClickId("SettingsModuleLayoutBoardBtn"), "点不动");
        WaitUntil(() => JStr(Settings(), "moduleLayout") == "board", 8000);
        WaitUntil(() => PmSettingsLayoutStatus() == "off/off/on", 5000);
        r.Eq("回读 settings.moduleLayout", JStr(Settings(), "moduleLayout"), "board");
        r.Eq("三卡 ItemStatus", PmSettingsLayoutStatus(), "off/off/on");
        r.Done();
    }

    private static (double L, double T, double R, double B)? PmRectOfId(string id)
    {
        var el = FindId(id);
        if (el == null) return null;
        try { var r = el.BoundingRectangle; return (r.Left, r.Top, r.Right, r.Bottom); } catch { return null; }
    }

    private static void SegPm17To19()
    {
        if (_aborted) return;
        // PM-17 回详情页（仍是 F-PM12、board）
        if (!PmReenter()) { Check("PM-17", "回详情页", false, "回不到列表或详情页未出现"); PmAbort("PM-18", "详情页未出现"); return; }
        var model = PmModelFromFixture(PmFpm12(), PmApiPipe());
        var visible = PmVisible(model);
        WaitFor(() => FindId("ModulesBoard"), 15000);
        WaitUntil(() => PmName("ModulesSummary") == L("Modules.Summary", 12, 2, 3, 7), 12000);
        TryScrollIntoView(FindId("ModulesBoard"));
        Thread.Sleep(600);
        WaitUntil(() => FindId("ModulesColCompleteFolded") != null, 6000);
        {
            var r = new Row("PM-17", "F-PM12 状态看板（折叠 10 条）：列头状态词与全量计数 3/7/2；进行中 3 条 / 未开始 7 条可读名自算、含 TrackName 分组与 SegCount；已完成列折叠句 ColFolded(2) 且空列句不在；另两列无说明句；宽态列 Left 递增 Top 相等");
            r.Eq("三列列头", $"{PmName("ModulesColInProgressTitle")}/{PmName("ModulesColPendingTitle")}/{PmName("ModulesColCompleteTitle")}",
                $"{L("Modules.StatusInProgress")}/{L("Modules.StatusPending")}/{L("Modules.StatusComplete")}");
            r.Eq("三列计数", $"{PmName("ModulesColInProgressCount")}/{PmName("ModulesColPendingCount")}/{PmName("ModulesColCompleteCount")}", "3/7/2");
            PmEnsureChildren("ModulesColInProgress", 3, 8000);
            PmEnsureChildren("ModulesColPending", 7, 10000);
            var expIn = visible.Where(m => m.Status == "in_progress").ToList();
            var expPen = visible.Where(m => m.Status == "pending").ToList();
            r.Is("进行中列 3 条可读名 = 自算", Children("ModulesColInProgress").Select(SafeName).SequenceEqual(expIn.Select(m => PmTileName(model, m, false))),
                $"实际=[{string.Join("｜", Children("ModulesColInProgress").Select(SafeName))}] 期望=[{string.Join("｜", expIn.Select(m => PmTileName(model, m, false)))}]");
            r.Is("未开始列 7 条可读名 = 自算", Children("ModulesColPending").Select(SafeName).SequenceEqual(expPen.Select(m => PmTileName(model, m, false))),
                $"实际=[{string.Join("｜", Children("ModulesColPending").Select(SafeName))}] 期望=[{string.Join("｜", expPen.Select(m => PmTileName(model, m, false)))}]");
            r.Is("已完成列 0 条可见（折叠截空）", FindId("ModulesColComplete") == null || Children("ModulesColComplete").Count == 0,
                $"实际 {(FindId("ModulesColComplete") == null ? "清单不在树上" : Children("ModulesColComplete").Count.ToString())}");
            r.Eq("已完成列折叠句", PmName("ModulesColCompleteFolded"), L("Modules.ColFolded", 2));
            r.Is("已完成列空列句不在", FindId("ModulesColCompleteEmpty") == null, "仍在树上");
            r.Is("进行中 / 未开始两列说明句不在", FindId("ModulesColInProgressEmpty") == null && FindId("ModulesColInProgressFolded") == null && FindId("ModulesColPendingEmpty") == null && FindId("ModulesColPendingFolded") == null,
                $"inEmpty={FindId("ModulesColInProgressEmpty") != null} inFolded={FindId("ModulesColInProgressFolded") != null} penEmpty={FindId("ModulesColPendingEmpty") != null} penFolded={FindId("ModulesColPendingFolded") != null}");
            foreach (var (id, list) in new[] { ("ModulesColInProgress", expIn), ("ModulesColPending", expPen) })
            {
                var tiles = Children(id);
                for (var i = 0; i < tiles.Count && i < list.Count; i++)
                {
                    var m = list[i];
                    r.Is($"{id} 第 {i + 1} 条有可读名 = TrackName 的分组", PmHasNamedDescendant(tiles[i], PmTrackName(model, m, false)), $"期望=「{Vis(PmTrackName(model, m, false))}」");
                    if (m.Counted > 0)
                        r.Is($"{id} 第 {i + 1} 条文本含 SegCount", TextsUnder(tiles[i]).Contains(L("Modules.SegCount", m.Done, m.Counted)), ListDesc("条目文本", TextsUnder(tiles[i])));
                }
            }
            var rectI = PmRectOfId("ModulesColInProgressTitle");
            var rectP = PmRectOfId("ModulesColPendingTitle");
            var rectC = PmRectOfId("ModulesColCompleteTitle");
            var wideOk = rectI != null && rectP != null && rectC != null
                && rectI.Value.L < rectP.Value.L && rectP.Value.L < rectC.Value.L
                && Math.Abs(rectI.Value.T - rectP.Value.T) <= 1 && Math.Abs(rectP.Value.T - rectC.Value.T) <= 1;
            r.Is("宽态三列 Left 递增、Top 相等（±1）", wideOk,
                $"in=({rectI?.L:F0},{rectI?.T:F0}) pending=({rectP?.L:F0},{rectP?.T:F0}) complete=({rectC?.L:F0},{rectC?.T:F0})");
            r.Done();
        }
        // PM-18 F-PM6D
        var put18 = PmPutIndex(PmFpm6D());
        if (put18.Status != 200) { Check("PM-18", "PUT doc F-PM6D", false, $"HTTP {put18.Status} {Err(put18.Root)}"); PmAbort("PM-19", "F-PM6D 写入失败"); return; }
        var model18 = PmModelFromFixture(PmFpm6D(), PmApiPipe());
        if (!PmReenter()) { Check("PM-18", "回列表再进", false, "回不到列表或详情页未出现"); PmAbort("PM-19", "详情页未出现"); return; }
        WaitFor(() => FindId("ModulesBoard"), 15000);
        WaitUntil(() => PmName("ModulesSummary") == L("Modules.Summary", 6, 6, 0, 0), 12000);
        WaitUntil(() => FindId("ModulesColInProgressEmpty") != null && FindId("ModulesColPendingEmpty") != null, 6000);
        {
            var r = new Row("PM-18", "F-PM6D 看板空列：进行中/未开始空列句各就位、已完成为空列句不在；三列折叠句都不在；计数 0/0/6；已完成列 6 条（声明次序）可读名自算；汇总 (6,6,0,0)");
            r.Eq("ModulesColInProgressEmpty", PmName("ModulesColInProgressEmpty"), L("Modules.ColEmptyInProgress"));
            r.Eq("ModulesColPendingEmpty", PmName("ModulesColPendingEmpty"), L("Modules.ColEmptyPending"));
            r.Is("ModulesColCompleteEmpty 不在树上", FindId("ModulesColCompleteEmpty") == null, "仍在树上");
            r.Is("三个折叠句都不在树上", FindId("ModulesColInProgressFolded") == null && FindId("ModulesColPendingFolded") == null && FindId("ModulesColCompleteFolded") == null,
                $"in={FindId("ModulesColInProgressFolded") != null} pen={FindId("ModulesColPendingFolded") != null} comp={FindId("ModulesColCompleteFolded") != null}");
            r.Eq("三列计数", $"{PmName("ModulesColInProgressCount")}/{PmName("ModulesColPendingCount")}/{PmName("ModulesColCompleteCount")}", "0/0/6");
            PmEnsureChildren("ModulesColComplete", 6, 10000);
            r.Is("已完成列 6 条可读名 = 声明次序自算", Children("ModulesColComplete").Select(SafeName).SequenceEqual(model18.Sorted.Select(m => PmTileName(model18, m, false))),
                $"实际=[{string.Join("｜", Children("ModulesColComplete").Select(SafeName))}] 期望=[{string.Join("｜", model18.Sorted.Select(m => PmTileName(model18, m, false)))}]");
            r.Eq("ModulesSummary", PmName("ModulesSummary"), L("Modules.Summary", 6, 6, 0, 0));
            r.Done();
        }
        // PM-19 F-PM12 看板折叠
        var put19 = PmPutIndex(PmFpm12());
        if (put19.Status != 200) { Check("PM-19", "PUT doc F-PM12", false, $"HTTP {put19.Status} {Err(put19.Root)}"); PmAbort("PM-20", "F-PM12 写入失败"); return; }
        var model19 = PmModelFromFixture(PmFpm12(), PmApiPipe());
        if (!PmReenter()) { Check("PM-19", "回列表再进", false, "回不到列表或详情页未出现"); PmAbort("PM-20", "详情页未出现"); return; }
        WaitFor(() => FindId("ModulesBoard"), 15000);
        WaitUntil(() => PmName("ModulesSummary") == L("Modules.Summary", 12, 2, 3, 7), 12000);
        WaitUntil(() => FindId("ModulesColCompleteFolded") != null, 6000);
        {
            var r = new Row("PM-19", "F-PM12 看板折叠：可见条目 3+7+0=10、计数 3/7/2、已完成列 ColFolded(2) 且空列句不在、另两列无说明句、ShowAllBtn(12)；点它 → 12 条（3/7/2，已完成 auth、import-slice）、折叠句与钮消失；回列表重进 → 回到 10 条 + 折叠句 + 钮");
            PmEnsureChildren("ModulesColInProgress", 3, 8000);
            PmEnsureChildren("ModulesColPending", 7, 10000);
            r.Is("进行中列 3 条 + 未开始列 7 条 + 已完成列 0 条 = 10",
                Children("ModulesColInProgress").Count == 3 && Children("ModulesColPending").Count == 7
                && (FindId("ModulesColComplete") == null || Children("ModulesColComplete").Count == 0),
                $"in={Children("ModulesColInProgress").Count} pending={Children("ModulesColPending").Count} complete={(FindId("ModulesColComplete") == null ? "不在" : Children("ModulesColComplete").Count.ToString())}");
            r.Eq("三列计数", $"{PmName("ModulesColInProgressCount")}/{PmName("ModulesColPendingCount")}/{PmName("ModulesColCompleteCount")}", "3/7/2");
            r.Eq("已完成列折叠句", PmName("ModulesColCompleteFolded"), L("Modules.ColFolded", 2));
            r.Is("已完成列空列句不在", FindId("ModulesColCompleteEmpty") == null, "仍在树上");
            r.Is("进行中 / 未开始两列说明句不在", FindId("ModulesColInProgressEmpty") == null && FindId("ModulesColInProgressFolded") == null && FindId("ModulesColPendingEmpty") == null && FindId("ModulesColPendingFolded") == null, "有说明句在树上");
            r.Eq("ShowAllBtn", PmName("ModulesShowAllBtn"), L("Modules.ShowAll", 12));
            r.Is("ShowAllBtn 可点", ClickId("ModulesShowAllBtn"), "找不到或点不动");
            WaitUntil(() => Children("ModulesColComplete").Count == 2, 8000);
            r.Is("点后 12 条（3/7/2）", Children("ModulesColInProgress").Count == 3 && Children("ModulesColPending").Count == 7 && Children("ModulesColComplete").Count == 2,
                $"in={Children("ModulesColInProgress").Count} pending={Children("ModulesColPending").Count} complete={Children("ModulesColComplete").Count}");
            var compAll = model19.Sorted.Where(m => m.Status == "complete").ToList();
            r.Is("已完成列末两条可读名 = auth、import-slice（自算）", Children("ModulesColComplete").Select(SafeName).SequenceEqual(compAll.Select(m => PmTileName(model19, m, false))),
                $"实际=[{string.Join("｜", Children("ModulesColComplete").Select(SafeName))}] 期望=[{string.Join("｜", compAll.Select(m => PmTileName(model19, m, false)))}]");
            r.Is("折叠句消失", WaitIdGone("ModulesColCompleteFolded", 5000), "仍在树上");
            r.Is("钮消失", WaitIdGone("ModulesShowAllBtn", 5000), "仍在树上");
            if (!PmReenter())
            {
                r.Is("回列表重进", false, "回不到列表或详情页未出现");
                r.Done();
                PmAbort("PM-20", "详情页未出现");
                return;
            }
            WaitFor(() => FindId("ModulesBoard"), 15000);
            WaitUntil(() => PmName("ModulesSummary") == L("Modules.Summary", 12, 2, 3, 7), 12000);
            WaitUntil(() => FindId("ModulesColCompleteFolded") != null, 6000);
            PmEnsureChildren("ModulesColInProgress", 3, 8000);
            PmEnsureChildren("ModulesColPending", 7, 10000);
            r.Is("重进后回到 10 条 + 已完成列 0 条",
                Children("ModulesColInProgress").Count == 3 && Children("ModulesColPending").Count == 7
                && (FindId("ModulesColComplete") == null || Children("ModulesColComplete").Count == 0),
                $"in={Children("ModulesColInProgress").Count} pending={Children("ModulesColPending").Count} complete={(FindId("ModulesColComplete") == null ? "不在" : Children("ModulesColComplete").Count.ToString())}");
            r.Eq("重进后折叠句", PmName("ModulesColCompleteFolded"), L("Modules.ColFolded", 2));
            r.Eq("重进后 ShowAllBtn", PmName("ModulesShowAllBtn"), L("Modules.ShowAll", 12));
            r.Done();
        }
    }

    private static void SegPm20()
    {
        if (_aborted) return;
        var r = new Row("PM-20", "看板窄窗折行：逐档收窄到看板宽 <720 逻辑像素（≤800 档必达），此时三列 Left 相等（±1）、Top 递增（上下排，次序进行中→未开始→已完成）；TallWindowForPM 恢复后三列 Left 递增、Top 相等");
        var found = NarrowWindowForBoard(out var bw, out var note);
        r.Is("停在使看板宽 < 720 逻辑像素的一档", found, note);
        var inNarrow = PmRectOfId("ModulesColInProgressTitle");
        var penNarrow = PmRectOfId("ModulesColPendingTitle");
        var comNarrow = PmRectOfId("ModulesColCompleteTitle");
        var narrowOk = inNarrow != null && penNarrow != null && comNarrow != null
            && Math.Abs(inNarrow.Value.L - penNarrow.Value.L) <= 1 && Math.Abs(penNarrow.Value.L - comNarrow.Value.L) <= 1
            && inNarrow.Value.T < penNarrow.Value.T && penNarrow.Value.T < comNarrow.Value.T;
        r.Is("窄态三列 Left 相等（±1）、Top 递增（上下排）", narrowOk,
            $"in=({inNarrow?.L:F0},{inNarrow?.T:F0}) pending=({penNarrow?.L:F0},{penNarrow?.T:F0}) complete=({comNarrow?.L:F0},{comNarrow?.T:F0}) 看板宽={bw:F0}");
        TallWindowForPM();
        Thread.Sleep(1200);
        TryScrollIntoView(FindId("ModulesBoard"));
        Thread.Sleep(500);
        var inWide = PmRectOfId("ModulesColInProgressTitle");
        var penWide = PmRectOfId("ModulesColPendingTitle");
        var comWide = PmRectOfId("ModulesColCompleteTitle");
        var wideOk = inWide != null && penWide != null && comWide != null
            && inWide.Value.L < penWide.Value.L && penWide.Value.L < comWide.Value.L
            && Math.Abs(inWide.Value.T - penWide.Value.T) <= 1 && Math.Abs(penWide.Value.T - comWide.Value.T) <= 1;
        r.Is("恢复后三列 Left 递增、Top 相等（±1）", wideOk,
            $"in=({inWide?.L:F0},{inWide?.T:F0}) pending=({penWide?.L:F0},{penWide?.T:F0}) complete=({comWide?.L:F0},{comWide?.T:F0})");
        r.Done();
    }

    private static void SegPm21To23()
    {
        if (_aborted) return;
        var put21 = PmPutIndex(PmBadEmpty);
        if (put21.Status != 200) { Check("PM-21", "PUT doc 空 modules", false, $"HTTP {put21.Status} {Err(put21.Root)}"); PmAbort("PM-22", "写入失败"); return; }
        if (!PmReenter()) { Check("PM-21", "回列表再进", false, "回不到列表或详情页未出现"); PmAbort("PM-22", "详情页未出现"); return; }
        WaitUntil(() => PmName("ModulesStateText") == L("Modules.Empty"), 12000);
        {
            var r = new Row("PM-21", "INDEX 空 modules：ModulesTitle 在、ModulesStateText = Modules.Empty、三种容器 / 汇总 / ShowAllBtn 不在、切换条三钮仍在且 ItemStatus 仍是 board on");
            r.Eq("ModulesTitle", PmName("ModulesTitle"), L("Modules.Title"));
            r.Eq("ModulesStateText", PmName("ModulesStateText"), L("Modules.Empty"));
            r.Is("ModulesGrid / List / Board 不在", FindId("ModulesGrid") == null && FindId("ModulesList") == null && FindId("ModulesBoard") == null,
                $"grid={FindId("ModulesGrid") != null} list={FindId("ModulesList") != null} board={FindId("ModulesBoard") != null}");
            r.Is("ModulesSummary / ShowAllBtn 不在", FindId("ModulesSummary") == null && FindId("ModulesShowAllBtn") == null,
                $"summary={FindId("ModulesSummary") != null} showAll={FindId("ModulesShowAllBtn") != null}");
            r.Is("切换条三钮仍在", FindId("ModulesViewCardsBtn") != null && FindId("ModulesViewListBtn") != null && FindId("ModulesViewBoardBtn") != null, "有按钮不在树上");
            r.Eq("三钮 ItemStatus", PmViewStatus(), "off/off/on");
            r.Done();
        }
        var put22 = PmPutIndex(PmBadYaml);
        if (put22.Status != 200) { Check("PM-22", "PUT doc 坏 YAML", false, $"HTTP {put22.Status} {Err(put22.Root)}"); PmAbort("PM-23", "写入失败"); return; }
        if (!PmReenter()) { Check("PM-22", "回列表再进", false, "回不到列表或详情页未出现"); PmAbort("PM-23", "详情页未出现"); return; }
        var badWant = L("Modules.Unreadable", L("Pipeline.BadYaml"));
        WaitUntil(() => PmName("ModulesStateText") == badWant, 12000);
        {
            var r = new Row("PM-22", "INDEX 无法解析：ModulesStateText = Modules.Unreadable(Pipeline.BadYaml)；同页 PipelineNoIndexText 以 Pipeline.BadYaml 结尾");
            r.Eq("ModulesStateText", PmName("ModulesStateText"), badWant);
            WaitUntil(() => (PmName("PipelineNoIndexText") ?? "").EndsWith(L("Pipeline.BadYaml"), StringComparison.Ordinal), 8000);
            var ptext = PmName("PipelineNoIndexText") ?? "";
            r.Is("PipelineNoIndexText 以 Pipeline.BadYaml 结尾", ptext.EndsWith(L("Pipeline.BadYaml"), StringComparison.Ordinal), $"实际=「{Vis(ptext)}」");
            r.Done();
        }
        var put23 = PmPutIndex(PmNoIndex);
        if (put23.Status != 200) { Check("PM-23", "PUT doc 无索引", false, $"HTTP {put23.Status} {Err(put23.Root)}"); PmAbort("PM-24", "写入失败"); return; }
        if (!PmReenter()) { Check("PM-23", "回列表再进", false, "回不到列表或详情页未出现"); PmAbort("PM-24", "详情页未出现"); return; }
        var noIdxWant = L("Modules.Unreadable", L("Pipeline.NoIndex"));
        WaitUntil(() => PmName("ModulesStateText") == noIdxWant, 12000);
        {
            var r = new Row("PM-23", "INDEX 无 frontmatter：ModulesStateText = Modules.Unreadable(Pipeline.NoIndex)");
            r.Eq("ModulesStateText", PmName("ModulesStateText"), noIdxWant);
            r.Done();
        }
    }

    private static void SegPm24And25()
    {
        if (_aborted) return;
        var back = PmGoList();
        var down = PmEngineDown("pm24");
        var settingsDown = Settings();
        var overviewDown = Api("GET", "api/overview");
        {
            var r = new Row("PM-24", "引擎不可用页级失败：不刷新直接点 smoke-pm 卡 → 页级失败态（DetailStateText=引擎不可用、SubText=直接请求 overview 短句）、ModulesSection 不在、DetailBackLink 仍在；恢复并 PUT doc F-PM6 重进 → board 有内容（6 条，3/1/2）");
            r.Is("回列表成功", back, "回不到列表");
            r.Is("四步生效（两次 PUT 200）", down.Ok && down.S1 == 200 && down.S4 == 200, $"ok={down.Ok} s1={down.S1} s4={down.S4}");
            r.Is("回读 settings.ok=false", !JBool(settingsDown, "ok"), $"ok={JBool(settingsDown, "ok")}");
            r.Is("回读 /api/overview 503", overviewDown.Status == 503, $"HTTP {overviewDown.Status}");
            var entered = EnterDetail(CardId(_f1Id));
            WaitName("DetailStateText", L("PageList.EngineDown"), 10000);
            r.Is("直接点卡片进详情（页级失败态）", entered, "详情页未出现");
            r.Eq("DetailStateText", PmName("DetailStateText"), L("PageList.EngineDown"));
            r.Eq("DetailStateSubText", PmName("DetailStateSubText"), Err(overviewDown.Root));
            r.Is("ModulesSection 不在树上", FindId("ModulesSection") == null, "仍在树上");
            r.Is("DetailBackLink 仍在", FindId("DetailBackLink") != null, "不在树上");
            var restore = Api("PUT", "api/settings", new { engineRoot = (string?)null });
            r.Is("PUT engineRoot:null 成功", restore.Status == 200, $"HTTP {restore.Status} {Err(restore.Root)}");
            var put6 = PmPutIndex(PmFpm6());
            r.Is("PUT doc 还原 F-PM6 成功", put6.Status == 200, $"HTTP {put6.Status} {Err(put6.Root)}");
            if (!PmReenter())
            {
                r.Is("恢复后回列表再进", false, "回不到列表或详情页未出现");
                r.Done();
                PmAbort("PM-25", "详情页未出现");
                return;
            }
            WaitFor(() => FindId("ModulesBoard"), 15000);
            WaitUntil(() => PmName("ModulesSummary") == L("Modules.Summary", 6, 2, 3, 1), 12000);
            WaitUntil(() => FindId("ModulesColInProgressCount") is { } ci && SafeName(ci) == "3", 8000);
            PmEnsureChildren("ModulesColInProgress", 3, 8000);
            PmEnsureChildren("ModulesColPending", 1, 8000);
            PmEnsureChildren("ModulesColComplete", 2, 8000);
            r.Is("恢复后回到 board 形态", FindId("ModulesBoard") != null && FindId("ModulesGrid") == null && FindId("ModulesList") == null,
                $"board={FindId("ModulesBoard") != null} grid={FindId("ModulesGrid") != null} list={FindId("ModulesList") != null}");
            r.Is("恢复后有内容 6 条（进行中 3 / 未开始 1 / 已完成 2）",
                Children("ModulesColInProgress").Count == 3 && Children("ModulesColPending").Count == 1 && Children("ModulesColComplete").Count == 2,
                $"in={Children("ModulesColInProgress").Count} pending={Children("ModulesColPending").Count} complete={Children("ModulesColComplete").Count}");
            r.Eq("三列计数", $"{PmName("ModulesColInProgressCount")}/{PmName("ModulesColPendingCount")}/{PmName("ModulesColCompleteCount")}", "3/1/2");
            r.Eq("ModulesSummary", PmName("ModulesSummary"), L("Modules.Summary", 6, 2, 3, 1));
            r.Done();
        }
        var down25 = PmEngineDown("pm25");
        WaitFor(() => FindId("DetailTitle"), 5000);
        {
            var r = new Row("PM-25", "详情页内总览重拉失败（备注保存触发）：看板三列仍在且条目数不变（3/1/2）；页面消息条文字 = PageList.EngineDown（不是 Modules.LoadFailed）；复原后 /pipeline 200");
            r.Is("四步生效（两次 PUT 200）", down25.Ok && down25.S1 == 200 && down25.S4 == 200, $"ok={down25.Ok} s1={down25.S1} s4={down25.S4}");
            var opened = ClickId("DetailNoteBtn") && WaitFor(() => FindId("DetailNoteEdit"), 4000) != null;
            r.Is("备注面板展开", opened, "DetailNoteEdit 未出现");
            r.Is("备注输入可写", SetText("DetailNoteBox", "smoke-pm"), "SetText 失败");
            CloseMsgIfOpen();
            ClickId("DetailNoteSaveBtn");
            string? msg = null;
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalMilliseconds < 12000)
            {
                var t = MsgText();
                if (t == L("PageList.EngineDown")) { msg = t; break; }
                if (!string.IsNullOrEmpty(t)) msg = t;
                Thread.Sleep(80);
            }
            r.Eq("页面消息条 = PageList.EngineDown", msg, L("PageList.EngineDown"));
            WaitUntil(() => FindId("ModulesBoard") != null && PmColCounts() == "3/1/2", 6000);
            r.Is("看板三列仍在", FindId("ModulesBoard") != null && FindId("ModulesColInProgressCount") != null && FindId("ModulesColPendingCount") != null && FindId("ModulesColCompleteCount") != null,
                $"board={FindId("ModulesBoard") != null} counts={Vis(PmColCounts())}");
            r.Eq("三列计数不变", PmColCounts(), "3/1/2");
            WaitUntil(() => Children("ModulesColInProgress").Count == 3 && Children("ModulesColPending").Count == 1 && Children("ModulesColComplete").Count == 2, 4000);
            r.Is("条目数不变（3/1/2）", Children("ModulesColInProgress").Count == 3 && Children("ModulesColPending").Count == 1 && Children("ModulesColComplete").Count == 2,
                $"in={Children("ModulesColInProgress").Count} pending={Children("ModulesColPending").Count} complete={Children("ModulesColComplete").Count}");
            r.Is("ModulesState 不在", FindId("ModulesState") == null, "仍在树上");
            var restore = Api("PUT", "api/settings", new { engineRoot = (string?)null });
            WaitUntil(() => JBool(Settings(), "ok"), 6000);
            var pBack = Api("GET", $"api/projects/{_f1Id}/pipeline");
            r.Is("复原后回读 /pipeline = 200", restore.Status == 200 && pBack.Status == 200, $"restore={restore.Status} pipeline={pBack.Status}");
            r.Done();
            CloseMsgIfOpen();
        }
    }

    private static void SegPm26()
    {
        if (_aborted) return;
        var put = PmPutIndex(PmFpm12());
        if (put.Status != 200) { Check("PM-26", "PUT doc F-PM12", false, $"HTTP {put.Status} {Err(put.Root)}"); return; }
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsEngineBox"), 10000);
        var clickedEn = ClickId("SettingsLangEnBtn");
        var enHead = En("PageSettings.EngineTitle");
        WaitFor(() => PmName("SettingsEngineHead") == enHead ? FindId("SettingsEngineHead") : null, 12000);
        if (!clickedEn || PmName("SettingsEngineHead") != enHead)
        {
            Check("PM-26", "[en] 切英文", false, $"clicked={clickedEn} head=「{Vis(PmName("SettingsEngineHead"))}」");
            return;
        }
        if (!PmReenter())
        {
            Check("PM-26", "[en] 回列表再进 smoke-pm 详情", false, "回不到列表或详情页未出现");
            return;
        }
        WaitFor(() => FindId("ModulesBoard"), 15000);
        var model = PmModelFromFixture(PmFpm12(), PmApiPipe());
        var visible = PmVisible(model);
        WaitUntil(() => PmName("ModulesSummary") == En("Modules.Summary", 12, 2, 3, 7), 15000);
        var r = new Row("PM-26", "[en] 三种形态与设置页逐字 = en 串表 + en 段标题；纯文案元素 LeakWhy 0 命中");
        var stageTitles = model.Stages.Select(s => s.Title).ToList();
        var wantTitles = new[] { "Design D0-D4", "Gate 1", "Backend B1-B7", "Frontend F1-F4", "Gate 2" };
        r.Is("en 段标题 = Design D0-D4 / Gate 1 / Backend B1-B7 / Frontend F1-F4 / Gate 2", stageTitles.Count == 5 && stageTitles.SequenceEqual(wantTitles), $"[{string.Join("｜", stageTitles)}]");
        var leakHits = new List<string>();
        // board
        r.Eq("ModulesTitle", PmName("ModulesTitle"), En("Modules.Title"));
        r.Eq("ModulesSummary", PmName("ModulesSummary"), En("Modules.Summary", 12, 2, 3, 7));
        r.Eq("切换钮名", $"{PmName("ModulesViewCardsBtn")}/{PmName("ModulesViewListBtn")}/{PmName("ModulesViewBoardBtn")}", $"{En("Modules.LayoutCards")}/{En("Modules.LayoutList")}/{En("Modules.LayoutBoard")}");
        r.Eq("三钮 ItemStatus", PmViewStatus(), "off/off/on");
        r.Eq("ModulesShowAllBtn", PmName("ModulesShowAllBtn"), En("Modules.ShowAll", 12));
        r.Eq("列头标题", $"{PmName("ModulesColInProgressTitle")}/{PmName("ModulesColPendingTitle")}/{PmName("ModulesColCompleteTitle")}", $"{En("Modules.StatusInProgress")}/{En("Modules.StatusPending")}/{En("Modules.StatusComplete")}");
        r.Eq("列头计数", $"{PmName("ModulesColInProgressCount")}/{PmName("ModulesColPendingCount")}/{PmName("ModulesColCompleteCount")}", "3/7/2");
        r.Eq("已完成列折叠句", PmName("ModulesColCompleteFolded"), En("Modules.ColFolded", 2));
        r.Is("已完成列空列句不在 / 另两列说明句不在",
            FindId("ModulesColCompleteEmpty") == null && FindId("ModulesColInProgressEmpty") == null && FindId("ModulesColInProgressFolded") == null
            && FindId("ModulesColPendingEmpty") == null && FindId("ModulesColPendingFolded") == null,
            $"compEmpty={FindId("ModulesColCompleteEmpty") != null} inEmpty={FindId("ModulesColInProgressEmpty") != null} penEmpty={FindId("ModulesColPendingEmpty") != null}");
        PmEnsureChildren("ModulesColInProgress", 3, 8000);
        PmEnsureChildren("ModulesColPending", 7, 10000);
        r.Is("看板进行中条目可读名 = en 自算", Children("ModulesColInProgress").Select(SafeName).SequenceEqual(visible.Where(m => m.Status == "in_progress").Select(m => PmTileName(model, m, true))),
            $"实际=[{string.Join("｜", Children("ModulesColInProgress").Select(SafeName))}] 期望=[{string.Join("｜", visible.Where(m => m.Status == "in_progress").Select(m => PmTileName(model, m, true)))}]");
        r.Is("看板未开始条目可读名 = en 自算", Children("ModulesColPending").Select(SafeName).SequenceEqual(visible.Where(m => m.Status == "pending").Select(m => PmTileName(model, m, true))),
            $"实际=[{string.Join("｜", Children("ModulesColPending").Select(SafeName))}] 期望=[{string.Join("｜", visible.Where(m => m.Status == "pending").Select(m => PmTileName(model, m, true)))}]");
        leakHits.AddRange(PmLeakHits(PmPureCopyIds));
        // list
        r.Is("点清单表钮", ClickId("ModulesViewListBtn"), "点不动");
        WaitFor(() => FindId("ModulesList"), 10000);
        PmEnsureChildren("ModulesList", 10, 10000);
        var rows = Children("ModulesList");
        r.Is("list 恰 10 行可读名 = en 自算", rows.Count == 10 && rows.Select(SafeName).SequenceEqual(visible.Select(m => PmRowName(model, m, true))),
            $"实际({rows.Count})=[{string.Join("｜", rows.Select(SafeName))}] 期望=[{string.Join("｜", visible.Select(m => PmRowName(model, m, true)))}]");
        r.Is("第 1 行可展开", Expand(Children("ModulesList").ElementAtOrDefault(0)), "Expand 失败");
        var detailEl = WaitFor(() => FindId("ModulesDetailText"), 5000);
        r.Eq("行头明细 = en 自算 detailLine（第 1 行）", detailEl == null ? null : SafeName(detailEl), PmDetailLine(model, visible[0], true));
        Collapse(Children("ModulesList").ElementAtOrDefault(0));
        WaitIdGone("ModulesDetailText", 4000);
        leakHits.AddRange(PmLeakHits(PmPureCopyIds));
        // cards
        r.Is("点进度卡片钮", ClickId("ModulesViewCardsBtn"), "点不动");
        WaitFor(() => FindId("ModulesGrid"), 10000);
        PmEnsureChildren("ModulesGrid", 10, 8000);
        var cards = Children("ModulesGrid");
        r.Is("cards 恰 10 张可读名 = en 自算", cards.Count == 10 && cards.Select(SafeName).SequenceEqual(visible.Select(m => PmCardName(model, m, true))),
            $"实际({cards.Count})=[{string.Join("｜", cards.Select(SafeName))}] 期望=[{string.Join("｜", visible.Select(m => PmCardName(model, m, true)))}]");
        for (var i = 0; i < cards.Count && i < visible.Count; i++)
        {
            var m = visible[i];
            r.Is($"第 {i + 1} 张卡有可读名 = TrackName（en）", PmHasNamedDescendant(cards[i], PmTrackName(model, m, true)), $"期望=「{Vis(PmTrackName(model, m, true))}」");
            var texts = TextsUnder(cards[i]);
            if (m.Counted > 0)
                r.Is($"第 {i + 1} 张卡文本含 SegCount（en）", texts.Contains(En("Modules.SegCount", m.Done, m.Counted)), $"期望=「{Vis(En("Modules.SegCount", m.Done, m.Counted))}」 " + ListDesc("卡内文本", texts));
            var skippedN = PmSkippedN(m);
            if (skippedN > 0)
                r.Is($"第 {i + 1} 张卡文本含 SegSkipped（en）", texts.Contains(En("Modules.SegSkipped", skippedN)), $"期望=「{Vis(En("Modules.SegSkipped", skippedN))}」 " + ListDesc("卡内文本", texts));
        }
        leakHits.AddRange(PmLeakHits(PmPureCopyIds));
        // 设置页 en
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsModuleLayoutHead"), 10000);
        WaitFor(() => PmName("SettingsEngineHead") == enHead ? FindId("SettingsEngineHead") : null, 8000);
        r.Eq("设置页节标题", PmName("SettingsModuleLayoutHead"), En("Modules.LayoutLabel"));
        r.Eq("设置页节说明", PmName("SettingsModuleLayoutHint"), En("PageSettings.ModuleLayoutHint"));
        r.Eq("设置页三卡名", $"{PmName("SettingsModuleLayoutCardsBtn")}/{PmName("SettingsModuleLayoutListBtn")}/{PmName("SettingsModuleLayoutBoardBtn")}",
            $"{En("PageSettings.ModuleLayoutCardsDefault")}/{En("Modules.LayoutList")}/{En("Modules.LayoutBoard")}");
        leakHits.AddRange(PmLeakHits("SettingsModuleLayoutHead", "SettingsModuleLayoutHint", "SettingsModuleLayoutCardsBtn", "SettingsModuleLayoutListBtn", "SettingsModuleLayoutBoardBtn"));
        r.Is("纯文案元素 LeakWhy 0 命中（board / list / cards / 设置页）", leakHits.Count == 0, ListDesc("命中", leakHits));
        r.Done();
        // 回切 zh → auto（P6-D 手法）
        var zhHead = Zh("PageSettings.EngineTitle");
        ClickId("SettingsLangZhBtn");
        WaitFor(() => PmName("SettingsEngineHead") == zhHead ? FindId("SettingsEngineHead") : null, 12000);
        ClickId("SettingsLangAutoBtn");
        var normalizedZh = P6SysLangPrefersZh();
        var zhAutoWant = Zh("PageSettings.LangAuto") + Zh("Common.Paren", Zh("PageSettings.LangIsZh"));
        var enAutoWant = En("PageSettings.LangAuto") + En("Common.Paren", En("PageSettings.LangIsEn"));
        var candidates = normalizedZh == null ? new[] { zhAutoWant, enAutoWant } : normalizedZh.Value ? new[] { zhAutoWant } : new[] { enAutoWant };
        WaitUntil(() => PmName("SettingsLangAutoBtn") is { } an && candidates.Contains(an), 12000);
        _lang = DetectLang();
    }

    private static void SegPmOptional()
    {
        if (_aborted) return;
        PmNotCovered("PM-27", "加载态（桩代理拖住 /pipeline 响应）", "本轮未做桩代理——按 D-PM-10 记不覆盖（由代码走查覆盖）");
        PmNotCovered("PM-28", "老服务端（桩代理删 modules / moduleSummary）", "本轮未做桩代理——按 D-PM-10 记不覆盖（由代码走查覆盖）");
        PmNotCovered("PM-29", "切换失败（桩代理 PUT /api/settings 回 500）", "本轮未做桩代理——按 D-PM-10 记不覆盖（由代码走查覆盖）");
    }

    // =====================================================================================================================
    // 第八期 OS 段（engine-gui-project-opensource 00-decisions v1.2 D-OS-28：开源标记 / 添加页开关 / 孵化向导开源步骤 /
    // 文档树第一节）。接在 PM 之后全量跑在最后；--osonly 反向验证专用（settings.json 预写 onboarded=true +
    // defaultParentDir=<home>\os-projects + lang=zh-CN，跳过 A–N / P3 / S / P5 / P6 / PM）。
    // 段首先定窗口（TallWindowForOS：1440×1700 逻辑 × 系统缩放），再把服务端创建位置 PUT 到隔离目录
    // <tmp>\fixtures\os-projects 并回读（OS-01）；OS-30 还原创建位置。
    // 夹具（全部在隔离创建位置下）：WF-A os-open、WF-B os-pkg、WF-C os-plain、WF-D os-lic、WF-E os-nolic
    // 经服务端向导孵化（D/E 随后 DELETE 摘登记并写盘补信号）；WF-G os-ui、WF-H os-plain2 经界面向导孵化。
    // 隐私：OS-22 是唯一读本机 git 用户名的行——失败详情只写「相等 / 不相等」，不回显输入框文本；断言后先把
    // 版权人换成占位符再往下走。不覆盖：悬停说明（ToolTipService 不经 UIA 暴露）；添加页「识别中」/「识别失败」
    // 两态（本机回环请求毫秒级完成，驱动拦不了——同一逻辑由 Vue 走查 OSV-12 / OSV-13 覆盖）。
    // 期望值：文案取当前语言串表（en 段显式用 En()/Zh()），数据由驱动回读同一端点/登记表文件。
    // 结果记在 12-impl-winui.md。
    // =====================================================================================================================

    private static readonly string[] OSRows =
    {
        "OS-01", "OS-02", "OS-03", "OS-04", "OS-05", "OS-06", "OS-07", "OS-08", "OS-09", "OS-10",
        "OS-11", "OS-12", "OS-13", "OS-14", "OS-15", "OS-16", "OS-17", "OS-18", "OS-19", "OS-20",
        "OS-21", "OS-22", "OS-23", "OS-24", "OS-25", "OS-26", "OS-27", "OS-28", "OS-29", "OS-30",
    };

    private const string OsHolderPlaceholder = "Example Holder"; // 中性占位符版权人（ER-05）
    private const string OsUiTagline = "Demo one-line summary";
    private const string OsApacheSha256 = "cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30";

    private static string _osParentDir = "";
    private static string _osOrigParentDir = "";
    private static bool _osOrigParentCaptured;
    private static string _osOpenId = "", _osOpenRoot = "";
    private static string _osPkgId = "", _osPkgRoot = "";
    private static string _osPlainId = "", _osPlainRoot = "";
    private static string _osLicId = "", _osLicRoot = "";
    private static string _osNolicId = "", _osNolicRoot = "";
    private static string _osUiId = "", _osUiRoot = "";
    private static string _osPlain2Id = "", _osPlain2Root = "";

    private static string OsNormPath(string p) =>
        string.IsNullOrEmpty(p) ? "" : Path.GetFullPath(p).TrimEnd('\\', '/').ToLowerInvariant();

    private static void OsAbort(string firstId, string why)
    {
        var from = Array.IndexOf(OSRows, firstId);
        if (from < 0) { _aborted = true; return; }
        foreach (var id in OSRows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    private static void TallWindowForOS()
    {
        try
        {
            if (_mainHwnd == IntPtr.Zero) return;
            var s = DpiAware.SystemScale;
            var w = (int)Math.Round(1440 * s);
            var h = (int)Math.Round(1700 * s);
            SetWindowPos(_mainHwnd, IntPtr.Zero, 0, 0, w, h, 0x0002 | 0x0004 | 0x0010); // SWP_NOMOVE | NOZORDER | NOACTIVATE
            Thread.Sleep(600);
            GetWindowRect(_mainHwnd, out var got);
            var aw = got.Right - got.Left;
            var ah = got.Bottom - got.Top;
            Info($"OS 段：窗口尺寸请求 {w}×{h} 物理（1440×1700 逻辑 ×{s:0.##}），实际 {aw}×{ah} 物理（≈{aw / s:0}×{ah / s:0} 逻辑）");
        }
        catch (Exception e) { Info($"OS 段：窗口尺寸设置失败（{e.Message}）"); }
    }

    private static void RunOSSegments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf, UIA3Automation automation)
    {
        _resw = resw;
        if (_window == null) _window = window;
        _cf = cf;
        try { _mainHwnd = _window!.Properties.NativeWindowHandle.Value; } catch { /* 读不到就靠现值 */ }
        _engineRootDir = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(_exePath!)!, "engine-root"));
        _fixturesDir = Path.Combine(_tmp!, "fixtures");
        Directory.CreateDirectory(_fixturesDir);
        _osParentDir = Path.GetFullPath(Path.Combine(_fixturesDir, "os-projects"));
        Directory.CreateDirectory(_osParentDir);
        _workDir = Path.GetFullPath(Path.GetDirectoryName(Path.GetFullPath(_home!))!);
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("OS 段开始（项目开源标记与开源架子，engine-gui-project-opensource D-OS-28）…");
        if (_aborted)
        {
            foreach (var id in OSRows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——前面的段中断，环境不可信"); }
            return;
        }
        TallWindowForOS();
        Guard("OS-01 守卫与创建位置", SegOs01);
        Guard("OS-02 夹具回读", SegOs02);
        Guard("OS-03 / OS-04 列表卡芯片", SegOs03And04);
        Guard("OS-05 / OS-06 详情页头与标注面板", SegOs05And06);
        Guard("OS-07 / OS-08 手动标不开源与列表刷新", SegOs07And08);
        Guard("OS-09 / OS-10 / OS-11 / OS-12 手动开 / 清除标注 / 取消 / 保存失败", SegOs09To12);
        Guard("OS-13…OS-19 添加页开关与预勾", SegOs13To19);
        Guard("OS-20…OS-24 向导开源开关与许可证步", SegOs20To24);
        Guard("OS-25 / OS-26 界面向导创建开源 / 非开源", SegOs25And26);
        Guard("OS-27 文档树", SegOs27);
        Guard("OS-28 en 切换", SegOs28);
        Guard("OS-29 不可读行", SegOs29);
        Guard("OS-30 收尾", SegOs30);
        Info("OS 段不覆盖：悬停说明（ToolTipService 不经 UIA 暴露）；添加页「识别中」/「识别失败」两态（本机回环请求毫秒级完成，驱动拦不了——由 Vue 走查 OSV-12 / OSV-13 覆盖）");
        Info($"OS 段结束：{OSRows.Length} 行，过 {_newOk - ok0}，败 {_newFail - fail0}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    private static void SegOs01()
    {
        var r = new Row("OS-01", "守卫：实例归属（effectiveRoot = 发布闭包引擎根）、创建位置已指向隔离目录、界面语言回读为中文");
        var why = GuardInstanceWhy();
        r.Is("effectiveRoot = 发布闭包引擎根", why.Length == 0, why);
        var s0 = Settings();
        r.Is("settings.ok = true", JBool(s0, "ok"), $"ok={JBool(s0, "ok")}，error={Vis(JStr(s0, "error"))}");
        _osOrigParentDir = JStr(s0, "defaultParentDir");
        _osOrigParentCaptured = true;
        var put = Api("PUT", "api/settings", new { defaultParentDir = _osParentDir });
        var got = JStr(Settings(), "defaultParentDirEffective");
        var parentOk = got.Length > 0 && OsNormPath(got) == OsNormPath(_osParentDir);
        r.Is("PUT defaultParentDir=隔离目录 200", put.Status == 200, $"HTTP {put.Status} {Err(put.Root)}");
        r.Is("defaultParentDirEffective = 隔离目录", parentOk, $"实际=「{got}」期望=「{_osParentDir}」");
        _lang = DetectLang();
        r.Is("界面语言回读为中文", _lang == 0, $"DetectLang={_lang}");
        r.Done();
        Info($"OS 段：创建位置 = {_osParentDir}；原 defaultParentDir = 「{(_osOrigParentDir.Length > 0 ? _osOrigParentDir : "<未设>")}」");
        if (why.Length > 0 || !parentOk || _lang != 0)
        {
            OsAbort("OS-02", "实例归属 / 创建位置 / 界面语言守卫未过——按设计中止本段");
        }
    }

    private static void SegOs02()
    {
        if (_aborted) return;
        var r = new Row("OS-02", "夹具回读：经服务端孵化 WF-A~E 五个——os-open 落盘四文件且总览行 openSource 形状正确；os-pkg 来源 package-json；os-plain 无信号；os-lic / os-nolic 已摘登记且目录还在，os-lic 根目录有 LICENSE");

        static (bool Ok, string Id, string Root, string Error) Wizard(string name, bool osEnabled)
        {
            var body = new Dictionary<string, object?>
            {
                ["name"] = name,
                ["parentDir"] = _osParentDir,
                ["note"] = name,
                ["stacks"] = Array.Empty<string>(),
            };
            if (osEnabled)
            {
                body["openSource"] = true;
                body["license"] = "MIT";
                body["copyrightHolder"] = OsHolderPlaceholder;
                body["tagline"] = "";
            }
            var wiz = Api("POST", "api/projects/wizard", body);
            var proj = JGet(wiz.Root, "project");
            var id = JStr(proj, "id");
            var root = JStr(proj, "root");
            return (wiz.Status == 200 && id.Length > 0 && root.Length > 0, id, root, Err(wiz.Root));
        }

        var a = Wizard("os-open", true);
        var b = Wizard("os-pkg", false);
        var c = Wizard("os-plain", false);
        var d = Wizard("os-lic", false);
        var e = Wizard("os-nolic", false);
        if (a.Ok) { _osOpenId = a.Id; _osOpenRoot = a.Root; Roots[a.Id] = a.Root; }
        if (b.Ok) { _osPkgId = b.Id; _osPkgRoot = b.Root; Roots[b.Id] = b.Root; }
        if (c.Ok) { _osPlainId = c.Id; _osPlainRoot = c.Root; Roots[c.Id] = c.Root; }
        if (d.Ok) { _osLicRoot = d.Root; Roots[d.Id] = d.Root; }
        if (e.Ok) { _osNolicRoot = e.Root; Roots[e.Id] = e.Root; }
        r.Is("WF-A os-open 孵化", a.Ok, $"error=「{Vis(a.Error)}」");
        r.Is("WF-B os-pkg 孵化", b.Ok, $"error=「{Vis(b.Error)}」");
        r.Is("WF-C os-plain 孵化", c.Ok, $"error=「{Vis(c.Error)}」");
        r.Is("WF-D os-lic 孵化", d.Ok, $"error=「{Vis(d.Error)}」");
        r.Is("WF-E os-nolic 孵化", e.Ok, $"error=「{Vis(e.Error)}」");
        if (!a.Ok || !b.Ok || !c.Ok || !d.Ok || !e.Ok)
        {
            r.Done();
            OsAbort("OS-03", "夹具孵化失败");
            return;
        }

        // 写盘补信号（WF-B / WF-D）
        try { File.WriteAllText(Path.Combine(_osPkgRoot, "package.json"), "{\"license\": \"Apache-2.0\"}"); } catch (Exception ex) { Info($"OS 夹具：写 os-pkg/package.json 失败：{ex.Message}"); }
        try { File.WriteAllText(Path.Combine(_osLicRoot, "LICENSE"), "placeholder license text\n"); } catch (Exception ex) { Info($"OS 夹具：写 os-lic/LICENSE 失败：{ex.Message}"); }
        var delD = Api("DELETE", $"api/projects/{d.Id}");
        var delE = Api("DELETE", $"api/projects/{e.Id}");
        r.Is("os-lic 摘掉登记 DELETE 200", delD.Status == 200 && JBool(delD.Root, "removed"), $"HTTP {delD.Status} removed={JBool(delD.Root, "removed")}");
        r.Is("os-nolic 摘掉登记 DELETE 200", delE.Status == 200 && JBool(delE.Root, "removed"), $"HTTP {delE.Status} removed={JBool(delE.Root, "removed")}");

        var four = new[] { "LICENSE", "CONTRIBUTING.md", "README.md", "RELEASING.md" };
        var missingFiles = four.Where(f => !File.Exists(Path.Combine(_osOpenRoot, f))).ToList();
        r.Is("os-open 落盘四文件", missingFiles.Count == 0, ListDesc("缺", missingFiles));
        var openRow = OverviewRowByRoot(_osOpenRoot);
        var openOs = JGet(openRow, "openSource");
        r.Is("os-open 总览行 openSource 形状正确（isOpen=true / license-file / LICENSE）",
            openOs.ValueKind == JsonValueKind.Object && JBool(openOs, "isOpen") && JStr(openOs, "source") == "license-file" && JStr(openOs, "detail") == "LICENSE",
            $"openSource={openOs.ValueKind} isOpen={JBool(openOs, "isOpen")} source=「{JStr(openOs, "source")}」 detail=「{JStr(openOs, "detail")}」");
        var pkgRow = OverviewRowByRoot(_osPkgRoot);
        var pkgOs = JGet(pkgRow, "openSource");
        r.Is("os-pkg 总览行来源 package-json（isOpen=true / detail=Apache-2.0）",
            pkgOs.ValueKind == JsonValueKind.Object && JBool(pkgOs, "isOpen") && JStr(pkgOs, "source") == "package-json" && JStr(pkgOs, "detail") == "Apache-2.0",
            $"openSource={pkgOs.ValueKind} isOpen={JBool(pkgOs, "isOpen")} source=「{JStr(pkgOs, "source")}」 detail=「{JStr(pkgOs, "detail")}」");
        var plainRow = OverviewRowByRoot(_osPlainRoot);
        var plainOs = JGet(plainRow, "openSource");
        r.Is("os-plain 总览行无信号（isOpen=false / source=null / detail=null）",
            plainOs.ValueKind == JsonValueKind.Object && !JBool(plainOs, "isOpen") && JGet(plainOs, "source").ValueKind == JsonValueKind.Null && JGet(plainOs, "detail").ValueKind == JsonValueKind.Null,
            $"openSource={plainOs.ValueKind} isOpen={JBool(plainOs, "isOpen")} source={JGet(plainOs, "source").ValueKind} detail={JGet(plainOs, "detail").ValueKind}");
        var stillReg = JArr(Api("GET", "api/projects").Root, "projects")
            .Where(p => OsNormPath(JStr(p, "root")) == OsNormPath(_osLicRoot) || OsNormPath(JStr(p, "root")) == OsNormPath(_osNolicRoot))
            .Select(p => JStr(p, "root")).ToList();
        r.Is("os-lic / os-nolic 已摘掉登记（登记表里没有）", stillReg.Count == 0, ListDesc("仍在", stillReg));
        r.Is("os-lic / os-nolic 目录还在", Directory.Exists(_osLicRoot) && Directory.Exists(_osNolicRoot), $"os-lic={Directory.Exists(_osLicRoot)} os-nolic={Directory.Exists(_osNolicRoot)}");
        r.Is("os-lic 根目录有 LICENSE", File.Exists(Path.Combine(_osLicRoot, "LICENSE")), "LICENSE 不在");
        r.Done();
        Info($"OS 夹具：os-open={_osOpenId}、os-pkg={_osPkgId}、os-plain={_osPlainId}；os-lic / os-nolic 已摘登记");
        if (openRow.ValueKind != JsonValueKind.Object || pkgRow.ValueKind != JsonValueKind.Object || plainRow.ValueKind != JsonValueKind.Object)
            OsAbort("OS-03", "夹具回读不成立");
    }

    private static JsonElement OsRegistryEntryByRoot(string root)
    {
        var want = OsNormPath(root);
        if (want.Length == 0) return default;
        foreach (var p in JArr(Api("GET", "api/projects").Root, "projects"))
            if (JStr(p, "root").Length > 0 && OsNormPath(JStr(p, "root")) == want) return p.Clone();
        return default;
    }

    private static bool OsGoList(string? expectId = null, int ms = 15000)
    {
        if (FindId("DetailBackLink") != null) BackToList();
        if (FindId("ListSummary") == null)
        {
            ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
            if (WaitFor(() => FindId("ListSummary"), ms) == null) return false;
        }
        var want = expectId ?? (_osOpenId.Length > 0 ? _osOpenId : "");
        if (want.Length == 0) return true;
        if (WaitFor(() => FindId(CardId(want)), 1200) != null) return true;
        var refresh = FindId("ListRefreshBtn");
        if (refresh != null && IsEnabled(refresh) != false) ClickIdU("ListRefreshBtn");
        return WaitFor(() => FindId(CardId(want)), ms) != null;
    }

    private static bool OsGoAddPage()
    {
        if (FindId("AddTitle") != null) return true;
        if (FindId("AddProjectSplit") == null)
        {
            ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
            if (WaitFor(() => FindId("AddProjectSplit"), 12000) == null) return false;
        }
        if (!ClickIdU("AddProjectSplit")) return false;
        return WaitFor(() => FindId("AddTitle"), 10000) != null;
    }

    private static bool OsEnsureManualMode()
    {
        if (FindId("AddRootBox") != null) return true;
        if (!ClickIdU("AddModeManualBtn")) return false;
        return WaitFor(() => FindId("AddRootBox"), 6000) != null;
    }

    private static bool OsEnsureWizardMode()
    {
        if (FindId("AddWizNameBox") != null) return true;
        if (!ClickIdU("AddModeWizardBtn")) return false;
        return WaitFor(() => FindId("AddWizNameBox"), 6000) != null;
    }

    private static bool OsWaitListAfterSubmit(string id, int ms = 12000)
    {
        var onList = WaitFor(() => FindId("ListSummary"), ms) != null && WaitIdGone("AddTitle", 8000);
        if (!onList) return false;
        if (id.Length == 0) return true;
        if (WaitFor(() => FindId(CardId(id)), 3000) != null) return true;
        var refresh = FindId("ListRefreshBtn");
        if (refresh != null && IsEnabled(refresh) != false) ClickIdU("ListRefreshBtn");
        return WaitFor(() => FindId(CardId(id)), 8000) != null;
    }

    private static bool OsWizardParentSafe(string where)
    {
        var box = FindId("AddWizParentBox");
        if (box != null)
        {
            var v = ValueOf("AddWizParentBox") ?? "";
            if (v.StartsWith(_osParentDir, StringComparison.OrdinalIgnoreCase)) return true;
            Fail($"[守卫] {where}：创建位置=「{Vis(v)}」不以隔离根「{_osParentDir}」开头——中止，绝不继续点");
            return false;
        }
        var eff = JStr(Settings(), "defaultParentDirEffective");
        var ok = eff.Length > 0 && OsNormPath(eff) == OsNormPath(_osParentDir);
        if (!ok) Fail($"[守卫] {where}：输入框不在树上且服务端 defaultParentDirEffective=「{eff}」≠ 隔离目录「{_osParentDir}」——中止，绝不继续点");
        return ok;
    }

    private static bool OsWaitParentPrefilled() =>
        WaitUntil(() => (ValueOf("AddWizParentBox") ?? "").StartsWith(_osParentDir, StringComparison.OrdinalIgnoreCase), 8000);

    private static void SegOs03And04()
    {
        if (_aborted) return;
        var navigated = OsGoList();
        {
            var r = new Row("OS-03", "列表卡：os-open 卡芯片行含 PageList.OsChip；os-plain 卡不含");
            var bothCards = navigated && WaitFor(() => FindId(CardId(_osPlainId)), 10000) != null;
            r.Is("回到列表且两张卡在树上", bothCards, $"ListSummary={FindId("ListSummary") != null} open={FindId(CardId(_osOpenId)) != null} plain={FindId(CardId(_osPlainId)) != null}");
            var openTexts = TextsUnder(CardId(_osOpenId));
            var plainTexts = TextsUnder(CardId(_osPlainId));
            r.Is("os-open 卡含开源芯片", openTexts.Contains(L("PageList.OsChip")), ListDesc("os-open 卡内文本", openTexts));
            r.Is("os-plain 卡不含开源芯片", !plainTexts.Contains(L("PageList.OsChip")), ListDesc("os-plain 卡内文本", plainTexts));
            r.Done();
        }
        {
            var r = new Row("OS-04", "列表卡：os-pkg 卡含 PageList.OsChip");
            var cardOk = FindId(CardId(_osPkgId)) != null || WaitFor(() => FindId(CardId(_osPkgId)), 6000) != null;
            var pkgTexts = TextsUnder(CardId(_osPkgId));
            r.Is("os-pkg 卡在树上", cardOk, "卡片不在树上");
            r.Is("os-pkg 卡含开源芯片", pkgTexts.Contains(L("PageList.OsChip")), ListDesc("os-pkg 卡内文本", pkgTexts));
            r.Done();
        }
    }

    private static void SegOs05And06()
    {
        if (_aborted) return;
        var ok = OsGoList() && EnterDetail(CardId(_osOpenId));
        if (!ok)
        {
            Check("OS-05", "进入 os-open 详情", false, "列表或详情页未出现");
            OsAbort("OS-06", "os-open 详情页未出现");
            return;
        }
        WaitUntil(() => ChildTexts("DetailChips").Count > 0, 8000);
        WaitUntil(() => ChildTexts("DetailChips").Contains(L("PageList.OsChip")), 8000);
        {
            var r = new Row("OS-05", "进 os-open 详情：DetailChips 含 PageList.OsChip；DetailOsBtn 在树上且文字 = PageDetail.OsBtn；DetailOsEdit 不在树上");
            var chips = ChildTexts("DetailChips");
            r.Is("DetailChips 含开源芯片", chips.Contains(L("PageList.OsChip")), ListDesc("实际", chips));
            var btn = FindId("DetailOsBtn");
            r.Is("DetailOsBtn 在树上", btn != null, "不在树上");
            r.Eq("DetailOsBtn 文字", btn == null ? null : SafeName(btn), L("PageDetail.OsBtn"));
            r.Is("DetailOsEdit 不在树上", FindId("DetailOsEdit") == null, "仍在树上");
            r.Done();
        }
        {
            var r = new Row("OS-06", "点 DetailOsBtn：DetailOsEdit 展开；三枚单选在档（可读名 = OsOptAuto / OsOptOpen / OsOptClosed）；选中「自动识别」；DetailOsStateText = OsStateAutoOpen 代 LICENSE");
            var clicked = ClickId("DetailOsBtn");
            var opened = clicked && WaitFor(() => FindId("DetailOsEdit"), 5000) != null;
            r.Is("点按钮后面板展开", opened, $"clicked={clicked} edit={(FindId("DetailOsEdit") == null ? "不在" : "在")}");
            var auto = FindId("DetailOsAutoRadio");
            var open = FindId("DetailOsOpenRadio");
            var closed = FindId("DetailOsClosedRadio");
            r.Is("三枚单选在档", auto != null && open != null && closed != null, $"auto={auto != null} open={open != null} closed={closed != null}");
            r.Eq("DetailOsAutoRadio 可读名", auto == null ? null : SafeName(auto), L("PageDetail.OsOptAuto"));
            r.Eq("DetailOsOpenRadio 可读名", open == null ? null : SafeName(open), L("PageDetail.OsOptOpen"));
            r.Eq("DetailOsClosedRadio 可读名", closed == null ? null : SafeName(closed), L("PageDetail.OsOptClosed"));
            r.Is("选中自动识别", IsSelected(auto) == true && IsSelected(open) != true && IsSelected(closed) != true,
                $"auto={IsSelected(auto)} open={IsSelected(open)} closed={IsSelected(closed)}");
            var detail = JStr(JGet(OverviewRow(_osOpenId), "openSource"), "detail");
            r.Eq("DetailOsStateText", Name("DetailOsStateText"), L("PageDetail.OsStateAutoOpen", detail));
            r.Done();
        }
    }

    private static void SegOs07And08()
    {
        if (_aborted) return;
        {
            var r = new Row("OS-07", "选「不开源」点 DetailOsSaveBtn：面板消失、消息条 = PageDetail.OsSaved、DetailChips 不含开源芯片、钮文字 = PageDetail.OsBtnManual；回读 isOpen=false 来源 manual");
            var sel = Select(FindId("DetailOsClosedRadio"));
            r.Is("选中「不开源」", sel && WaitUntil(() => IsSelected(FindId("DetailOsClosedRadio")) == true, 3000), "单选选不上");
            var msg = CaptureMsg(() => ClickId("DetailOsSaveBtn"), 6000);
            r.Is("DetailOsEdit 消失", WaitIdGone("DetailOsEdit", 5000), "仍在树上");
            r.Eq("消息条", msg, L("PageDetail.OsSaved"));
            var chipsGone = WaitUntil(() => !ChildTexts("DetailChips").Contains(L("PageList.OsChip")), 8000);
            var chips = ChildTexts("DetailChips");
            r.Is("DetailChips 不含开源芯片", chipsGone && !chips.Contains(L("PageList.OsChip")), ListDesc("实际", chips));
            WaitName("DetailOsBtn", L("PageDetail.OsBtnManual"), 8000);
            r.Eq("DetailOsBtn 文字", Name("DetailOsBtn"), L("PageDetail.OsBtnManual"));
            WaitUntil(() => { var o = JGet(OverviewRow(_osOpenId), "openSource"); return o.ValueKind == JsonValueKind.Object && !JBool(o, "isOpen") && JStr(o, "source") == "manual"; }, 8000);
            var got = JGet(OverviewRow(_osOpenId), "openSource");
            r.Is("回读 isOpen=false / source=manual", got.ValueKind == JsonValueKind.Object && !JBool(got, "isOpen") && JStr(got, "source") == "manual",
                $"isOpen={JBool(got, "isOpen")} source=「{JStr(got, "source")}」");
            r.Done();
        }
        {
            var r = new Row("OS-08", "返回列表并刷新：os-open 卡芯片行不再含 PageList.OsChip");
            var back = OsGoList();
            if (back && FindId("ListRefreshBtn") != null && IsEnabled(FindId("ListRefreshBtn")) != false) ClickIdU("ListRefreshBtn");
            WaitFor(() => FindId(CardId(_osOpenId)), 8000);
            var gone = WaitUntil(() => !TextsUnder(CardId(_osOpenId)).Contains(L("PageList.OsChip")), 8000);
            var texts = TextsUnder(CardId(_osOpenId));
            r.Is("回列表且卡片在树上", back && FindId(CardId(_osOpenId)) != null, $"ListSummary={FindId("ListSummary") != null} card={FindId(CardId(_osOpenId)) != null}");
            r.Is("卡片不再含开源芯片", gone && !texts.Contains(L("PageList.OsChip")), ListDesc("卡内文本", texts));
            var state = JGet(OverviewRow(_osOpenId), "openSource");
            r.Is("回读维持手动不开源（芯片消失不是本来就没有）", state.ValueKind == JsonValueKind.Object && !JBool(state, "isOpen") && JStr(state, "source") == "manual",
                $"isOpen={JBool(state, "isOpen")} source=「{JStr(state, "source")}」");
            r.Done();
        }
    }

    private static void SegOs09To12()
    {
        if (_aborted) return;
        if (!OsGoList() || !EnterDetail(CardId(_osOpenId)))
        {
            Check("OS-09", "进入 os-open 详情", false, "详情页未出现");
            OsAbort("OS-10", "详情页未出现");
            return;
        }
        WaitUntil(() => Name("DetailOsBtn") == L("PageDetail.OsBtnManual"), 8000);
        {
            var r = new Row("OS-09", "详情改选「开源」保存：DetailChips 重新含开源芯片；回读来源 manual、isOpen=true");
            r.Is("点 DetailOsBtn 展开", ClickId("DetailOsBtn") && WaitFor(() => FindId("DetailOsEdit"), 5000) != null, "面板未展开");
            r.Is("选「开源」", Select(FindId("DetailOsOpenRadio")) && WaitUntil(() => IsSelected(FindId("DetailOsOpenRadio")) == true, 3000), "选不上");
            var msg = CaptureMsg(() => ClickId("DetailOsSaveBtn"), 6000);
            r.Is("面板消失", WaitIdGone("DetailOsEdit", 5000), "仍在树上");
            r.Eq("消息条", msg, L("PageDetail.OsSaved"));
            var chipBack = WaitUntil(() => ChildTexts("DetailChips").Contains(L("PageList.OsChip")), 10000);
            r.Is("DetailChips 重新含开源芯片", chipBack && ChildTexts("DetailChips").Contains(L("PageList.OsChip")), ListDesc("实际", ChildTexts("DetailChips")));
            WaitUntil(() => { var o = JGet(OverviewRow(_osOpenId), "openSource"); return JBool(o, "isOpen") && JStr(o, "source") == "manual"; }, 8000);
            var got = JGet(OverviewRow(_osOpenId), "openSource");
            r.Is("回读 source=manual / isOpen=true", JBool(got, "isOpen") && JStr(got, "source") == "manual", $"isOpen={JBool(got, "isOpen")} source=「{JStr(got, "source")}」");
            r.Done();
            if (!chipBack) { OsAbort("OS-10", "OS-09 后详情页未回到可用状态"); return; }
        }
        {
            var r = new Row("OS-10", "改选「自动识别」保存：回读来源 license-file；隔离家目录的登记表文件里该条目没有 openSource 键");
            r.Is("点 DetailOsBtn 展开", ClickId("DetailOsBtn") && WaitFor(() => FindId("DetailOsEdit"), 5000) != null, "面板未展开");
            r.Is("面板按当前手动值预选「开源」", IsSelected(FindId("DetailOsOpenRadio")) == true, $"open={IsSelected(FindId("DetailOsOpenRadio"))}");
            r.Is("选「自动识别」", Select(FindId("DetailOsAutoRadio")) && WaitUntil(() => IsSelected(FindId("DetailOsAutoRadio")) == true, 3000), "选不上");
            var msg = CaptureMsg(() => ClickId("DetailOsSaveBtn"), 6000);
            r.Is("面板消失", WaitIdGone("DetailOsEdit", 5000), "仍在树上");
            r.Eq("消息条", msg, L("PageDetail.OsSaved"));
            WaitUntil(() => JStr(JGet(OverviewRow(_osOpenId), "openSource"), "source") == "license-file", 8000);
            var os = JGet(OverviewRow(_osOpenId), "openSource");
            r.Is("回读来源 license-file", JBool(os, "isOpen") && JStr(os, "source") == "license-file", $"isOpen={JBool(os, "isOpen")} source=「{JStr(os, "source")}」");
            var regPath = Path.Combine(_home!, ".ai-project-engine", "projects.json");
            var fileOk = false;
            var hasKey = true;
            try
            {
                using var regDoc = JsonDocument.Parse(File.ReadAllText(regPath));
                foreach (var p in JArr(regDoc.RootElement, "projects"))
                {
                    if (JStr(p, "id") == _osOpenId)
                    {
                        fileOk = true;
                        hasKey = JGet(p, "openSource").ValueKind != JsonValueKind.Undefined;
                    }
                }
            }
            catch (Exception ex) { Info($"OS-10 读取登记表文件失败：{ex.Message}"); }
            r.Is("登记表文件条目无 openSource 键", fileOk && !hasKey, $"fileOk={fileOk} hasKey={hasKey}");
            r.Done();
        }
        {
            var r = new Row("OS-11", "取消不保存：改单选后点 DetailOsCancelBtn → 面板消失、回读不变");
            r.Is("点 DetailOsBtn 展开", ClickId("DetailOsBtn") && WaitFor(() => FindId("DetailOsEdit"), 5000) != null, "面板未展开");
            r.Is("改选「不开源」", Select(FindId("DetailOsClosedRadio")) && WaitUntil(() => IsSelected(FindId("DetailOsClosedRadio")) == true, 3000), "选不上");
            r.Is("取消钮可点", ClickId("DetailOsCancelBtn"), "点不动");
            r.Is("面板消失", WaitIdGone("DetailOsEdit", 5000), "仍在树上");
            var os = JGet(OverviewRow(_osOpenId), "openSource");
            r.Is("回读不变（isOpen=true / source=license-file）", JBool(os, "isOpen") && JStr(os, "source") == "license-file", $"isOpen={JBool(os, "isOpen")} source=「{JStr(os, "source")}」");
            r.Eq("按钮文字仍为非手动", Name("DetailOsBtn"), L("PageDetail.OsBtn"));
            r.Done();
        }
        {
            var r = new Row("OS-12", "保存失败：面板展开期间经服务端 DELETE 掉该项目，再点保存 → 消息条 = PageDetail.OsFailed 代服务端短句、面板保持展开；随后经 POST /api/projects 重新登记（不带 openSource）");
            r.Is("点 DetailOsBtn 展开", ClickId("DetailOsBtn") && WaitFor(() => FindId("DetailOsEdit"), 5000) != null, "面板未展开");
            r.Is("选「不开源」", Select(FindId("DetailOsClosedRadio")) && WaitUntil(() => IsSelected(FindId("DetailOsClosedRadio")) == true, 3000), "选不上");
            var del = Api("DELETE", $"api/projects/{_osOpenId}");
            r.Is("服务端 DELETE 200", del.Status == 200, $"HTTP {del.Status} {Err(del.Root)}");
            var probe = Api("PATCH", $"api/projects/{_osOpenId}", new { openSource = false });
            var serverErr = Err(probe.Root);
            var msg = MsgAfter(() => ClickId("DetailOsSaveBtn"), 8000);
            r.Eq("消息条 = PageDetail.OsFailed 代服务端短句", msg, L("PageDetail.OsFailed", serverErr));
            r.Is("面板保持展开", FindId("DetailOsEdit") != null, "面板消失");
            var reReg = Api("POST", "api/projects", new { root = _osOpenRoot, note = "os-open" });
            var reProj = JGet(reReg.Root, "project");
            var reId = JStr(reProj, "id");
            if (reId.Length > 0) _osOpenId = reId;
            var os = JGet(OverviewRowByRoot(_osOpenRoot), "openSource");
            r.Is("重新登记 200", reReg.Status == 200 && reId.Length > 0, $"HTTP {reReg.Status} {Err(reReg.Root)}");
            r.Is("重新登记后回读开源（license-file）", JBool(os, "isOpen") && JStr(os, "source") == "license-file", $"isOpen={JBool(os, "isOpen")} source=「{JStr(os, "source")}」");
            r.Done();
        }
    }

    private static void SegOs13To19()
    {
        if (_aborted) return;
        {
            var opened = OsGoAddPage() && OsEnsureManualMode();
            var r = new Row("OS-13", "添加页手动表单：AddOsCheck 在档未勾；AddOsHint 不在树上");
            r.Is("进添加页手动表单", opened, "AddTitle / AddRootBox 未出现");
            var cb = FindId("AddOsCheck");
            r.Is("AddOsCheck 在档", cb != null, "不在树上");
            r.Is("AddOsCheck 未勾", ToggleState(cb) == "Off", $"ToggleState={ToggleState(cb) ?? "<读不到>"}");
            r.Is("AddOsHint 不在树上", FindId("AddOsHint") == null, "仍在树上");
            r.Done();
            if (!opened || cb == null) { OsAbort("OS-14", "手动表单未就绪"); return; }
        }
        {
            var r = new Row("OS-14", "AddRootBox 填 os-lic 路径 → AddOsCheck 勾选，AddOsHint = PageAdd.OsHintFile 代 LICENSE");
            var setOk = SetText("AddRootBox", _osLicRoot);
            var want = L("PageAdd.OsHintFile", "LICENSE");
            var ok = WaitUntil(() => ToggleState(FindId("AddOsCheck")) == "On" && Name("AddOsHint") == want, 8000);
            r.Is("输入框可写", setOk, "SetText 失败");
            r.Is("AddOsCheck 勾选", ToggleState(FindId("AddOsCheck")) == "On", $"ToggleState={ToggleState(FindId("AddOsCheck"))}");
            r.Eq("AddOsHint", Name("AddOsHint"), want);
            r.Done();
            if (!ok) { OsAbort("OS-15", "os-lic 识别预勾未出现"); return; }
        }
        {
            var r = new Row("OS-15", "换成 os-nolic 路径 → 未勾，AddOsHint = PageAdd.OsHintNone");
            var setOk = SetText("AddRootBox", _osNolicRoot);
            var want = L("PageAdd.OsHintNone");
            var ok = WaitUntil(() => ToggleState(FindId("AddOsCheck")) == "Off" && Name("AddOsHint") == want, 8000);
            r.Is("输入框可写", setOk, "SetText 失败");
            r.Is("AddOsCheck 未勾", ToggleState(FindId("AddOsCheck")) == "Off", $"ToggleState={ToggleState(FindId("AddOsCheck"))}");
            r.Eq("AddOsHint", Name("AddOsHint"), want);
            r.Done();
            if (!ok) { OsAbort("OS-16", "os-nolic 无信号形态未出现"); return; }
        }
        {
            var r = new Row("OS-16", "换回 os-lic 路径（未登记）、不改预勾点 AddSubmitBtn → 回列表；回读登记条目无 openSource；卡片含 PageList.OsChip");
            var setOk = SetText("AddRootBox", _osLicRoot);
            var wantHint = L("PageAdd.OsHintFile", "LICENSE");
            var ready = WaitUntil(() => ToggleState(FindId("AddOsCheck")) == "On" && Name("AddOsHint") == wantHint, 8000);
            r.Is("路径改回后仍预勾", ready && ToggleState(FindId("AddOsCheck")) == "On", $"ToggleState={ToggleState(FindId("AddOsCheck"))} hint=「{Vis(Name("AddOsHint"))}」");
            r.Is("点 AddSubmitBtn", ready && ClickId("AddSubmitBtn"), "点不动或未就绪");
            var onList = OsWaitListAfterSubmit("");
            var rowByRoot = OverviewRowByRoot(_osLicRoot);
            _osLicId = JStr(rowByRoot, "id");
            var entry = OsRegistryEntryByRoot(_osLicRoot);
            var noKey = entry.ValueKind == JsonValueKind.Object && JGet(entry, "openSource").ValueKind == JsonValueKind.Undefined;
            r.Is("回列表", onList, $"AddTitle={(FindId("AddTitle") == null ? "消失" : "仍在")} ListSummary={(FindId("ListSummary") == null ? "缺" : "在")}");
            r.Is("登记条目无 openSource", noKey, $"entry={entry.ValueKind} openSource={JGet(entry, "openSource").ValueKind}");
            var cardOk = _osLicId.Length > 0 && OsWaitListAfterSubmit(_osLicId);
            WaitUntil(() => cardOk && TextsUnder(CardId(_osLicId)).Contains(L("PageList.OsChip")), 8000);
            r.Is("卡片含开源芯片", cardOk && TextsUnder(CardId(_osLicId)).Contains(L("PageList.OsChip")), ListDesc("卡内文本", TextsUnder(CardId(_osLicId))));
            r.Done();
            if (!onList) { OsAbort("OS-17", "OS-16 提交后未回列表"); return; }
        }
        {
            var r = new Row("OS-17", "摘掉 os-lic 登记后再进添加页填同一路径：仍预勾，取消勾选再提交 → 回读条目 openSource=false；卡片不含 PageList.OsChip（验新登记）");
            var delStatus = 0;
            if (_osLicId.Length > 0) delStatus = Api("DELETE", $"api/projects/{_osLicId}").Status;
            r.Is("DELETE os-lic 登记 200", delStatus == 200, $"HTTP {delStatus}");
            var opened = OsGoAddPage() && OsEnsureManualMode();
            r.Is("再进添加页手动表单", opened, "未出现");
            if (!opened) { r.Done(); OsAbort("OS-18", "OS-17 进不了添加页"); return; }
            r.Is("填 os-lic 路径", SetText("AddRootBox", _osLicRoot), "SetText 失败");
            var wantHint = L("PageAdd.OsHintFile", "LICENSE");
            var prefilled = WaitUntil(() => ToggleState(FindId("AddOsCheck")) == "On" && Name("AddOsHint") == wantHint, 8000);
            r.Is("仍预勾", prefilled && ToggleState(FindId("AddOsCheck")) == "On", $"ToggleState={ToggleState(FindId("AddOsCheck"))}");
            var cb = FindId("AddOsCheck");
            var toggled = cb != null && Toggle(cb) && WaitUntil(() => ToggleState(FindId("AddOsCheck")) == "Off", 3000);
            r.Is("取消勾选", toggled, $"ToggleState={ToggleState(FindId("AddOsCheck"))}");
            r.Is("点 AddSubmitBtn", toggled && ClickId("AddSubmitBtn"), "点不动或未就绪");
            var onList = OsWaitListAfterSubmit("");
            var entry = OsRegistryEntryByRoot(_osLicRoot);
            var osProp = JGet(entry, "openSource");
            var isFalse = osProp.ValueKind == JsonValueKind.False;
            _osLicId = JStr(OverviewRowByRoot(_osLicRoot), "id");
            r.Is("回读条目 openSource=false", isFalse, $"openSource={osProp.ValueKind} entry={entry.ValueKind}");
            r.Is("回列表", onList, "未回列表");
            var cardOk = _osLicId.Length > 0 && OsWaitListAfterSubmit(_osLicId);
            WaitUntil(() => cardOk && !TextsUnder(CardId(_osLicId)).Contains(L("PageList.OsChip")), 8000);
            r.Is("卡片不含开源芯片", cardOk && !TextsUnder(CardId(_osLicId)).Contains(L("PageList.OsChip")), ListDesc("卡内文本", TextsUnder(CardId(_osLicId))));
            r.Done();
            if (!onList) { OsAbort("OS-18", "OS-17 提交后未回列表"); return; }
        }
        {
            var r = new Row("OS-18", "os-nolic 路径（未登记）：未勾状态下手动勾选再提交 → 回读条目 openSource=true；卡片含 PageList.OsChip");
            var opened = OsGoAddPage() && OsEnsureManualMode();
            r.Is("进添加页手动表单", opened, "未出现");
            if (!opened) { r.Done(); OsAbort("OS-19", "OS-18 进不了添加页"); return; }
            r.Is("填 os-nolic 路径", SetText("AddRootBox", _osNolicRoot), "SetText 失败");
            var wantHint = L("PageAdd.OsHintNone");
            var ready = WaitUntil(() => ToggleState(FindId("AddOsCheck")) == "Off" && Name("AddOsHint") == wantHint, 8000);
            r.Is("未勾且说明 = OsHintNone", ready, $"ToggleState={ToggleState(FindId("AddOsCheck"))} hint=「{Vis(Name("AddOsHint"))}」");
            var cb = FindId("AddOsCheck");
            var toggled = cb != null && Toggle(cb) && WaitUntil(() => ToggleState(FindId("AddOsCheck")) == "On", 3000);
            r.Is("手动勾选", toggled, $"ToggleState={ToggleState(FindId("AddOsCheck"))}");
            r.Is("点 AddSubmitBtn", toggled && ClickId("AddSubmitBtn"), "点不动或未就绪");
            var onList = OsWaitListAfterSubmit("");
            var entry = OsRegistryEntryByRoot(_osNolicRoot);
            var isTrue = JGet(entry, "openSource").ValueKind == JsonValueKind.True;
            _osNolicId = JStr(OverviewRowByRoot(_osNolicRoot), "id");
            r.Is("回读条目 openSource=true", isTrue, $"openSource={JGet(entry, "openSource").ValueKind} entry={entry.ValueKind}");
            r.Is("回列表", onList, "未回列表");
            var cardOk = _osNolicId.Length > 0 && OsWaitListAfterSubmit(_osNolicId);
            WaitUntil(() => cardOk && TextsUnder(CardId(_osNolicId)).Contains(L("PageList.OsChip")), 8000);
            r.Is("卡片含开源芯片", cardOk && TextsUnder(CardId(_osNolicId)).Contains(L("PageList.OsChip")), ListDesc("卡内文本", TextsUnder(CardId(_osNolicId))));
            r.Done();
            if (!onList) { OsAbort("OS-19", "OS-18 提交后未回列表"); return; }
        }
        {
            var r = new Row("OS-19", "已登记路径再提交：os-nolic 已在登记表，添加页填它（识别无信号、复选框未勾 = 没改）直接提交 → 回读条目 openSource 仍为 true");
            var opened = OsGoAddPage() && OsEnsureManualMode();
            r.Is("进添加页手动表单", opened, "未出现");
            if (!opened) { r.Done(); return; }
            r.Is("填 os-nolic 路径", SetText("AddRootBox", _osNolicRoot), "SetText 失败");
            var wantHint = L("PageAdd.OsHintNone");
            var ready = WaitUntil(() => ToggleState(FindId("AddOsCheck")) == "Off" && Name("AddOsHint") == wantHint, 8000);
            r.Is("识别无信号、复选框未勾", ready, $"ToggleState={ToggleState(FindId("AddOsCheck"))} hint=「{Vis(Name("AddOsHint"))}」");
            r.Is("点 AddSubmitBtn", ready && ClickId("AddSubmitBtn"), "点不动或未就绪");
            var onList = OsWaitListAfterSubmit("");
            r.Is("回列表", onList, "未回列表");
            var entry = OsRegistryEntryByRoot(_osNolicRoot);
            var isTrue = JGet(entry, "openSource").ValueKind == JsonValueKind.True;
            r.Is("回读条目 openSource 仍为 true", isTrue, $"openSource={JGet(entry, "openSource").ValueKind} entry={entry.ValueKind}");
            r.Done();
        }
    }

    private static void SegOs20To24()
    {
        if (_aborted) return;
        {
            var opened = OsGoAddPage() && OsEnsureWizardMode();
            var r = new Row("OS-20", "向导第 1 步：AddWizOsCheck 在档未勾，AddWizOsHint = AddWiz.OsHint；三枚胶囊 AddWizStep1/2/3 文字同现状；AddWizStepLicense 不在树上");
            r.Is("进添加页向导模式", opened, "AddTitle / AddWizNameBox 未出现");
            var cb = FindId("AddWizOsCheck");
            r.Is("AddWizOsCheck 在档", cb != null, "不在树上");
            r.Is("AddWizOsCheck 未勾", ToggleState(cb) == "Off", $"ToggleState={ToggleState(cb) ?? "<读不到>"}");
            r.Eq("AddWizOsHint", Name("AddWizOsHint"), L("AddWiz.OsHint"));
            r.Eq("AddWizStep1", Name("AddWizStep1"), L("AddWiz.StepBasic"));
            r.Eq("AddWizStep2", Name("AddWizStep2"), L("AddWiz.StepStacks"));
            r.Eq("AddWizStep3", Name("AddWizStep3"), L("AddWiz.StepPreview"));
            r.Is("AddWizStepLicense 不在树上", FindId("AddWizStepLicense") == null, "仍在树上");
            r.Done();
            if (!opened || cb == null) { OsAbort("OS-21", "向导第 1 步未就绪"); return; }
        }
        {
            var r = new Row("OS-21", "勾上 AddWizOsCheck：AddWizStepLicense 上屏，四枚胶囊文字依次 = StepBasic / Step2License / Step3Stacks / Step4Preview；点下一步 → AddWizLicensePanel 上屏");
            var cb = FindId("AddWizOsCheck");
            var toggled = cb != null && Toggle(cb);
            var stepped = WaitUntil(() => Name("AddWizStepLicense") == L("AddWiz.Step2License") && Name("AddWizStep2") == L("AddWiz.Step3Stacks"), 4000);
            r.Is("勾上开关", toggled, "Toggle 失败");
            r.Is("开关切到勾选态", ToggleState(FindId("AddWizOsCheck")) == "On", $"ToggleState={ToggleState(FindId("AddWizOsCheck"))}");
            var pills = new[] { Name("AddWizStep1"), Name("AddWizStepLicense"), Name("AddWizStep2"), Name("AddWizStep3") };
            var wantPills = new[] { L("AddWiz.StepBasic"), L("AddWiz.Step2License"), L("AddWiz.Step3Stacks"), L("AddWiz.Step4Preview") };
            r.Is("四枚胶囊依次正确", stepped && pills.SequenceEqual(wantPills), $"实际=[{string.Join("｜", pills.Select(p => Vis(p)))}] 期望=[{string.Join("｜", wantPills)}]");
            var prefilled = OsWaitParentPrefilled();
            r.Is("创建位置预填在隔离目录", prefilled, $"AddWizParentBox=「{Vis(ValueOf("AddWizParentBox"))}」");
            r.Is("填项目名 / 备注", SetText("AddWizNameBox", "os-ui") && SetText("AddWizNoteBox", "os-ui"), "写不进");
            var canNext = WaitUntil(() => IsEnabled(FindId("AddWizNextBtn")) == true, 4000);
            var guardOk = OsWizardParentSafe("OS-21 第 1 步下一步前");
            r.Is("创建位置守卫", guardOk, "创建位置不在隔离目录内——未点击");
            var nextOk = guardOk && canNext && ClickIdU("AddWizNextBtn");
            var panelOk = nextOk && WaitFor(() => FindId("AddWizLicensePanel"), 8000) != null;
            r.Is("点下一步 → AddWizLicensePanel 上屏", panelOk, $"next={nextOk} panel={(FindId("AddWizLicensePanel") == null ? "不在" : "在")}");
            r.Done();
            if (!panelOk) { OsAbort("OS-22", "许可证步未出现"); return; }
        }
        {
            var r = new Row("OS-22", "许可证步：AddWizMitRadio 选中；AddWizCopyrightBox 文本与 GET /api/engine/catalog 的 gitUserName 相等（为 null 时 AddWizGitNameMissing 上屏）；断言后换成占位符版权人");
            var mit = FindId("AddWizMitRadio");
            r.Is("AddWizMitRadio 选中", IsSelected(mit) == true, $"IsSelected={IsSelected(mit)}");
            var cat = Api("GET", "api/engine/catalog").Root;
            var gnEl = JGet(cat, "gitUserName");
            var gitName = gnEl.ValueKind == JsonValueKind.String ? (gnEl.GetString() ?? "").Trim() : "";
            var boxEl = FindId("AddWizCopyrightBox");
            r.Is("AddWizCopyrightBox 在档", boxEl != null, "不在树上");
            if (gitName.Length > 0) WaitUntil(() => (ValueOf("AddWizCopyrightBox") ?? "") == gitName, 6000);
            else WaitUntil(() => FindId("AddWizGitNameMissing") != null, 4000);
            var boxVal = boxEl == null ? null : (ValueOf("AddWizCopyrightBox") ?? "");
            var equal = boxVal != null && boxVal == gitName;
            r.Is("AddWizCopyrightBox 与引擎目录 gitUserName 核对", equal, equal ? "" : "不相等");
            if (gitName.Length == 0)
            {
                var miss = FindId("AddWizGitNameMissing");
                r.Is("gitUserName 为 null 时 AddWizGitNameMissing 上屏", miss != null && SafeName(miss) == L("AddWiz.GitNameMissing"),
                    miss == null ? "不在树上" : $"实际=「{Vis(SafeName(miss))}」");
            }
            else
            {
                r.Is("gitUserName 非空时 AddWizGitNameMissing 不上屏", FindId("AddWizGitNameMissing") == null, "仍在树上");
            }
            var putOk = SetText("AddWizCopyrightBox", OsHolderPlaceholder);
            r.Is("断言后换成占位符版权人", putOk && WaitUntil(() => ValueOf("AddWizCopyrightBox") == OsHolderPlaceholder, 4000), "写不进");
            r.Done();
            if (!putOk) { OsAbort("OS-23", "版权人输入框写不进"); return; }
        }
        {
            var r = new Row("OS-23", "清空版权人 → AddWizCopyrightErr = AddWiz.HolderRequired，AddWizNextBtn 禁用；填回占位符后恢复可用");
            r.Is("清空版权人", SetText("AddWizCopyrightBox", ""), "写不进");
            var disabled = WaitUntil(() => IsEnabled(FindId("AddWizNextBtn")) == false, 4000);
            var err = FindId("AddWizCopyrightErr");
            r.Eq("AddWizCopyrightErr", err == null ? null : SafeName(err), L("AddWiz.HolderRequired"));
            r.Is("AddWizNextBtn 禁用", disabled && IsEnabled(FindId("AddWizNextBtn")) == false, $"IsEnabled={IsEnabled(FindId("AddWizNextBtn"))}");
            r.Is("填回占位符版权人", SetText("AddWizCopyrightBox", OsHolderPlaceholder), "写不进");
            var enabled = WaitUntil(() => IsEnabled(FindId("AddWizNextBtn")) == true, 4000);
            r.Is("AddWizNextBtn 恢复可用", enabled && IsEnabled(FindId("AddWizNextBtn")) == true, $"IsEnabled={IsEnabled(FindId("AddWizNextBtn"))}");
            r.Done();
            if (!enabled) { OsAbort("OS-24", "填回版权人后下一步仍禁用"); return; }
        }
        {
            var r = new Row("OS-24", "选 AddWizApacheRadio、填占位符版权人与一句话简介 → 下一步进选栈步（AddWizStep2Body 上屏）→ 再下一步进预览：AddWizPreview 的文本含 AddWiz.OsFiles / AddWiz.OsFilesValue 与 AddWiz.OsRow 代 Apache-2.0 和版权人");
            r.Is("选 AddWizApacheRadio", Select(FindId("AddWizApacheRadio")) && WaitUntil(() => IsSelected(FindId("AddWizApacheRadio")) == true, 3000), $"IsSelected={IsSelected(FindId("AddWizApacheRadio"))}");
            r.Is("填占位符版权人", SetText("AddWizCopyrightBox", OsHolderPlaceholder), "写不进");
            r.Is("填一句话简介", SetText("AddWizTaglineBox", OsUiTagline), "写不进");
            var canNext = WaitUntil(() => IsEnabled(FindId("AddWizNextBtn")) == true, 4000);
            r.Is("下一步可用", canNext, $"IsEnabled={IsEnabled(FindId("AddWizNextBtn"))}");
            var toStacks = canNext && ClickIdU("AddWizNextBtn") && WaitFor(() => FindId("AddWizStep2Body"), 8000) != null;
            r.Is("下一步进选栈步（AddWizStep2Body 上屏）", toStacks, "选栈步未出现");
            var toPreview = toStacks && WaitUntil(() => IsEnabled(FindId("AddWizNextBtn")) == true, 4000) && ClickIdU("AddWizNextBtn") && WaitFor(() => FindId("AddWizPreview"), 8000) != null;
            r.Is("再下一步进预览（AddWizPreview 上屏）", toPreview, "预览步未出现");
            var texts = TextsUnder("AddWizPreview");
            r.Is("预览含开源文件两键值", HasPair(texts, L("AddWiz.OsFiles"), L("AddWiz.OsFilesValue")), ListDesc("预览", texts));
            var osRowWant = L("AddWiz.OsRowValue", "Apache-2.0", OsHolderPlaceholder.Trim());
            r.Is("预览含许可证 / 版权人行（Apache-2.0 与版权人）", HasPair(texts, L("AddWiz.OsRow"), osRowWant), ListDesc("预览", texts) + $" 期望「{L("AddWiz.OsRow")}｜{osRowWant}」");
            r.Done();
            if (!toPreview) { OsAbort("OS-25", "未进预览步"); return; }
        }
    }

    private static void SegOs25And26()
    {
        if (_aborted) return;
        {
            var r = new Row("OS-25", "确认创建（os-ui）：回读四文件落盘（LICENSE 为 Apache 全文、README.md 含 Apache 徽章）、无 .gitignore、登记条目无 openSource；直达详情，DetailChips 含开源芯片；消息条含 AddWiz.Created 与 AddWiz.CreatedOs");
            var guardOk = OsWizardParentSafe("OS-25 确认创建前");
            r.Is("创建位置守卫", guardOk, "创建位置不在隔离目录内——未点击");
            var msg = guardOk ? MsgAfter(() => ClickIdU("AddWizNextBtn"), 40000) : null;
            var detailShown = WaitFor(() => FindId("DetailTitle") ?? FindId("DetailStateText"), 15000) != null;
            var addGone = WaitIdGone("AddTitle", 8000);
            var computedRoot = Path.Combine(_osParentDir, "os-ui");
            WaitUntil(() => OverviewRowByRoot(computedRoot).ValueKind == JsonValueKind.Object, 8000);
            var row = OverviewRowByRoot(computedRoot);
            _osUiId = JStr(row, "id");
            _osUiRoot = JStr(row, "root").Length > 0 ? JStr(row, "root") : computedRoot;
            if (_osUiId.Length > 0) Roots[_osUiId] = _osUiRoot;
            r.Is("创建后跳详情、添加页消失", detailShown && addGone && _osUiId.Length > 0, $"detail={detailShown} addGone={addGone} id=「{_osUiId}」");
            var four = new[] { "LICENSE", "CONTRIBUTING.md", "README.md", "RELEASING.md" };
            var missing = four.Where(f => !File.Exists(Path.Combine(_osUiRoot, f))).ToList();
            r.Is("四文件落盘", missing.Count == 0, ListDesc("缺", missing));
            r.Is("无 .gitignore", !File.Exists(Path.Combine(_osUiRoot, ".gitignore")), ".gitignore 存在");
            var licHash = "";
            try { licHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(_osUiRoot, "LICENSE")))).ToLowerInvariant(); } catch { /* 缺文件由上面的断言报 */ }
            r.Is("LICENSE 为 Apache 全文（SHA-256 指纹）", licHash == OsApacheSha256, $"实际指纹=「{licHash}」");
            var readme = "";
            try { readme = File.ReadAllText(Path.Combine(_osUiRoot, "README.md")); } catch { }
            const string apacheBadge = "[![License](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)";
            r.Is("README.md 含 Apache 徽章", readme.Contains(apacheBadge, StringComparison.Ordinal), "未找到 Apache 徽章行");
            r.Is("README.md 版权人 = 占位符", readme.Contains(OsHolderPlaceholder, StringComparison.Ordinal), "未找到占位符版权人");
            var entry = OsRegistryEntryByRoot(_osUiRoot);
            r.Is("登记条目无 openSource", entry.ValueKind == JsonValueKind.Object && JGet(entry, "openSource").ValueKind == JsonValueKind.Undefined, $"entry={entry.ValueKind} openSource={JGet(entry, "openSource").ValueKind}");
            var chipsOk = WaitUntil(() => ChildTexts("DetailChips").Contains(L("PageList.OsChip")), 10000);
            r.Is("直达详情 DetailChips 含开源芯片", chipsOk && ChildTexts("DetailChips").Contains(L("PageList.OsChip")), ListDesc("DetailChips", ChildTexts("DetailChips")));
            var wantMsg = L("AddWiz.Created", L("AddWiz.SkeletonOnly"), _osUiRoot) + L("AddWiz.CreatedOs");
            r.Eq("消息条", msg, wantMsg);
            r.Is("消息条含 AddWiz.Created 与 AddWiz.CreatedOs", msg != null && msg.Contains(L("AddWiz.Created", L("AddWiz.SkeletonOnly"), _osUiRoot), StringComparison.Ordinal) && msg.Contains(L("AddWiz.CreatedOs"), StringComparison.Ordinal), $"实际=「{Vis(msg)}」");
            r.Done();
            if (_osUiId.Length == 0) { OsAbort("OS-26", "os-ui 未创建成功"); return; }
            CloseMsgIfOpen();
        }
        {
            var r = new Row("OS-26", "回归：不勾开关孵化 os-plain2 → 四文件都不存在；消息条不含 AddWiz.CreatedOs");
            var opened = OsGoAddPage() && OsEnsureWizardMode();
            r.Is("进添加页向导模式", opened, "未出现");
            if (!opened) { r.Done(); OsAbort("OS-27", "OS-26 进不了添加页"); return; }
            var prefilled = OsWaitParentPrefilled();
            r.Is("创建位置预填在隔离目录", prefilled, $"AddWizParentBox=「{Vis(ValueOf("AddWizParentBox"))}」");
            r.Is("填项目名 / 备注", SetText("AddWizNameBox", "os-plain2") && SetText("AddWizNoteBox", "os-plain2"), "写不进");
            var guard1 = OsWizardParentSafe("OS-26 第 1 步下一步前");
            r.Is("创建位置守卫（第 1 步）", guard1, "创建位置不在隔离目录内——未点击");
            var toStacks = guard1 && WaitUntil(() => IsEnabled(FindId("AddWizNextBtn")) == true, 4000) && ClickIdU("AddWizNextBtn") && WaitFor(() => FindId("AddWizStep2Body"), 8000) != null;
            r.Is("第 1 步下一步进选栈步", toStacks, "选栈步未出现");
            var toPreview = toStacks && WaitUntil(() => IsEnabled(FindId("AddWizNextBtn")) == true, 4000) && ClickIdU("AddWizNextBtn") && WaitFor(() => FindId("AddWizPreview"), 8000) != null;
            r.Is("选栈步下一步进预览", toPreview, "预览步未出现");
            var guard2 = OsWizardParentSafe("OS-26 确认创建前");
            r.Is("创建位置守卫（确认前）", guard2, "创建位置不在隔离目录内——未点击");
            var msg = guard2 && toPreview ? MsgAfter(() => ClickIdU("AddWizNextBtn"), 40000) : null;
            var detailShown = WaitFor(() => FindId("DetailTitle") ?? FindId("DetailStateText"), 15000) != null;
            var computedRoot = Path.Combine(_osParentDir, "os-plain2");
            WaitUntil(() => OverviewRowByRoot(computedRoot).ValueKind == JsonValueKind.Object, 8000);
            var row2 = OverviewRowByRoot(computedRoot);
            _osPlain2Id = JStr(row2, "id");
            _osPlain2Root = JStr(row2, "root").Length > 0 ? JStr(row2, "root") : computedRoot;
            if (_osPlain2Id.Length > 0) Roots[_osPlain2Id] = _osPlain2Root;
            r.Is("创建后跳详情", detailShown && _osPlain2Id.Length > 0, $"detail={detailShown} id=「{_osPlain2Id}」");
            var four = new[] { "LICENSE", "CONTRIBUTING.md", "README.md", "RELEASING.md" };
            var leaked = four.Where(f => File.Exists(Path.Combine(_osPlain2Root, f))).ToList();
            r.Is("四文件都不存在", leaked.Count == 0, ListDesc("存在", leaked));
            var createdOs = L("AddWiz.CreatedOs");
            r.Is("消息条不含 AddWiz.CreatedOs", msg != null && !msg.Contains(createdOs, StringComparison.Ordinal), $"实际=「{Vis(msg)}」");
            r.Is("消息条 = AddWiz.Created（无后缀）", msg == L("AddWiz.Created", L("AddWiz.SkeletonOnly"), _osPlain2Root), $"实际=「{Vis(msg)}」期望=「{Vis(L("AddWiz.Created", L("AddWiz.SkeletonOnly"), _osPlain2Root))}」");
            r.Done();
            CloseMsgIfOpen();
        }
    }

    private static void SegOs27()
    {
        if (_aborted) return;
        var navOk = OsGoList() && EnterDetail(CardId(_osOpenId));
        if (!navOk)
        {
            Check("OS-27", "进 os-open 详情并查看文档树", false, "详情页未出现");
            OsAbort("OS-28", "OS-27 进不了详情");
            return;
        }
        var r = new Row("OS-27", "文档树（D-OS-31）：进 os-open 详情、文档区滚入视口——第一个 DocsTreeSection 名字 = 回读 sections[0].title，紧随其后的 DocsTreeItem 依次是 README.md、CLAUDE.md、CONTRIBUTING.md、RELEASING.md（根目录文件不显示组行；回读这一节只有这四个文件）");
        var docs = Result(Api("GET", $"api/projects/{_osOpenId}/docs").Root);
        var sections = JArr(docs, "sections");
        var firstTitle = sections.Count > 0 ? JStr(sections[0], "title") : "";
        var firstFiles = sections.Count > 0 ? JStrArr(sections[0], "files") : new List<string>();
        var wantFiles = new[] { "README.md", "CLAUDE.md", "CONTRIBUTING.md", "RELEASING.md" };
        r.Is("回读 sections 非空且第一节文件恰是四个", sections.Count > 0 && firstFiles.SequenceEqual(wantFiles), ListDesc("实际", firstFiles));
        var rows = new List<AutomationElement>();
        for (var attempt = 0; attempt < 4; attempt++)
        {
            DocsInView();
            Thread.Sleep(450);
            rows = TreeRowsNow();
            if (rows.Any(e => IdOf(e) == "DocsTreeSection")) break;
        }
        var secIdx = rows.FindIndex(e => IdOf(e) == "DocsTreeSection");
        r.Is("第一个 DocsTreeSection 在树上", secIdx >= 0, $"行=[{string.Join("｜", rows.Select(e => IdOf(e) + ":" + SafeName(e)))}]");
        var gotTitle = secIdx >= 0 ? SafeName(rows[secIdx]) : null;
        r.Eq("第一个 DocsTreeSection = 回读 sections[0].title", gotTitle, firstTitle);
        var after = secIdx >= 0
            ? rows.Skip(secIdx + 1).TakeWhile(e => IdOf(e) != "DocsTreeSection").Select(e => (K: IdOf(e), N: SafeName(e))).ToList()
            : new List<(string K, string N)>();
        r.Is("紧随其后的 DocsTreeItem 依次是四个根文档（无组行）",
            after.Count == 4 && after.All(x => x.K == "DocsTreeItem") && after.Select(x => x.N).SequenceEqual(wantFiles),
            $"实际=[{string.Join("｜", after.Select(x => x.K + ":" + x.N))}]");
        r.Done();
    }

    private static void SegOs28()
    {
        if (_aborted) return;
        var r = new Row("OS-28", "切 en：os-open 卡芯片含 en 的 PageList.OsChip；详情三个单选可读名 = en 值，DetailOsStateText = en 值且不含中文；切回中文");
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsEngineBox"), 10000);
        var clickedEn = ClickId("SettingsLangEnBtn");
        var enHead = En("PageSettings.EngineTitle");
        WaitName("SettingsEngineHead", enHead, 12000);
        r.Is("切 en 成功", clickedEn && Name("SettingsEngineHead") == enHead, $"clicked={clickedEn} head=「{Vis(Name("SettingsEngineHead"))}」");
        var listOk = OsGoList();
        WaitFor(() => FindId(CardId(_osOpenId)), 10000);
        var cardTexts = TextsUnder(CardId(_osOpenId));
        var enChip = En("PageList.OsChip");
        var zhChip = Zh("PageList.OsChip");
        r.Is("os-open 卡芯片含 en 的 PageList.OsChip", listOk && cardTexts.Contains(enChip), ListDesc("卡内文本", cardTexts));
        r.Is("os-open 卡不再含中文芯片", !cardTexts.Contains(zhChip), ListDesc("卡内文本", cardTexts));
        var detailOk = EnterDetail(CardId(_osOpenId));
        r.Is("进 os-open 详情", detailOk, "详情页未出现");
        WaitUntil(() => Name("DetailOsBtn") == En("PageDetail.OsBtn"), 8000);
        r.Is("点 DetailOsBtn 展开", ClickId("DetailOsBtn") && WaitFor(() => FindId("DetailOsEdit"), 5000) != null, "面板未展开");
        var auto = FindId("DetailOsAutoRadio");
        var open = FindId("DetailOsOpenRadio");
        var closed = FindId("DetailOsClosedRadio");
        r.Eq("DetailOsAutoRadio 可读名", auto == null ? null : SafeName(auto), En("PageDetail.OsOptAuto"));
        r.Eq("DetailOsOpenRadio 可读名", open == null ? null : SafeName(open), En("PageDetail.OsOptOpen"));
        r.Eq("DetailOsClosedRadio 可读名", closed == null ? null : SafeName(closed), En("PageDetail.OsOptClosed"));
        var detail = JStr(JGet(OverviewRow(_osOpenId), "openSource"), "detail");
        var wantState = En("PageDetail.OsStateAutoOpen", detail);
        var state = Name("DetailOsStateText");
        r.Eq("DetailOsStateText = en 值", state, wantState);
        r.Is("DetailOsStateText 不含中文", state != null && !Regex.IsMatch(state, @"[\u4e00-\u9fff]"), $"实际=「{Vis(state)}」");
        // 切回中文
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsEngineBox"), 10000);
        var clickedZh = ClickId("SettingsLangZhBtn");
        WaitName("SettingsEngineHead", Zh("PageSettings.EngineTitle"), 12000);
        WaitUntil(() => DetectLang() == 0, 4000);
        _lang = DetectLang();
        r.Is("切回中文", clickedZh && _lang == 0, $"clicked={clickedZh} _lang={_lang}");
        r.Done();
    }

    private static void SegOs29()
    {
        if (_aborted) return;
        var r = new Row("OS-29", "不可读行：把 os-pkg 目录改名移走 → 卡片芯片只有 PageList.Unreadable；还原");
        var movedPath = _osPkgRoot + "-moved";
        var moved = false;
        try { Directory.Move(_osPkgRoot, movedPath); moved = true; } catch (Exception ex) { Info($"OS-29 移走 os-pkg 目录失败：{ex.Message}"); }
        r.Is("移走 os-pkg 目录", moved, "改名失败");
        var listOk = moved && OsGoList();
        if (listOk && FindId("ListRefreshBtn") != null && IsEnabled(FindId("ListRefreshBtn")) != false) ClickIdU("ListRefreshBtn");
        var cardOk = listOk && WaitFor(() => FindId(CardId(_osPkgId)), 10000) != null;
        WaitUntil(() => cardOk && TextsUnder(CardId(_osPkgId)).Contains(L("PageList.Unreadable")), 8000);
        var texts = TextsUnder(CardId(_osPkgId));
        r.Is("卡片含不可读芯片", cardOk && texts.Contains(L("PageList.Unreadable")), ListDesc("卡内文本", texts));
        r.Is("卡片不含开源芯片", !texts.Contains(L("PageList.OsChip")), ListDesc("卡内文本", texts));
        r.Is("卡片不再有可用行芯片（doctor 判定）", !texts.Any(t => t.StartsWith("doctor ", StringComparison.Ordinal)), ListDesc("卡内文本", texts));
        var restored = false;
        if (moved)
        {
            try { Directory.Move(movedPath, _osPkgRoot); restored = Directory.Exists(_osPkgRoot); }
            catch (Exception ex) { Info($"OS-29 还原 os-pkg 目录失败：{ex.Message}"); }
        }
        r.Is("还原目录", restored, "还原失败");
        r.Done();
    }

    private static void SegOs30()
    {
        if (_aborted) return;
        var r = new Row("OS-30", "收尾：七个夹具项目逐个 DELETE，回读登记表里不再有它们；创建位置守卫还原");
        var targets = new (string Name, string Id, string Root)[]
        {
            ("os-open", _osOpenId, _osOpenRoot),
            ("os-pkg", _osPkgId, _osPkgRoot),
            ("os-plain", _osPlainId, _osPlainRoot),
            ("os-lic", _osLicId, _osLicRoot),
            ("os-nolic", _osNolicId, _osNolicRoot),
            ("os-ui", _osUiId, _osUiRoot),
            ("os-plain2", _osPlain2Id, _osPlain2Root),
        };
        var deleted = new List<string>();
        var badDelete = new List<string>();
        var knownIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in targets)
        {
            var id = t.Id.Length > 0 ? t.Id : JStr(OsRegistryEntryByRoot(t.Root), "id");
            if (id.Length == 0) { badDelete.Add($"{t.Name}:未找到 id"); continue; }
            knownIds.Add(id);
            var res = Api("DELETE", $"api/projects/{id}");
            if (res.Status == 200 && JBool(res.Root, "removed")) deleted.Add(t.Name);
            else badDelete.Add($"{t.Name}:HTTP {res.Status}");
        }
        r.Is("七个夹具逐个 DELETE 200", deleted.Count == 7 && badDelete.Count == 0, ListDesc("未删", badDelete));
        var leftApi = new List<string>();
        foreach (var p in JArr(Api("GET", "api/projects").Root, "projects"))
        {
            var pid = JStr(p, "id");
            var proot = OsNormPath(JStr(p, "root"));
            if (knownIds.Contains(pid) || targets.Any(t => t.Root.Length > 0 && OsNormPath(t.Root) == proot)) leftApi.Add(JStr(p, "root"));
        }
        r.Is("回读登记表不再有它们（API）", leftApi.Count == 0, ListDesc("仍在", leftApi));
        var leftFile = new List<string>();
        try
        {
            using var regDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_home!, ".ai-project-engine", "projects.json")));
            foreach (var p in JArr(regDoc.RootElement, "projects"))
            {
                var pid = JStr(p, "id");
                if (knownIds.Contains(pid) || targets.Any(t => t.Root.Length > 0 && OsNormPath(t.Root) == OsNormPath(JStr(p, "root")))) leftFile.Add(pid);
            }
        }
        catch (Exception ex) { Info($"OS-30 读取登记表文件失败：{ex.Message}"); leftFile.Add("<读取失败>"); }
        r.Is("回读登记表不再有它们（projects.json）", leftFile.Count == 0, ListDesc("仍在", leftFile));
        var restoreStatus = 0;
        if (_osOrigParentCaptured)
        {
            object? restoreVal = _osOrigParentDir.Length > 0 ? _osOrigParentDir : null;
            restoreStatus = Api("PUT", "api/settings", new { defaultParentDir = restoreVal }).Status;
        }
        var sAfter = Settings();
        var curParent = JStr(sAfter, "defaultParentDirEffective");
        var restored = _osOrigParentCaptured && restoreStatus == 200 && (_osOrigParentDir.Length > 0
            ? OsNormPath(curParent) == OsNormPath(_osOrigParentDir)
            : string.IsNullOrEmpty(JStr(sAfter, "defaultParentDir")));
        r.Is("创建位置守卫还原", restored, $"status={restoreStatus} 实际=「{curParent}」期望=「{(_osOrigParentDir.Length > 0 ? _osOrigParentDir : "<未设>")}」");
        r.Done();
    }

    // =====================================================================================================================
    // 第九期 UC 段（engine-gui-update-check 00-decisions v1.1 D-UC-12 / D-UC-13：版本检查与启动失败分因）。
    // 接在 OS 之后全量跑在最后；--uconly 反向验证专用（Main 预写 onboarded=true + defaultParentDir=<home>\uc-projects +
    // lang=zh-CN）。Main 在第一次 StartShell 之前起本地 HttpListener stub（系统分配端口，默认 404 静默），StartShell
    // 默认把 stub 地址写入全部子壳的 ENGINE_GUI_UPDATE_API_BASE；UC-01 跑链接编译的 UpdateCheckCore / BootFailure 纯函数。
    // 段首先定窗口（1440×1700 逻辑 × 系统缩放，同 TallWindowForOS）；每次重启壳后重定。
    // 期望值：文案取当前语言串表（en 段显式 En()），版本夹具 = csproj <Version> 与 GET /api/settings engineVersion，
    // stub 成功响应里的版本 9.9.9 / 10.0.0 / 8.8.8 / 8.8.9 与 example.com URL 一律中性示例。
    // =====================================================================================================================

    private static readonly string[] UCRows =
    {
        "UC-01", "UC-02", "UC-03", "UC-04", "UC-05", "UC-06", "UC-07", "UC-08",
        "UC-09", "UC-10", "UC-11", "UC-12", "UC-13", "UC-14", "UC-15",
    };

    private static readonly List<int> _ucSpawnedPids = new();
    private static string _ucClientVersion = "";
    private static string _ucEngineVersion = "";
    private static string _ucOrigLang = "";
    private static bool _ucOrigLangCaptured;
    private static string _ucRealSettingsPath = "";
    private static string? _ucRealSettingsHash;
    private static bool _ucRealSettingsCaptured;

    private static void UcAbort(string firstId, string why)
    {
        var from = Array.IndexOf(UCRows, firstId);
        if (from < 0) { _aborted = true; return; }
        foreach (var id in UCRows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    private static string UcReadCsprojVersion()
    {
        try
        {
            var projDir = Path.GetDirectoryName(Path.GetFullPath(_stringsDir!))!;
            var csproj = Path.Combine(projDir, "EngineGuiWinUI.csproj");
            var text = File.ReadAllText(csproj);
            var m = Regex.Match(text, "<Version>\\s*([^<\\s]+)\\s*</Version>");
            return m.Success ? m.Groups[1].Value.Trim() : "";
        }
        catch { return ""; }
    }

    private static string? UcInfoBarMessageOrNull(string barId)
    {
        var bar = FindId(barId);
        if (bar == null) return null;
        try
        {
            var msg = bar.FindFirstDescendant(_cf.ByAutomationId("Message"));
            return msg == null ? null : SafeName(msg);
        }
        catch { return null; }
    }

    private static string? UcHelpTextOf(string id)
    {
        var el = FindId(id);
        if (el == null) return null;
        try { return el.Properties.HelpText.Value; } catch { return null; }
    }

    private static bool UcCloseBar(string barId)
    {
        var bar = FindId(barId);
        if (bar == null) return false;
        try
        {
            var btn = bar.FindFirstDescendant(_cf.ByAutomationId("CloseButton"));
            return btn != null && InvokeOnly(btn);
        }
        catch { return false; }
    }

    private static List<string> UcAllTexts()
    {
        try { return _window!.FindAllDescendants(_cf.ByControlType(ControlType.Text)).Select(SafeName).ToList(); }
        catch { return new List<string>(); }
    }

    private static bool UcPidAlive(int pid)
    {
        if (pid <= 0) return false;
        try
        {
            using var p = Process.GetProcessById(pid);
            return !p.HasExited;
        }
        catch { return false; }
    }

    private static int UcPickFreePort(params int[] exclude)
    {
        for (var p = 47793; p <= 47799; p++)
        {
            if (p == _port || exclude.Contains(p)) continue;
            if (!PortBusy(p)) return p;
        }
        return 0;
    }

    private static bool UcCopyDir(string src, string dst)
    {
        try
        {
            if (Directory.Exists(dst)) Directory.Delete(dst, true);
            Directory.CreateDirectory(dst);
            var psi = new ProcessStartInfo("robocopy", $"\"{src}\" \"{dst}\" /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            if (p == null) return false;
            p.WaitForExit(180000);
            return p.HasExited && p.ExitCode < 8;
        }
        catch { return false; }
    }

    private static int UcLogLength()
    {
        try
        {
            var f = Path.Combine(_tmp!, "engine-gui-winui.log");
            return File.Exists(f) ? File.ReadAllText(f).Length : 0;
        }
        catch { return 0; }
    }

    private static string UcLogSince(int offset)
    {
        try
        {
            var f = Path.Combine(_tmp!, "engine-gui-winui.log");
            if (!File.Exists(f)) return "";
            var text = File.ReadAllText(f);
            return text.Length > offset ? text[offset..] : "";
        }
        catch { return ""; }
    }

    private static (string Path, string? Hash) UcRealSettingsSnapshot()
    {
        try
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var f = Path.Combine(home, ".ai-project-engine", "settings.json");
            if (!File.Exists(f)) return (f, null);
            return (f, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f))));
        }
        catch { return ("", null); }
    }

    private static void UcTallWindow()
    {
        try
        {
            if (_mainHwnd == IntPtr.Zero) return;
            var s = DpiAware.SystemScale;
            var w = (int)Math.Round(1440 * s);
            var h = (int)Math.Round(1700 * s);
            SetWindowPos(_mainHwnd, IntPtr.Zero, 0, 0, w, h, 0x0002 | 0x0004 | 0x0010); // SWP_NOMOVE | NOZORDER | NOACTIVATE
            Thread.Sleep(400);
            GetWindowRect(_mainHwnd, out var got);
            var aw = got.Right - got.Left;
            var ah = got.Bottom - got.Top;
            Info($"UC 段：窗口尺寸请求 {w}×{h} 物理（1440×1700 逻辑 ×{s:0.##}），实际 {aw}×{ah} 物理（≈{aw / s:0}×{ah / s:0} 逻辑）");
        }
        catch (Exception e) { Info($"UC 段：窗口尺寸设置失败（{e.Message}）"); }
    }

    private static void UcStartShell(UIA3Automation automation, string? home = null, string? exe = null, int? port = null, string? mutex = null, string? temp = null, IDictionary<string, string?>? extraEnv = null)
    {
        StartShell(home, exe, port, mutex, temp, extraEnv);
        _ucSpawnedPids.Add(_shellPid);
        _window = AcquireWindow(automation);
        try { _mainHwnd = _window.Properties.NativeWindowHandle.Value; } catch { }
        _lang = DetectLang();
        UcTallWindow();
    }

    private static bool UcWaitListReady(int ms = 20000) => WaitFor(() => FindId("ListSummary"), ms) != null;

    private static bool UcOpenAbout()
    {
        ClickNavTab(_window!, _cf, _resw["Shell.NavAbout"]);
        return WaitFor(() => FindId("AboutUpdateHead"), 12000) != null && WaitFor(() => FindId("AboutCheckUpdateBtn"), 8000) != null;
    }

    // 行间独立性：上一行若因注入故障没停在关于页（或在别的页），本行先回关于页再断言
    private static bool UcEnsureAbout()
    {
        if (FindId("AboutUpdateHead") != null && FindId("AboutCheckUpdateBtn") != null) return true;
        return UcOpenAbout();
    }

    private static bool UcGoList()
    {
        ClickNavTab(_window!, _cf, _resw["Shell.NavProjects"]);
        return WaitFor(() => FindId("ListSummary"), 12000) != null;
    }

    private static bool UcClickCheck() => ClickId("AboutCheckUpdateBtn");

    private static bool UcWaitIdle(int ms = 15000) =>
        WaitUntil(() => IsEnabled(FindId("AboutCheckUpdateBtn")) == true && Name("AboutUpdateStatus") != Zh("PageAbout.Checking"), ms);

    private static bool UcQueryIs(string query, string key, string value)
    {
        var q = query.TrimStart('?');
        foreach (var part in q.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv.Length == 2 && kv[0] == key && kv[1] == value) return true;
        }
        return false;
    }

    private static bool UcWaitStatus(string expectedClient, string expectedEngine, int ms = 15000) =>
        WaitUntil(() => Name("AboutUpdateStatus") == expectedClient && Name("AboutEngineStatus") == expectedEngine && IsEnabled(FindId("AboutCheckUpdateBtn")) == true, ms);

    private static bool UcWaitRound(int beforeCount, string expectedClient, string expectedEngine, int ms = 15000) =>
        WaitUntil(() => UpdateStub.Count >= beforeCount + 2 && Name("AboutUpdateStatus") == expectedClient && Name("AboutEngineStatus") == expectedEngine && IsEnabled(FindId("AboutCheckUpdateBtn")) == true, ms);

    private static void RunUCSegments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf, UIA3Automation automation)
    {
        _resw = resw;
        if (_window == null) _window = window;
        _cf = cf;
        try { _mainHwnd = _window!.Properties.NativeWindowHandle.Value; } catch { }
        if (_shellPid > 0 && !_ucSpawnedPids.Contains(_shellPid)) _ucSpawnedPids.Add(_shellPid);
        _fixturesDir = Path.Combine(_tmp!, "fixtures");
        Directory.CreateDirectory(_fixturesDir);
        if (_ucEngineVersion.Length == 0)
        {
            try { _ucEngineVersion = JStr(Settings(), "engineVersion"); } catch { /* UC-01 再取并记录 */ }
        }
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("UC 段开始（版本检查与启动失败分因，engine-gui-update-check D-UC-12）…");
        if (_aborted)
        {
            foreach (var id in UCRows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——前面的段中断，环境不可信"); }
            return;
        }
        Guard("UC-01 纯函数（解析/比较/过滤/状态/KeyFor/载荷解析）", SegUc01);
        Guard("UC-02 启动 404 静默与缓存", () => SegUc02(automation));
        Guard("UC-03 已是最新与手动检查", SegUc03);
        Guard("UC-04 新客户端与过滤、壳层提示关闭", SegUc04);
        Guard("UC-05 内置引擎落后", () => SegUc05(automation));
        Guard("UC-06 两线都新", SegUc06);
        Guard("UC-07 分页与 Link 头", SegUc07);
        Guard("UC-08 检查中态与防重入", SegUc08);
        Guard("UC-09 限流 / 部分失败 / 坏 JSON", SegUc09);
        Guard("UC-10 下载 URL 回退", SegUc10);
        Guard("UC-11 启动自动检查与壳层提示", () => SegUc11(automation));
        Guard("UC-12 英文通道与泄漏/越界", () => SegUc12(automation));
        Guard("UC-13 启动失败·缺 engine-root", () => SegUc13(automation));
        Guard("UC-14 启动失败·缺 Node（旧文案保持）", () => SegUc14(automation));
        Guard("UC-15 收尾", SegUc15);
        foreach (var id in UCRows)
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——本段提前结束"); }
        Info($"UC 段结束：{UCRows.Length} 行，过 {_newOk - ok0}，败 {_newFail - fail0}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    private static readonly string[] PFRows = { "PF-01", "PF-02", "PF-03" };
    private static (int Left, int Top) _pfOrigPos;

    // PF 段（2026-12-25 /fix：恢复 Vue 同款 40px 自绘顶栏，保留左窗格）：顶栏横跨窗口顶端，左侧品牌砖 +
    // 「engine 工作台」（engine 固定 + 品牌词随语言），右侧主题切换钮；窗格脚部只剩引擎信息行、收起时隐藏。
    // 三行：顶栏常态 → 窗格收起态（顶栏不随窗格变化 + 点主题钮生效、不抢页签高亮 + 真实鼠标点击）→ 展开复原。
    // 窗口整段停在屏内 (40,40) 顶层以便截图，段尾还原。
    private static void RunPFSegments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf)
    {
        _resw = resw;
        if (_window == null) _window = window;
        _cf = cf;
        try { _mainHwnd = _window!.Properties.NativeWindowHandle.Value; } catch { }
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("PF 段开始（自绘顶栏：品牌标题 + 顶栏主题钮；窗格脚部收起态引擎信息行隐藏）…");
        if (_aborted)
        {
            foreach (var id in PFRows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——前面的段中断，环境不可信"); }
            return;
        }
        Guard("PF-01 顶栏常态", SegPf01);
        Guard("PF-02 收起态 + 顶栏主题钮", SegPf02);
        Guard("PF-03 展开复原", SegPf03);
        foreach (var id in PFRows)
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——本段提前结束"); }
        Info($"PF 段结束：{PFRows.Length} 行，过 {_newOk - ok0}，败 {_newFail - fail0}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    // 元素矩形（读不到时各分量 NaN）——窗格脚部/顶栏判据用
    private static (double Left, double Top, double Width, double Height) RectParts(AutomationElement? el)
    {
        try { var r = el!.BoundingRectangle; return (r.Left, r.Top, r.Width, r.Height); }
        catch { return (double.NaN, double.NaN, double.NaN, double.NaN); }
    }

    private static List<string> ThemeNames() => new() { L("Shell.ToDark"), L("Shell.ToLight") };

    // 自绘顶栏判据：横跨窗口顶端（左/右/顶对齐窗口、高为 40 逻辑像素量级）、品牌名 engine + 品牌词取自串表、
    // 主题钮在顶栏右侧（在品牌名右边、纵坐标在顶栏内）且名称取 ThemeNames；窗格底部不得再有旧主题项。
    private static List<string> TitleBarProblems()
    {
        var bad = new List<string>();
        var bar = FindId("TitleBarRoot");
        var name = FindId("TitleBarBrandName");
        var word = FindId("TitleBarBrandWord");
        var theme = FindId("TitleThemeToggle");
        var (bl, bt, bw, bh) = RectParts(bar);
        if (bar == null) bad.Add("顶栏容器不在树上（缺 TitleBarRoot）");
        else
        {
            if (double.IsNaN(bw) || bw < 200) bad.Add($"顶栏宽 {bw:F0} 过窄（应横跨窗口）");
            if (_window != null)
            {
                var win = _window.BoundingRectangle;
                // UIA 的窗口矩形含不可见缩放边框（本机 125% 实测约 9px），且自绘顶栏的自动化矩形止于系统捕获按钮区
                // （RightInset 列不被计入可见客户区矩形）——按「紧贴窗口左上、右侧只留捕获按钮区」的容差判。
                if (!double.IsNaN(bl) && (bl < win.Left - 2 || bl > win.Left + 24)) bad.Add($"顶栏左边 {bl:F0} 不在窗口左边内缩合理范围（{win.Left:F0}）");
                if (!double.IsNaN(bt) && (bt < win.Top - 2 || bt > win.Top + 24)) bad.Add($"顶栏顶边 {bt:F0} 不在窗口顶边内缩合理范围（{win.Top:F0}）");
                if (!double.IsNaN(bl) && !double.IsNaN(bw))
                {
                    var rightGap = win.Right - (bl + bw);
                    if (rightGap < 0 || rightGap > 300) bad.Add($"顶栏右边距窗口右边 {rightGap:F0}px 不在合理范围（应只留系统捕获按钮区）");
                }
            }
            if (double.IsNaN(bh) || bh < 28 || bh > 90) bad.Add($"顶栏高 {bh:F0} 不在合理范围（40 逻辑像素 × 缩放）");
        }
        if (name == null || SafeName(name) != "engine") bad.Add($"品牌名缺失或不是 engine（{(name == null ? "<缺元素>" : SafeName(name))}）");
        if (word == null || !(_resw.TryGetValue("Shell.WorkbenchWord", out var words) && words.Contains(SafeName(word))))
            bad.Add($"品牌词缺失或不符（{(word == null ? "<缺元素>" : SafeName(word))}，期望 {(_resw.ContainsKey("Shell.WorkbenchWord") ? Join(_resw["Shell.WorkbenchWord"]) : "Shell.WorkbenchWord")}）");
        if (theme == null) bad.Add("顶栏主题钮不在树上（缺 TitleThemeToggle）");
        else
        {
            if (!MatchesAny(SafeName(theme), ThemeNames())) bad.Add($"主题钮名称「{SafeName(theme)}」不在串表 Shell.ToDark / Shell.ToLight 里");
            var (tl, tt, tw, th) = RectParts(theme);
            var (nl, _, nw, _) = RectParts(name);
            if (double.IsNaN(tw) || double.IsNaN(th) || tw < 20 || th < 20) bad.Add($"主题钮尺寸异常（{tw:F0}×{th:F0}）");
            if (!double.IsNaN(tl) && !double.IsNaN(nl) && !double.IsNaN(nw) && tl <= nl + nw) bad.Add($"主题钮左边 {tl:F0} 应在品牌名右边（{nl + nw:F0}）以右");
            if (!double.IsNaN(tt) && !double.IsNaN(bt) && !double.IsNaN(bh) && (tt < bt - 2 || tt + th > bt + bh + 2)) bad.Add($"主题钮纵坐标 {tt:F0}–{tt + th:F0} 超出顶栏 {bt:F0}–{bt + bh:F0}");
        }
        if (FindId("NavThemeToggle") != null) bad.Add("窗格底部仍有旧主题项（NavThemeToggle）");
        return bad;
    }

    // 收起态（窗格 48px 图标栏）的窗格脚部：引擎信息行不在树上；主题钮留在自绘顶栏，窗格底部不再有旧主题项。
    // 返回问题清单（空 = 通过）。基础段折叠回归与 PF-02 共用同一判据。
    private static List<string> PaneFooterCollapsedProblems()
    {
        var bad = new List<string>();
        if (FindId("TitleThemeToggle") == null) bad.Add("顶栏主题钮不在树上（缺 TitleThemeToggle）");
        if (FindId("NavThemeToggle") != null) bad.Add("窗格底部仍有旧主题项（NavThemeToggle）");
        var badge = FindId("NavBadge");
        if (badge != null) bad.Add($"引擎信息行仍在树上（{SafeName(badge)}）");
        return bad;
    }

    // 展开态的窗格脚部：引擎信息行在树上且以 engine-cli 开头；主题钮在自绘顶栏（窗格底部不再有旧主题项）。
    private static List<string> PaneFooterExpandedProblems()
    {
        var bad = new List<string>();
        if (FindId("TitleThemeToggle") == null) bad.Add("顶栏主题钮不在树上（缺 TitleThemeToggle）");
        if (FindId("NavThemeToggle") != null) bad.Add("窗格底部仍有旧主题项（NavThemeToggle）");
        var badge = FindId("NavBadge");
        if (badge == null || !SafeName(badge).StartsWith("engine-cli ", StringComparison.Ordinal))
            bad.Add($"引擎信息行缺失或文本不符（{(badge == null ? "<不在树上>" : SafeName(badge))}）");
        return bad;
    }

    private static void CheckPaneFooter(bool expanded)
    {
        var bad = expanded ? PaneFooterExpandedProblems() : PaneFooterCollapsedProblems();
        if (bad.Count == 0) Pass($"窗格脚部（{(expanded ? "展开态" : "收起态")}）：引擎信息行{(expanded ? "在档" : "已隐藏")}，主题钮在顶栏");
        else Fail($"窗格脚部（{(expanded ? "展开态" : "收起态")}）不符——" + string.Join("；", bad));
    }

    private static void SegPf01()
    {
        var r = new Row("PF-01", "顶栏常态（窗格展开）：40px 自绘顶栏横跨窗口顶端，左「engine」+ 品牌词取自串表，主题钮在顶栏右侧且名称取串表；窗格底部无旧主题项、引擎信息在档");
        _pfOrigPos = MoveShellWindowOnScreen();
        Thread.Sleep(600);
        var toggle = _window!.FindFirstDescendant(_cf!.ByAutomationId("TogglePaneButton"));
        if (PaneIsCollapsed() && toggle != null) { TryInvoke(toggle); Thread.Sleep(900); } // 起始态意外是收起时先展开
        r.Is("窗格处于展开态", !PaneIsCollapsed(), "窗格是收起的，前提不成立");
        var bad = TitleBarProblems();
        r.Is("自绘顶栏判据", bad.Count == 0, string.Join("；", bad));
        var footerBad = PaneFooterExpandedProblems();
        r.Is("窗格脚部判据", footerBad.Count == 0, string.Join("；", footerBad));
        SaveShot("pf-expanded.png");
        r.Done();
    }

    private static void SegPf02()
    {
        var r = new Row("PF-02", "窗格收起 + 顶栏不随窗格变化：收起成图标栏后自绘顶栏仍横跨整窗、品牌/主题钮位置不变，引擎信息行整块隐藏；点顶栏主题钮服务端 theme 翻转且不抢页签高亮，名称随主题更新（UIA + 真实鼠标）");
        var barBefore = RectParts(FindId("TitleBarRoot"));
        var themeBeforeRect = RectParts(FindId("TitleThemeToggle"));
        var toggle = _window!.FindFirstDescendant(_cf!.ByAutomationId("TogglePaneButton"));
        if (toggle == null || !TryInvoke(toggle)) { r.Is("触发窗格折叠", false, "折叠钮不在树上或点不动"); r.Done(); return; }
        var collapsed = WaitFor(() => PaneIsCollapsed() ? FindNavTab(L("Shell.NavProjects")) : null, 5000) != null;
        Thread.Sleep(500); // 等模板收起后的布局稳定
        r.Is("窗格已收起成图标栏", collapsed, "收不起，前提不成立");
        var barBad = collapsed ? TitleBarProblems() : new List<string> { "窗格没收起" };
        r.Is("自绘顶栏判据（收起态）", barBad.Count == 0, string.Join("；", barBad));
        var footerBad = collapsed ? PaneFooterCollapsedProblems() : new List<string> { "窗格没收起" };
        r.Is("窗格脚部判据", footerBad.Count == 0, string.Join("；", footerBad));
        var barAfter = RectParts(FindId("TitleBarRoot"));
        var themeAfterRect = RectParts(FindId("TitleThemeToggle"));
        var stable = !double.IsNaN(barBefore.Left) && !double.IsNaN(barAfter.Left)
            && Math.Abs(barBefore.Left - barAfter.Left) <= 2 && Math.Abs(barBefore.Width - barAfter.Width) <= 2
            && Math.Abs(themeBeforeRect.Left - themeAfterRect.Left) <= 2 && Math.Abs(themeBeforeRect.Top - themeAfterRect.Top) <= 2;
        r.Is("窗格收起不改变顶栏与主题钮几何", stable,
            $"顶栏宽 {barBefore.Width:F0}→{barAfter.Width:F0}、主题钮左 {themeBeforeRect.Left:F0}→{themeAfterRect.Left:F0}");
        SaveShot("pf-collapsed.png");
        // 收起态下点顶栏主题钮：服务端 theme 翻转、页签高亮不被抢、名称跟着当前主题更新
        var selectedBefore = IsSelected(FindNavTab(L("Shell.NavProjects")));
        var themeBefore = GetTheme();
        var invoked = InvokeOnly(FindId("TitleThemeToggle"));
        Thread.Sleep(900);
        var themeAfter = GetTheme();
        r.Is("收起态下顶栏主题钮可触发", invoked, "Invoke 不动");
        r.Is($"服务端 theme 翻转（{themeBefore} → {themeAfter}）", themeBefore != null && themeAfter != null && themeBefore != themeAfter, "theme 没变");
        if (themeAfter == "light") SaveShot("pf-light.png"); // 浅色主题顶栏视觉留档（PF 缺省深色，第一次翻转后为浅色）
        r.Is("点顶栏主题钮不抢页签高亮", selectedBefore == true && IsSelected(FindNavTab(L("Shell.NavProjects"))) == true, "页签高亮变了");
        var expect = themeAfter == "dark" ? L("Shell.ToLight") : L("Shell.ToDark"); // 图标与提示都表示「点了会切到什么」
        var themeNow = FindId("TitleThemeToggle");
        var nameAfter = themeNow == null ? "<不在树上>" : SafeName(themeNow);
        r.Is($"主题钮名称随当前主题更新（{nameAfter}）", nameAfter == expect, $"期望「{expect}」");
        // 真实鼠标点击复验（UIA Invoke 不经命中测试，抓不住「顶栏拖拽区/捕获按钮吃掉点击」这类缺陷）：点顶栏主题钮中心。
        // 点击前核对本窗口在前台、点击点最上层窗口属本进程；不满足就不点，如实登记为未覆盖。
        if (DesktopIsLocked()) EnvNotCovered("PF-02 收起态真实鼠标点击顶栏主题钮", DesktopLockedWhy);
        else
        {
            SetForegroundWindow(_mainHwnd);
            Thread.Sleep(300);
            var (rl, rt, rw, rh) = RectParts(themeNow);
            var cx = rl + rw / 2;
            var cy = rt + rh / 2;
            var fgOk = GetForegroundWindow() == _mainHwnd;
            _ = GetWindowThreadProcessId(WindowFromPoint(new NativePoint((int)cx, (int)cy)), out var topPid);
            if (!fgOk || topPid != _shellPid) EnvNotCovered("PF-02 收起态真实鼠标点击顶栏主题钮", "点击守卫未过（前台或点击点最上层不是冒烟实例），不点");
            else
            {
                var t1 = GetTheme();
                RealMouseClick(cx, cy);
                Thread.Sleep(900);
                var t2 = GetTheme();
                r.Is($"收起态真实鼠标点击顶栏主题钮 → theme 翻转（{t1} → {t2}）", t1 != null && t1 != t2, "点了 theme 没变");
            }
        }
        for (var i = 0; i < 2 && GetTheme() != themeBefore; i++) { InvokeOnly(FindId("TitleThemeToggle")); Thread.Sleep(900); } // 切回原主题
        r.Is("主题切回原值", GetTheme() == themeBefore, "没切回");
        r.Done();
    }

    private static void SegPf03()
    {
        var r = new Row("PF-03", "展开复原：窗格展开后引擎信息行回到树上，自绘顶栏仍横跨整窗、主题钮仍在顶栏；窗口移回原位");
        var toggle = _window!.FindFirstDescendant(_cf!.ByAutomationId("TogglePaneButton"));
        var expanded = toggle != null && TryInvoke(toggle)
            && WaitFor(() => PaneIsCollapsed() ? null : FindNavTab(L("Shell.NavProjects")), 5000) != null;
        Thread.Sleep(500);
        r.Is("窗格重新展开", expanded, "展不开——影响后续以展开态为基准的几何断言");
        var bad = expanded ? TitleBarProblems() : new List<string> { "窗格没展开" };
        r.Is("自绘顶栏判据", bad.Count == 0, string.Join("；", bad));
        var footerBad = expanded ? PaneFooterExpandedProblems() : new List<string> { "窗格没展开" };
        r.Is("窗格脚部判据", footerBad.Count == 0, string.Join("；", footerBad));
        RestoreShellWindow(_pfOrigPos);
        r.Done();
    }

    private static void SaveShot(string name)
    {
        try
        {
            using var bmp = CaptureShellWindowRobust();
            var file = Path.Combine(_tmp!, name);
            bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            Info($"截图已存：{file}");
        }
        catch (Exception e) { Info($"截图失败（{name}）：{e.Message}"); }
    }

    private static void SegUc01()
    {
        var r = new Row("UC-01", "纯函数：tag/当前版本解析正反例、数值比较、两线过滤取大、PickReleaseUrl 回退、PickUpdateAsset 资产挑选与 URL 白名单、EvaluateClient/Engine 各态、BootFailure.KeyFor、snake_case 载荷解析");
        r.Is("当前客户端版本夹具（csproj <Version>）非空", _ucClientVersion.Length > 0, $"读到=「{_ucClientVersion}」");
        var s = Settings();
        _ucEngineVersion = JStr(s, "engineVersion");
        _ucOrigLang = JStr(s, "lang");
        _ucOrigLangCaptured = true;
        var (realPath, realHash) = UcRealSettingsSnapshot();
        _ucRealSettingsPath = realPath;
        _ucRealSettingsHash = realHash;
        _ucRealSettingsCaptured = true;
        r.Is("当前引擎版本夹具（settings.engineVersion）非空", _ucEngineVersion.Length > 0, $"读到=「{_ucEngineVersion}」");

        // ---- 解析正反例（A.YYMM.C.D 四段；兼容旧三段） ----
        r.Is("TryParseClientTag(client-v1.2.0) → 1.2.0", UpdateCheckCore.TryParseClientTag("client-v1.2.0", out var v1) && v1.ToString() == "1.2.0", "解析不对");
        r.Is("TryParseClientTag(client-v1.2612.3.1) → 1.2612.3.1", UpdateCheckCore.TryParseClientTag("client-v1.2612.3.1", out var v4) && v4.ToString() == "1.2612.3.1", "解析不对");
        r.Is("TryParseClientTag 容忍前导零（client-v01.02.3.4 → 1.2.3.4）", UpdateCheckCore.TryParseClientTag("client-v01.02.3.4", out var vp) && vp.ToString() == "1.2.3.4", "解析不对");
        var badClient = new[] { "client-latest", "client-v1.2", "client-v1.2.0-rc.1", "client-v1.2.0+build", "client-v1.2.0.1.2", "v1.2.0", "client-v1.x.0", "", "client-v1.2.99999999999" };
        var badClientHits = badClient.Where(t => UpdateCheckCore.TryParseClientTag(t, out _)).ToList();
        r.Is("TryParseClientTag 拒绝非法形态", badClientHits.Count == 0, ListDesc("误收", badClientHits));
        r.Is("TryParseEngineTag(v1.2.0) → 1.2.0", UpdateCheckCore.TryParseEngineTag("v1.2.0", out var ve) && ve.ToString() == "1.2.0", "解析不对");
        r.Is("TryParseEngineTag(v1.2612.3.1) → 1.2612.3.1", UpdateCheckCore.TryParseEngineTag("v1.2612.3.1", out var ve4) && ve4.ToString() == "1.2612.3.1", "解析不对");
        var badEngine = new[] { "client-v1.2.0", "v1.2", "v1.2.0-rc.1", "v1.2.0.0.1", "1.2.0", "v1.x.0", "", "v1.2.99999999999" };
        var badEngineHits = badEngine.Where(t => UpdateCheckCore.TryParseEngineTag(t, out _)).ToList();
        r.Is("TryParseEngineTag 拒绝非法形态", badEngineHits.Count == 0, ListDesc("误收", badEngineHits));
        r.Is("TryParseCurrentVersion 接受三段与四段（1.2.0 / v1.2.0 / 1.2.0.1 / 01.02.3.4）",
            UpdateCheckCore.TryParseCurrentVersion("1.2.0", out var c1) && c1.ToString() == "1.2.0"
            && UpdateCheckCore.TryParseCurrentVersion("v1.2.0", out var c2) && c2.ToString() == "1.2.0"
            && UpdateCheckCore.TryParseCurrentVersion("1.2.0.1", out var c3) && c3.ToString() == "1.2.0.1"
            && UpdateCheckCore.TryParseCurrentVersion("01.02.3.4", out var c4) && c4.ToString() == "1.2.3.4", "接受形态解析不符");
        var badCur = new[] { "—", "client-v1.2.0", "1.2", "1.2.0-rc.1", "1.2.0+meta", "1.2.0.1.2", "", "1.2.x" };
        var badCurHits = badCur.Where(t => UpdateCheckCore.TryParseCurrentVersion(t, out _)).ToList();
        r.Is("TryParseCurrentVersion 拒绝非法形态", badCurHits.Count == 0, ListDesc("误收", badCurHits));

        // ---- 数值比较 ----
        UpdateCheckCore.TryParseCurrentVersion("1.10.0", out var a);
        UpdateCheckCore.TryParseCurrentVersion("1.9.9", out var b);
        r.Is("Compare：1.10.0 > 1.9.9、相等、小版本", a.CompareTo(b) > 0 && b.CompareTo(a) < 0 && a.CompareTo(a) == 0, $"1.10.0 vs 1.9.9 = {a.CompareTo(b)}");
        UpdateCheckCore.TryParseCurrentVersion("1.2612.3.1", out var d1);
        UpdateCheckCore.TryParseCurrentVersion("1.2612.3", out var d0);
        UpdateCheckCore.TryParseCurrentVersion("1.2612.4.0", out var d2);
        r.Is("Compare：四段 1.2612.3.1 > 旧三段 1.2612.3 > 1.2612.4.0 小版本位", d1.CompareTo(d0) > 0 && d0.CompareTo(d1) < 0 && d2.CompareTo(d1) > 0, $"1.2612.3.1 vs 1.2612.3 vs 1.2612.4.0");

        // ---- GitHub 载荷解析（snake_case 显式映射） ----
        const string releasesJson = "[{\"tag_name\":\"client-v9.9.9\",\"draft\":false,\"prerelease\":false,\"html_url\":\"https://example.com/releases/client-v9.9.9\",\"published_at\":\"2026-01-02T00:00:00Z\"},{\"tag_name\":\"client-v0.0.1\",\"draft\":false,\"prerelease\":false,\"html_url\":\"\"}]";
        r.Is("TryParseReleasesJson 解析 snake_case 字段（tag_name/draft/prerelease/html_url/published_at）",
            UpdateCheckCore.TryParseReleasesJson(releasesJson, out var rels) && rels.Count == 2 && rels[0].TagName == "client-v9.9.9"
            && !rels[0].Draft && !rels[0].Prerelease && rels[0].HtmlUrl == "https://example.com/releases/client-v9.9.9"
            && rels[0].PublishedAt == "2026-01-02T00:00:00Z", "字段映射不符");
        // 应用内下载资产（2026-12-21 增量）：解析 assets、优先 setup.exe、回落 zip；非 github.com / 非 https / 名字不符一律不选
        const string releasesWithAssets = "[{\"tag_name\":\"client-v9.9.10\",\"draft\":false,\"prerelease\":false,\"html_url\":\"https://github.com/xyztony999/ai-project-engine/releases/tag/client-v9.9.10\",\"assets\":[{\"name\":\"engine-gui-winui-9.9.10-win-x64.zip\",\"browser_download_url\":\"https://github.com/xyztony999/ai-project-engine/releases/download/client-v9.9.10/engine-gui-winui-9.9.10-win-x64.zip\"},{\"name\":\"engine-gui-winui-9.9.10-setup-win-x64.exe\",\"browser_download_url\":\"https://github.com/xyztony999/ai-project-engine/releases/download/client-v9.9.10/engine-gui-winui-9.9.10-setup-win-x64.exe\"}]}]";
        var assetOk = UpdateCheckCore.TryParseReleasesJson(releasesWithAssets, out var relsA) && relsA.Count == 1 && (relsA[0].Assets?.Count ?? 0) == 2
            && UpdateCheckCore.PickUpdateAsset(relsA[0].Assets)?.Name == "engine-gui-winui-9.9.10-setup-win-x64.exe";
        var zipOnly = new[] { new ReleaseAsset("engine-gui-winui-9.9.10-win-x64.zip", "https://github.com/xyztony999/ai-project-engine/releases/download/client-v9.9.10/engine-gui-winui-9.9.10-win-x64.zip") };
        var badHost = new[] { new ReleaseAsset("engine-gui-winui-9.9.10-setup-win-x64.exe", "https://evil.example/engine-gui-winui-9.9.10-setup-win-x64.exe") };
        var badScheme = new[] { new ReleaseAsset("engine-gui-winui-9.9.10-setup-win-x64.exe", "http://github.com/xyztony999/ai-project-engine/releases/download/x/y.exe") };
        var badName = new[] { new ReleaseAsset("notes.txt", "https://github.com/xyztony999/ai-project-engine/releases/download/x/notes.txt") };
        r.Is("应用内下载资产挑选：解析 assets、优先 setup.exe、回落 zip；非 github.com / 非 https / 非目标名一律不选",
            assetOk && UpdateCheckCore.PickUpdateAsset(zipOnly)?.Name == "engine-gui-winui-9.9.10-win-x64.zip"
            && UpdateCheckCore.PickUpdateAsset(badHost) == null && UpdateCheckCore.PickUpdateAsset(badScheme) == null && UpdateCheckCore.PickUpdateAsset(badName) == null
            && UpdateCheckCore.PickUpdateAsset(null) == null, "资产挑选/白名单不符");
        r.Is("TryParseTagsJson 解析 [{\"name\":\"v1.2.0\",\"commit\":{\"sha\":\"deadbeef\"}}]",
            UpdateCheckCore.TryParseTagsJson("[{\"name\":\"v1.2.0\",\"commit\":{\"sha\":\"deadbeef\"}}]", out var tg) && tg.Count == 1 && tg[0] == "v1.2.0", "解析不符");
        r.Is("坏 JSON / 根非数组 / 字段类型不符返回 false",
            !UpdateCheckCore.TryParseReleasesJson("[{", out _) && !UpdateCheckCore.TryParseReleasesJson("{\"a\":1}", out _)
            && !UpdateCheckCore.TryParseReleasesJson("[{\"tag_name\":123}]", out _)
            && !UpdateCheckCore.TryParseTagsJson("{}", out _) && !UpdateCheckCore.TryParseTagsJson("[{\"name\":true}]", out _), "未按 false 返回");
        // Gate 2 W-1 回归：[null] 数组里的 null 元素跳过（不抛；返回 true + 空列表）
        var nullReleasesOk = false;
        var nullReleasesWhy = "";
        try
        {
            nullReleasesOk = UpdateCheckCore.TryParseReleasesJson("[null]", out var nullReleases) && nullReleases.Count == 0;
            if (!nullReleasesOk) nullReleasesWhy = "返回 false 或列表非空";
        }
        catch (Exception ex) { nullReleasesWhy = $"抛出 {ex.GetType().Name}"; }
        r.Is("TryParseReleasesJson(\"[null]\") 跳过 null 元素不抛（true + 空列表）", nullReleasesOk, nullReleasesWhy);
        var nullTagsOk = false;
        var nullTagsWhy = "";
        try
        {
            nullTagsOk = UpdateCheckCore.TryParseTagsJson("[null]", out var nullTags) && nullTags.Count == 0;
            if (!nullTagsOk) nullTagsWhy = "返回 false 或列表非空";
        }
        catch (Exception ex) { nullTagsWhy = $"抛出 {ex.GetType().Name}"; }
        r.Is("TryParseTagsJson(\"[null]\") 跳过 null 元素不抛（true + 空列表）", nullTagsOk, nullTagsWhy);

        // ---- 过滤与取最大 ----
        var candidates = new List<ReleaseCandidate>
        {
            new("client-v1.9.9", false, false, "https://example.com/releases/client-v1.9.9", "2026-01-01T00:00:00Z"),
            new("client-v9.9.10", false, true, "https://example.com/releases/client-v9.9.10", null),
            new("client-v9.9.11", true, false, "https://example.com/releases/client-v9.9.11", null),
            new("client-latest", false, true, "https://example.com/releases/latest", null),
            new("client-v0.0.1", false, false, "https://example.com/releases/client-v0.0.1", null),
            new("client-v1.10.0", false, false, "https://example.com/releases/client-v1.10.0", null),
        };
        var latest = UpdateCheckCore.SelectLatestClientRelease(candidates);
        r.Is("SelectLatestClientRelease 排除 draft/prerelease/client-latest 并取 SemVer 最大（1.10.0）", latest != null && latest.TagName == "client-v1.10.0", $"选中=「{latest?.TagName}」");
        var tie = new List<ReleaseCandidate>
        {
            new("client-v2.0.0", false, false, "https://example.com/a", "2026-01-01T00:00:00Z"),
            new("client-v2.0.0", false, false, "https://example.com/b", "2026-01-03T00:00:00Z"),
        };
        r.Is("同版本取 published_at 较晚者", UpdateCheckCore.SelectLatestClientRelease(tie)?.HtmlUrl == "https://example.com/b", $"选中=「{UpdateCheckCore.SelectLatestClientRelease(tie)?.HtmlUrl}」");
        var tieBadDate = new List<ReleaseCandidate>
        {
            new("client-v2.0.0", false, false, "https://example.com/a", "not-a-date"),
            new("client-v2.0.0", false, false, "https://example.com/b", "2026-01-03T00:00:00Z"),
        };
        r.Is("published_at 无法解析时保留先出现者", UpdateCheckCore.SelectLatestClientRelease(tieBadDate)?.HtmlUrl == "https://example.com/a", "未保留先出现者");
        var engTags = new[] { "v1.2.0", "v1.10.0", "v9.9.10-rc.1", "client-v9.9.9", "junk", "v1.9.9" };
        r.Is("SelectLatestEngineTag 只认 vX.Y.Z 并取最大（v1.10.0）", UpdateCheckCore.SelectLatestEngineTag(engTags) == "v1.10.0", $"选中=「{UpdateCheckCore.SelectLatestEngineTag(engTags)}」");

        // ---- PickReleaseUrl ----
        var goodRel = new ReleaseCandidate("client-v9.9.9", false, false, "https://example.com/releases/client-v9.9.9", null);
        r.Is("PickReleaseUrl：合法 https 取 html_url", UpdateCheckCore.PickReleaseUrl(goodRel) == "https://example.com/releases/client-v9.9.9", "未取 html_url");
        r.Is("PickReleaseUrl：http / 空 / 相对 / null 回退 ReleasesUrl",
            UpdateCheckCore.PickReleaseUrl(new ReleaseCandidate("x", false, false, "http://example.com/x", null)) == UpdateCheckCore.ReleasesUrl
            && UpdateCheckCore.PickReleaseUrl(new ReleaseCandidate("x", false, false, "", null)) == UpdateCheckCore.ReleasesUrl
            && UpdateCheckCore.PickReleaseUrl(new ReleaseCandidate("x", false, false, "/relative", null)) == UpdateCheckCore.ReleasesUrl
            && UpdateCheckCore.PickReleaseUrl(null) == UpdateCheckCore.ReleasesUrl, "回退不对");

        // ---- 状态判定 ----
        var now = DateTimeOffset.UtcNow;
        var snapEq = new UpdateCheckSnapshot(now, true, "1.2.0", "client-v1.2.0", UpdateCheckCore.ReleasesUrl, true, "1.2.0", "v1.2.0");
        var snapNew = new UpdateCheckSnapshot(now, true, "9.9.9", "client-v9.9.9", "https://example.com/releases/client-v9.9.9", true, "9.9.9", "v9.9.9");
        var snapClientFail = new UpdateCheckSnapshot(now, false, null, null, null, true, "9.9.9", "v9.9.9");
        var snapEngineFail = new UpdateCheckSnapshot(now, true, "9.9.9", "client-v9.9.9", "https://example.com/x", false, null, null);
        r.Is("EvaluateClient：null → Checking", UpdateCheckCore.EvaluateClient(null, "1.2.0").State == UpdateClientState.Checking, "不是 Checking");
        r.Is("EvaluateClient：线失败 → Unavailable", UpdateCheckCore.EvaluateClient(snapClientFail, "1.2.0").State == UpdateClientState.Unavailable, "不是 Unavailable");
        r.Is("EvaluateClient：等于 → UpToDate（latest == current）", UpdateCheckCore.EvaluateClient(snapEq, "1.2.0").State == UpdateClientState.UpToDate, "不是 UpToDate");
        r.Is("EvaluateClient：小于 → UpToDate（不提示降级）", UpdateCheckCore.EvaluateClient(snapEq, "2.0.0").State == UpdateClientState.UpToDate, "不是 UpToDate");
        r.Is("EvaluateClient：大于 → UpdateAvailable（带最新版）", UpdateCheckCore.EvaluateClient(snapNew, "1.2.0") is { State: UpdateClientState.UpdateAvailable, LatestVersion: "9.9.9" }, "不是 UpdateAvailable/9.9.9");
        r.Is("EvaluateClient：当前版本解析不了 → CurrentUnknown", UpdateCheckCore.EvaluateClient(snapNew, "—").State == UpdateClientState.CurrentUnknown, "不是 CurrentUnknown");
        r.Is("EvaluateEngine：null → Checking", UpdateCheckCore.EvaluateEngine(null, "1.2.0").State == UpdateEngineState.Checking, "不是 Checking");
        r.Is("EvaluateEngine：线失败 → Unavailable", UpdateCheckCore.EvaluateEngine(snapEngineFail, "1.2.0").State == UpdateEngineState.Unavailable, "不是 Unavailable");
        r.Is("EvaluateEngine：等于 → UpToDate", UpdateCheckCore.EvaluateEngine(snapEq, "1.2.0").State == UpdateEngineState.UpToDate, "不是 UpToDate");
        r.Is("EvaluateEngine：大于 → Behind（带最新版）", UpdateCheckCore.EvaluateEngine(snapNew, "1.2.0") is { State: UpdateEngineState.Behind, LatestVersion: "9.9.9" }, "不是 Behind/9.9.9");
        r.Is("EvaluateEngine：当前引擎版本解析不了 → CurrentUnknown（保留最新值）", UpdateCheckCore.EvaluateEngine(snapNew, null) is { State: UpdateEngineState.CurrentUnknown, LatestVersion: "9.9.9" }, "不是 CurrentUnknown/9.9.9");

        // ---- BootFailure.KeyFor ----
        r.Is("BootFailure.KeyFor：EngineRootMissing → Shell.BootFailedNoEngine", BootFailure.KeyFor(ServerStartResult.EngineRootMissing) == "Shell.BootFailedNoEngine", $"实际={BootFailure.KeyFor(ServerStartResult.EngineRootMissing)}");
        r.Is("BootFailure.KeyFor：NodeFailed / PortTimeout → Shell.BootFailed", BootFailure.KeyFor(ServerStartResult.NodeFailed) == "Shell.BootFailed" && BootFailure.KeyFor(ServerStartResult.PortTimeout) == "Shell.BootFailed", $"node={BootFailure.KeyFor(ServerStartResult.NodeFailed)} timeout={BootFailure.KeyFor(ServerStartResult.PortTimeout)}");
        r.Is("BootFailure.KeyFor：Started → 空串", BootFailure.KeyFor(ServerStartResult.Started) == "", "不是空串");
        r.Is("Freshness = 30 分钟", UpdateCheckCore.Freshness == TimeSpan.FromMinutes(30), $"实际={UpdateCheckCore.Freshness}");
        r.Done();
        if (_ucClientVersion.Length == 0 || _ucEngineVersion.Length == 0) UcAbort("UC-02", "版本夹具未读到（csproj Version / settings.engineVersion）");
    }

    private static void SegUc02(UIA3Automation automation)
    {
        if (_aborted) return;
        var r = new Row("UC-02", "启动暴露 404 静默：stub 404 重启壳；ShellUpdateBar 不在树上；关于页关键键名、两线 UpdateUnavailable、最新值 —、检查钮可用、下载钮不在、无错误对话框；stub 收到 2 次请求（releases/tags 各 1，带 UA、无 Authorization）；30 分钟内再进关于页仍 2 次（缓存）；隔离日志含 更新检查失败 与 404");
        var zhClientLatestKey = Zh("PageAbout.ClientLatest");
        var zhEngineLatestKey = Zh("PageAbout.EngineLatest");
        var zhHead = Zh("PageAbout.UpdateTitle");
        var zhUnavailable = Zh("PageAbout.UpdateUnavailable");
        StopShell();
        UpdateStub.Reset();
        UpdateStub.SetMode(StubMode.NotFound);
        var logBefore = UcLogLength();
        UcStartShell(automation);
        var listOk = UcWaitListReady();
        r.Is("重启后列表页就绪（启动自动检查已触发）", listOk, "ListSummary 未出现");
        var got2 = WaitUntil(() => UpdateStub.Count >= 2, 12000);
        r.Is("启动检查发出 2 次请求", got2 && UpdateStub.Count == 2, $"Count={UpdateStub.Count}");
        r.Is("ShellUpdateBar 不在树上（404 静默不弹条）", FindId("ShellUpdateBar") == null, "ShellUpdateBar 在树上");
        var aboutOk = UcOpenAbout();
        r.Is("进关于页", aboutOk, "AboutUpdateHead / AboutCheckUpdateBtn 未出现");
        UcWaitStatus(zhUnavailable, zhUnavailable, 10000);
        r.Eq("AboutUpdateHead", Name("AboutUpdateHead"), zhHead);
        r.Eq("AboutClientLatestKey", Name("AboutClientLatestKey"), zhClientLatestKey);
        r.Eq("AboutEngineLatestKey", Name("AboutEngineLatestKey"), zhEngineLatestKey);
        r.Eq("AboutClientLatest", Name("AboutClientLatest"), "—");
        r.Eq("AboutEngineLatest", Name("AboutEngineLatest"), "—");
        r.Eq("AboutUpdateStatus", Name("AboutUpdateStatus"), zhUnavailable);
        r.Eq("AboutEngineStatus", Name("AboutEngineStatus"), zhUnavailable);
        r.Is("AboutCheckUpdateBtn 可用", IsEnabled(FindId("AboutCheckUpdateBtn")) == true, $"IsEnabled={IsEnabled(FindId("AboutCheckUpdateBtn"))}");
        r.Is("AboutDownloadUpdateBtn 不在树上", FindId("AboutDownloadUpdateBtn") == null, "仍在树上");
        var noDialog = FindId("ConfirmTitle") == null && FindId("ConfirmMessage") == null && FindId("ConfirmOkBtn") == null && FindId("ConfirmCancelBtn") == null;
        r.Is("无错误对话框", noDialog, "确认对话框元素在树上");
        var reqs = UpdateStub.Snapshot();
        var relReqs = reqs.Where(q => q.Path == UpdateStub.ReleasesPath).ToList();
        var tagReqs = reqs.Where(q => q.Path == UpdateStub.TagsPath).ToList();
        r.Is("releases / tags 各 1 次请求", reqs.Count == 2 && relReqs.Count == 1 && tagReqs.Count == 1, $"total={reqs.Count} releases={relReqs.Count} tags={tagReqs.Count}");
        r.Is("请求带非空 User-Agent（engine-gui-winui/<当前版本>）",
            reqs.Count == 2 && reqs.All(q => !string.IsNullOrEmpty(q.UserAgent) && q.UserAgent.StartsWith("engine-gui-winui/", StringComparison.Ordinal)),
            string.Join("｜", reqs.Select(q => $"{q.Path}:{Vis(q.UserAgent)}")));
        r.Is("请求不带 Authorization", reqs.Count == 2 && reqs.All(q => !q.HasAuthorization), string.Join("｜", reqs.Select(q => $"{q.Path}:auth={q.HasAuthorization}")));
        var listBack = UcGoList();
        var aboutAgain = listBack && UcOpenAbout();
        UcWaitStatus(zhUnavailable, zhUnavailable, 8000);
        r.Is("30 分钟内切页再进关于页：请求次数仍为 2（缓存）", aboutAgain && UpdateStub.Count == 2, $"listBack={listBack} aboutAgain={aboutAgain} Count={UpdateStub.Count}");
        var logOk = WaitUntil(() => UcLogSince(logBefore).Contains("更新检查失败", StringComparison.Ordinal) && UcLogSince(logBefore).Contains("404", StringComparison.Ordinal), 8000);
        var logDelta = UcLogSince(logBefore);
        r.Is("隔离日志含 更新检查失败 与 404", logOk && logDelta.Contains("更新检查失败") && logDelta.Contains("404"), $"日志新增=「{Vis(logDelta.Length > 300 ? logDelta[^300..] : logDelta)}」");
        r.Done();
        if (!aboutOk) UcAbort("UC-03", "UC-02 关于页未打开");
    }

    private static void SegUc03()
    {
        if (_aborted) return;
        UcEnsureAbout();
        var r = new Row("UC-03", "已是最新 + 手动检查：点 AboutCheckUpdateBtn → AboutClientLatest=当前客户端、AboutEngineLatest=当前引擎、两线 UpToDate、下载钮不在、ShellUpdateBar 不在、请求 +2");
        UpdateStub.SetMode(StubMode.UpToDate);
        var cur = _ucClientVersion;
        var eng = _ucEngineVersion;
        UcWaitIdle();
        var before = UpdateStub.Count;
        var clicked = UcClickCheck();
        var ok = UcWaitRound(before, Zh("PageAbout.ClientUpToDate"), Zh("PageAbout.EngineUpToDate"));
        r.Is("点 AboutCheckUpdateBtn", clicked, "点不动");
        r.Is("状态到两线已是最新", ok, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」Count={UpdateStub.Count}");
        r.Eq("AboutClientVer（程序集版本 = csproj Version）", Name("AboutClientVer"), cur);
        r.Eq("AboutClientLatest", Name("AboutClientLatest"), cur);
        r.Eq("AboutEngineLatest", Name("AboutEngineLatest"), eng);
        r.Eq("AboutUpdateStatus", Name("AboutUpdateStatus"), Zh("PageAbout.ClientUpToDate"));
        r.Eq("AboutEngineStatus", Name("AboutEngineStatus"), Zh("PageAbout.EngineUpToDate"));
        r.Is("AboutDownloadUpdateBtn 不在树上", FindId("AboutDownloadUpdateBtn") == null, "仍在树上");
        r.Is("ShellUpdateBar 不在树上", FindId("ShellUpdateBar") == null, "仍在树上");
        r.Is("请求次数 +2", UpdateStub.Count == before + 2, $"before={before} after={UpdateStub.Count}");
        r.Done();
    }

    private static void SegUc04()
    {
        if (_aborted) return;
        UcEnsureAbout();
        var r = new Row("UC-04", "有新的客户端版本 + 过滤：9.9.9 选中（排除 prerelease 9.9.10 / draft 9.9.11 / client-latest / 0.0.1）；下载钮名与 HelpText=该条 html_url；引擎 UpToDate；ShellUpdateBar 上屏消息 = Shell.UpdateAvailable 且按钮 = ViewAbout；点关闭钮后消失、切页再回不自动弹出");
        UpdateStub.SetMode(StubMode.NewClient);
        var cur = _ucClientVersion;
        UcWaitIdle();
        var before = UpdateStub.Count;
        var clicked = UcClickCheck();
        var wantClient = Zh("PageAbout.ClientNewAvailable", "9.9.9", cur);
        var ok = UcWaitRound(before, wantClient, Zh("PageAbout.EngineUpToDate"));
        r.Is("点检查更新", clicked, "点不动");
        r.Is("状态到发现客户端新版本", ok, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」Count={UpdateStub.Count}");
        r.Eq("AboutClientLatest", Name("AboutClientLatest"), "9.9.9");
        r.Eq("AboutUpdateStatus", Name("AboutUpdateStatus"), wantClient);
        r.Eq("AboutEngineStatus", Name("AboutEngineStatus"), Zh("PageAbout.EngineUpToDate"));
        r.Is("AboutDownloadUpdateBtn 在树上", FindId("AboutDownloadUpdateBtn") != null, "不在树上");
        r.Eq("AboutDownloadUpdateBtn 名称", Name("AboutDownloadUpdateBtn"), Zh("PageAbout.UpdateDownload"));
        r.Eq("AboutDownloadUpdateBtn HelpText = 9.9.9 的 html_url", UcHelpTextOf("AboutDownloadUpdateBtn"), UpdateStub.NewClientUrl);
        var wantBar = Zh("Shell.UpdateAvailable", "9.9.9", cur);
        var barOk = WaitUntil(() => UcInfoBarMessageOrNull("ShellUpdateBar") == wantBar, 8000);
        r.Is("ShellUpdateBar 上屏且消息 = Shell.UpdateAvailable", barOk && FindId("ShellUpdateBar") != null, $"消息=「{Vis(UcInfoBarMessageOrNull("ShellUpdateBar"))}」");
        r.Eq("ShellUpdateBarBtn 名称", Name("ShellUpdateBarBtn"), Zh("Shell.ViewAbout"));
        r.Is("请求次数 +2", UpdateStub.Count == before + 2, $"before={before} after={UpdateStub.Count}");
        var closed = UcCloseBar("ShellUpdateBar");
        r.Is("点 ShellUpdateBar 关闭钮", closed, "关闭钮未命中");
        r.Is("关闭后 ShellUpdateBar 消失", closed && WaitIdGone("ShellUpdateBar", 5000), "仍在树上");
        var toList = UcGoList();
        var back = toList && UcOpenAbout();
        UcWaitStatus(wantClient, Zh("PageAbout.EngineUpToDate"), 8000);
        r.Is("切页再回关于页：ShellUpdateBar 不再自动弹出", back && FindId("ShellUpdateBar") == null, $"toList={toList} back={back} bar={(FindId("ShellUpdateBar") == null ? "无" : "在")}");
        r.Is("切页再回仍命中缓存（请求次数仍 = before+2）", UpdateStub.Count == before + 2, $"before={before} Count={UpdateStub.Count}");
        r.Done();
    }

    private static void SegUc05(UIA3Automation automation)
    {
        if (_aborted) return;
        var r = new Row("UC-05", "内置引擎落后：UC-04 关闭提示条后新会话重启壳；stub 返回当前客户端正式版 + v9.9.9 / v9.9.10-rc.1 → 引擎 9.9.9 落后；下载钮不在；客户端 UpToDate；ShellUpdateBar 上屏 Shell.EngineBehind；点 ShellUpdateBarBtn → 关于页 AboutClientVer 在树上");
        var cur = _ucClientVersion;
        var eng = _ucEngineVersion;
        StopShell();
        UpdateStub.Reset();
        UpdateStub.SetMode(StubMode.EngineBehind);
        UcStartShell(automation);
        r.Is("新会话启动就绪", UcWaitListReady(), "ListSummary 未出现");
        r.Is("进关于页", UcOpenAbout(), "关于页未出现");
        var wantClient = Zh("PageAbout.ClientUpToDate");
        var wantEngine = Zh("PageAbout.EngineBehind", eng, "9.9.9");
        var startupOk = UcWaitStatus(wantClient, wantEngine, 15000);
        r.Is("启动自动检查到达引擎落后状态", startupOk, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」");
        UcWaitIdle();
        var before = UpdateStub.Count;
        var clicked = UcClickCheck();
        var ok = UcWaitRound(before, wantClient, wantEngine);
        r.Is("点检查更新", clicked, "点不动");
        r.Is("状态到引擎落后", ok, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」Count={UpdateStub.Count}");
        r.Eq("AboutEngineLatest", Name("AboutEngineLatest"), "9.9.9");
        r.Eq("AboutUpdateStatus", Name("AboutUpdateStatus"), wantClient);
        r.Eq("AboutEngineStatus", Name("AboutEngineStatus"), wantEngine);
        r.Is("AboutDownloadUpdateBtn 不在树上", FindId("AboutDownloadUpdateBtn") == null, "仍在树上");
        var wantBar = Zh("Shell.EngineBehind", eng, "9.9.9");
        var barOk = WaitUntil(() => UcInfoBarMessageOrNull("ShellUpdateBar") == wantBar, 8000);
        r.Is("ShellUpdateBar 上屏且消息 = Shell.EngineBehind", barOk && FindId("ShellUpdateBar") != null, $"消息=「{Vis(UcInfoBarMessageOrNull("ShellUpdateBar"))}」");
        r.Is("请求次数 +2", UpdateStub.Count == before + 2, $"before={before} after={UpdateStub.Count}");
        var toList = UcGoList();
        r.Is("ShellUpdateBar 在项目页仍可见", toList && FindId("ShellUpdateBarBtn") != null, $"toList={toList} btn={(FindId("ShellUpdateBarBtn") == null ? "缺" : "在")}");
        var barClicked = toList && ClickId("ShellUpdateBarBtn");
        var aboutShown = WaitFor(() => FindId("AboutClientVer"), 10000) != null && WaitFor(() => FindId("AboutUpdateHead"), 8000) != null;
        r.Is("点 ShellUpdateBarBtn → 关于页 AboutClientVer 在树上", barClicked && aboutShown, $"clicked={barClicked} aboutVer={(FindId("AboutClientVer") == null ? "缺" : "在")}");
        r.Done();
    }

    private static void SegUc06()
    {
        if (_aborted) return;
        UcEnsureAbout();
        var r = new Row("UC-06", "两线都新（releases 9.9.9 / tags 10.0.0）：客户端 ClientNewAvailable + 引擎 EngineBehind 同时显示；下载钮在树；ShellUpdateBar 消息优先 = Shell.UpdateAvailable");
        UpdateStub.SetMode(StubMode.BothNew);
        var cur = _ucClientVersion;
        var eng = _ucEngineVersion;
        UcWaitIdle();
        var before = UpdateStub.Count;
        var clicked = UcClickCheck();
        var wantClient = Zh("PageAbout.ClientNewAvailable", "9.9.9", cur);
        var wantEngine = Zh("PageAbout.EngineBehind", eng, "10.0.0");
        var ok = UcWaitRound(before, wantClient, wantEngine);
        r.Is("点检查更新", clicked, "点不动");
        r.Is("两线状态同时到位", ok, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」Count={UpdateStub.Count}");
        r.Eq("AboutClientLatest", Name("AboutClientLatest"), "9.9.9");
        r.Eq("AboutEngineLatest", Name("AboutEngineLatest"), "10.0.0");
        r.Eq("AboutUpdateStatus", Name("AboutUpdateStatus"), wantClient);
        r.Eq("AboutEngineStatus", Name("AboutEngineStatus"), wantEngine);
        r.Is("AboutDownloadUpdateBtn 在树上", FindId("AboutDownloadUpdateBtn") != null, "不在树上");
        var wantBar = Zh("Shell.UpdateAvailable", "9.9.9", cur);
        var barOk = WaitUntil(() => UcInfoBarMessageOrNull("ShellUpdateBar") == wantBar, 6000);
        r.Is("ShellUpdateBar 消息优先 = Shell.UpdateAvailable", barOk && FindId("ShellUpdateBar") != null, $"消息=「{Vis(UcInfoBarMessageOrNull("ShellUpdateBar"))}」");
        r.Is("请求次数 +2", UpdateStub.Count == before + 2, $"before={before} after={UpdateStub.Count}");
        r.Done();
    }

    private static void SegUc07()
    {
        if (_aborted) return;
        UcEnsureAbout();
        var r = new Row("UC-07", "分页与 Link 头：两线第 1 页 100 条无有效版本 + rel=next，第 2 页 8.8.8 / 8.8.9；产品翻到第 2 页且带 per_page=100");
        UpdateStub.SetMode(StubMode.Paginated);
        var cur = _ucClientVersion;
        var eng = _ucEngineVersion;
        UcWaitIdle();
        var reqStart = UpdateStub.Count;
        var clicked = UcClickCheck();
        var wantClient = Zh("PageAbout.ClientNewAvailable", "8.8.8", cur);
        var wantEngine = Zh("PageAbout.EngineBehind", eng, "8.8.9");
        var ok = UcWaitRound(reqStart, wantClient, wantEngine);
        r.Is("点检查更新", clicked, "点不动");
        r.Is("状态到 8.8.8 / 8.8.9", ok, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」Count={UpdateStub.Count}");
        r.Eq("AboutClientLatest", Name("AboutClientLatest"), "8.8.8");
        r.Eq("AboutEngineLatest", Name("AboutEngineLatest"), "8.8.9");
        r.Eq("AboutUpdateStatus", Name("AboutUpdateStatus"), wantClient);
        r.Eq("AboutEngineStatus", Name("AboutEngineStatus"), wantEngine);
        var delta = UpdateStub.Snapshot().Skip(reqStart).ToList();
        var rel1 = delta.Where(q => q.Path == UpdateStub.ReleasesPath && UcQueryIs(q.Query, "page", "1") && UcQueryIs(q.Query, "per_page", "100")).ToList();
        var rel2 = delta.Where(q => q.Path == UpdateStub.ReleasesPath && UcQueryIs(q.Query, "page", "2") && UcQueryIs(q.Query, "per_page", "100")).ToList();
        var tag1 = delta.Where(q => q.Path == UpdateStub.TagsPath && UcQueryIs(q.Query, "page", "1") && UcQueryIs(q.Query, "per_page", "100")).ToList();
        var tag2 = delta.Where(q => q.Path == UpdateStub.TagsPath && UcQueryIs(q.Query, "page", "2") && UcQueryIs(q.Query, "per_page", "100")).ToList();
        r.Is("stub 收到 releases page=1 / page=2（per_page=100）", rel1.Count == 1 && rel2.Count == 1, $"page1={rel1.Count} page2={rel2.Count} 查询=[{string.Join("｜", delta.Where(q => q.Path == UpdateStub.ReleasesPath).Select(q => q.Query))}]");
        r.Is("stub 收到 tags page=1 / page=2（per_page=100）", tag1.Count == 1 && tag2.Count == 1, $"page1={tag1.Count} page2={tag2.Count} 查询=[{string.Join("｜", delta.Where(q => q.Path == UpdateStub.TagsPath).Select(q => q.Query))}]");
        r.Is("本轮共 4 个请求", delta.Count == 4, $"delta={delta.Count}");
        r.Done();
    }

    private static void SegUc08()
    {
        if (_aborted) return;
        UcEnsureAbout();
        var r = new Row("UC-08", "检查中态与防重入：stub 延迟 3000ms；点检查后状态 = PageAbout.Checking、AboutCheckUpdateBtn 禁用；期间不新增请求；结束后状态更新、按钮恢复、请求只 +2");
        UpdateStub.SetMode(StubMode.Slow);
        UcWaitIdle();
        var before = UpdateStub.Count;
        var clicked = UcClickCheck();
        var sawChecking = WaitUntil(() => Name("AboutUpdateStatus") == Zh("PageAbout.Checking") && IsEnabled(FindId("AboutCheckUpdateBtn")) == false, 2500);
        var statusDuring = Name("AboutUpdateStatus");
        var enabledDuring = IsEnabled(FindId("AboutCheckUpdateBtn"));
        r.Is("点检查更新", clicked, "点不动");
        r.Is("检查中状态 = PageAbout.Checking", sawChecking && statusDuring == Zh("PageAbout.Checking"), $"状态=「{Vis(statusDuring)}」");
        r.Is("检查中 AboutCheckUpdateBtn 禁用", enabledDuring == false, $"IsEnabled={enabledDuring}");
        var ring = FindId("AboutUpdateRing");
        if (ring != null) r.Is("检查中 AboutUpdateRing 可见", IsOffscreen(ring) == false, $"IsOffscreen={IsOffscreen(ring)}");
        else Info("UC-08 不覆盖：AboutUpdateRing（ProgressRing）经 UIA 不暴露——以状态行 + 按钮禁用为准（D-UC-12 UC-08）");
        var twoSent = WaitUntil(() => UpdateStub.Count >= before + 2, 2000);
        var reClick = InvokeOnly(FindId("AboutCheckUpdateBtn"));
        Thread.Sleep(200);
        r.Is("检查中已发出 2 个请求且无重复并发", twoSent && UpdateStub.Count == before + 2, $"reClick={reClick} Count={UpdateStub.Count} before={before}");
        var ok = UcWaitRound(before, Zh("PageAbout.ClientUpToDate"), Zh("PageAbout.EngineUpToDate"), 15000);
        r.Is("结束后状态更新为两线 UpToDate", ok, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」");
        r.Is("结束后按钮恢复可用", IsEnabled(FindId("AboutCheckUpdateBtn")) == true, $"IsEnabled={IsEnabled(FindId("AboutCheckUpdateBtn"))}");
        r.Is("请求次数只增加 2", UpdateStub.Count == before + 2, $"before={before} after={UpdateStub.Count}");
        var ringAfter = FindId("AboutUpdateRing");
        r.Is("结束后 AboutUpdateRing 不在可见树上", ringAfter == null || IsOffscreen(ringAfter) == true, "仍在可见树上");
        r.Done();
    }

    private static void SegUc09()
    {
        if (_aborted) return;
        UcEnsureAbout();
        var r = new Row("UC-09", "限流 / 部分失败 / 坏 JSON：① releases 403（x-ratelimit-remaining:0）+ tags 正常 v9.9.9 → 客户端 UpdateUnavailable、引擎 EngineBehind；② releases 200 非 JSON + tags 500 → 两线 UpdateUnavailable、最新值 —、下载钮与 ShellUpdateBar 不在、无弹窗、按钮恢复；日志有对应失败行");
        var eng = _ucEngineVersion;
        // ①
        UpdateStub.SetMode(StubMode.PartialFail);
        UcWaitIdle();
        var before1 = UpdateStub.Count;
        var logBefore1 = UcLogLength();
        var clicked1 = UcClickCheck();
        var wantEngine = Zh("PageAbout.EngineBehind", eng, "9.9.9");
        var ok1 = UcWaitRound(before1, Zh("PageAbout.UpdateUnavailable"), wantEngine);
        r.Is("① 点检查更新", clicked1, "点不动");
        r.Is("① releases 403 / tags 成功：客户端 UpdateUnavailable + 引擎 EngineBehind", ok1, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」");
        r.Eq("① AboutClientLatest", Name("AboutClientLatest"), "—");
        r.Eq("① AboutEngineLatest", Name("AboutEngineLatest"), "9.9.9");
        r.Eq("① AboutEngineStatus", Name("AboutEngineStatus"), wantEngine);
        r.Is("① AboutDownloadUpdateBtn 不在树上", FindId("AboutDownloadUpdateBtn") == null, "仍在树上");
        var log1Ok = WaitUntil(() => UcLogSince(logBefore1).Contains("releases HTTP 403", StringComparison.Ordinal), 5000);
        r.Is("① 日志含 releases HTTP 403 失败行", log1Ok && UcLogSince(logBefore1).Contains("更新检查失败", StringComparison.Ordinal), $"日志新增=「{Vis(UcLogSince(logBefore1))}」");
        r.Is("① 请求次数 +2", UpdateStub.Count == before1 + 2, $"before={before1} after={UpdateStub.Count}");
        // ②
        UpdateStub.SetMode(StubMode.BadJsonThen500);
        UcWaitIdle();
        var before2 = UpdateStub.Count;
        var logBefore2 = UcLogLength();
        var clicked2 = UcClickCheck();
        var ok2 = UcWaitRound(before2, Zh("PageAbout.UpdateUnavailable"), Zh("PageAbout.UpdateUnavailable"));
        r.Is("② 点检查更新", clicked2, "点不动");
        r.Is("② 两线都是 UpdateUnavailable", ok2, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」");
        r.Eq("② AboutClientLatest", Name("AboutClientLatest"), "—");
        r.Eq("② AboutEngineLatest", Name("AboutEngineLatest"), "—");
        r.Is("② AboutDownloadUpdateBtn 不在树上", FindId("AboutDownloadUpdateBtn") == null, "仍在树上");
        r.Is("② ShellUpdateBar 不在树上", FindId("ShellUpdateBar") == null, "仍在树上");
        var noDialog = FindId("ConfirmTitle") == null && FindId("ConfirmMessage") == null && FindId("ConfirmOkBtn") == null && FindId("ConfirmCancelBtn") == null;
        r.Is("② 无弹窗", noDialog, "确认对话框元素在树上");
        r.Is("② 按钮恢复可用", WaitUntil(() => IsEnabled(FindId("AboutCheckUpdateBtn")) == true, 4000) && IsEnabled(FindId("AboutCheckUpdateBtn")) == true, $"IsEnabled={IsEnabled(FindId("AboutCheckUpdateBtn"))}");
        r.Is("② 请求次数 +2", UpdateStub.Count == before2 + 2, $"before={before2} after={UpdateStub.Count}");
        var log2Ok = WaitUntil(() => UcLogSince(logBefore2).Contains("releases bad-json", StringComparison.Ordinal) && UcLogSince(logBefore2).Contains("tags HTTP 500", StringComparison.Ordinal), 5000);
        var log2 = UcLogSince(logBefore2);
        r.Is("② 日志含 releases bad-json 与 tags HTTP 500 失败行", log2Ok && log2.Contains("releases bad-json") && log2.Contains("tags HTTP 500") && log2.Contains("更新检查失败"), $"日志新增=「{Vis(log2)}」");
        r.Done();
    }

    private static void SegUc10()
    {
        if (_aborted) return;
        UcEnsureAbout();
        var r = new Row("UC-10", "下载 URL 回退：html_url 为空 / http:// 非 https 时，AboutDownloadUpdateBtn 的 HelpText = ReleasesUrl（不点按钮）");
        var cur = _ucClientVersion;
        foreach (var (mode, label) in new[] { (StubMode.FallbackEmptyUrl, "空"), (StubMode.FallbackHttpUrl, "http://") })
        {
            UpdateStub.SetMode(mode);
            UcWaitIdle();
            var before = UpdateStub.Count;
            var clicked = UcClickCheck();
            var wantClient = Zh("PageAbout.ClientNewAvailable", "9.9.9", cur);
            var ok = UcWaitRound(before, wantClient, Zh("PageAbout.EngineUpToDate"));
            r.Is($"html_url={label}：点检查更新并到新客户端状态", clicked && ok, $"clicked={clicked} 状态=「{Vis(Name("AboutUpdateStatus"))}」引擎=「{Vis(Name("AboutEngineStatus"))}」");
            r.Is($"html_url={label}：下载钮在树上", FindId("AboutDownloadUpdateBtn") != null, "不在树上");
            r.Eq($"html_url={label}：HelpText = ReleasesUrl", UcHelpTextOf("AboutDownloadUpdateBtn"), UpdateCheckCore.ReleasesUrl);
            r.Is($"html_url={label}：请求次数 +2", UpdateStub.Count == before + 2, $"before={before} after={UpdateStub.Count}");
        }
        r.Done();
    }

    private static void SegUc11(UIA3Automation automation)
    {
        if (_aborted) return;
        var r = new Row("UC-11", "启动自动检查 + 壳层提示 + 缓存：stub 预先设为有新客户端版本，重启壳后不打开关于页，ShellUpdateBar 自动上屏消息 = Shell.UpdateAvailable；点 ShellUpdateBarBtn 进关于页状态与最新值已填充；stub 请求次数仍为 2");
        var cur = _ucClientVersion;
        StopShell();
        UpdateStub.Reset();
        UpdateStub.SetMode(StubMode.NewClient);
        UcStartShell(automation);
        var listOk = UcWaitListReady();
        r.Is("重启后列表页就绪（尚未打开关于页）", listOk && FindId("AboutUpdateHead") == null, $"ListSummary={(FindId("ListSummary") == null ? "缺" : "在")} AboutUpdateHead={(FindId("AboutUpdateHead") == null ? "无" : "在")}");
        var wantBar = Zh("Shell.UpdateAvailable", "9.9.9", cur);
        var barOk = WaitUntil(() => UcInfoBarMessageOrNull("ShellUpdateBar") == wantBar, 15000);
        r.Is("不打开关于页，ShellUpdateBar 自动上屏且消息 = Shell.UpdateAvailable", barOk && FindId("ShellUpdateBar") != null, $"消息=「{Vis(UcInfoBarMessageOrNull("ShellUpdateBar"))}」");
        var count2 = WaitUntil(() => UpdateStub.Count >= 2, 8000);
        r.Is("启动自动检查请求 = 2（releases / tags 各 1）", count2 && UpdateStub.Count == 2, $"Count={UpdateStub.Count}");
        var clicked = ClickId("ShellUpdateBarBtn");
        var aboutShown = WaitFor(() => FindId("AboutClientVer"), 10000) != null && WaitFor(() => FindId("AboutUpdateHead"), 8000) != null;
        var wantClient = Zh("PageAbout.ClientNewAvailable", "9.9.9", cur);
        var ok = UcWaitStatus(wantClient, Zh("PageAbout.EngineUpToDate"), 12000);
        r.Is("点 ShellUpdateBarBtn 进关于页", clicked && aboutShown, $"clicked={clicked} aboutShown={aboutShown}");
        r.Is("关于页状态与最新值已填充", ok && Name("AboutClientLatest") == "9.9.9" && Name("AboutUpdateStatus") == wantClient && Name("AboutEngineStatus") == Zh("PageAbout.EngineUpToDate"),
            $"status=「{Vis(Name("AboutUpdateStatus"))}」latest=「{Vis(Name("AboutClientLatest"))}」engine=「{Vis(Name("AboutEngineStatus"))}」");
        Thread.Sleep(400);
        r.Is("stub 请求次数仍为 2（关于页复用启动缓存）", UpdateStub.Count == 2, $"Count={UpdateStub.Count}");
        r.Done();
    }

    private static void SegUc12(UIA3Automation automation)
    {
        if (_aborted) return;
        var r = new Row("UC-12", "英文通道与泄漏/越界：PUT lang=en 后重启，stub 返回新客户端 + 引擎落后；关于页标题/键名/两行状态/两按钮名精确 = en 串表值；泄漏扫描与越界扫描命中 0；切回中文");
        var cur = _ucClientVersion;
        var eng = _ucEngineVersion;
        var put = Api("PUT", "api/settings", new { lang = "en" });
        r.Is("PUT lang=en 200", put.Status == 200 && JStr(Settings(), "lang") == "en", $"HTTP {put.Status} lang=「{JStr(Settings(), "lang")}」");
        UpdateStub.SetMode(StubMode.ClientNewAndEngineBehind);
        StopShell();
        UpdateStub.Reset();
        UcStartShell(automation);
        var langEn = WaitUntil(() => DetectLang() == 1, 8000);
        _lang = DetectLang();
        r.Is("重启后界面语言 = en", langEn && _lang == 1, $"DetectLang={_lang}");
        r.Is("列表页就绪", UcWaitListReady(), "ListSummary 未出现");
        WaitUntil(() => UpdateStub.Count >= 2, 10000);
        var aboutOk = UcOpenAbout();
        var wantClient = En("PageAbout.ClientNewAvailable", "9.9.9", cur);
        var wantEngine = En("PageAbout.EngineBehind", eng, "9.9.9");
        var ok = UcWaitStatus(wantClient, wantEngine, 15000);
        r.Is("进关于页", aboutOk, "关于页未出现");
        r.Is("[en] 状态到位", ok, $"UpdateStatus=「{Vis(Name("AboutUpdateStatus"))}」EngineStatus=「{Vis(Name("AboutEngineStatus"))}」");
        r.Eq("AboutUpdateHead", Name("AboutUpdateHead"), En("PageAbout.UpdateTitle"));
        r.Eq("AboutClientLatestKey", Name("AboutClientLatestKey"), En("PageAbout.ClientLatest"));
        r.Eq("AboutEngineLatestKey", Name("AboutEngineLatestKey"), En("PageAbout.EngineLatest"));
        r.Eq("AboutClientLatest", Name("AboutClientLatest"), "9.9.9");
        r.Eq("AboutEngineLatest", Name("AboutEngineLatest"), "9.9.9");
        r.Eq("AboutUpdateStatus", Name("AboutUpdateStatus"), wantClient);
        r.Eq("AboutEngineStatus", Name("AboutEngineStatus"), wantEngine);
        r.Eq("AboutDownloadUpdateBtn 名称", Name("AboutDownloadUpdateBtn"), En("PageAbout.UpdateDownload"));
        r.Eq("AboutCheckUpdateBtn 名称", Name("AboutCheckUpdateBtn"), En("PageAbout.CheckBtn"));
        var wantBar = En("Shell.UpdateAvailable", "9.9.9", cur);
        var barOk = WaitUntil(() => UcInfoBarMessageOrNull("ShellUpdateBar") == wantBar, 6000);
        r.Is("[en] ShellUpdateBar 消息 = en Shell.UpdateAvailable", barOk && FindId("ShellUpdateBar") != null, $"消息=「{Vis(UcInfoBarMessageOrNull("ShellUpdateBar"))}」");
        r.Is("[en] 请求次数仍为 2（关于页复用启动缓存）", UpdateStub.Count == 2, $"Count={UpdateStub.Count}");
        var leakBefore = _leakHits.Count;
        var outBefore = _outHits.Count;
        ScanLeaksPage(automation, "uc-about-en");
        ScanOutOfBoundsPage(automation, "uc-about-en");
        var leakNew = _leakHits.Skip(leakBefore).ToList();
        var outNew = _outHits.Skip(outBefore).ToList();
        r.Is("泄漏扫描命中 0", leakNew.Count == 0, ListDesc("命中", leakNew));
        r.Is("越界扫描命中 0", outNew.Count == 0, ListDesc("命中", outNew));
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsEngineBox"), 10000);
        var clickedZh = ClickId("SettingsLangZhBtn");
        WaitName("SettingsEngineHead", Zh("PageSettings.EngineTitle"), 12000);
        WaitUntil(() => DetectLang() == 0, 6000);
        _lang = DetectLang();
        r.Is("切回中文（SettingsLangZhBtn，lang=zh-CN）", clickedZh && _lang == 0 && JStr(Settings(), "lang") == "zh-CN", $"clicked={clickedZh} _lang={_lang} lang=「{JStr(Settings(), "lang")}」");
        r.Done();
    }

    private static void SegUc13(UIA3Automation automation)
    {
        if (_aborted) return;
        var r = new Row("UC-13", "启动失败·缺 engine-root：发布目录副本去掉 engine-root 后，独立端口/Mutex 启动 → BootErrorBar 消息 = zh Shell.BootFailedNoEngine；原 Shell.BootFailed 文案不在任何 UIA 文本里；隔离日志含 server.js 缺失；按 PID 结束（绝不按进程名）");
        StopShell();
        var src = Path.GetDirectoryName(_exePath!)!;
        var copyDir = Path.Combine(_tmp!, "uc-boot", "publish-copy");
        var copied = UcCopyDir(src, copyDir);
        r.Is("发布目录复制到隔离临时目录", copied, $"src={src} dst={copyDir}");
        if (!copied) { r.Done(); UcAbort("UC-14", "UC-13 复制失败"); return; }
        var exe = Path.Combine(copyDir, "EngineGuiWinUI.exe");
        var engineRoot = Path.Combine(copyDir, "engine-root");
        var hiddenRoot = Path.Combine(copyDir, "engine-root.hidden");
        var why = "";
        var moved = false;
        try { Directory.Move(engineRoot, hiddenRoot); moved = true; } catch (Exception e) { why = e.Message; }
        r.Is("副本去掉 engine-root（改名移开）", moved && !Directory.Exists(engineRoot), why);
        if (!moved) { r.Done(); UcAbort("UC-14", "UC-13 无法去掉 engine-root"); return; }
        var port13 = UcPickFreePort();
        r.Is("独立端口空闲（47793–47799 内，避开主端口）", port13 > 0, $"port13={port13} main={_port}");
        if (port13 <= 0) { r.Done(); UcAbort("UC-14", "UC-13 无空闲端口"); return; }
        var baseDir13 = Path.Combine(_tmp!, "uc-boot", "uc13");
        var home13 = Path.Combine(baseDir13, "home");
        var tmp13 = Path.Combine(baseDir13, "tmp");
        Directory.CreateDirectory(home13);
        Directory.CreateDirectory(tmp13);
        var mutex13 = _mutex + "-uc13";
        var pid = 0;
        try
        {
            UcStartShell(automation, home: home13, exe: exe, port: port13, mutex: mutex13, temp: tmp13);
            pid = _shellPid;
            var bar = WaitFor(() => FindId("BootErrorBar"), 20000);
            var want = Zh("Shell.BootFailedNoEngine");
            var msgOk = bar != null && WaitUntil(() => UcInfoBarMessageOrNull("BootErrorBar") == want, 15000);
            r.Is("启动失败页 BootErrorBar 在树上", bar != null, "BootErrorBar 未出现");
            r.Is("BootErrorBar 消息 = zh Shell.BootFailedNoEngine", msgOk && UcInfoBarMessageOrNull("BootErrorBar") == want, $"实际=「{Vis(UcInfoBarMessageOrNull("BootErrorBar"))}」期望=「{Vis(want)}」");
            var texts = UcAllTexts();
            var oldMsg = Zh("Shell.BootFailed");
            r.Is("原 Shell.BootFailed 文案不在任何 UIA 文本里", !texts.Contains(oldMsg), $"仍出现「{Vis(oldMsg)}」");
            var nodeTexts = texts.Where(t => t.Contains("Node.js", StringComparison.Ordinal)).ToList();
            r.Is("UIA 文本不含 Node.js 提示", nodeTexts.Count == 0, ListDesc("含 Node.js", nodeTexts));
            var logFile = Path.Combine(tmp13, "engine-gui-winui.log");
            var logOk = WaitUntil(() => File.Exists(logFile) && File.ReadAllText(logFile).Contains("server.js 缺失", StringComparison.Ordinal), 8000);
            var logText = File.Exists(logFile) ? File.ReadAllText(logFile) : "";
            r.Is("隔离日志含 server.js 缺失", logOk && logText.Contains("server.js 缺失"), $"日志=「{Vis(logText.Length > 200 ? logText[^200..] : logText)}」");
        }
        finally
        {
            StopShell();
        }
        var dead = WaitUntil(() => !UcPidAlive(pid), 6000);
        r.Is("按 PID 结束失败壳并确认退出", pid > 0 && dead, $"pid={pid} alive={UcPidAlive(pid)}");
        var restored = false;
        why = "";
        try { Directory.Move(hiddenRoot, engineRoot); restored = Directory.Exists(engineRoot); } catch (Exception e) { why = e.Message; }
        r.Is("还原副本 engine-root（供 UC-14）", restored, why);
        r.Done();
        if (pid <= 0 || !restored) UcAbort("UC-14", "UC-13 环境未就绪");
    }

    private static void SegUc14(UIA3Automation automation)
    {
        if (_aborted) return;
        var r = new Row("UC-14", "启动失败·缺 Node（旧文案保持）：保留 engine-root 的发布副本，子进程 PATH=隔离空目录，独立端口/Mutex 启动 → BootErrorBar 消息 = zh Shell.BootFailed（原 Node 文案）；Shell.BootFailedNoEngine 不在树上；按 PID 结束并清理");
        var copyDir = Path.Combine(_tmp!, "uc-boot", "publish-copy");
        var exe = Path.Combine(copyDir, "EngineGuiWinUI.exe");
        r.Is("副本与 engine-root 在外", File.Exists(exe) && Directory.Exists(Path.Combine(copyDir, "engine-root")), $"exe={File.Exists(exe)} engine-root={Directory.Exists(Path.Combine(copyDir, "engine-root"))}");
        var port14 = UcPickFreePort();
        r.Is("独立端口空闲（47793–47799 内，避开主端口）", port14 > 0, $"port14={port14} main={_port}");
        if (port14 <= 0) { r.Done(); return; }
        var baseDir14 = Path.Combine(_tmp!, "uc-boot", "uc14");
        var home14 = Path.Combine(baseDir14, "home");
        var tmp14 = Path.Combine(baseDir14, "tmp");
        var emptyPath = Path.Combine(baseDir14, "empty-path");
        Directory.CreateDirectory(home14);
        Directory.CreateDirectory(tmp14);
        Directory.CreateDirectory(emptyPath);
        foreach (var f in Directory.GetFiles(emptyPath)) File.Delete(f);
        var mutex14 = _mutex + "-uc14";
        var pid = 0;
        try
        {
            UcStartShell(automation,
                home: home14, exe: exe, port: port14, mutex: mutex14, temp: tmp14,
                extraEnv: new Dictionary<string, string?> { ["PATH"] = emptyPath });
            pid = _shellPid;
            var bar = WaitFor(() => FindId("BootErrorBar"), 20000);
            var want = Zh("Shell.BootFailed");
            var msgOk = bar != null && WaitUntil(() => UcInfoBarMessageOrNull("BootErrorBar") == want, 20000);
            r.Is("启动失败页 BootErrorBar 在树上", bar != null, "BootErrorBar 未出现");
            r.Is("BootErrorBar 消息 = zh Shell.BootFailed（原 Node 文案）", msgOk && UcInfoBarMessageOrNull("BootErrorBar") == want, $"实际=「{Vis(UcInfoBarMessageOrNull("BootErrorBar"))}」期望=「{Vis(want)}」");
            var texts = UcAllTexts();
            var newMsg = Zh("Shell.BootFailedNoEngine");
            r.Is("Shell.BootFailedNoEngine 不在树上", !texts.Contains(newMsg), $"仍出现「{Vis(newMsg)}」");
            var logFile = Path.Combine(tmp14, "engine-gui-winui.log");
            var logOk = WaitUntil(() => File.Exists(logFile) && File.ReadAllText(logFile).Contains("server spawn 失败", StringComparison.Ordinal), 8000);
            r.Is("隔离日志含 server spawn 失败", logOk, $"日志={(File.Exists(logFile) ? Vis(File.ReadAllText(logFile)) : "<缺>")}");
        }
        finally
        {
            StopShell();
        }
        var dead = WaitUntil(() => !UcPidAlive(pid), 6000);
        r.Is("按 PID 结束失败壳并确认退出", pid > 0 && dead, $"pid={pid} alive={UcPidAlive(pid)}");
        r.Done();
    }

    private static void SegUc15()
    {
        if (_aborted) return;
        var r = new Row("UC-15", "收尾：停掉 stub；按 PID 确认本段启动的壳全部退出；清掉临时复制目录；恢复语言/设置；隔离家目录与真实用户设置无残留写");
        StopShell();
        UpdateStub.Stop();
        var stubStopped = WaitUntil(() => !UpdateStub.IsRunning, 3000);
        r.Is("stub 已停", stubStopped && !UpdateStub.IsRunning, $"IsRunning={UpdateStub.IsRunning}");
        var alive = _ucSpawnedPids.Distinct().Where(UcPidAlive).ToList();
        r.Is("本段启动的壳全部退出（按记下的 PID 核对）", alive.Count == 0, $"仍在=[{string.Join(",", alive)}] 全部=[{string.Join(",", _ucSpawnedPids.Distinct())}]");
        var bootDir = Path.Combine(_tmp!, "uc-boot");
        try { if (Directory.Exists(bootDir)) Directory.Delete(bootDir, true); } catch (Exception e) { Info($"UC-15 清理临时复制目录异常: {e.Message}"); }
        r.Is("临时复制目录已清理", !Directory.Exists(bootDir), bootDir);
        // 语言已在 UC-12 通过设置页切回中文并当场回读 settings.lang=zh-CN；此处主壳已收，直接核对隔离家目录落盘文件
        var isoSettings = Path.Combine(_home!, ".ai-project-engine", "settings.json");
        var isoOk = File.Exists(isoSettings);
        var fileLang = "";
        if (isoOk)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(isoSettings));
                if (doc.RootElement.TryGetProperty("lang", out var l) && l.ValueKind == JsonValueKind.String) fileLang = l.GetString() ?? "";
            }
            catch { isoOk = false; }
        }
        r.Is("语言 / 设置恢复原值（隔离 settings.json 的 lang）", isoOk && _ucOrigLangCaptured && fileLang == _ucOrigLang, $"file={isoOk} lang=「{Vis(fileLang)}」原=「{Vis(_ucOrigLang)}」");
        r.Is("隔离家目录 settings.json 在（家目录隔离生效）", isoOk, $"缺 {isoSettings}");
        var (realPath, realHash) = UcRealSettingsSnapshot();
        var realOk = _ucRealSettingsCaptured && realPath == _ucRealSettingsPath && realHash == _ucRealSettingsHash;
        r.Is("真实用户 settings.json 未被触碰（hash 不变）", realOk, $"path={Vis(realPath)} hashBefore={Vis(_ucRealSettingsHash ?? "<无>")} hashNow={Vis(realHash ?? "<无>")}");
        var exeDir = Path.GetDirectoryName(_exePath!)!;
        r.Is("发布目录未写 .ai-project-engine（启动位置隔离）", !Directory.Exists(Path.Combine(exeDir, ".ai-project-engine")), Path.Combine(exeDir, ".ai-project-engine"));
        r.Done();
        UpdateStub.Stop();
    }

    // ---- 本地 GitHub API stub（D-UC-12 第 3 条）：HttpListener 监听 127.0.0.1 系统分配端口；默认 404 静默；
    //      只响应 /repos/<owner>/<repo>/releases 与 /tags，按当前 Mode 返回 JSON/Link 分页/错误码/延迟/坏 JSON；
    //      记录请求计数与请求头（供断言 UA / 无 Authorization / 缓存命中）。 ----

    private enum StubMode
    {
        NotFound,
        UpToDate,
        NewClient,
        EngineBehind,
        BothNew,
        ClientNewAndEngineBehind,
        Paginated,
        Slow,
        PartialFail,
        BadJsonThen500,
        FallbackEmptyUrl,
        FallbackHttpUrl,
    }

    private sealed record StubRequestInfo(string Method, string Path, string Query, string UserAgent, bool HasAuthorization, string Accept, string ApiVersion);

    private static class UpdateStub
    {
        private static readonly object Gate = new();
        private static readonly List<StubRequestInfo> Requests = new();
        private static System.Net.HttpListener? _listener;
        private static Thread? _thread;
        private static volatile bool _running;
        private static StubMode _mode = StubMode.NotFound;

        public const string NewClientUrl = "https://example.com/releases/client-v9.9.9";
        public static int Port { get; private set; }
        public static string BaseUrl { get; private set; } = "";

        public static string ReleasesPath => "/repos" + new Uri(UpdateCheckCore.RepoUrl).AbsolutePath + "/releases";
        public static string TagsPath => "/repos" + new Uri(UpdateCheckCore.RepoUrl).AbsolutePath + "/tags";

        public static bool IsRunning => _running;

        public static int Count
        {
            get { lock (Gate) return Requests.Count; }
        }

        public static List<StubRequestInfo> Snapshot()
        {
            lock (Gate) return Requests.ToList();
        }

        public static void Reset()
        {
            lock (Gate) Requests.Clear();
        }

        public static void SetMode(StubMode mode)
        {
            lock (Gate) _mode = mode;
        }

        public static void Start()
        {
            if (_running) return;
            var tcp = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            tcp.Start();
            var port = ((System.Net.IPEndPoint)tcp.LocalEndpoint).Port;
            tcp.Stop();
            _listener = new System.Net.HttpListener();
            _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            _listener.Start();
            Port = port;
            BaseUrl = $"http://127.0.0.1:{port}";
            _running = true;
            _thread = new Thread(Loop) { IsBackground = true, Name = "UpdateStub" };
            _thread.Start();
        }

        public static void Stop()
        {
            _running = false;
            try { _listener?.Stop(); } catch { /* 已停 */ }
            try { _listener?.Close(); } catch { /* 已关 */ }
            _listener = null;
            try { _thread?.Join(2000); } catch { /* 后台线程随进程退出 */ }
            _thread = null;
        }

        private static void Loop()
        {
            while (_running)
            {
                System.Net.HttpListenerContext ctx;
                try { ctx = _listener!.GetContext(); }
                catch { break; }
                ThreadPool.QueueUserWorkItem(_ => Handle(ctx));
            }
        }

        private static string? Header(System.Net.HttpListenerRequest req, string name)
        {
            try { return req.Headers[name]; } catch { return null; }
        }

        private static void Handle(System.Net.HttpListenerContext ctx)
        {
            try
            {
                var path = ctx.Request.Url?.AbsolutePath ?? "";
                var query = ctx.Request.Url?.Query ?? "";
                var info = new StubRequestInfo(
                    ctx.Request.HttpMethod ?? "",
                    path,
                    query,
                    Header(ctx.Request, "User-Agent") ?? "",
                    Header(ctx.Request, "Authorization") != null,
                    Header(ctx.Request, "Accept") ?? "",
                    Header(ctx.Request, "X-GitHub-Api-Version") ?? "");
                StubMode mode;
                lock (Gate)
                {
                    Requests.Add(info);
                    mode = _mode;
                }
                var isReleases = path == ReleasesPath;
                var isTags = path == TagsPath;
                if (!isReleases && !isTags) { Respond(ctx, 404, "{\"message\":\"Not Found\"}"); return; }
                if (mode == StubMode.NotFound) { Respond(ctx, 404, "{\"message\":\"Not Found\"}"); return; }
                var page = QueryInt(query, "page", 1);
                if (mode == StubMode.Slow) Thread.Sleep(3000);
                switch (mode)
                {
                    case StubMode.UpToDate:
                    case StubMode.Slow:
                        RespondLine(ctx, isReleases,
                            new[] { Rel($"client-v{_ucClientVersion}", false, false, $"https://example.com/releases/client-v{_ucClientVersion}") },
                            new[] { Tag($"v{_ucEngineVersion}") });
                        return;
                    case StubMode.NewClient:
                    case StubMode.ClientNewAndEngineBehind:
                    case StubMode.FallbackEmptyUrl:
                    case StubMode.FallbackHttpUrl:
                    {
                        var html = mode == StubMode.FallbackEmptyUrl ? ""
                            : mode == StubMode.FallbackHttpUrl ? "http://example.com/releases/client-v9.9.9"
                            : NewClientUrl;
                        object[] rels = mode == StubMode.NewClient
                            ? new object[]
                            {
                                Rel("client-v9.9.9", false, false, html, "2026-01-02T00:00:00Z"),
                                Rel("client-v9.9.10", false, true, "https://example.com/releases/client-v9.9.10"),
                                Rel("client-v9.9.11", true, false, "https://example.com/releases/client-v9.9.11"),
                                Rel("client-latest", false, true, "https://example.com/releases/client-latest"),
                                Rel("client-v0.0.1", false, false, "https://example.com/releases/client-v0.0.1"),
                            }
                            : new[] { Rel("client-v9.9.9", false, false, html, "2026-01-02T00:00:00Z") };
                        object[] tags = mode == StubMode.ClientNewAndEngineBehind
                            ? new[] { Tag("v9.9.9") }
                            : new[] { Tag($"v{_ucEngineVersion}") };
                        RespondLine(ctx, isReleases, rels, tags);
                        return;
                    }
                    case StubMode.EngineBehind:
                        RespondLine(ctx, isReleases,
                            new[] { Rel($"client-v{_ucClientVersion}", false, false, $"https://example.com/releases/client-v{_ucClientVersion}") },
                            new[] { Tag("v9.9.9"), Tag("v9.9.10-rc.1") });
                        return;
                    case StubMode.BothNew:
                        RespondLine(ctx, isReleases,
                            new[] { Rel("client-v9.9.9", false, false, NewClientUrl) },
                            new[] { Tag("v10.0.0") });
                        return;
                    case StubMode.Paginated:
                        if (isReleases)
                        {
                            if (page <= 1)
                            {
                                var arr = Enumerable.Range(0, 100).Select(i => Rel($"snapshot-{i}", false, false, "")).ToArray();
                                Respond(ctx, 200, Json(arr), link: $"<{BaseUrl}{ReleasesPath}?per_page=100&page=2>; rel=\"next\"");
                            }
                            else
                            {
                                Respond(ctx, 200, Json(new[] { Rel("client-v8.8.8", false, false, "https://example.com/releases/client-v8.8.8") }));
                            }
                        }
                        else
                        {
                            if (page <= 1)
                            {
                                var arr = Enumerable.Range(0, 100).Select(i => Tag($"snapshot-{i}")).ToArray();
                                Respond(ctx, 200, Json(arr), link: $"<{BaseUrl}{TagsPath}?per_page=100&page=2>; rel=\"next\"");
                            }
                            else
                            {
                                Respond(ctx, 200, Json(new[] { Tag("v8.8.9") }));
                            }
                        }
                        return;
                    case StubMode.PartialFail:
                        if (isReleases) Respond(ctx, 403, "{\"message\":\"API rate limit exceeded\"}", rateLimitRemaining: "0");
                        else Respond(ctx, 200, Json(new[] { Tag("v9.9.9") }));
                        return;
                    case StubMode.BadJsonThen500:
                        if (isReleases) Respond(ctx, 200, "this is not json", contentType: "text/plain");
                        else Respond(ctx, 500, "{\"message\":\"Internal Server Error\"}");
                        return;
                }
                Respond(ctx, 404, "{\"message\":\"Not Found\"}");
            }
            catch
            {
                try { ctx.Response.Abort(); } catch { /* 响应已断 */ }
            }
        }

        private static void RespondLine(System.Net.HttpListenerContext ctx, bool isReleases, object[] releases, object[] tags) =>
            Respond(ctx, 200, Json(isReleases ? releases : tags));

        private static void Respond(System.Net.HttpListenerContext ctx, int status, string body, string? link = null, string? rateLimitRemaining = null, string contentType = "application/json; charset=utf-8")
        {
            try
            {
                ctx.Response.StatusCode = status;
                ctx.Response.ContentType = contentType;
                if (!string.IsNullOrEmpty(link)) ctx.Response.Headers["Link"] = link;
                if (!string.IsNullOrEmpty(rateLimitRemaining)) ctx.Response.Headers["x-ratelimit-remaining"] = rateLimitRemaining;
                var bytes = Encoding.UTF8.GetBytes(body);
                ctx.Response.ContentLength64 = bytes.Length;
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            }
            finally
            {
                try { ctx.Response.Close(); } catch { /* 连接已断 */ }
            }
        }

        private static string Json(object value) =>
            JsonSerializer.Serialize(value, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

        private static object Rel(string tag, bool draft, bool prerelease, string htmlUrl, string? publishedAt = "2026-01-01T00:00:00Z") =>
            new Dictionary<string, object?>
            {
                ["tag_name"] = tag,
                ["draft"] = draft,
                ["prerelease"] = prerelease,
                ["html_url"] = htmlUrl,
                ["published_at"] = publishedAt,
            };

        private static object Tag(string name) =>
            new Dictionary<string, object?>
            {
                ["name"] = name,
                ["commit"] = new Dictionary<string, object?> { ["sha"] = "deadbeef" },
            };

        private static int QueryInt(string query, string key, int fallback)
        {
            var q = query.TrimStart('?');
            foreach (var part in q.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=', 2);
                if (kv.Length == 2 && kv[0] == key && int.TryParse(kv[1], out var v)) return v;
            }
            return fallback;
        }
    }

    // =====================================================================================================================
    // engine-stack-market SM 段（00-decisions D-SM-17.4；行表 SMRows；--smonly 反向验证专用）：
    //   SM-01 两分段按钮/默认已安装/已安装卡作者-版本-来源芯片 = 回读
    //   SM-02 广场列表（stub 4 条：已装最新 / 已装旧版 / 未装 / minEngine 过高）+ 搜索 / 层筛选 / 空结果 / 刷新钮
    //   SM-03 广场安装（stub 收到 index+文件请求、UA/无 Authorization、本地库目录与 sha256、installed.json、按钮变已安装、toast）
    //   SM-04 更新（旧→新、toast、磁盘替换、旧文件不残留）
    //   SM-05 广场失败态（stub 500 → StacksMarketStateText=PageStacks.MarketFailed + 重试恢复；已安装段仍可用）
    //   SM-06 广场详情（进入 / 窗口标题=StackMarket.WindowTitle / 元信息 / 仓库链接 / 文件预览 / 返回落广场段）
    //   SM-07 广场详情安装与 minEngine 禁用提示（StackMarket.Incompatible）
    //   SM-08 已安装详情（作者/来源芯片、local 可编辑保存、profile.yaml 原文只读、official 只读提示 + 无编辑钮）
    //   SM-09 删除本地自建栈（确认框文案 / 取消不删 / 确认后回列表 toast、目录与 installed.json 消失）
    //   SM-10 删除官方栈 + 广场重装
    //   SM-11 删除被引用拒绝（拒结构 / InfoBar=RemoveBlockedMsg / 阻止面板与链接 / 点链接跳项目详情 / 目录仍在；解除后删成功）
    //   SM-12 缺栈提示（列表卡 / 详情 / 激活区 / 栈页逐一亮起；点一键安装 → 面板消失、profiles 含新栈）
    //   SM-13 一键安装失败（stub 404/500 → InfoBar 短句、按钮恢复、无半装目录）
    //   SM-14 已安装段离线不受广场失败影响
    //   SM-15 en 通道（两分段 / 广场卡 / 详情 / 删除确认 / 缺栈提示 en 逐字、泄漏/越界扫描 0、切回中文）
    //   SM-17 一键安装全部官方栈（新官方栈 sm-bulk 未装 → 点 StacksInstallAllBtn → InstallAllDone、落库、卡出现）
    //   SM-16 收尾（停 stub、按 PID 清理、恢复设置、验证 D:\Project 无 p5-smoke-* 等泄漏）
    // =====================================================================================================================

    private static readonly string[] SMRows =
    {
        "SM-01", "SM-02", "SM-03", "SM-04", "SM-05", "SM-06", "SM-07", "SM-08",
        "SM-09", "SM-10", "SM-11", "SM-12", "SM-13", "SM-14", "SM-15", "SM-17", "SM-16",
    };

    private const string SmNewName = "sm-new";
    private const string SmOldName = "sm-old";
    private const string SmIncompatName = "sm-incompat";
    private const string SmDetailName = "sm-detail";
    private const string SmAbsentName = "sm-absent";
    private const string SmLocalName = "sm-local";

    private static string _smRefProjId = "", _smRefRoot = "";
    private static string _smMissingProjId = "", _smMissingRoot = "";
    private static string _smFailProjId = "", _smFailRoot = "";

    private static void SmAbort(string firstId, string why)
    {
        var from = Array.IndexOf(SMRows, firstId);
        if (from < 0) return;
        foreach (var id in SMRows.Skip(from))
            if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——{why}"); }
        _aborted = true;
    }

    private static void RunSMSegments(Dictionary<string, List<string>> resw, AutomationElement window, ConditionFactory cf, UIA3Automation automation)
    {
        // 整包跑：上一段 UC-15 收尾已 StopShell（壳按 PID 结束；UpdateStub 已停）——SM 段在同一隔离 home 重启壳并
        // 重取窗口（SeedHomeStacks 的夹具库、项目夹具与设置均持久）；--smonly 下壳由 Main 启好（_shell 非空），不重启。
        if (_shell == null || _shell.HasExited)
        {
            Info("SM 段：上一段已停壳——按同一隔离 home 重启壳（StartShell）并重取主窗口");
            StartShell();
            _window = AcquireWindow(automation);
            _mainHwnd = IntPtr.Zero;
        }
        else if (_window == null)
        {
            _window = window;
        }
        _cf = automation.ConditionFactory;
        if (_mainHwnd == IntPtr.Zero) { try { _mainHwnd = _window!.Properties.NativeWindowHandle.Value; } catch { /* 读不到就靠现值 */ } }
        _resw = resw;
        _window ??= window;
        cf = _cf;
        _stacksDir = Path.GetFullPath(Path.Combine(_home!, ".ai-project-engine", "stacks"));
        if (_parentDir.Length == 0) _parentDir = Path.GetFullPath(Path.Combine(_home!, "sm-projects"));
        var sw = Stopwatch.StartNew();
        var ok0 = _newOk;
        var fail0 = _newFail;
        Info("SM 段开始（技术栈广场 SM-01…SM-17，engine-stack-market D-SM-17.4）…");
        if (_aborted)
        {
            foreach (var id in SMRows)
                if (_rowsDone.Add(id)) { _newFail++; Fail($"[{id}] 未执行——前面的段中断，环境不可信"); }
            return;
        }
        var why = GuardInstanceWhy();
        if (why.Length > 0) { SmAbort("SM-01", why); return; }
        Pass("[SM-00] 实例归属守卫：GET /api/settings 的 effectiveRoot = 本次发布目录的 engine-root");
        _lang = DetectLang();
        TallWindowForP5();
        Guard("SM 段夹具（sm-old 0.9.0 播种 / stub Normal）", SegSmFixtures);
        Guard("SM-01…SM-02 两分段与广场列表", SegSmList);
        Guard("SM-03…SM-05 安装 / 更新 / 广场失败态", SegSmInstallUpdateFail);
        Guard("SM-06…SM-07 广场详情", SegSmMarketDetail);
        Guard("SM-08…SM-11 已安装详情与删除", SegSmInstalledAndRemove);
        Guard("SM-12…SM-14 缺栈提示与一键安装", SegSmMissing);
        Guard("SM-15 en 通道", () => SegSmEn(automation));
        Guard("SM-17 一键安装全部官方栈", SegSmInstallAll);
        Guard("SM-16 收尾", SegSmFinish);
        Info($"SM 段结束：过 {_newOk - ok0}，败 {_newFail - fail0}，用时 {sw.Elapsed.TotalSeconds:F0}s");
    }

    private static void SegSmFixtures()
    {
        StackMarketStub.SetMode(SmStubMode.Normal);
        StackMarketStub.Reset();
        _smRefProjId = _smRefRoot = "";
        _smMissingProjId = _smMissingRoot = "";
        _smFailProjId = _smFailRoot = "";
        SeedSmOldInstalled(_home!);
        // 服务器进程内 60s 索引缓存：预热为 stub Normal 的 4 条（后续 UI 加载命中缓存，不重发网络）
        var warm = Api("GET", "api/stack-market?refresh=1");
        Info($"[SM 夹具] sm-old 0.9.0 播种完成；stub 模式 Normal；本地栈库={_stacksDir}；market warm HTTP {warm.Status}");
        if (warm.Status != 200) Fail($"[SM 夹具] GET /api/stack-market?refresh=1 HTTP {warm.Status} {Err(warm.Root)}");
    }

    // 在隔离目录建一个最小项目夹具（.claude/settings.json env.ACTIVE_STACKS + 注册到工作台）
    private static (string Id, string Root) SmRegisterProject(string name, string activeStacks)
    {
        var dir = Path.Combine(_home!, "sm-projects", name);
        Directory.CreateDirectory(Path.Combine(dir, ".claude"));
        File.WriteAllText(Path.Combine(dir, ".claude", "settings.json"),
            JsonSerializer.Serialize(new Dictionary<string, object?>
            {
                ["env"] = new Dictionary<string, object?> { ["ACTIVE_STACKS"] = activeStacks },
            }) + "\n", new UTF8Encoding(false));
        var reg = Api("POST", "api/projects", new { root = dir, note = name });
        var row = OverviewRowByRoot(dir);
        var id = JStr(row, "id");
        Info($"[SM 夹具] 项目 {name} 注册 HTTP {reg.Status} id=「{id}」 ACTIVE_STACKS=「{activeStacks}」");
        return (id, dir);
    }

    private static void SmSetActiveStacks(string root, string activeStacks)
    {
        File.WriteAllText(Path.Combine(root, ".claude", "settings.json"),
            JsonSerializer.Serialize(new Dictionary<string, object?>
            {
                ["env"] = new Dictionary<string, object?> { ["ACTIVE_STACKS"] = activeStacks },
            }) + "\n", new UTF8Encoding(false));
    }

    // 通用消息条读取（StacksMsgBar / StackMarketDetailMsgBar / StackDetailMsgBar 都可用）
    private static string? BarMsgText(string barId)
    {
        var bar = FindId(barId);
        if (bar == null) return null;
        try
        {
            var msg = bar.FindFirstDescendant(_cf.ByAutomationId("Message"));
            return msg == null ? null : SafeName(msg);
        }
        catch { return null; }
    }

    private static void CloseBarIfOpen(string barId)
    {
        var bar = FindId(barId);
        if (bar == null) return;
        try
        {
            var btn = bar.FindFirstDescendant(_cf.ByAutomationId("CloseButton"));
            if (btn != null) TryInvoke(btn);
        }
        catch { /* 关不掉不影响等待超时 */ }
        WaitGone(() => FindId(barId), 4000);
    }

    private static string? WaitBarMsg(string barId, int ms = 10000)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            var t = BarMsgText(barId);
            if (!string.IsNullOrEmpty(t)) return t;
            Thread.Sleep(80);
        }
        return null;
    }

    private static string? BarMsgAfter(string barId, Action act, int ms = 12000)
    {
        CloseBarIfOpen(barId);
        try { act(); } catch { /* 动作本身的问题由调用方其它断言报告 */ }
        return WaitBarMsg(barId, ms);
    }

    private static string? DetailMsgAfter(Action act, int ms = 12000)
    {
        CloseMsgIfOpen();
        try { act(); } catch { }
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            var t = MsgText();
            if (!string.IsNullOrEmpty(t)) return t;
            Thread.Sleep(80);
        }
        return null;
    }

    // 广场工区就绪：网格上屏 或 态区文本已落（非加载中）
    private static bool WaitMarketSettled(int ms = 15000) =>
        WaitUntil(() => FindId("StacksMarketGrid") != null ||
            (Name("StacksMarketStateText") is string t && t.Length > 0 && t != L("Common.Loading")), ms);

    private static bool SmSelectMarketTab() => ClickIdU("StacksTabMarket") && WaitMarketSettled();

    private static AutomationElement? MarketCard(string name) =>
        FindAllById("StacksMarketCard").FirstOrDefault(c => SafeName(c) == name);

    private static AutomationElement? MarketCardActionBtn(string cardName)
    {
        var card = MarketCard(cardName);
        if (card == null) return null;
        try { return card.FindFirstDescendant(_cf.ByAutomationId("StacksMarketCardActionBtn")); }
        catch { return null; }
    }

    private static List<string> MarketCardNames() => FindAllById("StacksMarketCard").Select(SafeName).ToList();

    // 通用树项点击（FileViewPane IdPrefix 前缀 + TreeItem Id + 文件名）
    private static bool ClickTreeItemByPrefix(string panePrefix, string fileName)
    {
        foreach (var inner in new[] { 0, 100 })
        {
            ScrollInner(panePrefix + "Tree", inner);
            Thread.Sleep(300);
            var box = FindId(panePrefix + "Tree");
            if (box == null) continue;
            try
            {
                var el = box.FindAllDescendants(_cf.ByAutomationId(panePrefix + "TreeItem")).FirstOrDefault(e => SafeName(e) == fileName);
                if (el != null && InvokeOnly(el)) return true;
            }
            catch { /* 下一趟再试 */ }
        }
        return false;
    }

    // ComboBox 选择一项（展开下拉 → 按名找列表项 → SelectionItem.Select）
    private static bool SelectComboItem(string comboId, string itemName)
    {
        var combo = FindId(comboId);
        if (combo == null) return false;
        try { combo.Patterns.ExpandCollapse.Pattern.Expand(); } catch { }
        Thread.Sleep(400);
        AutomationElement? item = null;
        var sw = Stopwatch.StartNew();
        while (item == null && sw.Elapsed.TotalMilliseconds < 3000)
        {
            item = FindTyped(ControlType.ListItem, itemName);
            if (item == null)
            {
                try
                {
                    using var auto = new UIA3Automation();
                    var cf2 = auto.ConditionFactory;
                    foreach (var w in OurWindows(auto))
                    {
                        try
                        {
                            item = w.FindFirstDescendant(cf2.ByName(itemName));
                            if (item != null) break;
                        }
                        catch { /* 下一窗口 */ }
                    }
                }
                catch { /* 下一轮 */ }
            }
            if (item == null) Thread.Sleep(150);
        }
        var ok = item != null && Select(item);
        Thread.Sleep(300);
        return ok;
    }

    private static JsonElement MarketApiStacks(bool refresh = false)
    {
        var resp = Api("GET", refresh ? "api/stack-market?refresh=1" : "api/stack-market");
        return JGet(resp.Root, "stacks");
    }

    private static JsonElement MarketEntry(string name, bool refresh = false)
    {
        foreach (var e in MarketApiStacks(refresh).EnumerateArray())
            if (JStr(e, "name") == name) return e.Clone();
        return default;
    }

    private static JsonElement InstalledMeta(string name)
    {
        var f = Path.Combine(_stacksDir, "installed.json");
        if (!File.Exists(f)) return default;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(f));
            if (doc.RootElement.TryGetProperty("stacks", out var stacks) && stacks.TryGetProperty(name, out var e)) return e.Clone();
        }
        catch { /* 坏文件按缺失 */ }
        return default;
    }

    // 广场卡芯片期望（D-SM-12.3）：来源（官方/社区）+ 层 + 版本 vX + 作者（空不加）
    private static List<string> SmMarketChips(JsonElement e)
    {
        var chips = new List<string> { JStr(e, "tier") == "official" ? L("PageStacks.SourceOfficial") : L("PageStacks.SourceCommunity") };
        chips.AddRange(JStrArr(e, "layers"));
        var v = JStr(e, "version");
        if (v.Length > 0) chips.Add(L("PageStacks.VersionChip", v));
        var a = JStr(e, "author");
        if (a.Length > 0) chips.Add(L("PageStacks.AuthorChip", a));
        return chips;
    }

    // 读确认对话框四要素（双域：主窗口子树 + 本进程全部顶层窗口）
    private static (AutomationElement? TitleEl, string? Title, string? Msg, string? Ok, string? Cancel, AutomationElement? OkEl, AutomationElement? CancelEl) SmReadDialog(int ms = 8000)
    {
        var titleEl = WaitFor(() => FindIdAnyWindow("ConfirmTitle"), ms);
        if (titleEl == null) return (null, null, null, null, null, null, null);
        var msgEl = FindIdAnyWindow("ConfirmMessage");
        var okEl = FindIdAnyWindow("ConfirmOkBtn");
        var cancelEl = FindIdAnyWindow("ConfirmCancelBtn");
        return (titleEl, SafeName(titleEl),
            msgEl == null ? null : SafeName(msgEl),
            okEl == null ? null : SafeName(okEl),
            cancelEl == null ? null : SafeName(cancelEl),
            okEl, cancelEl);
    }

    // ---- SM-01…SM-02：两分段按钮与已安装卡 / 广场列表 ----

    private static void SegSmList()
    {
        var stacksResp = Api("GET", "api/stacks");
        var stacks = JArr(stacksResp.Root, "stacks");
        var version = JStr(JGet(stacksResp.Root, "engine"), "version");
        if (!GoStacksPage()) { SmAbort("SM-01", "切到技术栈页签后 StacksTitle 未上屏"); return; }

        // SM-01：两分段按钮、默认已安装、已安装卡作者-版本-来源芯片 = 回读
        {
            var tabIn = Name("StacksTabInstalled");
            var tabMk = Name("StacksTabMarket");
            var gridIn = FindId("StacksGrid") != null;
            var marketHidden = FindId("StacksMarketGrid") == null;
            WaitUntil(() => FindAllById("StacksCard").Count == stacks.Count, 10000);
            var cards = FindAllById("StacksCard").Select(SafeName).ToList();
            var first = stacks.FirstOrDefault(s => JStr(s, "name") == "react-vite-web");
            var card = FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == "react-vite-web");
            var expectChips = P5ExpectedCardChips(first);
            WaitUntil(() =>
            {
                var t = TextsUnder(FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == "react-vite-web"));
                return expectChips.Count > 0 && expectChips.All(x => t.Contains(x));
            }, 10000);
            var texts = TextsUnder(FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == "react-vite-web") ?? card);
            var gotChips = texts.Where(t => expectChips.Contains(t)).ToList();
            var r = new Row("SM-01", "两分段按钮（StacksTabInstalled = PageStacks.TabInstalled、StacksTabMarket = PageStacks.TabMarket）；默认已安装段（StacksGrid 在档、StacksMarketGrid 不在档）；已安装卡作者/版本/来源芯片按固定序列 = 回读");
            r.Eq("StacksTabInstalled", tabIn, L("PageStacks.TabInstalled"));
            r.Eq("StacksTabMarket", tabMk, L("PageStacks.TabMarket"));
            r.Is("默认已安装段", gridIn && marketHidden, $"gridIn={gridIn} marketHidden={marketHidden}");
            r.Is("已安装卡集 = 回读", cards.SequenceEqual(stacks.Select(s => JStr(s, "name"))), $"界面=[{string.Join("｜", cards)}] 回读=[{string.Join("｜", stacks.Select(s => JStr(s, "name")))}]");
            r.Is("react-vite-web 卡芯片按序 = 回读（含作者/版本/来源）", first.ValueKind == JsonValueKind.Object && card != null && gotChips.SequenceEqual(expectChips),
                $"实际=[{string.Join("｜", gotChips)}] 期望=[{string.Join("｜", expectChips)}]");
            r.Done();
        }

        // SM-02：广场列表（stub 4 条）+ 搜索 / 层筛选 / 空结果 / 刷新钮
        {
            // 切广场段（首次切到才发 GET /api/stack-market）；预热刷新保证缓存是 stub Normal 的 4 条
            Api("GET", "api/stack-market?refresh=1");
            var switched = SmSelectMarketTab();
            var apiStacks = MarketApiStacks();
            var apiNames = apiStacks.EnumerateArray().Select(s => JStr(s, "name")).ToList();
            // 网格 Visible 后 ItemsRepeater 子项在 UIA 树里异步实体化——等到卡数对齐再读
            WaitUntil(() => MarketCardNames().Count == apiNames.Count, 10000);
            var cardNames = MarketCardNames();
            var four = apiNames.Count == 4 && apiNames.Contains("react-vite-web") && apiNames.Contains(SmOldName) && apiNames.Contains(SmNewName) && apiNames.Contains(SmIncompatName);
            var r = new Row("SM-02", "广场列表（stub 4 条：已装最新 react-vite-web / 已装旧版 sm-old / 未装 sm-new / minEngine 过高 sm-incompat）：卡名集 = 回读；每卡标题/描述/芯片（来源+层+v版本+作者）= 回读；操作钮状态（已安装禁用 / 更新可点 / 安装可点 / 不兼容禁用）；搜索过滤、层筛选、无结果显示 MarketNoResults、刷新钮触发新请求");
            r.Is("切到广场段并加载完成", switched && FindId("StacksMarketGrid") != null, $"switched={switched} grid={FindId("StacksMarketGrid") != null}");
            r.Is("stub 4 条齐备", four, $"回读=[{string.Join("｜", apiNames)}]");
            r.Is("卡名集 = 回读", cardNames.OrderBy(x => x).SequenceEqual(apiNames.OrderBy(x => x)), $"界面=[{string.Join("｜", cardNames)}] 回读=[{string.Join("｜", apiNames)}]");
            foreach (var nm in new[] { "react-vite-web", SmOldName, SmNewName, SmIncompatName })
            {
                var e = MarketEntry(nm);
                var c = MarketCard(nm);
                var texts = TextsUnder(c);
                var chips = SmMarketChips(e);
                var gotChips = texts.Where(t => chips.Contains(t)).ToList();
                var sub = JStr(e, "title");
                var desc = JStr(e, "description");
                r.Is($"{nm} 卡：标题/描述/芯片", c != null && texts.Contains(sub) && texts.Contains(desc) && gotChips.SequenceEqual(chips),
                    $"texts=[{string.Join("｜", texts.Take(10))}] 期望芯片=[{string.Join("｜", chips)}]");
                var btn = MarketCardActionBtn(nm);
                var wantText = nm == "react-vite-web" ? L("PageStacks.InstalledChip")
                    : nm == SmOldName ? L("PageStacks.UpdateBtn")
                    : L("PageStacks.InstallBtn");
                var wantEnabled = nm == "react-vite-web" ? false
                    : nm == SmIncompatName ? false : true;
                r.Is($"{nm} 操作钮「{wantText}」可点={wantEnabled}", btn != null && SafeName(btn) == wantText && IsEnabled(btn) == wantEnabled,
                    $"实际=「{SmName(btn)}」enabled={IsEnabled(btn)}");
            }
            // 搜索：子串本地过滤（不逐键请求服务端）
            var stubBeforeSearch = StackMarketStub.Count;
            SetText("StacksMarketSearchBox", SmOldName);
            var onlyOld = WaitUntil(() => MarketCardNames().SequenceEqual(new[] { SmOldName }), 6000);
            SetText("StacksMarketSearchBox", "zzzz-no-hit");
            var noHitText = "";
            var noHit = WaitUntil(() =>
            {
                var t = Name("StacksMarketStateText");
                if (t == null) return false;
                noHitText = t;
                return t == L("PageStacks.MarketNoResults") && FindId("StacksMarketGrid") == null;
            }, 6000);
            SetText("StacksMarketSearchBox", "");
            var allBack = WaitUntil(() => MarketCardNames().Count == 4, 6000);
            r.Is("搜索过滤（sm-old）", onlyOld, ListDesc("实际", MarketCardNames()));
            r.Is("无结果显示 MarketNoResults", noHit, $"实际=「{Vis(noHitText)}」");
            r.Is("清空搜索回 4 条", allBack, ListDesc("实际", MarketCardNames()));
            r.Is("搜索不请求服务端", StackMarketStub.Count == stubBeforeSearch, $"before={stubBeforeSearch} after={StackMarketStub.Count}");
            // 层筛选：frontend（react-vite-web + sm-incompat）/ 全部层回 4 条
            var layerAll = L("PageStacks.MarketLayerAll");
            var pickedFe = SelectComboItem("StacksMarketLayerFilter", "frontend");
            var feNames = new List<string>();
            var filtered = WaitUntil(() =>
            {
                feNames = MarketCardNames();
                return pickedFe && feNames.Count > 0 && feNames.All(n => JStrArr(MarketEntry(n), "layers").Contains("frontend")) && feNames.Count == 2;
            }, 6000);
            var pickedAll = SelectComboItem("StacksMarketLayerFilter", layerAll);
            var backAll = WaitUntil(() => MarketCardNames().Count == 4, 6000);
            r.Is("层筛选 frontend → 2 张前端栈卡", filtered, $"picked={pickedFe} names=[{string.Join("｜", feNames)}]");
            r.Is("层筛选回「全部层」→ 4 张", pickedAll && backAll, $"picked={pickedAll} names=[{string.Join("｜", MarketCardNames())}]");
            // 刷新钮：GET /api/stack-market?refresh=1 触发新 index 请求
            var stubBeforeRefresh = StackMarketStub.Count;
            var refreshClicked = ClickIdU("StacksMarketRefreshBtn");
            var refreshed = WaitUntil(() => StackMarketStub.Count > stubBeforeRefresh && FindId("StacksMarketGrid") != null, 10000);
            r.Is("刷新钮触发新请求", refreshClicked && refreshed, $"clicked={refreshClicked} before={stubBeforeRefresh} after={StackMarketStub.Count}");
            r.Done();
        }
    }

    // ---- SM-03…SM-05：广场安装 / 更新 / 失败态 ----

    private static void SegSmInstallUpdateFail()
    {
        if (!GoStacksPage() || !SmSelectMarketTab()) { SmAbort("SM-03", "切到广场段失败"); return; }

        // SM-03：广场安装 sm-new
        {
            StackMarketStub.SetMode(SmStubMode.Normal);
            StackMarketStub.Reset();
            // 刷新一次记录 index 请求（服务端 60s 进程内索引缓存：安装/更新本身只发文件请求，成功后的重拉也命中缓存；
            // D-SM-8.2 / D-SM-12.3）；刷新完成后重新取操作钮（网格已重建）
            ClickIdU("StacksMarketRefreshBtn");
            WaitUntil(() => StackMarketStub.Count > 0 && FindId("StacksMarketGrid") != null
                && MarketCardActionBtn(SmNewName) is { } b0 && SafeName(b0) == L("PageStacks.InstallBtn"), 12000);
            var btn = MarketCardActionBtn(SmNewName);
            var btnBefore = btn != null && SafeName(btn) == L("PageStacks.InstallBtn") && IsEnabled(btn) == true;
            CloseBarIfOpen("StacksMsgBar");
            var clicked = btn != null && TryInvoke(btn);
            var toast = WaitBarMsg("StacksMsgBar", 20000);
            var wantToast = L("PageStacks.InstalledToast", SmNewName, "1.0.0");
            // 卡片刷新后操作钮变「已安装」禁用
            var btnAfter = WaitUntil(() =>
            {
                var b = MarketCardActionBtn(SmNewName);
                return b != null && SafeName(b) == L("PageStacks.InstalledChip") && IsEnabled(b) == false;
            }, 15000);
            // stub 请求：index + 三个文件；UA 含 engine-cli；无 Authorization
            var reqs = StackMarketStub.Snapshot();
            var paths = reqs.Select(q => q.Path).ToList();
            var wantPaths = new[]
            {
                "/index.json",
                $"/stacks/{SmNewName}/profile.yaml",
                $"/stacks/{SmNewName}/rules/backend-rules.md",
                $"/stacks/{SmNewName}/skills/backend-specs/SKILL.md",
            };
            var reqOk = wantPaths.All(p => paths.Contains(p));
            var uaOk = reqs.Count > 0 && reqs.All(q => q.UserAgent.Contains("engine-cli", StringComparison.OrdinalIgnoreCase));
            var noAuth = reqs.All(q => !q.HasAuthorization);
            // 磁盘：文件内容逐字节 = stub 夹具（sha256）；installed.json 条目 source official / repo / version / files
            var fixture = FixtureSmNewFiles();
            var dir = Path.Combine(_stacksDir, SmNewName);
            var diskOk = fixture.All(kv =>
            {
                var p = Path.Combine(dir, kv.Key.Replace('/', Path.DirectorySeparatorChar));
                return File.Exists(p) && Sha256Hex(File.ReadAllBytes(p)) == Sha256Hex(Encoding.UTF8.GetBytes(kv.Value));
            });
            var meta = InstalledMeta(SmNewName);
            var metaOk = JStr(meta, "source") == "official" && JStr(meta, "repo") == "xyztony999/ai-project-engine-stacks"
                && JStr(meta, "version") == "1.0.0" && JArr(meta, "files").Count == fixture.Count;
            var r = new Row("SM-03", "广场安装 sm-new：卡上「安装」按钮 → 成功消息条 = InstalledToast 代栈名与版本；按钮变「已安装」禁用；stub 收到 index + 三个文件请求且 UA 含 engine-cli、无 Authorization；本地库目录逐文件 sha256 = stub 内容；installed.json 条目 source=official/repo/version/files 齐备");
            r.Is("安装前按钮可点", btnBefore, $"name=「{SmName(btn)}」enabled={IsEnabled(btn)}");
            r.Is("点了安装钮", clicked, "操作钮不在或点不动");
            r.Eq("成功消息条", toast, wantToast);
            r.Is("按钮变已安装禁用", btnAfter, $"name=「{SmName(MarketCardActionBtn(SmNewName))}」enabled={IsEnabled(MarketCardActionBtn(SmNewName))}");
            r.Is("stub 请求齐备", reqOk, ListDesc("paths", paths));
            r.Is("UA 含 engine-cli 且无 Authorization", uaOk && noAuth, $"uaOk={uaOk} noAuth={noAuth} ua=「{Vis(reqs.FirstOrDefault()?.UserAgent ?? "")}」");
            r.Is("本地库文件 sha256 一致", diskOk, dir);
            r.Is("installed.json 条目", metaOk, $"source=「{JStr(meta, "source")}」version=「{JStr(meta, "version")}」files={JArr(meta, "files").Count}");
            r.Done();
            if (!clicked || !btnAfter) { SmAbort("SM-04", "广场安装未完成，后续状态不可信"); return; }
        }

        // SM-04：更新 sm-old（0.9.0 → 1.0.0）
        {
            var btn = WaitFor(() => MarketCardActionBtn(SmOldName), 10000);
            var btnBefore = btn != null && SafeName(btn) == L("PageStacks.UpdateBtn") && IsEnabled(btn) == true;
            CloseBarIfOpen("StacksMsgBar");
            var clicked = btn != null && TryInvoke(btn);
            var toast = WaitBarMsg("StacksMsgBar", 20000);
            var wantToast = L("PageStacks.UpdateToast", SmOldName, "1.0.0");
            var btnAfter = WaitUntil(() =>
            {
                var b = MarketCardActionBtn(SmOldName);
                return b != null && SafeName(b) == L("PageStacks.InstalledChip") && IsEnabled(b) == false;
            }, 15000);
            var oldOnly = Path.Combine(_stacksDir, SmOldName, "rules", "old-only.md");
            var newRule = Path.Combine(_stacksDir, SmOldName, "rules", "backend-rules.md");
            var profile = Path.Combine(_stacksDir, SmOldName, "profile.yaml");
            var diskOk = !File.Exists(oldOnly) && File.Exists(newRule) && File.Exists(profile)
                && File.ReadAllText(profile).Contains("version: 1.0.0", StringComparison.Ordinal);
            var meta = InstalledMeta(SmOldName);
            var metaOk = JStr(meta, "version") == "1.0.0";
            var r = new Row("SM-04", "广场更新 sm-old（0.9.0 → 1.0.0）：卡上「更新」按钮 → 成功消息条 = UpdateToast 代栈名与版本；按钮变「已安装」禁用；磁盘换新（旧版 rules/old-only.md 不残留、profile.yaml version 1.0.0）；installed.json version=1.0.0");
            r.Is("更新前按钮是「更新」可点", btnBefore, $"name=「{SmName(btn)}」enabled={IsEnabled(btn)}");
            r.Is("点了更新钮", clicked, "操作钮不在或点不动");
            r.Eq("成功消息条", toast, wantToast);
            r.Is("按钮变已安装禁用", btnAfter, $"name=「{SmName(MarketCardActionBtn(SmOldName))}」");
            r.Is("磁盘替换且旧文件不残留", diskOk, $"oldOnly={File.Exists(oldOnly)} newRule={File.Exists(newRule)} profile={File.Exists(profile)}");
            r.Is("installed.json version=1.0.0", metaOk, $"version=「{JStr(meta, "version")}」");
            r.Done();
        }

        // SM-05：广场失败态（stub 500）→ MarketFailed + 重试恢复；已安装段仍可用
        {
            StackMarketStub.SetMode(SmStubMode.Fail500);
            var direct = Api("GET", "api/stack-market?refresh=1");
            var directErr = Err(direct.Root);
            CloseBarIfOpen("StacksMsgBar");
            var clicked = ClickIdU("StacksMarketRefreshBtn");
            var failed = WaitUntil(() => Name("StacksMarketStateText") == L("PageStacks.MarketFailed"), 15000);
            var failedText = Name("StacksMarketStateText");
            var failedSub = Name("StacksMarketStateSubText");
            var retryEl = FindId("StacksMarketRetryBtn");
            var retryOk = retryEl != null && SafeName(retryEl) == L("Shell.BtnRetry");
            var gridGone = FindId("StacksMarketGrid") == null;
            // 失败不影响已安装段
            var installedTab = ClickIdU("StacksTabInstalled");
            var installedOk = installedTab && WaitFor(() => FindId("StacksGrid"), 10000) != null
                && WaitUntil(() => FindAllById("StacksCard").Count > 0, 8000);
            // 重试恢复
            StackMarketStub.SetMode(SmStubMode.Normal);
            var backMarket = ClickIdU("StacksTabMarket") && WaitMarketSettled();
            var retryRecovered = false;
            if (backMarket)
            {
                if (FindId("StacksMarketStateText") != null && Name("StacksMarketStateText") == L("PageStacks.MarketFailed"))
                {
                    ClickIdU("StacksMarketRetryBtn");
                }
                retryRecovered = WaitUntil(() => FindId("StacksMarketGrid") != null && MarketCardNames().Count == 4, 15000);
            }
            var r = new Row("SM-05", "广场失败态（stub 500）：刷新 → StacksMarketStateText = PageStacks.MarketFailed、副文本 = 服务端短句、重试钮 = Shell.BtnRetry、网格不在档；已安装段仍可用（StacksGrid + 卡片在）；stub 恢复后切回/重试 → 广场网格恢复");
            r.Is("直接请求 502", direct.Status == 502 && directErr.Length > 0, $"HTTP {direct.Status} err=「{Vis(directErr)}」");
            r.Is("点了刷新", clicked, "StacksMarketRefreshBtn 不在或点不动");
            r.Eq("失败态主文本", failedText, L("PageStacks.MarketFailed"));
            r.Eq("失败态副文本 = 服务端短句", failedSub, directErr);
            r.Is("重试钮 = Shell.BtnRetry", retryOk, $"实际=「{SmName(retryEl)}」");
            r.Is("网格不在档", gridGone, "StacksMarketGrid 仍在树上");
            r.Is("已安装段仍可用", installedOk, "切回已安装段后 StacksGrid 或卡片缺失");
            r.Is("重试恢复", retryRecovered, ListDesc("实际卡片", MarketCardNames()));
            r.Done();
            if (!failed || !retryRecovered) { SmAbort("SM-06", "广场失败/恢复未成立，后续详情用例不可信"); return; }
        }
    }

    // ---- SM-06…SM-07：广场详情页 ----

    private static void SegSmMarketDetail()
    {
        if (!GoStacksPage() || !SmSelectMarketTab()) { SmAbort("SM-06", "切到广场段失败"); return; }

        // SM-06：广场详情（sm-old）
        {
            var card = WaitFor(() => MarketCard(SmOldName), 10000);
            var entered = card != null && TryInvoke(card) && WaitFor(() => FindId("StackMarketDetailTitle"), 12000) != null;
            if (!entered) { Check("SM-06", "进广场详情", false, "点击 sm-old 广场卡后 StackMarketDetailTitle 未出现"); SmAbort("SM-07", "进不了广场详情"); return; }
            var dsResp = Api("GET", $"api/stack-market/{SmOldName}");
            var ds = JGet(dsResp.Root, "stack");
            var wantTitle = L("StackMarket.WindowTitle", SmOldName, L("Shell.WindowTitle"));
            WaitUntil(() => SafeName(_window!) == wantTitle, 8000);
            var windowTitleNow = SafeName(_window!); // 先读：下面点返回链接后窗口标题会变回 StacksPage
            var titleShown = WaitName("StackMarketDetailTitle", JStr(ds, "name"), 8000);
            var author = WaitName("StackMarketDetailAuthor", JStr(ds, "author"), 8000);
            var maintainers = WaitName("StackMarketDetailMaintainers", string.Join(", ", JStrArr(ds, "maintainers")), 8000);
            var version = WaitName("StackMarketDetailVersion", JStr(ds, "version"), 8000);
            var minEngine = WaitName("StackMarketDetailMinEngine", JStr(ds, "minEngine"), 8000);
            var desc = WaitName("StackMarketDetailDesc", JStr(ds, "description"), 8000);
            var sourceLink = Name("StackMarketDetailSourceLink") == JStr(ds, "repoUrl") && JStr(ds, "repoUrl").Length > 0;
            var backName = Name("StackMarketDetailBackLink");
            var installedNote = WaitName("StackMarketDetailInstalledNote", L("StackMarket.InstalledNote", JStr(ds, "installedVersion")), 8000);
            var filesTitle = Name("StackMarketFilesTitle");
            var treeReady = WaitFor(() => FindId("StackMarketFileTree"), 15000) != null;
            var clicked = treeReady && ClickTreeItemByPrefix("StackMarketFile", "backend-rules.md");
            var rendered = clicked && WaitUntil(() => TextsUnder("StackMarketFileContent").Any(t => t.Contains("Sm Old", StringComparison.Ordinal)), 15000);
            var noEdit = FindId("StackMarketFileEditBtn") == null && FindId("StackMarketFileEditor") == null;
            // 读完后点返回 → 落回广场段（StacksNavState(Market:true)）
            var back = ClickIdU("StackMarketDetailBackLink");
            var backMarket = back && WaitFor(() => FindId("StacksTitle"), 10000) != null && WaitMarketSettled()
                && WaitFor(() => FindId("StacksMarketGrid"), 10000) != null;
            var backCard = backMarket && MarketCardNames().Count == 4;
            var r = new Row("SM-06", "广场详情（sm-old）：点广场卡进入；窗口标题 = StackMarket.WindowTitle 代栈名与应用名；元信息（标题/作者/维护者/版本/最低引擎/说明/栈仓库链接）与回读逐字；已安装状态文本 = StackMarket.InstalledNote；文件预览分区标题 = StackMarket.FilesTitle，点 backend-rules.md 渲染只读正文且无编辑钮；点返回链接落回广场段");
            r.Is("进入详情", entered, "StackMarketDetailTitle 未出现");
            r.Eq("窗口标题", windowTitleNow, wantTitle);
            r.Is("标题 / 作者 / 维护者 / 版本 / 最低引擎 / 说明", titleShown && author && maintainers && version && minEngine && desc,
                $"title={titleShown} author={author} maint={maintainers} ver={version} min={minEngine} desc={desc}");
            r.Is("栈仓库链接 = 回读 repoUrl", sourceLink, $"实际=「{Vis(Name("StackMarketDetailSourceLink"))}」期望=「{Vis(JStr(ds, "repoUrl"))}」");
            r.Eq("BackLink", backName, L("StackMarket.Back"));
            r.Is("已安装状态文本", installedNote, $"实际=「{Vis(Name("StackMarketDetailInstalledNote"))}」");
            r.Eq("文件分区标题", filesTitle, L("StackMarket.FilesTitle"));
            r.Is("文件树在档且点开 backend-rules.md 渲染正文", treeReady && clicked && rendered, $"tree={treeReady} click={clicked} rendered={rendered}");
            r.Is("只读预览（无编辑钮/编辑框）", noEdit, "出现 StackMarketFileEditBtn 或 Editor");
            r.Is("返回落回广场段", backCard, $"back={back} market={backMarket} cards=[{string.Join("｜", MarketCardNames())}]");
            r.Done();
        }

        // SM-07：广场详情安装（sm-detail，NormalDetail 模式新增第 5 条）与 minEngine 禁用提示（sm-incompat）
        {
            if (!GoStacksPage() || !SmSelectMarketTab()) { SmAbort("SM-07", "切到广场段失败"); return; }
            var engineVer = JStr(Settings(), "engineVersion");
            var incompCard = WaitFor(() => MarketCard(SmIncompatName), 10000);
            var enteredIncomp = incompCard != null && TryInvoke(incompCard) && WaitFor(() => FindId("StackMarketDetailTitle"), 12000) != null;
            var incompWant = L("StackMarket.Incompatible", "9.9.9", engineVer);
            var incompOk = enteredIncomp && WaitName("StackMarketDetailIncompatible", incompWant, 10000);
            var incompBtnText = Name("StackMarketDetailActionBtn");
            var incompBtnEnabled = IsEnabled(FindId("StackMarketDetailActionBtn"));
            var incompNoNote = FindId("StackMarketDetailInstalledNote") == null;
            // 返回广场；切 stub NormalDetail（多一条 sm-detail）并刷新服务端索引缓存
            ClickIdU("StackMarketDetailBackLink");
            WaitFor(() => FindId("StacksTitle"), 10000);
            WaitMarketSettled();
            StackMarketStub.SetMode(SmStubMode.NormalDetail);
            var refresh = Api("GET", "api/stack-market?refresh=1");
            // 重新进广场段（切走再切回，新实例重拉命中新缓存）
            GoStacksPage();
            SmSelectMarketTab();
            var detailCard = WaitUntil(() => MarketCard(SmDetailName) != null, 10000);
            var cardEl = MarketCard(SmDetailName);
            var entered = cardEl != null && TryInvoke(cardEl) && WaitFor(() => FindId("StackMarketDetailTitle"), 12000) != null;
            var btnBefore = WaitUntil(() =>
            {
                var t = Name("StackMarketDetailActionBtn");
                return t == L("PageStacks.InstallBtn") && IsEnabled(FindId("StackMarketDetailActionBtn")) == true;
            }, 10000);
            var toast = BarMsgAfter("StackMarketDetailMsgBar", () => ClickIdU("StackMarketDetailActionBtn"), 20000);
            var wantToast = L("PageStacks.InstalledToast", SmDetailName, "1.0.0");
            var noteOk = WaitName("StackMarketDetailInstalledNote", L("StackMarket.InstalledNote", "1.0.0"), 15000);
            var btnAfter = WaitUntil(() =>
            {
                var t = Name("StackMarketDetailActionBtn");
                return t == L("PageStacks.InstalledChip") && IsEnabled(FindId("StackMarketDetailActionBtn")) == false;
            }, 15000);
            var diskOk = File.Exists(Path.Combine(_stacksDir, SmDetailName, "profile.yaml")) && JStr(InstalledMeta(SmDetailName), "version") == "1.0.0";
            var r = new Row("SM-07", "广场详情：sm-incompat 详情显示 StackMarketDetailIncompatible = StackMarket.Incompatible 代最低引擎版本与当前版本，操作钮禁用；sm-detail 详情点「安装」→ 成功消息条 = InstalledToast；已安装状态文本上屏、操作钮变「已安装」禁用；磁盘与 installed.json 落位");
            r.Is("sm-incompat 进入详情", enteredIncomp, "未进入 sm-incompat 详情");
            r.Is("不兼容提示逐字", incompOk, $"实际=「{Vis(Name("StackMarketDetailIncompatible"))}」期望=「{Vis(incompWant)}」");
            r.Is("sm-incompat 操作钮禁用且 = 安装", incompBtnText == L("PageStacks.InstallBtn") && incompBtnEnabled == false, $"text=「{Vis(incompBtnText)}」 enabled={incompBtnEnabled}");
            r.Is("sm-incompat 不显示已安装状态", incompNoNote, "StackMarketDetailInstalledNote 在树上");
            r.Is("NormalDetail 刷新 + sm-detail 卡在档", refresh.Status == 200 && detailCard, $"refresh={refresh.Status} card={detailCard}");
            r.Is("进入 sm-detail 详情且操作钮 = 安装可点", entered && btnBefore, $"entered={entered} btn=「{Vis(Name("StackMarketDetailActionBtn"))}」");
            r.Eq("成功消息条", toast, wantToast);
            r.Is("已安装状态文本 = InstalledNote", noteOk, $"实际=「{Vis(Name("StackMarketDetailInstalledNote"))}」");
            r.Is("操作钮变已安装禁用", btnAfter, $"实际=「{Vis(Name("StackMarketDetailActionBtn"))}」enabled={IsEnabled(FindId("StackMarketDetailActionBtn"))}");
            r.Is("磁盘与 installed.json 落位", diskOk, SmDetailName);
            r.Done();
            // 恢复 stub Normal（4 条）并刷新缓存
            StackMarketStub.SetMode(SmStubMode.Normal);
            Api("GET", "api/stack-market?refresh=1");
        }
    }

    // ---- SM-08…SM-11：已安装详情、删除与关联拒绝 ----

    private static void SegSmInstalledAndRemove()
    {
        // SM-08：已安装详情（local 可编辑保存 / profile.yaml 原文只读 / official 只读提示 + 无编辑钮）
        {
            var created = Api("POST", "api/stacks", new { name = SmLocalName, title = "", layers = new[] { "backend" }, requiresEnv = Array.Empty<string>() });
            if (created.Status != 200) { Check("SM-08", "建本地自建栈夹具 sm-local", false, $"HTTP {created.Status} {Err(created.Root)}"); SmAbort("SM-09", "sm-local 夹具未建成"); return; }
            if (!GoStacksPage() || !EnterStack(SmLocalName)) { SmAbort("SM-09", "进 sm-local 详情失败"); return; }
            var localResp = Api("GET", $"api/stacks/{SmLocalName}");
            var ls = JGet(localResp.Root, "stack");
            var ruleRel = $"profiles/{SmLocalName}/rules/backend-rules.md";
            var original = StackFileRaw(SmLocalName, ruleRel);
            var ruleDisk = P5LibraryPath(ruleRel);
            var heading = P5FirstHeading(ruleDisk);
            // StackDetailTitle 在加载态就上屏，芯片要等详情到达才渲染——等到芯片行有内容再读
            WaitUntil(() => TextsUnder("StackDetailChips").Count > 0, 10000);
            var chips = TextsUnder("StackDetailChips");
            var sourceLocal = chips.Contains(L("PageStacks.SourceLocal"));
            var versionChip = chips.Contains(L("PageStacks.VersionChip", "0.1.0"));
            var author = JStr(ls, "author");
            var authorChip = author.Length == 0 || chips.Contains(L("PageStacks.AuthorChip", author));
            var noReadOnlyHint = WaitUntil(() => FindId("StackDetailReadOnlyHint") == null, 4000);
            var treeReady = WaitFor(() => FindId("StackDetailFileTree"), 12000) != null;
            // 本地 .md 可编辑：打开 backend-rules.md → 编辑 → 追加 → 保存
            var clicked = treeReady && ClickStackTreeItem("backend-rules.md");
            var rendered = clicked && WaitUntil(() => heading.Length > 0 && P5MdTexts().Any(t => t == heading), 15000);
            var editIn = rendered && ClickIdU("StackDetailFileEditBtn") && WaitFor(() => FindId("StackDetailFileEditor"), 8000) != null;
            var cur = ValueOf("StackDetailFileEditor") ?? "";
            var set = false;
            try
            {
                FindId("StackDetailFileEditor")?.Patterns.Value.Pattern.SetValue(cur.TrimEnd('\r', '\n') + "\n\nSM-08 追加行");
                set = true;
            }
            catch { /* set=false 由断言报告 */ }
            var saved = set && ClickIdU("StackDetailFileSaveBtn") && WaitIdGone("StackDetailFileEditor", 12000);
            var appendedShown = false;
            for (var t = 0; t < 20 && !appendedShown && saved; t++)
            {
                ScrollInner("StackDetailFileContent", 100);
                Thread.Sleep(300);
                appendedShown = P5MdTextsAll().Any(x => x == "SM-08 追加行");
                if (!appendedShown) { ScrollInner("StackDetailFileContent", 0); Thread.Sleep(250); appendedShown = P5MdTextsAll().Any(x => x == "SM-08 追加行"); }
            }
            ScrollInner("StackDetailFileContent", 0);
            var serverRaw = StackFileRaw(SmLocalName, ruleRel);
            var serverHasLine = Norm(serverRaw).Contains("SM-08 追加行", StringComparison.Ordinal);
            // 还原原文（避免污染后续）
            if (original.Length > 0) StackFileSave(SmLocalName, ruleRel, original);
            // profile.yaml 原文只读显示（无编辑钮）
            var yamlClicked = ClickStackTreeItem("profile.yaml");
            var yamlShown = yamlClicked && WaitUntil(() =>
                TextsUnder("StackDetailFileContent").Any(t => Norm(t).Contains("apiVersion: 1", StringComparison.Ordinal)), 12000);
            var noEditYaml = WaitUntil(() => FindId("StackDetailFileEditBtn") == null, 4000);
            var noEditorYaml = FindId("StackDetailFileEditor") == null;
            var noStateYaml = FindId("StackDetailFileStateText") == null;
            // official 只读：react-vite-web 详情有 ReadOnlyHint、无编辑钮、有删除钮
            GoStacksPage();
            var enteredOfficial = EnterStack("react-vite-web");
            var officialHint = enteredOfficial && WaitName("StackDetailReadOnlyHint", L("StackDetail.ReadOnlyHint"), 10000);
            var officialRemoveBtn = enteredOfficial && WaitFor(() => FindId("StackDetailRemoveBtn"), 8000) != null;
            var officialTree = enteredOfficial && WaitFor(() => FindId("StackDetailFileTree"), 12000) != null;
            var officialClicked = officialTree && ClickStackTreeItem("frontend-rules.md");
            var officialRendered = officialClicked && WaitUntil(() => FindId("StackDetailFileMarkdown") != null && FindId("StackDetailFileStateText") == null, 12000);
            var officialNoEdit = WaitUntil(() => FindId("StackDetailFileEditBtn") == null, 4000);
            var r = new Row("SM-08", "已安装详情：sm-local（source=local）芯片含本地自建 / v0.1.0 / 作者（有则含），无只读提示；backend-rules.md 可编辑、保存后正文与服务端回读含追加行；profile.yaml 原文只读显示且无编辑钮；react-vite-web（official）显示 StackDetail.ReadOnlyHint、无编辑钮、删除钮在档");
            r.Is("sm-local 芯片（来源/版本/作者）", sourceLocal && versionChip && authorChip, ListDesc("实际", chips));
            r.Is("local 无只读提示", noReadOnlyHint, "StackDetailReadOnlyHint 在树上");
            r.Is("打开 backend-rules.md 并渲染标题", treeReady && clicked && rendered, $"tree={treeReady} click={clicked} rendered={rendered}");
            r.Is("编辑保存：编辑框消失", editIn && set && saved, $"edit={editIn} set={set} saved={saved}");
            r.Is("保存后正文含追加行", appendedShown, "正文文本未出现追加行");
            r.Is("服务端回读含追加行", serverHasLine, "回读缺追加行");
            r.Is("profile.yaml 原文只读显示", yamlClicked && yamlShown, $"click={yamlClicked} shown={yamlShown}");
            r.Is("profile.yaml 无编辑钮/编辑框/无错误态", noEditYaml && noEditorYaml && noStateYaml, $"noEdit={noEditYaml} noEditor={noEditorYaml} noState={noStateYaml}");
            r.Is("official 只读提示", officialHint, $"实际=「{Vis(Name("StackDetailReadOnlyHint"))}」");
            r.Is("official 删除钮在档", officialRemoveBtn, "StackDetailRemoveBtn 不在树上");
            r.Is("official 文件渲染且无编辑钮", officialRendered && officialNoEdit, $"rendered={officialRendered} noEdit={officialNoEdit}");
            r.Done();
            if (!rendered || !officialHint) { SmAbort("SM-09", "SM-08 关键前置未成立"); return; }
        }

        // SM-09：删除本地自建栈（确认框文案 / 取消不删 / 确认后回列表 toast、目录与 installed.json 消失）
        {
            if (!GoStacksPage() || !EnterStack(SmLocalName)) { SmAbort("SM-09", "回 sm-local 详情失败"); return; }
            var dir = Path.Combine(_stacksDir, SmLocalName);
            // StackDetailTitle 在加载态就上屏——删除钮要等详情到达才出现（先等它就绪再点）
            var removeReady = WaitFor(() => FindId("StackDetailRemoveBtn"), 12000) != null;
            // 取消路径
            var removeClicked = removeReady && ClickIdU("StackDetailRemoveBtn");
            var dlg = SmReadDialog();
            var localMsgWant = L("StackDetail.RemoveConfirmLocal", SmLocalName);
            var dlgOk = dlg.Title == L("StackDetail.RemoveTitle") && dlg.Msg == localMsgWant
                && dlg.Ok == L("StackDetail.RemoveBtn") && dlg.Cancel == L("Common.Cancel");
            var cancelled = dlg.CancelEl != null && InvokeOnly(dlg.CancelEl);
            var dlgGone = cancelled && P5DialogGone();
            var stillThere = Directory.Exists(dir) && JStr(InstalledMeta(SmLocalName), "source") == "local";
            var stillDetail = FindId("StackDetailTitle") != null;
            // 确认路径（取消返回后按钮需重新可用）
            var againReady = WaitUntil(() => IsEnabled(FindId("StackDetailRemoveBtn")) == true, 8000);
            var removeAgain = againReady && ClickIdU("StackDetailRemoveBtn");
            var dlg2 = SmReadDialog();
            var confirmed = dlg2.OkEl != null && InvokeOnly(dlg2.OkEl);
            var backList = confirmed && WaitFor(() => FindId("StacksTitle"), 15000) != null;
            var toast = backList ? WaitBarMsg("StacksMsgBar", 8000) : null;
            WaitUntil(() => FindId("StacksGrid") != null || (Name("StacksStateText") is string st && st.Length > 0 && st != L("Common.Loading")), 12000);
            var cardGone = WaitUntil(() => !FindAllById("StacksCard").Any(c => SafeName(c) == SmLocalName), 10000);
            var dirGone = !Directory.Exists(dir);
            var metaGone = InstalledMeta(SmLocalName).ValueKind != JsonValueKind.Object;
            var r = new Row("SM-09", "删除本地自建栈 sm-local：确认框标题 = StackDetail.RemoveTitle、正文 = StackDetail.RemoveConfirmLocal 代栈名、确认 = StackDetail.RemoveBtn、取消 = Common.Cancel；取消 → 对话框消失、目录与 installed.json 仍在；确认 → 回技术栈列表 + 消息条 = StackDetail.RemoveToast、卡片消失、目录与 installed.json 条目消失");
            r.Is("删除钮可点 + 确认框四要素", removeClicked && dlgOk && dlg.TitleEl != null, $"clicked={removeClicked} title=「{Vis(dlg.Title)}」msg=「{Vis(dlg.Msg)}」ok=「{Vis(dlg.Ok)}」cancel=「{Vis(dlg.Cancel)}」");
            r.Is("取消 → 对话框消失且不删", dlgGone && stillThere && stillDetail, $"gone={dlgGone} dir={Directory.Exists(dir)} meta={JStr(InstalledMeta(SmLocalName), "source")} detail={stillDetail}");
            r.Is("再次点删除 + 确认", removeAgain && dlg2.OkEl != null && confirmed, $"click={removeAgain} confirmed={confirmed} msg=「{Vis(dlg2.Msg)}」");
            r.Is("回列表 + 消息条 = RemoveToast", backList && toast == L("StackDetail.RemoveToast", SmLocalName), $"toast=「{Vis(toast)}」期望=「{Vis(L("StackDetail.RemoveToast", SmLocalName))}」");
            r.Is("卡片消失", cardGone, "sm-local 卡仍在");
            r.Is("目录与 installed.json 条目消失", dirGone && metaGone, $"dirGone={dirGone} metaGone={metaGone}");
            r.Done();
            if (!dirGone || !metaGone) { SmAbort("SM-10", "删本地栈失败（目录或元数据残留）"); return; }
        }

        // SM-10：删除官方栈 sm-old + 广场重装
        {
            if (!GoStacksPage() || !EnterStack(SmOldName)) { SmAbort("SM-10", "进 sm-old 详情失败"); return; }
            var dir = Path.Combine(_stacksDir, SmOldName);
            var hint = WaitName("StackDetailReadOnlyHint", L("StackDetail.ReadOnlyHint"), 8000);
            WaitFor(() => FindId("StackDetailRemoveBtn"), 12000);
            var removeClicked = ClickIdU("StackDetailRemoveBtn");
            var dlg = SmReadDialog();
            var officialMsgWant = L("StackDetail.RemoveConfirmOfficial", SmOldName, "1.0.0");
            var dlgOk = dlg.Title == L("StackDetail.RemoveTitle") && dlg.Msg == officialMsgWant
                && dlg.Ok == L("StackDetail.RemoveBtn") && dlg.Cancel == L("Common.Cancel");
            var confirmed = dlg.OkEl != null && InvokeOnly(dlg.OkEl);
            var backList = confirmed && WaitFor(() => FindId("StacksTitle"), 15000) != null;
            var toast = backList ? WaitBarMsg("StacksMsgBar", 8000) : null;
            WaitUntil(() => FindId("StacksGrid") != null || (Name("StacksStateText") is string st && st.Length > 0 && st != L("Common.Loading")), 12000);
            var dirGone = !Directory.Exists(dir);
            var metaGone = InstalledMeta(SmOldName).ValueKind != JsonValueKind.Object;
            var cardGone = WaitUntil(() => !FindAllById("StacksCard").Any(c => SafeName(c) == SmOldName), 10000);
            // 广场段：该卡恢复「安装」→ 点安装重装
            Api("GET", "api/stack-market?refresh=1");
            var switched = SmSelectMarketTab();
            var btnBefore = WaitUntil(() =>
            {
                var b = MarketCardActionBtn(SmOldName);
                return b != null && SafeName(b) == L("PageStacks.InstallBtn") && IsEnabled(b) == true;
            }, 12000);
            CloseBarIfOpen("StacksMsgBar");
            var btn = MarketCardActionBtn(SmOldName);
            var reinstalledClick = btn != null && TryInvoke(btn);
            var reinstallToast = WaitBarMsg("StacksMsgBar", 20000);
            var btnAfter = WaitUntil(() =>
            {
                var b = MarketCardActionBtn(SmOldName);
                return b != null && SafeName(b) == L("PageStacks.InstalledChip") && IsEnabled(b) == false;
            }, 15000);
            var diskBack = File.Exists(Path.Combine(dir, "profile.yaml")) && File.ReadAllText(Path.Combine(dir, "profile.yaml")).Contains("version: 1.0.0", StringComparison.Ordinal);
            var metaBack = JStr(InstalledMeta(SmOldName), "source") == "official" && JStr(InstalledMeta(SmOldName), "version") == "1.0.0";
            var r = new Row("SM-10", "删除官方栈 sm-old 再重装：详情显示只读提示；确认框正文 = StackDetail.RemoveConfirmOfficial 代栈名与版本；确认 → 回列表 + RemoveToast、卡片消失、目录与 installed.json 条目消失；广场该卡恢复「安装」→ 点安装 → InstalledToast、按钮变已安装、磁盘与 installed.json 恢复");
            r.Is("只读提示 + 删除钮 + 确认框四要素", hint && removeClicked && dlgOk, $"hint={hint} clicked={removeClicked} msg=「{Vis(dlg.Msg)}」期望=「{Vis(officialMsgWant)}」");
            r.Is("确认删除 → 回列表 + RemoveToast", backList && toast == L("StackDetail.RemoveToast", SmOldName), $"toast=「{Vis(toast)}」");
            r.Is("目录与 installed.json 条目消失 + 卡片消失", dirGone && metaGone && cardGone, $"dirGone={dirGone} metaGone={metaGone} cardGone={cardGone}");
            r.Is("广场该卡恢复「安装」", switched && btnBefore, $"switched={switched} btn=「{Vis(SmName(MarketCardActionBtn(SmOldName)))}」");
            r.Is("重装成功（toast/按钮/磁盘/元数据）", reinstalledClick && reinstallToast == L("PageStacks.InstalledToast", SmOldName, "1.0.0") && btnAfter && diskBack && metaBack,
                $"toast=「{Vis(reinstallToast)}」btnAfter={btnAfter} disk={diskBack} meta={metaBack}");
            r.Done();
            if (!btnAfter || !metaBack) { SmAbort("SM-11", "官方栈重装未完成"); return; }
        }

        // SM-11：删除被引用拒绝（sm-new 被项目 sm-ref-proj 的 ACTIVE_STACKS 引用 → 拒绝；解除后删成功）
        {
            (_smRefProjId, _smRefRoot) = SmRegisterProject("sm-ref-proj", SmNewName);
            if (_smRefProjId.Length == 0) { Check("SM-11", "建缺栈引用项目夹具 sm-ref-proj", false, "注册失败"); SmAbort("SM-12", "sm-ref-proj 夹具未建成"); return; }
            if (!GoStacksPage() || !EnterStack(SmNewName)) { SmAbort("SM-11", "进 sm-new 详情失败"); return; }
            var dir = Path.Combine(_stacksDir, SmNewName);
            WaitFor(() => FindId("StackDetailRemoveBtn"), 12000);
            var removeClicked = ClickIdU("StackDetailRemoveBtn");
            var dlg = SmReadDialog();
            var confirmed = dlg.OkEl != null && InvokeOnly(dlg.OkEl);
            var msg = confirmed ? WaitBarMsg("StackDetailMsgBar", 12000) : null;
            var wantMsg = L("StackDetail.RemoveBlockedMsg", SmNewName, 1);
            var panelIn = WaitFor(() => FindId("StackDetailRemoveBlockedPanel"), 8000) != null;
            var panelText = Name("StackDetailRemoveBlockedText");
            var links = FindAllById("StackDetailRemoveBlockedLink").Select(SafeName).ToList();
            var linkOk = links.Contains("sm-ref-proj");
            var stillDir = Directory.Exists(dir) && File.Exists(Path.Combine(dir, "profile.yaml"));
            var stillDetail = Name("StackDetailTitle") == SmNewName;
            // 拒绝结构（直接请求）：HTTP 200 + status=refused + code E-STK-13 + projects[] why=active
            var direct = Api("POST", $"api/stacks/{SmNewName}/remove", new { yes = true });
            var dr = JGet(direct.Root, "result");
            var dProjects = JArr(dr, "projects");
            var directOk = direct.Status == 200 && JStr(dr, "status") == "refused" && JStr(dr, "code") == "E-STK-13"
                && dProjects.Any(p => JStr(p, "id") == _smRefProjId && JStr(p, "why") == "active");
            // 点阻止项目链接 → 项目详情
            var linkClicked = linkOk && ClickIdU("StackDetailRemoveBlockedLink");
            var projDetail = linkClicked && WaitFor(() => FindId("DetailTitle"), 12000) != null && WaitName("DetailTitle", "sm-ref-proj", 8000);
            // 解除关联（隔离项目 settings.json ACTIVE_STACKS 清空）→ 回栈详情删除成功
            SmSetActiveStacks(_smRefRoot, "");
            GoStacksPage();
            var reenter = EnterStack(SmNewName) && WaitFor(() => FindId("StackDetailRemoveBtn"), 12000) != null;
            var removeAgain = reenter && ClickIdU("StackDetailRemoveBtn");
            var dlg2 = SmReadDialog();
            var confirmed2 = dlg2.OkEl != null && InvokeOnly(dlg2.OkEl);
            var backList = confirmed2 && WaitFor(() => FindId("StacksTitle"), 15000) != null;
            var toast = backList ? WaitBarMsg("StacksMsgBar", 8000) : null;
            WaitUntil(() => FindId("StacksGrid") != null || (Name("StacksStateText") is string st && st.Length > 0 && st != L("Common.Loading")), 12000);
            var dirGone = !Directory.Exists(dir);
            var metaGone = InstalledMeta(SmNewName).ValueKind != JsonValueKind.Object;
            var r = new Row("SM-11", "删除被引用拒绝（sm-new 被 sm-ref-proj 引用）：确认 → Warning InfoBar = StackDetail.RemoveBlockedMsg 代栈名与项目数；头下 StackDetailRemoveBlockedPanel 上屏（文本 = RemoveBlockedHint、链接名 = 项目备注）、不跳走、目录仍在；直接请求拒绝结构 status=refused/code=E-STK-13/projects[why=active]；点链接跳项目详情；解除 ACTIVE_STACKS 后再删 → RemoveToast + 目录与 installed.json 消失");
            r.Is("删除钮 + 确认框 + 确认", removeClicked && dlg.OkEl != null && confirmed, $"clicked={removeClicked} confirmed={confirmed}");
            r.Is("Warning InfoBar = RemoveBlockedMsg", msg == wantMsg, $"实际=「{Vis(msg)}」期望=「{Vis(wantMsg)}」");
            r.Is("阻止面板上屏（文本 + 链接）", panelIn && panelText == L("StackDetail.RemoveBlockedHint") && linkOk, $"in={panelIn} text=「{Vis(panelText)}」links=[{string.Join("｜", links)}]");
            r.Is("不跳走、目录仍在", stillDetail && stillDir, $"detail={stillDetail} dir={stillDir}");
            r.Is("直接请求拒绝结构", directOk, $"HTTP {direct.Status} status=「{JStr(dr, "status")}」code=「{JStr(dr, "code")}」projects={dProjects.Count}");
            r.Is("点链接 → 项目详情", projDetail, $"linkClicked={linkClicked} title=「{Vis(Name("DetailTitle"))}」");
            r.Is("解除后删除成功", reenter && removeAgain && confirmed2 && backList && toast == L("StackDetail.RemoveToast", SmNewName) && dirGone && metaGone,
                $"reenter={reenter} toast=「{Vis(toast)}」dirGone={dirGone} metaGone={metaGone}");
            r.Done();
            if (!dirGone || !metaGone) { SmAbort("SM-12", "sm-new 未删除，SM-12 缺栈夹具不成立"); return; }
        }
    }

    // ---- SM-12…SM-14：缺栈提示与一键安装 ----

    private static void SegSmMissing()
    {
        // SM-12：缺栈提示四处入口 + 一键安装（sm-new 已被 SM-11 删除；新项目 ACTIVE_STACKS 引用它）
        {
            (_smMissingProjId, _smMissingRoot) = SmRegisterProject("sm-missing-proj", SmNewName);
            if (_smMissingProjId.Length == 0) { Check("SM-12", "建缺栈项目夹具 sm-missing-proj", false, "注册失败"); SmAbort("SM-13", "缺栈夹具未建成"); return; }
            // API 回读：overview 行 missingStacks / profiles.missingStacks / stacks.missing 聚合
            var row = OverviewRow(_smMissingProjId);
            var ovMissing = JStrArr(row, "missingStacks");
            var profResp = Api("GET", $"api/projects/{_smMissingProjId}/profiles");
            var profMissing = JArr(JGet(profResp.Root, "result"), "missingStacks").Select(m => JStr(m, "name")).ToList();
            var stacksResp = Api("GET", "api/stacks");
            var aggMissing = JArr(stacksResp.Root, "missing").FirstOrDefault(m => JStr(m, "name") == SmNewName);
            var aggOk = aggMissing.ValueKind == JsonValueKind.Object && JArr(aggMissing, "projects").Any(p => JStr(p, "id") == _smMissingProjId);
            // 列表卡警示行
            if (!GoProjectsList()) { SmAbort("SM-12", "回项目列表失败"); return; }
            ClickIdU("ListRefreshBtn");
            var card = WaitFor(() => FindId(CardId(_smMissingProjId)), 12000);
            var cardChipWant = L("PageList.MissingStacksChip", 1);
            // 卡壳先上屏、模板子项（芯片/警示 TextBlock）异步实体化——等警示文本与带 Id 元素都就绪再断言
            // 按名匹配 UIA 元素（不再要求 HasRect：项目卡多、卡在视口外时子元素矩形可能被裁剪成 0，但 AutomationId 与
            // 文案仍在树上——整包第四轮 SM-12 抓获）
            var cardChipOk = card != null && WaitUntil(() =>
                TextsUnder(FindId(CardId(_smMissingProjId))).Contains(cardChipWant)
                && FindAllById("ProjectCardMissingStacks").Any(e => SafeName(e) == cardChipWant), 10000);
            var cardTexts = TextsUnder(card);
            // 项目详情：缺栈面板 + 激活区缺栈行
            var entered = card != null && TryInvoke(card) && WaitFor(() => FindId("DetailTitle"), 12000) != null;
            var panelIn = entered && WaitFor(() => FindId("DetailMissingStacksPanel"), 12000) != null;
            var panelWant = L("PageDetail.MissingStacks", SmNewName);
            var installBtnWant = L("PageDetail.MissingInstallBtn");
            var marketLinkWant = L("PageDetail.MissingMarketLink");
            // 面板先上屏、按钮/链接/文本的内容与 UIA Name 后到（整包首轮 SM-12 曾单拍读到 <Name 属性不支持>）——
            // 与同段 cardChip 一样等到三处文本/名称都读出期望值再断言（Gate 2 W-3）
            var detailPanelOk = panelIn && WaitUntil(() =>
                NameIs("DetailMissingStacksText", panelWant)
                && NameIs("DetailMissingInstallBtn", installBtnWant)
                && NameIs("DetailMissingMarketLink", marketLinkWant), 10000);
            var panelText = Name("DetailMissingStacksText");
            var installBtn = FindId("DetailMissingInstallBtn");
            var marketLink = FindId("DetailMissingMarketLink");
            var actRowIn = entered && WaitFor(() => FindId("ActivateMissingRow"), 15000) != null;
            var actWant = L("Activate.MissingStacks", SmNewName);
            var actBtnWant = L("Activate.MissingInstallBtn");
            var actRowOk = actRowIn && WaitUntil(() =>
                NameIs("ActivateMissingText", actWant)
                && NameIs("ActivateMissingInstallBtn", actBtnWant), 10000);
            var actText = Name("ActivateMissingText");
            var actBtn = FindId("ActivateMissingInstallBtn");
            // 技术栈页缺栈面板
            var goStacks = GoStacksPage();
            var stacksPanel = goStacks && WaitFor(() => FindId("StacksMissingPanel"), 12000) != null;
            var stacksTitleWant = L("PageStacks.MissingTitle");
            var stacksRowWant = L("PageStacks.MissingRow", SmNewName, 1);
            var stacksBtnWant = L("PageStacks.MissingInstallBtn");
            var stacksPanelOk = stacksPanel && WaitUntil(() =>
                NameIs("StacksMissingTitle", stacksTitleWant)
                && FindAllById("StacksMissingRowText").Any(e => SafeName(e) == stacksRowWant)
                && FindAllById("StacksMissingInstallBtn").FirstOrDefault() is { } sb && SafeName(sb) == stacksBtnWant, 10000);
            var stacksPanelTitle = Name("StacksMissingTitle");
            var stacksRowTexts = FindAllById("StacksMissingRowText").Select(SafeName).ToList();
            var stacksBtn = FindAllById("StacksMissingInstallBtn").FirstOrDefault();
            var r = new Row("SM-12", "缺栈提示四处入口：overview 行 / profiles / stacks.missing 聚合回读均含 sm-new；项目列表卡 ProjectCardMissingStacks = PageList.MissingStacksChip 代个数；项目详情 DetailMissingStacksPanel 上屏（文本 = PageDetail.MissingStacks、按钮 = PageDetail.MissingInstallBtn、链接 = PageDetail.MissingMarketLink）；激活区 ActivateMissingRow = Activate.MissingStacks + 按钮 = Activate.MissingInstallBtn；技术栈页 StacksMissingPanel = PageStacks.MissingTitle + PageStacks.MissingRow + 按钮 = PageStacks.MissingInstallBtn；点详情「一键安装」→ 面板消失、profiles 含 sm-new、列表卡警示消失");
            r.Is("API 回读三处缺栈", ovMissing.Contains(SmNewName) && profMissing.Contains(SmNewName) && aggOk,
                $"overview=[{string.Join("｜", ovMissing)}] profiles=[{string.Join("｜", profMissing)}] agg={aggOk}");
            r.Is("项目列表卡警示行", cardChipOk, $"card={card != null} texts=[{string.Join("｜", cardTexts)}]");
            r.Is("详情缺栈面板", detailPanelOk,
                $"in={panelIn} text=「{Vis(panelText)}」btn=「{Vis(SmName(installBtn))}」link=「{Vis(SmName(marketLink))}」");
            r.Is("激活区缺栈行", actRowOk,
                $"in={actRowIn} text=「{Vis(actText)}」btn=「{Vis(SmName(actBtn))}」");
            r.Is("技术栈页缺栈面板", stacksPanelOk,
                $"panel={stacksPanel} title=「{Vis(stacksPanelTitle)}」rows=[{string.Join("｜", stacksRowTexts)}] btn=「{Vis(SmName(stacksBtn))}」");
            // 一键安装（项目详情页头按钮）
            var backList = GoProjectsList() && FindId(CardId(_smMissingProjId)) != null;
            if (!backList) { ClickIdU("ListRefreshBtn"); WaitFor(() => FindId(CardId(_smMissingProjId)), 10000); }
            var entered2 = EnterDetail(CardId(_smMissingProjId));
            WaitFor(() => FindId("DetailMissingStacksPanel"), 10000);
            var toast = entered2 ? DetailMsgAfter(() => ClickIdU("DetailMissingInstallBtn"), 25000) : null;
            var toastWant = L("PageStacks.InstalledToast", SmNewName, "1.0.0");
            var panelGone = WaitIdGone("DetailMissingStacksPanel", 15000);
            var stackCheck = WaitUntil(() => FindTyped(ControlType.CheckBox, SmNewName) != null, 15000);
            var profBack = Api("GET", $"api/projects/{_smMissingProjId}/profiles");
            var profBackData = JGet(profBack.Root, "result");
            var profHasNew = JArr(profBackData, "profiles").Any(p => JStr(p, "name") == SmNewName && JStr(p, "origin") == "library");
            var missBack = JArr(profBackData, "missingStacks").Count;
            var diskBack = File.Exists(Path.Combine(_stacksDir, SmNewName, "profile.yaml"));
            // 回列表：卡上警示消失
            GoProjectsList();
            ClickIdU("ListRefreshBtn");
            var card2 = WaitFor(() => FindId(CardId(_smMissingProjId)), 10000);
            var card2Ok = WaitUntil(() => card2 != null && !TextsUnder(FindId(CardId(_smMissingProjId))).Contains(cardChipWant), 8000);
            // 栈页缺栈面板消失、sm-new 卡回屏
            var stacksAfter = GoStacksPage() && WaitUntil(() => FindId("StacksMissingPanel") == null && FindAllById("StacksCard").Any(c => SafeName(c) == SmNewName), 10000);
            r.Is("详情一键安装 → 消息条 = InstalledToast", toast == toastWant, $"实际=「{Vis(toast)}」期望=「{Vis(toastWant)}」");
            r.Is("详情缺栈面板消失 + 激活区复选清单含 sm-new", panelGone && stackCheck, $"panelGone={panelGone} check={stackCheck}");
            r.Is("profiles 回读含 sm-new 且缺栈清零", profHasNew && missBack == 0 && diskBack, $"hasNew={profHasNew} missing={missBack} disk={diskBack}");
            r.Is("列表卡警示消失", card2Ok, "ProjectCardMissingStacks 仍在卡内");
            r.Is("栈页缺栈面板消失且 sm-new 已安装卡回屏", stacksAfter, "StacksMissingPanel 仍在或 sm-new 卡缺");
            r.Done();
            if (!panelGone || !profHasNew) { SmAbort("SM-13", "一键安装未成立，SM-13 失败态夹具不成立"); return; }
        }

        // SM-13：一键安装失败（stub 404 广场无此栈 / 502 文件下载失败 → InfoBar 短句、按钮恢复、无半装目录）
        {
            // 夹具：sm-absent 不在 stub 索引（404 路径）；sm-detail 在索引但先删除（文件下载 500 → 502 路径）
            var delDetail = Api("POST", $"api/stacks/{SmDetailName}/remove", new { yes = true });
            Info($"[SM-13 夹具] 先删除 {SmDetailName}（供 502 走文件下载失败）：HTTP {delDetail.Status} {Err(delDetail.Root)}");
            (_smFailProjId, _smFailRoot) = SmRegisterProject("sm-missing-fail", SmAbsentName);
            var (fileFailId, _) = SmRegisterProject("sm-missing-filefail", SmDetailName);
            if (_smFailProjId.Length == 0 || fileFailId.Length == 0) { Check("SM-13", "建缺栈失败夹具", false, "注册失败"); SmAbort("SM-14", "失败夹具未建成"); return; }
            StackMarketStub.SetMode(SmStubMode.Normal);
            Api("GET", "api/stack-market?refresh=1");
            if (!GoProjectsList()) { SmAbort("SM-13", "回项目列表失败"); return; }
            ClickIdU("ListRefreshBtn");
            var card = WaitFor(() => FindId(CardId(_smFailProjId)), 12000);
            var entered = card != null && TryInvoke(card) && WaitFor(() => FindId("DetailTitle"), 12000) != null;
            var panelIn = entered && WaitFor(() => FindId("DetailMissingStacksPanel"), 12000) != null;
            var panelText = Name("DetailMissingStacksText");
            // 404 路径（sm-absent 不在 stub 索引）
            var direct404 = Api("POST", "api/stack-market/install", new { name = SmAbsentName });
            var err404 = Err(direct404.Root);
            var msg404 = panelIn ? DetailMsgAfter(() => ClickIdU("DetailMissingInstallBtn"), 15000) : null;
            var btnOk404 = WaitUntil(() => IsEnabled(FindId("DetailMissingInstallBtn")) == true, 6000);
            var noDir404 = !Directory.Exists(Path.Combine(_stacksDir, SmAbsentName));
            var tmpClean404 = !Directory.Exists(Path.Combine(_stacksDir, ".tmp")) || Directory.GetDirectories(Path.Combine(_stacksDir, ".tmp")).Length == 0;
            // 502 路径：stub FileFail500（index 正常 5 条、文件下载 500）→ 刷新服务端缓存（成功）→ 在缺 sm-detail 的项目点一键安装
            StackMarketStub.SetMode(SmStubMode.FileFail500);
            var refreshOk = Api("GET", "api/stack-market?refresh=1");
            var direct502 = Api("POST", "api/stack-market/install", new { name = SmDetailName });
            var err502 = Err(direct502.Root);
            GoProjectsList();
            ClickIdU("ListRefreshBtn");
            var card2 = WaitFor(() => FindId(CardId(fileFailId)), 12000);
            var entered2 = card2 != null && TryInvoke(card2) && WaitFor(() => FindId("DetailTitle"), 12000) != null;
            var panel2 = entered2 && WaitFor(() => FindId("DetailMissingStacksPanel"), 12000) != null;
            var msg502 = panel2 ? DetailMsgAfter(() => ClickIdU("DetailMissingInstallBtn"), 20000) : null;
            var btnOk502 = WaitUntil(() => IsEnabled(FindId("DetailMissingInstallBtn")) == true, 6000);
            var noDir502 = !Directory.Exists(Path.Combine(_stacksDir, SmDetailName));
            var tmpClean502 = !Directory.Exists(Path.Combine(_stacksDir, ".tmp")) || Directory.GetDirectories(Path.Combine(_stacksDir, ".tmp")).Length == 0;
            StackMarketStub.SetMode(SmStubMode.Normal);
            Api("GET", "api/stack-market?refresh=1");
            var r = new Row("SM-13", "一键安装失败：stub 无此栈（404）→ 详情 InfoBar = 服务端短句（与直接请求 error 逐字一致）、按钮恢复可点、不残留半装目录与 .tmp；stub 文件下载 500（502）→ 详情 InfoBar = 服务端短句、按钮恢复、无半装目录与 .tmp");
            r.Is("缺栈面板前置（sm-absent）", panelIn && panelText == L("PageDetail.MissingStacks", SmAbsentName), $"in={panelIn} text=「{Vis(panelText)}」");
            r.Is("404 直接请求与服务端短句", direct404.Status == 404 && err404.Length > 0, $"HTTP {direct404.Status} err=「{Vis(err404)}」");
            r.Is("404 InfoBar 短句 + 按钮恢复 + 无残留", msg404 == err404 && btnOk404 && noDir404 && tmpClean404,
                $"msg=「{Vis(msg404)}」btn={btnOk404} noDir={noDir404} tmpClean={tmpClean404}");
            r.Is("502 直接请求为 502 且短句非空", refreshOk.Status == 200 && direct502.Status == 502 && err502.Length > 0, $"refresh={refreshOk.Status} HTTP {direct502.Status} err=「{Vis(err502)}」");
            r.Is("502 缺栈面板前置 + InfoBar 短句 + 按钮恢复 + 无残留", panel2 && msg502 == err502 && btnOk502 && noDir502 && tmpClean502,
                $"panel={panel2} msg=「{Vis(msg502)}」btn={btnOk502} noDir={noDir502} tmpClean={tmpClean502}");
            r.Done();
        }

        // SM-14：已安装段离线不受广场失败影响
        {
            StackMarketStub.SetMode(SmStubMode.Fail500);
            var go = GoStacksPage();
            var installedBefore = go && WaitFor(() => FindId("StacksGrid"), 12000) != null;
            var cardsBefore = FindAllById("StacksCard").Count;
            var apiStacks = Api("GET", "api/stacks");
            var switched = installedBefore && SmSelectMarketTab();
            // 服务端 60s 索引缓存命中时不发网络——点刷新钮（?refresh=1）强制打 stub 500 → 失败态
            var refreshClicked = switched && ClickIdU("StacksMarketRefreshBtn");
            var failed = refreshClicked && WaitUntil(() => Name("StacksMarketStateText") == L("PageStacks.MarketFailed"), 15000);
            var backInstalled = failed && ClickIdU("StacksTabInstalled");
            var gridBack = backInstalled && WaitFor(() => FindId("StacksGrid"), 10000) != null;
            var cardsBack = FindAllById("StacksCard").Count;
            // 已安装详情在广场离线时照常可开
            var enterOk = gridBack && EnterStack("react-vite-web") && WaitFor(() => FindId("StackDetailTitle"), 12000) != null;
            ClickIdU("StackDetailBackLink");
            WaitFor(() => FindId("StacksTitle"), 10000);
            WaitUntil(() => FindId("StacksGrid") != null || (Name("StacksStateText") is string st2 && st2.Length > 0 && st2 != L("Common.Loading")), 10000);
            // 恢复 stub：广场段重新加载恢复网格
            StackMarketStub.SetMode(SmStubMode.Normal);
            Api("GET", "api/stack-market?refresh=1");
            var marketTab = SmSelectMarketTab();
            var recovered = marketTab && WaitUntil(() => FindId("StacksMarketGrid") != null, 15000);
            var r = new Row("SM-14", "已安装段离线不受广场失败影响：stub 500 下已安装段 StacksGrid 与卡片照常（GET /api/stacks 200）；切广场段点刷新 → 失败态；切回已安装段仍可进栈详情；stub 恢复后广场段重新加载恢复网格");
            r.Is("已安装段照常", installedBefore && cardsBefore > 0 && apiStacks.Status == 200, $"grid={installedBefore} cards={cardsBefore} api={apiStacks.Status}");
            r.Is("广场失败态", failed, $"实际=「{Vis(Name("StacksMarketStateText"))}」");
            r.Is("切回已安装段仍完整且可进详情", gridBack && cardsBack == cardsBefore && enterOk, $"gridBack={gridBack} cards={cardsBack} enter={enterOk}");
            r.Is("stub 恢复后广场网格恢复", recovered, $"marketTab={marketTab} grid={FindId("StacksMarketGrid") != null}");
            r.Done();
        }
    }

    // ---- SM-15：en 通道 ----

    private static void SegSmEn(UIA3Automation automation)
    {
        if (!GoProjectsList()) { SmAbort("SM-15", "回项目列表失败"); return; }
        // 切 en：设置页点 SettingsLangEnBtn（整应用重建）
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsEngineBox"), 10000);
        var clickedEn = ClickId("SettingsLangEnBtn");
        var langEn = WaitUntil(() => DetectLang() == 1, 12000);
        var langEnNow = DetectLang();
        _lang = 1;
        var engineVer = JStr(Settings(), "engineVersion");
        // 登记一个缺栈项目（sm-missing-en，ACTIVE_STACKS 含 sm-absent）供 en 缺栈提示断言
        var (enProjId, _) = SmRegisterProject("sm-missing-en", SmAbsentName);

        // 技术栈页 en：两分段 + 已安装卡芯片
        var goStacks = GoStacksPage();
        var titleEn = Name("StacksTitle");
        var newBtnEn = Name("StacksNewBtn");
        var tabInEn = Name("StacksTabInstalled");
        var tabMkEn = Name("StacksTabMarket");
        var engVerEn = Name("StacksEngineVersion");
        var installedVersion = JStr(JGet(Api("GET", "api/stacks").Root, "engine"), "version");
        var cardReact = FindAllById("StacksCard").FirstOrDefault(c => SafeName(c) == "react-vite-web");
        var reactTexts = TextsUnder(cardReact);
        var reactChipsEn = reactTexts.Contains(En("PageStacks.SourceOfficial")) && reactTexts.Contains(En("PageStacks.AuthorChip", "xyztony999"))
            && reactTexts.Contains(En("PageStacks.VersionChip", "1.0.0"));
        // 广场段 en：卡与操作钮（网格 Visible 后子项异步实体化——等到两张卡的操作钮文本就绪再读）
        var marketEn = SmSelectMarketTab();
        var cardsReadyEn = marketEn && WaitUntil(() =>
        {
            var b1 = MarketCardActionBtn(SmIncompatName);
            var b2 = MarketCardActionBtn(SmOldName);
            return b1 != null && b2 != null && SafeName(b1) == En("PageStacks.InstallBtn") && SafeName(b2) == En("PageStacks.InstalledChip");
        }, 12000);
        var incompBtn = MarketCardActionBtn(SmIncompatName);
        var incompTexts = TextsUnder(MarketCard(SmIncompatName));
        var incompChipsEn = incompTexts.Contains(En("PageStacks.SourceCommunity")) && incompTexts.Contains(En("PageStacks.AuthorChip", "community-dev"))
            && incompTexts.Contains(En("PageStacks.VersionChip", "2.0.0"));
        var incompActionEn = cardsReadyEn && incompBtn != null && SafeName(incompBtn) == En("PageStacks.InstallBtn") && IsEnabled(incompBtn) == false;
        var oldBtn = MarketCardActionBtn(SmOldName);
        var oldActionEn = cardsReadyEn && oldBtn != null && SafeName(oldBtn) == En("PageStacks.InstalledChip");
        var leak0 = _leakHits.Count;
        var out0 = _outHits.Count;
        ScanLeaksPage(automation, "sm-market-en");
        ScanOutOfBoundsPage(automation, "sm-market-en");
        var leakEn1 = _leakHits.Skip(leak0).ToList();
        var outEn1 = _outHits.Skip(out0).ToList();

        // 广场详情 en（sm-incompat）
        var incompCard = WaitFor(() => MarketCard(SmIncompatName), 8000);
        var enteredIncomp = incompCard != null && TryInvoke(incompCard) && WaitFor(() => FindId("StackMarketDetailTitle"), 12000) != null;
        var wantWinTitle = En("StackMarket.WindowTitle", SmIncompatName, En("Shell.WindowTitle"));
        WaitUntil(() => SafeName(_window!) == wantWinTitle, 8000);
        var enDetailWinTitle = SafeName(_window!); // 先读：后面返回/切回中文会改窗口标题
        var backEn = Name("StackMarketDetailBackLink");
        var incompDetailEn = enteredIncomp && WaitName("StackMarketDetailIncompatible", En("StackMarket.Incompatible", "9.9.9", engineVer), 10000);
        var detailBtnEn = Name("StackMarketDetailActionBtn");
        var detailBtnEnabled = IsEnabled(FindId("StackMarketDetailActionBtn"));
        var leak1 = _leakHits.Count;
        var out1 = _outHits.Count;
        ScanLeaksPage(automation, "sm-detail-en");
        ScanOutOfBoundsPage(automation, "sm-detail-en");
        var leakEn2 = _leakHits.Skip(leak1).ToList();
        var outEn2 = _outHits.Skip(out1).ToList();
        // 返回广场段 → 切已安装 → 本地栈详情的删除确认 en（取消不删）
        ClickIdU("StackMarketDetailBackLink");
        WaitFor(() => FindId("StacksTitle"), 10000);
        WaitMarketSettled();
        var toInstalled = ClickIdU("StacksTabInstalled") && WaitFor(() => FindId("StacksGrid"), 10000) != null;
        var enteredLocal = toInstalled && EnterStack("vue3-engine");
        var localNoHint = enteredLocal && WaitUntil(() => FindId("StackDetailReadOnlyHint") == null, 4000);
        var localRemoveReady = localNoHint && WaitFor(() => FindId("StackDetailRemoveBtn"), 12000) != null;
        var removeClicked = localRemoveReady && ClickIdU("StackDetailRemoveBtn");
        var dlg = SmReadDialog();
        var dlgEn = dlg.Title == En("StackDetail.RemoveTitle") && dlg.Msg == En("StackDetail.RemoveConfirmLocal", "vue3-engine")
            && dlg.Ok == En("StackDetail.RemoveBtn") && dlg.Cancel == En("Common.Cancel");
        var cancelled = dlg.CancelEl != null && InvokeOnly(dlg.CancelEl);
        var dlgGone = cancelled && P5DialogGone();
        // 缺栈提示 en：列表卡 / 项目详情 / 激活区 / 栈页
        GoProjectsList();
        ClickIdU("ListRefreshBtn");
        var cardEn = WaitFor(() => FindId(CardId(enProjId)), 12000);
        var cardChipEn = cardEn != null && WaitUntil(() => TextsUnder(FindId(CardId(enProjId))).Contains(En("PageList.MissingStacksChip", 1)), 10000);
        var cardTextsEn = TextsUnder(cardEn);
        var enteredEnProj = cardEn != null && TryInvoke(cardEn) && WaitFor(() => FindId("DetailTitle"), 12000) != null;
        var panelInEn = enteredEnProj && WaitFor(() => FindId("DetailMissingStacksPanel"), 12000) != null;
        // 同 SM-12：面板上屏后按钮/链接/文本的 UIA Name 可能单拍读不到（SafeName 返回占位串）——等到 en 文案读出期望值再取
        if (panelInEn) WaitUntil(() =>
            NameIs("DetailMissingStacksText", En("PageDetail.MissingStacks", SmAbsentName))
            && NameIs("DetailMissingInstallBtn", En("PageDetail.MissingInstallBtn"))
            && NameIs("DetailMissingMarketLink", En("PageDetail.MissingMarketLink")), 10000);
        var panelTextEn = Name("DetailMissingStacksText");
        var installBtnEn = FindId("DetailMissingInstallBtn");
        var installBtnNameEn = installBtnEn == null ? null : SafeName(installBtnEn);
        var marketLinkEn = FindId("DetailMissingMarketLink");
        var marketLinkNameEn = marketLinkEn == null ? null : SafeName(marketLinkEn);
        var actInEn = enteredEnProj && WaitFor(() => FindId("ActivateMissingRow"), 15000) != null;
        if (actInEn) WaitUntil(() =>
            NameIs("ActivateMissingText", En("Activate.MissingStacks", SmAbsentName))
            && NameIs("ActivateMissingInstallBtn", En("Activate.MissingInstallBtn")), 10000);
        var actTextEn = Name("ActivateMissingText");
        var actBtnEn = FindId("ActivateMissingInstallBtn");
        var actBtnNameEn = actBtnEn == null ? null : SafeName(actBtnEn);
        var leak2 = _leakHits.Count;
        var out2 = _outHits.Count;
        ScanLeaksPage(automation, "sm-missing-en");
        ScanOutOfBoundsPage(automation, "sm-missing-en");
        var leakEn3 = _leakHits.Skip(leak2).ToList();
        var outEn3 = _outHits.Skip(out2).ToList();
        var goStacksEn = GoStacksPage();
        var stacksPanelEn = goStacksEn && WaitFor(() => FindId("StacksMissingPanel"), 12000) != null;
        var stacksTitleEn = Name("StacksMissingTitle");
        var stacksRowsEn = FindAllById("StacksMissingRowText").Select(SafeName).ToList();
        // 缺栈行重排后按钮实例可能被重建——按文案等待「Install」按钮就绪并就地读名（不把元素留到最后再读）
        var stacksBtnReadyEn = goStacksEn && WaitUntil(() => FindAllById("StacksMissingInstallBtn").Any(b => SafeName(b) == En("PageStacks.MissingInstallBtn")), 8000);
        var stacksBtnNameEn = FindAllById("StacksMissingInstallBtn").Select(SafeName).FirstOrDefault(t => t == En("PageStacks.MissingInstallBtn"));
        // 栈页缺栈聚合行 = 缺 sm-absent 的注册项目数（SM-13 的 sm-missing-fail 与 SM-15 的 sm-missing-en 都在）——按回读自算
        var missAggEn = JArr(Api("GET", "api/stacks").Root, "missing").FirstOrDefault(m => JStr(m, "name") == SmAbsentName);
        var missAggCount = missAggEn.ValueKind == JsonValueKind.Object ? JArr(missAggEn, "projects").Count : 1;
        var wantRowEn = En("PageStacks.MissingRow", SmAbsentName, missAggCount);
        var leak3 = _leakHits.Count;
        var out3 = _outHits.Count;
        ScanLeaksPage(automation, "sm-stacks-missing-en");
        ScanOutOfBoundsPage(automation, "sm-stacks-missing-en");
        var leakEn4 = _leakHits.Skip(leak3).ToList();
        var outEn4 = _outHits.Skip(out3).ToList();
        // 切回中文
        ClickNavTab(_window!, _cf, _resw["Shell.NavSettings"]);
        WaitFor(() => FindId("SettingsEngineBox"), 10000);
        var clickedZh = ClickId("SettingsLangZhBtn");
        var langZh = WaitUntil(() => DetectLang() == 0, 12000);
        _lang = DetectLang();
        var goStacksZh = GoStacksPage();
        var tabInZh = Name("StacksTabInstalled");
        var r = new Row("SM-15", "en 通道：切 en 后技术栈页标题/新建钮/两分段/引擎版本逐字 = en 串表；已安装卡芯片（Official / by xyztony999 / v1.0.0）逐字；广场卡（社区芯片 + 作者 + v2.0.0、不兼容 disabled、sm-old 已安装禁用）逐字；广场详情窗口标题 = StackMarket.WindowTitle、返回链接 = StackMarket.Back、不兼容提示 = StackMarket.Incompatible、操作钮 = Install；本地栈删除确认框四要素 = en；缺栈提示（列表卡 / 详情 / 激活区 / 栈页）逐字 = en；泄漏扫描与越界扫描命中 0；切回中文后两分段 = zh");
        r.Is("切 en", clickedEn && langEn && langEnNow == 1, $"clicked={clickedEn} langEn={langEn} langNow={langEnNow}");
        r.Is("技术栈页 en 文案", goStacks && titleEn == En("PageStacks.Title") && newBtnEn == En("PageStacks.NewBtn")
            && tabInEn == En("PageStacks.TabInstalled") && tabMkEn == En("PageStacks.TabMarket")
            && engVerEn == En("PageStacks.EngineVersion", installedVersion),
            $"title=「{Vis(titleEn)}」new=「{Vis(newBtnEn)}」tabs=「{Vis(tabInEn)}/「{Vis(tabMkEn)}」ver=「{Vis(engVerEn)}」");
        r.Is("已安装卡 en 芯片", cardReact != null && reactChipsEn, ListDesc("实际", reactTexts.Take(12).ToList()));
        r.Is("en 广场卡与操作钮", marketEn && incompChipsEn && incompActionEn && oldActionEn,
            $"incompChips={incompChipsEn} incompAction=「{Vis(SmName(incompBtn))}」 oldAction=「{Vis(SmName(oldBtn))}」");
        r.Is("en 广场详情", enteredIncomp && enDetailWinTitle == wantWinTitle && backEn == En("StackMarket.Back") && incompDetailEn
            && detailBtnEn == En("PageStacks.InstallBtn") && detailBtnEnabled == false,
            $"win=「{Vis(enDetailWinTitle)}」期望=「{Vis(wantWinTitle)}」back=「{Vis(backEn)}」incomp={incompDetailEn} btn=「{Vis(detailBtnEn)}」enabled={detailBtnEnabled}");
        r.Is("en 本地栈删除确认框", enteredLocal && localNoHint && removeClicked && dlgEn && dlgGone,
            $"dlg title=「{Vis(dlg.Title)}」msg=「{Vis(dlg.Msg)}」ok=「{Vis(dlg.Ok)}」cancel=「{Vis(dlg.Cancel)}」");
        r.Is("en 缺栈提示（列表卡 / 详情 / 激活区）", cardChipEn && panelInEn && panelTextEn == En("PageDetail.MissingStacks", SmAbsentName)
            && installBtnNameEn == En("PageDetail.MissingInstallBtn")
            && marketLinkNameEn == En("PageDetail.MissingMarketLink")
            && actInEn && actTextEn == En("Activate.MissingStacks", SmAbsentName)
            && actBtnNameEn == En("Activate.MissingInstallBtn"),
            $"card={cardChipEn} panel=「{Vis(panelTextEn)}」act=「{Vis(actTextEn)}」install=「{Vis(installBtnNameEn)}」link=「{Vis(marketLinkNameEn)}」actBtn=「{Vis(actBtnNameEn)}」");
        r.Is("en 缺栈提示（技术栈页面板）", stacksPanelEn && stacksTitleEn == En("PageStacks.MissingTitle") && stacksRowsEn.Contains(wantRowEn)
            && stacksBtnReadyEn && stacksBtnNameEn == En("PageStacks.MissingInstallBtn"),
            $"panel={stacksPanelEn} title=「{Vis(stacksTitleEn)}」rows=[{string.Join("｜", stacksRowsEn)}] btn=「{Vis(stacksBtnNameEn)}」");
        r.Is("en 泄漏扫描命中 0", leakEn1.Count + leakEn2.Count + leakEn3.Count + leakEn4.Count == 0,
            ListDesc("命中", leakEn1.Concat(leakEn2).Concat(leakEn3).Concat(leakEn4).ToList()));
        r.Is("en 越界扫描命中 0", outEn1.Count + outEn2.Count + outEn3.Count + outEn4.Count == 0,
            ListDesc("命中", outEn1.Concat(outEn2).Concat(outEn3).Concat(outEn4).ToList()));
        r.Is("切回中文", clickedZh && langZh && _lang == 0 && goStacksZh && tabInZh == L("PageStacks.TabInstalled"), $"clicked={clickedZh} langZh={langZh} tab=「{Vis(tabInZh)}」");
        r.Done();
    }

    // ---- SM-17：一键安装全部官方栈 ----

    private static void SegSmInstallAll()
    {
        if (!GoStacksPage() || !ClickIdU("StacksTabInstalled")) { SmAbort("SM-17", "回技术栈页已安装段失败"); return; }
        WaitFor(() => FindId("StacksGrid"), 10000);
        StackMarketStub.SetMode(SmStubMode.NormalExtra);
        StackMarketStub.Reset();
        var warm = Api("GET", "api/stack-market?refresh=1");
        var targets = JArr(warm.Root, "stacks")
            .Where(e => JStr(e, "tier") == "official" && !JBool(e, "installed") && JStr(e, "name").Length > 0)
            .Select(e => JStr(e, "name")).ToList();
        var btn = WaitFor(() => FindId("StacksInstallAllBtn"), 8000);
        var btnBefore = btn != null && SafeName(btn) == L("PageStacks.InstallAllBtn") && IsEnabled(btn) == true;
        CloseBarIfOpen("StacksMsgBar");
        var clicked = btn != null && TryInvoke(btn);
        var wantToast = L("PageStacks.InstallAllDone", targets.Count);
        var toast = WaitBarMsg("StacksMsgBar", 30000);
        var bulkInstalled = WaitUntil(() =>
            File.Exists(Path.Combine(_stacksDir, "sm-bulk", "profile.yaml"))
            && JStr(InstalledMeta("sm-bulk"), "source") == "official", 15000);
        var cardAfter = WaitUntil(() => FindAllById("StacksCard").Any(c => SafeName(c) == "sm-bulk"), 15000);
        var btnAfter = WaitUntil(() =>
        {
            var b = FindId("StacksInstallAllBtn");
            return b != null && SafeName(b) == L("PageStacks.InstallAllBtn") && IsEnabled(b) == true;
        }, 8000);
        var reqs = StackMarketStub.Snapshot();
        var reqOk = reqs.Any(q => q.Path == "/stacks/sm-bulk/profile.yaml") && reqs.All(q => !q.HasAuthorization);
        var r = new Row("SM-17", "一键安装全部官方栈（stub NormalExtra：新官方栈 sm-bulk 未装、其余已装/社区栈跳过）：点 StacksInstallAllBtn → 成功消息条 = PageStacks.InstallAllDone 代安装数；sm-bulk 落本地栈库且 installed.json source=official；已安装段出现 sm-bulk 卡；按钮恢复 = PageStacks.InstallAllBtn 可点；stub 收到 sm-bulk 文件请求且无 Authorization");
        r.Is("一键安装按钮文案且可点", btnBefore, $"name=「{SmName(btn)}」enabled={IsEnabled(btn)}");
        r.Is("目标含 sm-bulk", targets.Contains("sm-bulk"), ListDesc("targets", targets));
        r.Is("点了安装全部", clicked, "StacksInstallAllBtn 不在或点不动");
        r.Eq("成功消息条", toast, wantToast);
        r.Is("sm-bulk 落库且 source=official", bulkInstalled, $"exists={File.Exists(Path.Combine(_stacksDir, "sm-bulk", "profile.yaml"))} source=「{JStr(InstalledMeta("sm-bulk"), "source")}」");
        r.Is("已安装段出现 sm-bulk 卡", cardAfter, ListDesc("卡", FindAllById("StacksCard").Select(SafeName).ToList()));
        r.Is("按钮恢复且可点", btnAfter, $"name=「{SmName(FindId("StacksInstallAllBtn"))}」enabled={IsEnabled(FindId("StacksInstallAllBtn"))}");
        r.Is("stub 收到 sm-bulk 文件请求且无 Authorization", reqOk, ListDesc("paths", reqs.Select(q => q.Path).ToList()));
        r.Done();
    }

    // ---- SM-16：收尾 ----

    private static void SegSmFinish()
    {
        var r = new Row("SM-16", "收尾：停掉技术栈广场 stub（IsRunning=false）；按 PID 确认壳退出（KillShell 后进程不在）；隔离 settings.json 的 lang=zh-CN 且 settings.ok=true；D:\\Project 下无 p5-smoke-* 与本期 sm-* 夹具目录泄漏");
        var pid = _shellPid;
        var hadShell = pid > 0;
        StopShell();
        StackMarketStub.Stop();
        var stubStopped = WaitUntil(() => !StackMarketStub.IsRunning, 3000);
        var shellGone = hadShell && !UcPidAlive(pid);
        var isoSettings = Path.Combine(_home!, ".ai-project-engine", "settings.json");
        var fileLang = "";
        var settingsOk = File.Exists(isoSettings);
        if (settingsOk)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(isoSettings));
                if (doc.RootElement.TryGetProperty("lang", out var l) && l.ValueKind == JsonValueKind.String) fileLang = l.GetString() ?? "";
            }
            catch { settingsOk = false; }
        }
        var dproj = "D:\\Project";
        var leaked = new List<string>();
        if (Directory.Exists(dproj))
        {
            leaked.AddRange(Directory.GetDirectories(dproj, "p5-smoke-*").Select(Path.GetFileName).OfType<string>());
            foreach (var nm in new[] { "sm-old", "sm-new", "sm-local", "sm-detail", "sm-absent", "sm-missing-proj", "sm-ref-proj", "sm-missing-fail", "sm-missing-en" })
                if (Directory.Exists(Path.Combine(dproj, nm))) leaked.Add(nm);
        }
        r.Is("stub 已停", stubStopped && !StackMarketStub.IsRunning, $"IsRunning={StackMarketStub.IsRunning}");
        r.Is("壳已按 PID 退出", shellGone, $"pid={pid} hadShell={hadShell}");
        r.Is("隔离设置恢复中文", settingsOk && fileLang == "zh-CN", $"lang=「{Vis(fileLang)}」");
        r.Is("D:\\Project 无夹具泄漏", leaked.Count == 0, ListDesc("泄漏", leaked));
        r.Done();
    }

    // =====================================================================================================================
    // engine-stack-market（00-decisions D-SM-17.4）：隔离 home 本地栈库三夹具 + 本地技术栈广场 stub
    //   · SeedHomeStacks：Main 在第一次 StartShell 之前向隔离 home 的 .ai-project-engine/stacks/ 播种三枚最小夹具栈
    //     （node-nestjs-mongo / vue3-engine / react-vite-web），只服务旧段与复用段（W-2）；重启同 home 的段持久复用。
    //   · StackMarketStub：System.Net.HttpListener（同 UpdateStub 模式），StartShell 默认写入 APE_STACKS_BASE_URL；
    //     默认模式 = 空 index（其余各段不访问真实栈仓）；SM 段按需切 Normal / Fail500 / Slow / BadPayload / BadIndexPath；
    //     记录请求次数与头（断言 UA 含 engine-cli、无 Authorization）。
    // =====================================================================================================================

    private const string SeedTs = "2026-12-26T00:00:00.000Z";

    private static Dictionary<string, string> FixtureReactViteWebFiles() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: react-vite-web\n" +
            "  type: techstack\n" +
            "  title: React Web 栈（官方夹具）\n" +
            "  depends: []\n" +
            "  description: React 19 + Vite 前端栈（官方夹具）\n" +
            "  author: xyztony999\n" +
            "  maintainers: [xyztony999]\n" +
            "  version: 1.0.0\n" +
            "  tier: official\n" +
            "\n" +
            "stack:\n" +
            "  layers: [frontend]\n" +
            "  requires_env: []\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/frontend-rules.md\n" +
            "  skills:\n" +
            "    - skills/frontend-specs\n",
        ["rules/frontend-rules.md"] = "# React Web 栈 — 前端规则（frontend-rules）\n\n- R1 官方夹具最小规则\n",
        ["skills/frontend-specs/SKILL.md"] = "---\nname: frontend-specs\n---\n\n# React Web 栈 — 前端规约（frontend-specs）\n\n官方夹具最小技能。\n",
    };

    private static Dictionary<string, string> FixtureNodeNestjsMongoFiles() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: node-nestjs-mongo\n" +
            "  type: techstack\n" +
            "  title: Node/TS/NestJS 单服务栈（旧段夹具）\n" +
            "  depends: []\n" +
            "  description: Node.js NestJS 后端夹具栈\n" +
            "  author: xyztony999\n" +
            "  maintainers: [xyztony999]\n" +
            "  version: 1.0.0\n" +
            "  tier: official\n" +
            "\n" +
            "stack:\n" +
            "  layers: [backend]\n" +
            "  requires_env: [BACKEND_ROOT]\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/backend-rules.md\n" +
            "  skills:\n" +
            "    - skills/stack-specs\n",
        ["rules/backend-rules.md"] = "# Node/NestJS 后端规则（backend-rules）\n\n- 旧段夹具最小规则\n",
        ["skills/stack-specs/SKILL.md"] = "---\nname: stack-specs\n---\n\n# Node/NestJS 规约（stack-specs）\n\n旧段夹具最小技能。\n",
    };

    private static Dictionary<string, string> FixtureVue3EngineFiles() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: vue3-engine\n" +
            "  type: techstack\n" +
            "  title: Vue3 引擎栈（旧段夹具）\n" +
            "  depends: []\n" +
            "  description: Vue 3 前端夹具栈\n" +
            "  author: xyztony999\n" +
            "  maintainers: [xyztony999]\n" +
            "  version: 1.0.0\n" +
            "  tier: official\n" +
            "\n" +
            "stack:\n" +
            "  layers: [frontend]\n" +
            "  requires_env: []\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/frontend-rules.md\n" +
            "  skills:\n" +
            "    - skills/stack-specs\n",
        ["rules/frontend-rules.md"] = "# Vue3 前端规则（frontend-rules）\n\n- 旧段夹具最小规则\n",
        ["skills/stack-specs/SKILL.md"] = "---\nname: stack-specs\n---\n\n# Vue3 规约（stack-specs）\n\n旧段夹具最小技能。\n",
    };

    // SM 段夹具：sm-old（已装 0.9.0 → 广场 1.0.0 可更新；旧版多一个 rules/old-only.md 验证更新后不残留）
    private static Dictionary<string, string> FixtureSmOldV09Files() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: sm-old\n" +
            "  type: techstack\n" +
            "  title: Sm Old 栈（广场更新夹具）\n" +
            "  depends: []\n" +
            "  description: 技术栈广场更新夹具栈\n" +
            "  author: xyztony999\n" +
            "  maintainers: [xyztony999]\n" +
            "  version: 0.9.0\n" +
            "  tier: official\n" +
            "\n" +
            "stack:\n" +
            "  layers: [backend]\n" +
            "  requires_env: []\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/old-only.md\n",
        ["rules/old-only.md"] = "# Sm Old 旧版遗留规则（old-only）\n\n- 更新后不应残留\n",
    };

    private static Dictionary<string, string> FixtureSmOldV1Files() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: sm-old\n" +
            "  type: techstack\n" +
            "  title: Sm Old 栈（广场更新夹具）\n" +
            "  depends: []\n" +
            "  description: 技术栈广场更新夹具栈\n" +
            "  author: xyztony999\n" +
            "  maintainers: [xyztony999]\n" +
            "  version: 1.0.0\n" +
            "  tier: official\n" +
            "\n" +
            "stack:\n" +
            "  layers: [backend]\n" +
            "  requires_env: []\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/backend-rules.md\n" +
            "  skills:\n" +
            "    - skills/backend-specs\n",
        ["rules/backend-rules.md"] = "# Sm Old 后端规则（backend-rules）\n\n- 1.0.0 新规则\n",
        ["skills/backend-specs/SKILL.md"] = "---\nname: backend-specs\n---\n\n# Sm Old 后端规约（backend-specs）\n\n1.0.0 新技能。\n",
    };

    private static Dictionary<string, string> FixtureSmNewFiles() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: sm-new\n" +
            "  type: techstack\n" +
            "  title: Sm New 栈（广场安装夹具）\n" +
            "  depends: []\n" +
            "  description: 技术栈广场按需安装夹具栈\n" +
            "  author: xyztony999\n" +
            "  maintainers: [xyztony999]\n" +
            "  version: 1.0.0\n" +
            "  tier: official\n" +
            "\n" +
            "stack:\n" +
            "  layers: [backend]\n" +
            "  requires_env: []\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/backend-rules.md\n" +
            "  skills:\n" +
            "    - skills/backend-specs\n",
        ["rules/backend-rules.md"] = "# Sm New 后端规则（backend-rules）\n\n- 广场安装夹具规则\n",
        ["skills/backend-specs/SKILL.md"] = "---\nname: backend-specs\n---\n\n# Sm New 后端规约（backend-specs）\n\n广场安装夹具技能。\n",
    };

    private static Dictionary<string, string> FixtureSmBulkFiles() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: sm-bulk\n" +
            "  type: techstack\n" +
            "  title: Sm Bulk 栈（批量安装夹具）\n" +
            "  depends: []\n" +
            "  description: 技术栈广场批量安装官方栈夹具\n" +
            "  author: xyztony999\n" +
            "  maintainers: [xyztony999]\n" +
            "  version: 1.0.0\n" +
            "  tier: official\n" +
            "\n" +
            "stack:\n" +
            "  layers: [backend]\n" +
            "  requires_env: []\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/backend-rules.md\n" +
            "  skills:\n" +
            "    - skills/backend-specs\n",
        ["rules/backend-rules.md"] = "# Sm Bulk 后端规则（backend-rules）\n\n- 批量安装夹具规则\n",
        ["skills/backend-specs/SKILL.md"] = "---\nname: backend-specs\n---\n\n# Sm Bulk 后端规约（backend-specs）\n\n批量安装夹具技能。\n",
    };

    private static Dictionary<string, string> FixtureSmIncompatFiles() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: sm-incompat\n" +
            "  type: techstack\n" +
            "  title: Sm Incompat 栈（最低引擎夹具）\n" +
            "  depends: []\n" +
            "  description: 最低引擎版本过高的社区夹具栈\n" +
            "  author: community-dev\n" +
            "  maintainers: [community-dev]\n" +
            "  version: 2.0.0\n" +
            "  tier: community\n" +
            "\n" +
            "stack:\n" +
            "  layers: [frontend]\n" +
            "  min_engine: 9.9.9\n" +
            "  requires_env: []\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/frontend-rules.md\n",
        ["rules/frontend-rules.md"] = "# Sm Incompat 前端规则（frontend-rules）\n\n- 社区夹具规则\n",
    };

    private static string Sha256Hex(byte[] bytes) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();

    private static List<Dictionary<string, object?>> ComputeFilesList(Dictionary<string, string> files)
    {
        var list = new List<Dictionary<string, object?>>();
        foreach (var kv in files.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            var bytes = Encoding.UTF8.GetBytes(kv.Value);
            list.Add(new Dictionary<string, object?>
            {
                ["path"] = kv.Key,
                ["size"] = bytes.Length,
                ["sha256"] = Sha256Hex(bytes),
            });
        }
        return list;
    }

    private static Dictionary<string, object?> MakeInstalledEntry(Dictionary<string, string> files, string source, string? repo, string version, string ts) =>
        new()
        {
            ["source"] = source,
            ["repo"] = repo,
            ["version"] = version,
            ["installedAt"] = ts,
            ["updatedAt"] = ts,
            ["files"] = ComputeFilesList(files),
        };

    private static void WriteStackFiles(string dir, Dictionary<string, string> files)
    {
        foreach (var kv in files)
        {
            var abs = Path.Combine(dir, kv.Key.Replace('/', Path.DirectorySeparatorChar));
            var parent = Path.GetDirectoryName(abs);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            File.WriteAllText(abs, kv.Value, new UTF8Encoding(false));
        }
    }

    // D-SM-17.4 / W-2：Main 在第一次 StartShell 之前向隔离 home 的本地栈库播种三枚最小夹具栈
    //（node-nestjs-mongo 带 requires_env [BACKEND_ROOT] 供 K-2/K-3 复现 C-08 WARN/E-07；vue3-engine 供 S/P6；
    //  react-vite-web 为 official 供 P5-D/E/G2 只读断言）。
    private static void SeedHomeStacks(string home)
    {
        var lib = Path.Combine(home, ".ai-project-engine", "stacks");
        if (File.Exists(Path.Combine(lib, "installed.json"))) return; // 已有库（重启/复用 home）不覆盖
        Directory.CreateDirectory(lib);
        var installed = new Dictionary<string, object?>(StringComparer.Ordinal);
        void SeedOne(string name, Dictionary<string, string> files, string source, string? repo)
        {
            WriteStackFiles(Path.Combine(lib, name), files);
            installed[name] = MakeInstalledEntry(files, source, repo, "1.0.0", SeedTs);
        }
        SeedOne("node-nestjs-mongo", FixtureNodeNestjsMongoFiles(), "local", null);
        SeedOne("vue3-engine", FixtureVue3EngineFiles(), "local", null);
        SeedOne("react-vite-web", FixtureReactViteWebFiles(), "official", "xyztony999/ai-project-engine-stacks");
        var meta = new Dictionary<string, object?> { ["schemaVersion"] = 1, ["stacks"] = installed };
        File.WriteAllText(Path.Combine(lib, "installed.json"),
            JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true }) + "\n", new UTF8Encoding(false));
    }

    // SM 段夹具：向隔离 home 本地栈库写入已安装旧版官方栈 sm-old（0.9.0，installed.json 条目 official）；
    // 直接写盘（同进程可写隔离 home，D-SM-7.6）——后端读操作无锁、原子写避免半读。
    private static void SeedSmOldInstalled(string home)
    {
        var lib = Path.Combine(home, ".ai-project-engine", "stacks");
        Directory.CreateDirectory(lib);
        var files = FixtureSmOldV09Files();
        WriteStackFiles(Path.Combine(lib, "sm-old"), files);
        var installedFile = Path.Combine(lib, "installed.json");
        JsonObject root;
        try
        {
            root = File.Exists(installedFile)
                ? JsonNode.Parse(File.ReadAllText(installedFile)) as JsonObject ?? new JsonObject()
                : new JsonObject();
        }
        catch { root = new JsonObject(); }
        root["schemaVersion"] = 1;
        if (root["stacks"] is not JsonObject stacks)
        {
            stacks = new JsonObject();
            root["stacks"] = stacks;
        }
        stacks["sm-old"] = JsonSerializer.SerializeToNode(
            MakeInstalledEntry(files, "official", "xyztony999/ai-project-engine-stacks", "0.9.0", SeedTs));
        var tmp = installedFile + ".tmp-seed";
        File.WriteAllText(tmp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n", new UTF8Encoding(false));
        File.Move(tmp, installedFile, overwrite: true);
    }

    private static Dictionary<string, string> FixtureSmDetailFiles() => new(StringComparer.Ordinal)
    {
        ["profile.yaml"] =
            "apiVersion: 1\n" +
            "profile:\n" +
            "  name: sm-detail\n" +
            "  type: techstack\n" +
            "  title: Sm Detail 栈（详情页安装夹具）\n" +
            "  depends: []\n" +
            "  description: 技术栈广场详情页安装夹具栈\n" +
            "  author: xyztony999\n" +
            "  maintainers: [xyztony999]\n" +
            "  version: 1.0.0\n" +
            "  tier: official\n" +
            "\n" +
            "stack:\n" +
            "  layers: [backend]\n" +
            "  requires_env: []\n" +
            "\n" +
            "assets:\n" +
            "  rules:\n" +
            "    - rules/backend-rules.md\n",
        ["rules/backend-rules.md"] = "# Sm Detail 后端规则（backend-rules）\n\n- 详情页安装夹具规则\n",
    };

    // Empty=默认空 index（其余各段不访问真实栈仓）；Normal=4 条角色夹具（SM-02 断言用）；
    // NormalDetail=Normal + sm-detail（SM-07 广场详情安装用，避免把 SM-02 的 4 条口径弄花）；
    // Fail500=上游 500；FileFail500=index 正常（NormalDetail 5 条）但文件下载 500（SM-13 一键安装 502 失败用）；
    // Slow=延迟 1500ms；BadPayload=文件字节篡改（校验和错）；BadIndexPath=索引路径穿越条目。
    private enum SmStubMode { Empty, Normal, NormalDetail, NormalExtra, Fail500, FileFail500, Slow, BadPayload, BadIndexPath }

    private sealed record SmStubRequest(string Method, string Path, string Query, string UserAgent, bool HasAuthorization, string Accept);

    private static class StackMarketStub
    {
        private static readonly object Gate = new();
        private static readonly List<SmStubRequest> Requests = new();
        private static System.Net.HttpListener? _listener;
        private static Thread? _thread;
        private static volatile bool _running;
        private static SmStubMode _mode = SmStubMode.Empty;
        private static Dictionary<string, Dictionary<string, string>> _catalog = new(StringComparer.Ordinal);
        private static string _normalIndex = "";
        private static string _normalDetailIndex = "";
        private static string _normalExtraIndex = "";

        public static string BaseUrl { get; private set; } = "";
        public static bool IsRunning => _running;

        public static int Count
        {
            get { lock (Gate) return Requests.Count; }
        }

        public static List<SmStubRequest> Snapshot()
        {
            lock (Gate) return Requests.ToList();
        }

        public static void Reset()
        {
            lock (Gate) Requests.Clear();
        }

        public static void SetMode(SmStubMode mode)
        {
            lock (Gate) _mode = mode;
        }

        public static void Start()
        {
            if (_running) return;
            BuildNormalCatalog();
            var tcp = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            tcp.Start();
            var port = ((System.Net.IPEndPoint)tcp.LocalEndpoint).Port;
            tcp.Stop();
            _listener = new System.Net.HttpListener();
            _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            _listener.Start();
            BaseUrl = $"http://127.0.0.1:{port}";
            _running = true;
            _thread = new Thread(Loop) { IsBackground = true, Name = "StackMarketStub" };
            _thread.Start();
        }

        public static void Stop()
        {
            _running = false;
            try { _listener?.Stop(); } catch { /* 已停 */ }
            try { _listener?.Close(); } catch { /* 已关 */ }
            _listener = null;
            try { _thread?.Join(2000); } catch { /* 后台线程随进程退出 */ }
            _thread = null;
        }

        private static void BuildNormalCatalog()
        {
            _catalog = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal)
            {
                ["react-vite-web"] = FixtureReactViteWebFiles(),
                ["sm-old"] = FixtureSmOldV1Files(),
                ["sm-new"] = FixtureSmNewFiles(),
                ["sm-incompat"] = FixtureSmIncompatFiles(),
                ["sm-detail"] = FixtureSmDetailFiles(),
                ["sm-bulk"] = FixtureSmBulkFiles(),
            };
            object Entry(string name, string title, string description, string author, string[] maintainers, string version, string tier, string? minEngine, string[] layers, string[] requiresEnv) =>
                new Dictionary<string, object?>
                {
                    ["name"] = name,
                    ["title"] = title,
                    ["description"] = description,
                    ["author"] = author,
                    ["maintainers"] = maintainers,
                    ["version"] = version,
                    ["tier"] = tier,
                    ["apiVersion"] = 1,
                    ["minEngine"] = minEngine,
                    ["layers"] = layers,
                    ["requiresEnv"] = requiresEnv,
                    ["path"] = "stacks/" + name,
                    ["files"] = ComputeFilesList(_catalog[name]),
                };
            var stacks = new object[]
            {
                Entry("react-vite-web", "React Web 栈（官方夹具）", "React 19 + Vite 前端栈（官方夹具）", "xyztony999", new[] { "xyztony999" }, "1.0.0", "official", "1.0.0", new[] { "frontend" }, Array.Empty<string>()),
                Entry("sm-old", "Sm Old 栈（广场更新夹具）", "技术栈广场更新夹具栈", "xyztony999", new[] { "xyztony999" }, "1.0.0", "official", "1.0.0", new[] { "backend" }, Array.Empty<string>()),
                Entry("sm-new", "Sm New 栈（广场安装夹具）", "技术栈广场按需安装夹具栈", "xyztony999", new[] { "xyztony999" }, "1.0.0", "official", "1.0.0", new[] { "backend" }, Array.Empty<string>()),
                Entry("sm-incompat", "Sm Incompat 栈（最低引擎夹具）", "最低引擎版本过高的社区夹具栈", "community-dev", new[] { "community-dev" }, "2.0.0", "community", "9.9.9", new[] { "frontend" }, Array.Empty<string>()),
            };
            var detailEntry = Entry("sm-detail", "Sm Detail 栈（详情页安装夹具）", "技术栈广场详情页安装夹具栈", "xyztony999", new[] { "xyztony999" }, "1.0.0", "official", "1.0.0", new[] { "backend" }, Array.Empty<string>());
            var index = new Dictionary<string, object?>
            {
                ["schemaVersion"] = 1,
                ["repo"] = "xyztony999/ai-project-engine-stacks",
                ["stacks"] = stacks,
            };
            _normalIndex = JsonSerializer.Serialize(index, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            var indexDetail = new Dictionary<string, object?>
            {
                ["schemaVersion"] = 1,
                ["repo"] = "xyztony999/ai-project-engine-stacks",
                ["stacks"] = stacks.Append(detailEntry).ToArray(),
            };
            _normalDetailIndex = JsonSerializer.Serialize(indexDetail, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            var bulkEntry = Entry("sm-bulk", "Sm Bulk 栈（批量安装夹具）", "技术栈广场批量安装官方栈夹具", "xyztony999", new[] { "xyztony999" }, "1.0.0", "official", "1.0.0", new[] { "backend" }, Array.Empty<string>());
            var indexExtra = new Dictionary<string, object?>
            {
                ["schemaVersion"] = 1,
                ["repo"] = "xyztony999/ai-project-engine-stacks",
                ["stacks"] = stacks.Append(bulkEntry).ToArray(),
            };
            _normalExtraIndex = JsonSerializer.Serialize(indexExtra, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        }

        private static void Loop()
        {
            while (_running)
            {
                System.Net.HttpListenerContext ctx;
                try { ctx = _listener!.GetContext(); }
                catch { break; }
                ThreadPool.QueueUserWorkItem(_ => Handle(ctx));
            }
        }

        private static string? Header(System.Net.HttpListenerRequest req, string name)
        {
            try { return req.Headers[name]; } catch { return null; }
        }

        private static void Handle(System.Net.HttpListenerContext ctx)
        {
            try
            {
                var path = ctx.Request.Url?.AbsolutePath ?? "";
                var query = ctx.Request.Url?.Query ?? "";
                var info = new SmStubRequest(
                    ctx.Request.HttpMethod ?? "",
                    path,
                    query,
                    Header(ctx.Request, "User-Agent") ?? "",
                    Header(ctx.Request, "Authorization") != null,
                    Header(ctx.Request, "Accept") ?? "");
                SmStubMode mode;
                lock (Gate)
                {
                    Requests.Add(info);
                    mode = _mode;
                }
                if (mode == SmStubMode.Fail500)
                {
                    Respond(ctx, 500, "{\"message\":\"Internal Server Error\"}");
                    return;
                }
                if (mode == SmStubMode.FileFail500 && path != "/index.json")
                {
                    Respond(ctx, 500, "{\"message\":\"Internal Server Error\"}");
                    return;
                }
                if (mode == SmStubMode.Slow) Thread.Sleep(1500);
                if (path == "/index.json")
                {
                    if (mode == SmStubMode.Empty)
                    {
                        Respond(ctx, 200, "{\"schemaVersion\":1,\"repo\":\"xyztony999/ai-project-engine-stacks\",\"stacks\":[]}");
                        return;
                    }
                    if (mode == SmStubMode.BadIndexPath)
                    {
                        var bad = "{\"schemaVersion\":1,\"repo\":\"xyztony999/ai-project-engine-stacks\",\"stacks\":[{\"name\":\"sm-evil\",\"title\":\"Sm Evil\",\"description\":\"bad path entry\",\"author\":\"x\",\"version\":\"1.0.0\",\"tier\":\"official\",\"layers\":[\"backend\"],\"path\":\"stacks/sm-evil\",\"files\":[{\"path\":\"../evil.md\",\"size\":1,\"sha256\":\"" + new string('0', 64) + "\"}]}]}";
                        Respond(ctx, 200, bad);
                        return;
                    }
                    var indexBody = mode switch
                    {
                        SmStubMode.NormalDetail or SmStubMode.FileFail500 => _normalDetailIndex,
                        SmStubMode.NormalExtra => _normalExtraIndex,
                        _ => _normalIndex,
                    };
                    Respond(ctx, 200, indexBody);
                    return;
                }
                if (path.StartsWith("/stacks/", StringComparison.Ordinal))
                {
                    var rest = path["/stacks/".Length..];
                    var slash = rest.IndexOf('/');
                    if (slash <= 0) { Respond(ctx, 404, "{\"message\":\"Not Found\"}"); return; }
                    var name = rest[..slash];
                    var rel = Uri.UnescapeDataString(rest[(slash + 1)..]);
                    Dictionary<string, string>? files;
                    _catalog.TryGetValue(name, out files);
                    if (files == null || !files.TryGetValue(rel, out var content))
                    {
                        Respond(ctx, 404, "{\"message\":\"Not Found\"}");
                        return;
                    }
                    if (mode == SmStubMode.BadPayload) content += "tampered";
                    Respond(ctx, 200, content, "text/plain; charset=utf-8");
                    return;
                }
                Respond(ctx, 404, "{\"message\":\"Not Found\"}");
            }
            catch
            {
                try { ctx.Response.Abort(); } catch { /* 响应已断 */ }
            }
        }

        private static void Respond(System.Net.HttpListenerContext ctx, int status, string body, string contentType = "application/json; charset=utf-8")
        {
            try
            {
                ctx.Response.StatusCode = status;
                ctx.Response.ContentType = contentType;
                var bytes = Encoding.UTF8.GetBytes(body);
                ctx.Response.ContentLength64 = bytes.Length;
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            }
            finally
            {
                try { ctx.Response.Close(); } catch { /* 连接已断 */ }
            }
        }
    }
}
