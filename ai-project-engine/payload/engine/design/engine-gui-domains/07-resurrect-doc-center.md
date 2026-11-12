# engine-gui 领域视图 — 07 老版文档中心复活（doc-center 原样接入）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-09 |
| 输入源 | 用户 /workflow："没有按老版文档中心的功能视图来（去找分拆前的历史记录）+ 只有 deck-loop 是新版视图"；工作流「领域视图返工·老版考古与修复」考古+10 条复核差距 + 用户两题确认（独立页原样复活 / doc-center.json 缺失按架构生成） |
| 执行 | 动态工作流（三路考古→综合→逐条复核→尾洞实施+门禁），主产物见 gap-report |

## 1. 考古结论（全 verified，详见 gap-report）

- **老版真身**：`engine/doc-center/`（gitid `1823959`：doc-center.html 3127 行 + server.js + vendor + defaults/doc-center.json），拆仓（3f98a81）时未携带——用户所指"老版文档中心"即此，非 GUI 状态板。
- **老版形态**：功能视图/文档视图双页签、面包屑；L1 业务域卡横排箭头串接；L2 领域对象关系图（聚合根蓝→实体绿→子实体紫、边标 relation/1:N）+ 鱼骨流程图 + 右侧悬浮锚点；L3 模块详情文档树。数据契约 = 项目仓 `doc-center.json`。
- **关键否定事实**：历史无任何一版完整接线——enterDomain 无 L1 入口、enterModule 为占位、renderL3 死代码；用户记忆是 docs/ 时代实例数据 + 1823959 未接线代码 + 2026-11 FR-V7/V8 的三层叠加。
- **「其它项目没变」真因**：数据而非界面——regions/依赖图仅在 domain-model.md 存在时构造，8 项目仅 deck-loop 有。

## 2. 方案（用户确认）

| # | 决策 | 内容 |
|---|------|------|
| D-R1 | 独立页原样复活 | gitid 1823959 整目录导出至 engine/doc-center/；老页仅 7 处接入必需差异（6 处 fetch 基路径 /api/*→/dc/api/* + loadFuncDoc 深链路径），结构/交互/文案逐字保留 |
| D-R2 | 接入 engine-gui | server.js 挂 /doc-center/ 静态（扩展名白名单+包含校验+301）与 /dc/api/{roots,tree,file,refs,names,domains}（lib/doccenter.js；roots=引擎+注册表 project:<id>，active=该项目 settingsActive） |
| D-R3 | doc-center.json 生成器 | 项目仓 profiles/<name>/doc-center.json 已有则逐字用；缺失从架构合成写盘（rich=DDD 域/对象/关系；fallback=business-arch depth1 域卡+INDEX 模块 spine），_generated 键注明可手工编辑；写失败内存兜底 |
| D-R4 | GUI 入口 | router 认 #/doccenter；App.vue 全屏同源 iframe（/doc-center/）；DomainsSection 头部「完整功能视图」按钮；老页不支持 URL 预选根（checkUrlPath 仅认 ?path=），用自带根签切换 |

## 3. 已知边界（原样保留，非缺陷）

- L2/L3 域详情在老页本就无 UI 入口（/dc/api/domains 数据已按契约就位，后续如需点亮属新特性）；
- vendor 保留历史原件：marked 实测可用、highlight.js 为 CJS 构建仅损失代码高亮（无网未能换浏览器版）、mermaid 为浏览器版；
- 旧 GUI DomainsSection 分区维持 4bcceda 形态不动（与新入口并存，验收后可议去留）。

## 4. 验证

门禁：npm test 18/18（含 doc-center.test.js：静态/越界/roots/tree/file/refs/domains DDD+fallback/落盘/兜底）、build 退出码 0。主会话 IAB：老页直开完整渲染（gitid 合成数据出域流程）；根切 Deck Loop 出 DDD 六域串接；GUI 按钮→#/doccenter→iframe（755px）全通；gitid 仓生成 doc-center.json（_generated）。
