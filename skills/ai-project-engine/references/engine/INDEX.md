---
# 引擎仓状态索引（schema 定义：engine/01-pipeline-definition.md §2.5）
pipeline:
  - id: plugin-ization
    title: "插件化改造决策"
    path: "engine/design/plugin-ization/00-decisions.md"
    status: partial
    note: "P1/P2/P3 打包链完成（2026-09-26：清欠+解耦+许可清理+engine-cli pack 双壳产出，真仓实打包验证）；P4 统一市场（2026-11-08：私有市场仓 + pack --target market 单目录三清单 + Cursor 接入脚本 + v* tag CI 发布）；遗留：状态瘦身；发布许可已选定 MIT（2026-11-12 open-source-prep 销项）"

  - id: kb-bootstrap-design
    title: "/profile kb 冷启动机制设计"
    path: "engine/design/kb-bootstrap/README.md"
    status: complete
    note: "PASS 附 W-1/W-2（2026-08-18）；实施完成：profile.md kb 节 + 08 §8 + C-11 + 03 指南/CLAUDE.md 双路径；待真实项目 dogfood"

  - id: engine-gui-redesign
    title: "engine-gui 交互重设计"
    path: "engine/design/engine-gui-redesign/README.md"
    status: complete
    note: "设计 Gate 1 PASS + 实施完成（2026-09-27：三视图/全局引擎设置/改绑/栈直选组合激活）；实施修正：跨仓挂载复用 srcRootFor 回退（不引入 engine:// 锚），另修复 .claude/-only 轻仓不合并引擎随发栈；测试 cli 80 + gui 7 全绿，真仓浏览器实测通过"

  - id: engine-gui-vue
    title: "engine-gui Vue 3 重写 + Electron 退场"
    path: "engine/design/engine-gui-vue/00-decisions.md"
    status: complete
    note: "00-decisions 短决策 + 实施完成（2026-10-02）：Vite+SFC 重写前端（行为与 redesign 版一致，运行时零新增依赖）；Electron 退场 → Tauri 桌面壳（D-6：7.7MB exe，spawn node/端口复用/单实例/Job Object 双保险收尸，强杀与优雅关闭均实测无孤儿）；dist 服务+降级页；测试 7/7 + cli 80/80"

  - id: engine-gui-improvements
    title: "engine-gui 能力增强（孵化向导+可编辑文档+驾驶舱+修复一键化+操作历史）"
    path: "engine/design/engine-gui-improvements/README.md"
    status: complete
    note: "五件套设计 Gate 1 PASS + 实施完成（2026-10-07）：FR-W 孵化向导（独立仓直建/到开跑，D-W7a 实施修正=profile 相对布局）+ FR-D 文档可编辑 + FR-C 流水线驾驶舱 + FR-F 修复白名单（E-07/重激活）+ FR-H 操作历史 jsonl；core 零变更；gui 14/14 + cli 81/81 + 真机向导全链路实测；Gate 2 PASS（05 报告，偏差 4 项闭环）；用户验收后追加 onboarding 增量（见 engine-gui-onboarding）"

  - id: engine-gui-onboarding
    title: "engine-gui 首启向导 + 明暗主题"
    path: "engine/design/engine-gui-onboarding/00-decisions.md"
    status: complete
    note: "短决策 + 实施完成（2026-10-07）：settings 扩 theme/onboarded 双键（校验+保留式写入）；OnboardingModal 三步（引擎位置/父目录/样式风格，皆可跳过）；浅色主题 CSS 变量套 + index 免闪 + 顶栏切换 + mermaid 跟随；gui 14/14"

  - id: engine-gui-stacks
    title: "engine-gui 技术栈管理（全景/详情/新建向导）"
    path: "engine/design/engine-gui-stacks/README.md"
    status: complete
    note: "五件套设计 Gate 1 PASS + 实施完成（2026-10-07）：#/stacks 独立视图（栈卡 manifest/资产计数/usedBy + 详情资产树/文件查看编辑复用 docs 端点）+ 新建向导（引擎仓骨架，模板槽位化=新建即 check PASS，D-S4 不激活）；core/registry 零变更；gui 16/16 + cli 81/81 + 真机清单/详情实测；Gate 2 PASS（05 报告，偏差 2 项闭环）"

  - id: engine-gui-nav
    title: "engine-gui 顶栏重设计 + 导航回归修复"
    path: "engine/design/engine-gui-nav/00-decisions.md"
    status: complete
    note: "短决策 + 实施完成（2026-10-07，stacks 轮验收反馈）：D-N1 顶栏双层化（渐变品牌导航条+半透明胶囊组[项目/技术栈/设置/主题]，参考 debateTimer timer-nav；功能栏仅列表视图）；D-N2 [项目] 常驻导航根治 #/stacks 回不去 bug；主题图标响应式修复（store.theme）；gui 16/16 回归 + 真机四视图互切"

  - id: engine-gui-polish
    title: "engine-gui 设置页修复 + 开源字体统一"
    path: "engine/design/engine-gui-polish/00-decisions.md"
    status: complete
    note: "短决策 + 实施完成（2026-10-07，导航轮验收反馈）：D-P1 字体开源化（Noto Sans SC + JetBrains Mono，OFL @fontsource 打包 12MB 离线内置，系统字体降回退栈；DIST_MIME 补 woff2/woff，--font-mono 收敛 15 处散落）；D-P2 设置页返回钮移除 + 卡片 gap 补齐；gui 16/16"

  - id: skill-orchestration
    title: "技能编排增强（agent 动态化 + 工作流双轨 + 步骤治理）"
    path: "engine/design/skill-orchestration/00-requirement-clarification.md"
    status: complete
    note: "四决策（SO-01~04）+ 实施完成（2026-11-04，引擎 0.5.0）：design 技能拆分（SKILL.md 2432→209 行 + d1~d4 分册）+ 悬空引用清零（check.sh→内联机械自检表 M1~M5 / prd-to-api-design / api-designs 槽位化）+ G1 编号统一（engine-rules G1-01~11 唯一源，design 侧 S 系列）+ 执行注册表（01 §6 三层覆盖，profile execution: 节）+ 插件 agents 声明（pipeline agent → subagent_type）+ ZCode 工作流双轨（05 手册 + workflows/pipeline.dwf.ts 与 design.dwf.ts 双模板，/pipeline 与 /design 双轨入口，/validate 不设工作流轨，codex 降级）"

  - id: doccenter-sync
    title: "doc-center 数据同步（设计变更 → 领域视图刷新）"
    path: "engine/design/doccenter-sync/00-decisions.md"
    status: complete
    note: "短决策 DC-1~3 + 实施完成（2026-11-11，引擎 0.5.2）：engine-cli 新命令 doccenter [--force]（懒加载 gui/doccenter 合成器绑定 core，单一契约实现；带 _generated 重写/手工编辑 WARN 跳过/--force 覆盖/裸仓不落盘）+ design SKILL.md「领域视图同步」总则与 d1（G5/Step5）、d2（落盘节）条件触发点 + pipeline agent 检查点 + 两张工作流模板 D1/D2 ask 注入 + 01 §5 状态协议增行；cli e2e 2 例（生成/重写/保护/force/约束）"

  - id: stack-mgmt
    title: "技术栈管理（/stack 命令族：list/create/adopt/edit/forget）"
    path: "engine/design/stack-mgmt/00-decisions.md"
    status: complete
    note: "短决策 SK-1~5 + 实施完成（2026-11-12，引擎 0.5.3）：engine-cli stack 子命令（list 本地+bundled 合并视图含分发登记/链内占用；scaffold 复用 gui/stack-scaffold 槽位化骨架+ownership 登记；adopt move 语义=引擎仓落位+项目仓原件归档 .archived/；forget 去登记+引擎仓 archived/）+ /stack 命令文档（create=项目本体分析→选择题确认→骨架→按 03 §4 契约会话填充→check 收口；edit=引擎根定位+可编辑面选择+槽位纪律）+ 03-extension-guide §4.1 归属语义 + core.engineSelfRoot 支持 APE_ENGINE_ROOT 覆盖（测试隔离/多引擎）；E-STK-4~8；cli e2e 全链 1 例"

  - id: user-manual
    title: "操作手册（engine/manual/ 8 章）"
    path: "engine/manual/README.md"
    status: complete
    note: "纯文档轮（2026-11-12，引擎 0.5.4 随发版进插件）：按使用旅程 8 章（上手/概念/命令速查/工作台/新项目接入/技术栈生命周期/ZCode 工作流/维护与排障 FAQ），使用者主线+维护者末章；落位 engine/manual/ 一处三渠道（GitHub 浏览 · GUI 文档树自动收录 · 随 payload 分发，collectMd 递归 engine/ 零接线）；通篇中性示例+📎 标注过 C-09"

  - id: copy-naturalness
    title: "文案自然性约束（ER-04 + 各栈文案规约）"
    path: "engine/design/copy-naturalness/00-decisions.md"
    status: complete
    note: "短决策 CN-1~3 + 实施完成（2026-11-20，引擎 1.0.3，经 /design 进入走引擎维护轮）：engine-rules ER-04（用户可见文案三禁令判定语义：emoji/感叹号堆叠·空洞夸赞与同义反复·系统腔翻译腔）+ 四栈规则文件各落地文案节与 Gate2 自查行（前端 §文案节+selfcheck 行 / 后端错误消息节+清单行；详见 design/copy-naturalness 落地清单）+ scaffold 模板按层自动生成文案节（新栈不漏）+ d4 PageSpec 输出补 ER-04 行；范围仅用户可见文案（注释/commit/日志不受约束）；客套敬语未入选（用户未勾）；执行链 d4→栈规则→Gate2 GR-01"

  - id: pipeline-entry-fix
    title: "流水线入口归位 + /fix 修复模式"
    path: "engine/design/pipeline-entry-fix/00-decisions.md"
    status: complete
    note: "短决策 PE-1~5 + FX-1~3（2026-11-24，引擎 1.0.4，经 /design 进入走引擎维护轮）。问题 1 根因：0.5.0 起 pipeline agent 是真子代理，/pipeline 把环境探测与模式选择题带进了子代理（不能启动工作流、不能提问），工作流模式永远选不到——回归由 0.5.0 引入。修正：/pipeline 重排为入口（主会话：绑定/注册表/启动模式/探测三项/模式选择题/计划确认）→ 执行 → 收尾；05 适配手册探测改三项逐项命名（主会话/dynamic-workflows 技能/ToolSearch 查 CreateWorkflow）并如实表述；pipeline agent 去掉阻塞提问工具、不做探测、连续执行到底。问题 2：新增 /fix 与 fix skill（定位→判定受影响面→计划确认→只做受影响项→轻量验证四项→写回），事实源 01-pipeline-definition §7（适用边界/变更类型映射表/轻量验证口径/状态写回，与增量模式共用映射表），执行注册表加 fix 键，GR-01 补扫描范围条款"

  - id: multi-tool-tracks
    title: "多工具执行方式（工作流与多代理：Codex / Cursor / DSH 接入）"
    path: "engine/design/multi-tool-tracks/00-decisions.md"
    status: complete
    note: "短决策 MT-1~8 + 实施（2026-11-24，引擎 1.0.4）。调研（官方来源）：ZCode 与 DSH 有工作流，Codex 与 Cursor 只有子代理；DSH 的 workflow 工具默认启用、脚本为纯 JS（agent/parallel/pipeline/phase/log），不能跑命令、不能暂停等用户、不支持续跑；Codex 只在明确要求时才派生子代理且插件不能带代理定义；Cursor 子代理可并行且插件清单支持 agents。落地：05 适配手册改题为执行方式适配（能力探测按能力分客户端、按探测结果给选项；新增 §9 DSH 工作流轨、§10 多代理轨，原章节编号不变）；DSH 模板 dsh-design.js 与 dsh-code.js 分两段、门控回主会话（控制流测试 6 例）；入口三命令按能力给选项；pipeline agent 被直接点名时不开工；Codex 路由技能、DSH 技能、市场 README、手册同步。未实测：DSH 引擎真实表现、Codex 是否照做派生、Cursor 里 /pipeline 触发命令还是同名子代理"

  - id: engine-gui-wizard-import
    title: "engine-gui 孵化向导想法描述导入文件"
    path: "engine/design/engine-gui-wizard-import/00-decisions.md"
    status: complete
    note: "短决策 D-WI-1~6 + 实施完成（2026-11-12）：向导想法描述「导入文件」（.md/.markdown/.txt，原生 input[type=file] 零新依赖，1MB 上限+直白报错）+ 非空三选确认（替换/追加/取消；store.confirmChoice 多选扩展，confirmAction 二选语义不动）+ 项目名/显示名空位建议（toKebab/firstHeading 推导，过向导既有 NAME_RE 才填）+ src/ideaImport.mjs 纯函数抽离（.mjs 破仓内 commonjs 使 node --test 直测 ESM）；API 契约零变更零新依赖零 server 变更；gui 34/34（基线 26+新增 8）+ vite build 过 + 运行实例已服务新构建；Gate 1 PASS（01 报告）/Gate 2 PASS（02 报告，B-1 真机文件对话框流程留用户验收）"

  - id: engine-gui-localization
    title: "engine-gui 客户端本地化修复（历史时间 + locale 审计 + i18n 决策）"
    path: "engine/design/engine-gui-localization/00-decisions.md"
    status: complete
    note: "短决策 D-L1~4 + 实施完成（2026-11-12）：历史时间本地化（src/timefmt.mjs 纯函数 Intl.DateTimeFormat 跟随系统 locale，HistorySection 旧 fmtTs UTC 切串 bug 修复——UTC+8 下 16:30 操作复现显示 16:30）+ 全客户端审计唯一违规实锤（detail dump/addedAt/generatedAt 豁免在档）+ i18n 暂缓决策落档+cli README 路线条目 6；API/存储零变更零新依赖；gui 39/39（基线 34+新增 5）+ vite build 过 + 运行实例真机 DOM 断言/截图留档；Gate 1 PASS（01 报告）/Gate 2 PASS（02 报告）"

  - id: engine-i18n
    title: "engine 双语国际化（gui + cli 中英文）"
    path: "engine/design/engine-i18n/00-requirement-clarification.md"
    status: complete
    note: "D-L4 触发条件正式执行轮，设计+实施完成（2026-11-12）：自建轻量 dict 双端分置（cli/lib 355 键 + gui/src 392 键，零运行时新依赖；D-I1 届时重估=维持自建不引 vue-i18n）+ 三入口（CLI --lang>ENGINE_LANG>环境链兜底 zh-CN；GUI settings.lang 三选+localStorage 双写沿 theme，t() 响应式切换免刷新）+ 全量翻译注释文档不译（豁免 X-1~4：Tauri 静态窗口标题/CLAUDE.md 绑定区与生成资产契约面/markdown 文档内容/品牌专名）+ 既有断言零改动（进程内 zh-CN 钉扎语义）+ USAGE 惰性求值修复 + 历史时间接 resolvedLang（语言即 locale 单一事实源）；cli 96/96（87 既有+9 i18n 专项）+ gui 46/46（39 既有+7 i18n 专项）+ vite build（217KB/gzip 73KB，字典 45KB 源码级）；真机 CLI 双语/server lang 全链实测通过，en 整站目检留用户验收；Gate 1 PASS（04 报告）/Gate 2 PASS（05 报告）"

  - id: engine-gui-addflow
    title: "engine-gui 项目添加流重设计（右下 FAB + 独立添加页）"
    path: "engine/design/engine-gui-addflow/00-decisions.md"
    status: complete
    note: "短决策 D-AF-1~7 + 实施完成（2026-11-12）：列表页顶部工具条退役 → 右下 Material 风格 FAB（品牌渐变 #3b6fd4→#7c5cd6，fixed 视口右下、focus-visible 白环/reduced-motion 可达）唯一入口 → #/add 独立添加页双区（手动添加已有项目[目录对话框+路径+备注→回列表+toast] / 从想法新建[WizardSteps 页内化三步向导，WizardModal 退场删除，ideaImport 链零改动]→创建跳详情）+ 刷新总览迁导航条右端安静小钮（列表视图专属）+ 空态引导文案 + 路由/导航 tab/窗口标题联动；API 契约零变更零新依赖；gui 39/39（基线保持）+ vite build 过 + 运行实例新构建 DOM 断言（#/ 无 add-form 有 add-fab；#/add 双区无 modal-mask）+ 深链回归 + 截图留档；Gate 1 PASS（01 报告）/Gate 2 PASS（02 报告，B-1 真机目录对话框全流程留用户验收）"

  - id: engine-gui-refresh
    title: "engine-gui 状态面刷新修复（操作后徽章即时跟真值）"
    path: "engine/design/engine-gui-refresh/00-decisions.md"
    status: complete
    note: "短决策 D-R1~5 + 实施完成（2026-11-12，增量 bug 修复轮）：考古定层——服务端 /api/overview 逐项目实时 core.doctor 重算无缓存（refreshOverview 拉回即真值），缺口纯在前端触发点（OpsSection.run 原仅 off emit refresh，sync 翻转判定后徽章陈旧=用户实测；ReportPanel applied 一键修复两宿主仅就地更新）→ 修复=两组件接线（run 成功一律 emit + onApplied 补 emit）+ 服务端零变更；其余操作面全审计已接零缺口；API 契约零变更零新依赖；新增 refresh.test.js（服务端新鲜度契约锁回归）；gui 45/46（新增 1 绿；唯一失败=i18n 轮并行 WIP 引用完备性，非本轮）+ vite build 过 + 47730 运行实例已服务新构建 + Edge headless CDP 点击走查五断言全 PASS（漂移 FAIL→sync 徽章即时 PASS→doctor 报告/徽章一致→列表卡同变）+ 截图四张留档 + deck-loop 只读 doctor 真值对拍一致；与 i18n/localization/addflow 三轮 WIP 文件零交集；Gate 1 PASS（01 报告）/Gate 2 PASS（02 报告）"

  - id: open-source-prep
    title: "开源准备（脱敏 + README + MIT）"
    path: "engine/design/open-source-prep/00-decisions.md"
    status: partial
    note: "四决策（D-O1~4）+ 脱敏实施完成（2026-11-12）：旧后端技术栈整删（硬痕迹随目录清除）+ 迁移史设计集退役（承重规格迁 engine/06、07）+ 前端随发栈/引擎技能/规格全面中性化（组件族/字典前缀/业务示例域换中性名）+ doc-center 复活目录保留并补 NOTICE（vendored 三方库许可声明）+ README 开源版重写 + LICENSE（MIT, Xinyi Zhang）+ cli/gui package.json license 字段；余：等 cli i18n 轮测试全绿 → orphan 重建 + bundle 备份 + 删本地备份分支 + 强推"

reference:
  - title: "Profile 契约"
    path: "engine/02-profile-spec.md"
  - title: "执行方式适配手册（工作流与多代理）"
    path: "engine/05-workflow-adapter.md"

modules:
  # 引擎自身元模块
  - name: engine
    domain: platform
    stages:
      requirement: { status: complete, note: "v2.0 设计定稿（剥离→删除，D-05~D-08）" }
      api: { status: complete, note: "Profile 契约（manifest/槽位/激活/check 门禁）" }
      interaction: { status: complete, note: "/profile 命令族 + CLAUDE.md 注入链" }
      backend: { status: complete, note: "Profile 契约 API（manifest/槽位/激活序列）；文档中心能力由 gui/server.js + engine/doc-center/ 承接（2026-11-09 老版复活接入）" }
      frontend: { status: partial, note: "文档浏览/状态板：GUI 内置视图 + 老版文档中心 /doc-center/ 独立页（2026-11-09 复活接入）" }
      validation: { status: complete, note: "终验FR-E E1/E2/E3全部PASS（2026-08-17）；迁移勾选清单已随开源准备退役（2026-11-12）" }
    gates:
      gate1: { status: pass, note: "v1.0/v1.1/v2.0/v2.1 四检 PASS" }
      gate2: { status: todo }

  - name: engine-cli
    domain: platform
    stages:
      requirement: { status: complete, note: "计划①（core 库+CLI→GUI）讨论定稿，见根 README/engine/cli/README.md" }
      api: { status: complete, note: "JSON 报告契约（doctor 13 项 D-01~D-13 + check 11 项 C-01~C-11 + use/off/sync 动作报告，字段只增不删）" }
      interaction: { status: complete, note: "doctor/list/check/use/off/sync 全上线（--root/--json/退出码门禁）；profile.md 已委托 engine-cli，create/kb 保留 LLM" }
      backend: { status: complete, note: "lib/core.js 唯一逻辑层 + lib/yaml.js 极简解析器（含 INDEX dash-map/流式 map），零依赖，66 测试" }
      frontend: { status: partial, note: "web 工作台已上线（engine/gui）；Tauri 桌面壳已上线（engine-gui-vue D-6，真客户端化 0.5.0 一体化标题栏）" }
      validation: { status: complete, note: "node --test 66/66；真仓 use（当前激活业务）幂等 + doctor 13/13 全 PASS（2026-09-26）" }
    gates:
      gate1: { status: pass, note: "use/off/sync 端到端幂等验证（12 场景 e2e，2026-09-26）；engine-i18n 双语输出 Gate 1 PASS（04 报告，2026-11-12）" }
      gate2: { status: todo }

  - name: engine-gui
    domain: platform
    stages:
      requirement: { status: complete, note: "计划⑤ + engine-gui-redesign（三视图/引擎设置/改绑/栈直选）+ engine-gui-vue（Vue 3 重写/Electron 退场）+ engine-gui-improvements（孵化向导等五特性，已设计待实施——见 design 索引）" }
      api: { status: complete, note: "本机 REST（注册表/总览/五操作/文档四端点/settings/PATCH-root/activate）+ www-dist 静态层 + /vendor/mermaid；API 经 lib/engine.js 动态取 core；改进轮契约增补 wizard/catalog/pipeline/fix/history/doc-write（未实施）" }
      interaction: { status: complete, note: "Vue 3 + Vite SFC 三视图（src/：ListView/DetailView[Ops·Activate·Docs]/SettingsView，hash 路由自实现）；Tauri 壳一体化标题栏为唯一客户端形态（真客户端化 0.5.0：无边框窗口+窗口控制；--open=app 浏览器形态已退役）" }
      backend: { status: complete, note: "server.js（127.0.0.1，dist 服务+降级页；--open 启动器已随浏览器形态退役）+ engine/registry/docs/md 库 + improvements 四 lib（scaffold/pipeline/history/fixes，2026-10-07）；运行时依赖仅 mermaid；e2e 13 例" }
      frontend: { status: complete, note: "Vue 3 构建产物 91KB（gzip 35KB）；vue/vite/plugin-vue 为 devDeps（构建期打包，运行时零新增）；mermaid 未装依赖时降级源码显示" }
      validation: { status: complete, note: "e2e 13/13 + cli 81/81 + 真机实测（2026-10-02 Vue 版三视图；2026-10-07 improvements：向导 demo-live 全链路/修复/驾驶舱/历史）" }
    gates:
      gate1: { status: pass, note: "redesign 设计集 Gate 1 PASS（2026-09-27）；engine-gui-vue 走 00-decisions 短决策（实现层置换，契约不变）；engine-gui-improvements Gate 1 PASS（2026-10-07，W-1/W-2 当场收敛）；engine-gui-wizard-import Gate 1 PASS（2026-11-12）；engine-gui-localization Gate 1 PASS（2026-11-12，G1 7 PASS/4 N-A）；engine-gui-refresh Gate 1 PASS（2026-11-12，G1 8/8 适用项）；engine-i18n Gate 1 PASS（2026-11-12，适用子集 CT/S 全过）" }
      gate2: { status: pass, note: "测试全绿 + 深链三视图实测；improvements 轮 Gate 2 PASS（05 报告：机制层 4/4 + AL 4/4 + 偏差 4 项闭环，2026-10-07）；wizard-import 轮 Gate 2 PASS（2026-11-12）；engine-gui-localization Gate 2 PASS（02 报告：GR 机制层全过 + 真值源对拍/DOM 断言，2026-11-12）；engine-gui-refresh Gate 2 PASS（02 报告：GR 6/6 + CDP 点击走查五断言 + deck-loop 真值对拍，2026-11-12）；engine-i18n Gate 2 PASS（05 报告：cli 96/96 + gui 46/46 + build，CLI/server 双语真机实测，en 目检留用户验收，2026-11-12）" }
---
