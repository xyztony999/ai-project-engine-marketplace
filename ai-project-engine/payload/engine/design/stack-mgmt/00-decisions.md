# 技术栈管理 — 00 短决策

| 属性 | 值 |
|------|-----|
| 模块 | stack-mgmt（/stack 命令族 + engine-cli stack 子命令） |
| 版本 | v1.0（引擎 0.5.3） |
| 状态 | 已确认 |
| 日期 | 2026-11-12 |

> 需求原话：在管理 profile 的基础上管理技术栈——项目内的可转到 ai-project-engine 管理；在 ai-project-engine 内的可通过会话修改；无关联技术栈的项目可根据项目本身创建新栈并交由引擎管理。

## 决策

| # | 决策 | 内容 | 理由 |
|---|------|------|------|
| SK-1 | 形态 = `/stack` 命令族 + engine-cli `stack <verb>` | 确定性动词（list/scaffold/adopt/forget）代码化委托 CLI（幂等/排除清单/归档/原子写 manifest）；生成式动词（create 分析+填充、edit 会话修改）由 LLM 按契约执行——完全复刻 /profile 的"确定性委托 + 生成式留白"模式 | 与既有命令族一致的心智模型；GUI 已有 #/stacks 视图与向导，CLI/命令补齐会话入口 |
| SK-2 | adopt = **move 语义** | 引擎仓复制成功后项目仓原件移入 `.archived/profiles/<name>-<ts>/`（rename，跨盘降级 copy+rm；绝不直删）；ownership.engine 登记后单一事实源=引擎仓 | 双源（copy）会漂移且 srcRootFor 项目仓优先会遮蔽引擎仓修正；move 保留归档即保留回退路径（复制回去即恢复本地态）；链内占用先 refused 引导 off |
| SK-3 | create = **分析+填充一步可用** | 第一段读项目本体（依赖/构建/目录/env）产栈画像并逐项选择题确认 → 第二段 `stack scaffold`（复用 gui/lib/stack-scaffold 槽位化骨架 + ownership 登记，新建即 check PASS）→ 第三段会话按 03 §4 契约四件套填充实质（编排 agent/specs/api_spec/validation rules/build）→ check 收口 | 用户要"根据项目本身创建"；scaffold 复用 GUI 向导同一实现（单一模板源，C-09 纪律内置） |
| SK-4 | forget 本轮同做 | ownership 去登记 + 目录 → 引擎仓 `archived/<name>-<ts>/`（不删除）；链内占用 refused | adopt 的逆操作对称补齐；去登记后 pack 即刻不分发、项目可自建同名栈 |
| SK-5 | 引擎根注入点 | core.engineSelfRoot 支持 `APE_ENGINE_ROOT` 覆盖（须含 engine-manifest.json，非法回退） | stack 命令的纳管目标是引擎根；测试隔离（不读开发仓真实 profiles）与多引擎场景共用 |

错误码：E-STK-4 非法/非 techstack · 5 引擎根未定位或即引擎仓自身 · 6 引擎仓同名冲突 · 7 forget 目标不存在 · 8 清单缺 ownership.engine（GUI 栈向导的 E-STK-1~3 保持不动）。

## 验证

cli e2e stack.test.js（list 合并视图与 distributed/inChain / scaffold 登记+check / adopt move+排除+归档+占用 refused / forget 去登记+归档 / 用法与不存在 exit 3）+ 全量回归 + 真仓冒烟。
