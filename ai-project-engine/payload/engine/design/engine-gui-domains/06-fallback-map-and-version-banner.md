# engine-gui 领域视图 — 06 增量：fallback 区块地图 + 版本升级横幅

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-08 |
| 输入源 | 用户 /pipeline："为什么只有 deck-loop 是新的，其它的都是老视图？deck-loop 的 engine-cli 0.4.0 升级不上去 0.5.0？" |
| 决策人 | 引擎维护者（两案各一题经选择题当面确认） |

## 1. 调查结论（2026-11-08 实测）

| # | 现象 | 根因 |
|---|------|------|
| P1 | 7 绑定项目仅 deck-loop 出领域地图 | 三级降级设计：仅 deck-loop 有 domain-model.md（rich+regions）；unigate rich 无域清单（仅实体网格）；**其余 5 项目 fallback 只有树**——观感"老视图" |
| P2 | deck-loop 引擎版本停在 0.4.0 | 挂载清单 `created_with` 是孵化时历史写入；当前引擎 0.5.0；`activateCombo` **无条件重写清单**（core.js 1100 行，无幂等跳过分支）→ 机制没坏，**坏在入口**：「重新激活」只是详情页角落小按钮，列表页 ⚠ 标注无行动入口 |

## 2. 范围决策（已确认）

| # | 决策 | 内容 |
|---|------|------|
| D-V1 | **树升级为区块地图** | archTree depth1=领域区块（每域一色轮转，与 rich 地图同构）、depth2=区块内功能卡（depth3 并为卡内摘要行）；fallback 与 unigate（rich 无 regions）都生效；funcTree 独立面板改为默认收起折叠（信息已在区块卡内）；rich 态已有 regions 不受影响。前端 computed 构造，契约零变更 |
| D-V2 | **版本横幅 + 一键全部升级** | 列表页检测 `created_with` 落后项目出横幅（引擎版本 / 落后数 / 「全部升级」）→ 逐项目幂等重放激活（与详情页「重新激活」同一链路，当前组合原样重写）；失败项（门禁 refused/异常）逐条 toast；详情页按钮保留 |

## 3. 功能需求

| # | 特性 | 验收要点 |
|---|------|---------|
| FR-V1 | fallback 区块地图 | gitid 等出「领域全景」区块地图（区块=depth1，卡=depth2+depth3 摘要），零表格、每域一色；deck-loop 形态不变 |
| FR-V2 | unigate 统一 | 区块地图置于「聚合与库表」上方 |
| FR-V3 | 版本横幅 | 仅列表页；落后 0 项不显示；「全部升级」逐项目 POST /activate（active/stacks 原样重放），完成后 refreshOverview + 汇总 toast |
| FR-V4 | 真实升级 | deck-loop 经横幅升级后 overview 显示 0.5.0（created_with 重写验证） |
| FR-V5 | 升级序列含 sync | 每项目先 POST /sync（挂载副本更新为引擎侧干净模板，未激活项目 sync 失败静默）再 activate；refused toast 携带 reason 摘要（≤80 字） |
| FR-V7 | 实体卡就地展开数据结构（2026-11-08 追加，用户点名「点击模块看聚合根/依赖/1对几」） | 点聚合根实体卡展开：建模判定/与上级关系（隶属+外联=依赖与基数方向）/关键枚举/说明全文/字段全文 + **下属对象联动**（relation 含卡名词元的值对象/实体，中英混名按词元匹配）；无关系与枚举的卡不响应点击；契约增 objects 全量清单（objects[].kind/relation/enums，domain 缺失时以最近 ## 节标题去尾缀兜底） |
| FR-V8 | 依赖图两张（2026-11-08 追加，用户点名「域流程式串接 + 模块依赖关系图」） | ①域间 TD 图（「域间依赖图」toggle，graph TD 自上而下）：节点=域区块（**每域一色填充**，label 去括号后缀），边=related 段解析——纯域名=本域依赖段域；注记含「被引用/被调用/被下发」反向虚线；「全部业务域/全部域」展开为实际各域；图下图例说明边语义。②域内对象 TD 图（有 objects 的域区块「对象依赖图」按钮）：节点=聚合根（**域色实心**）/值对象/子流程（域色描边），边=relation 含其它对象名词元（子指父虚线+**瘦身边标签**：括号前主段/JSON 字段名，截 16 字）。共享 src/mermaid.js 渲染（**串行互斥锁**防并发 render 互毁 + initialize 按主题缓存 + **classDef 禁用 CSS var**（mermaid 不解析）+ 主题随 data-theme，失败降级文本并 toast）；无边对象图附「该域文档未记录对象间关系」提示；无 related/objects 数据的项目不出现按钮 |

## 4.5 实施期根因追记（2026-11-08）

**deck-loop 升不上去的真因是引擎仓栈模板 C-09 违规**：`profiles/node-nestjs-mongo|vue3-engine`
的 rules/agents/skills 共 13 处自带栈专名（`栈归属（X profile）`×10、`L2 技术栈 profile（X）`×3、
`栈级强制规则（X）`×1、跨栈引用 ×1——立 C-09 槽位化红线前的遗留），挂载副本随之带毒 →
activate 前置 check 每次拒绝 → created_with 永不更新。此前用户点「重新激活」即被静默拒（toast 一闪而过）。
修复：模板去名化措辞（`栈归属（激活的技术栈 profile）`/`L2 技术栈 profile`/去括号标题/「在前端栈」），
批量 sed 后自检 0 命中；升级序列前置 sync 使项目仓副本同步为干净版（deck-loop node-rules.md 等已随
sync 更新），activate 通过，deck-loop 实测升至 0.5.0。其余项目（gitid 等已 0.5.0）不受影响。

## 4. 非目标

- 自动静默批量重放（引擎升级后未经确认写各项目清单，越权）；fallback 项目的聚合根/库表面板（文档本就没有）；manifest 实装型项目（source=manifest/cli 不走 created_with 语义）。

## 5. 自检（G1-G5）

目标（全项目统一地图观感 + 版本升级一键可达）✅；范围（§3/§4）✅；单用户 ✅；实体（区块/卡为既有域数据的前端投影，无新持久化）✅；关系 ✅。Gate：实现后真机三态复验 + 升级链路实测（FR-V4），记入 05 报告追记。
