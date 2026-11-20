# 文案自然性约束 — 00 短决策

| 属性 | 值 |
|------|-----|
| 模块 | copy-naturalness（ER-04 + 各栈文案规约落地） |
| 版本 | v1.0（引擎 1.0.3） |
| 状态 | 已确认 |
| 日期 | 2026-11-20 |

> 需求原话（经 /design 进入，D0 澄清收敛）："需要对每一个前后端规则加约束——写这种指示/提示/引导的语句时必须约束 AI 不能乱加 AI 味的提示，要用人看得懂的话术去写。"
> 📎 全文级参考实现声明（现存栈实名）：落地清单中的栈规则文件路径为引擎仓现存栈的实名引用（非示例），按 C-09 文件级声明约定放行。

## 背景缺口

生成代码中的用户可见文案（toast/提示/确认框/placeholder/空状态/错误消息）时常带 AI 味——emoji 装饰、感叹号堆叠、"太棒了"式空洞夸赞、"请确认您是否确定要…"同义反复、"操作成功完成"系统腔。既有规则体系（engine-rules + 4 栈 rules）零文案自然性约束。

## 决策（用户三题确认，2026-11-20）

| # | 决策 | 内容 | 理由 |
|---|------|------|------|
| CN-1 | 两层落点 | engine-rules 新增 **ER-04 文案自然性**（机制层：定义用户可见文案范围 + 三类禁令判定语义）；各栈规则文件落地节（禁令正反例 + 自查项 + Gate 2 grep 行） | 既有"机制引擎、方法栈"分层纪律（02-spec §5.2）；新栈 scaffold 模板自动带文案节，不漏 |
| CN-2 | AI 味 = 三类禁令 | ① emoji/装饰符与感叹号堆叠滥入功能性文案；② 空洞夸赞与同义反复；③ 系统腔/翻译腔（应说结果与下一步）。**客套敬语未选入**（用户明确未勾） | 词表保持最小可执行；正反例驱动而非穷举 |
| CN-3 | 范围 = 仅用户可见文案 | 前端 UI 文案 + 后端面向用户的错误消息/业务提示；**代码注释 / commit 信息 / 开发文档不在范围**（注释另有既定规范体系）；日志写给开发者，同样不受约束 | 与"指示/提示/引导语句"的原始诉求对齐，避免与注释规范打架 |

## 落地清单

| 文件 | 变更 |
|------|------|
| `.claude/rules/engine-rules.md` | ER-04（运行纪律第 4 条） |
| `profiles/vue3-engine/rules/frontend-rules.md` | §1.6 用户可见文案（三类禁令表 + 自查 3 项） |
| `profiles/vue3-engine/rules/selfcheck.md` | F-32 自查行（三、UI/UX 合规） |
| `profiles/go-vue3/rules/frontend-rules.md` | §4.6 + Gate 2 清单 F-07 |
| `profiles/go-vue3/rules/backend-rules.md` | §6 面向用户的错误消息（原 6/7 节顺延为 7/8）+ Gate 2 清单 G-08 |
| `profiles/node-nestjs-mongo/rules/node-rules.md` | NR-14（WARN 级） |
| `profiles/react-vite-web/rules/frontend-rules.md` | R6 |
| `engine/gui/lib/stack-scaffold.js` | rulesTemplate 按层自动生成文案节（新建栈不漏） |
| `.claude/skills/design/d4-interaction.md` | Step 5 输出 PageSpec 处补 ER-04 文案约束行 |

执行链：设计期 d4 PageSpec 文案按 ER-04 → 代码期栈规则约束 → Gate 2 经 GR-01 栈规则扫描（机械 grep 词表 + 人工读自然度）。
