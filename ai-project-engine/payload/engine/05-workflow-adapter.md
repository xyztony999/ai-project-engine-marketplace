# 05 — 执行方式适配（工作流与多代理）

> 引擎流水线有三种执行方式：会话编排、多代理、工作流。哪个能用取决于客户端的能力，本手册规定怎么探测、怎么选、每种方式怎么落地。执行注册表（{engine.doc.pipeline-definition} §6）中 `mode: workflow` / `mode: subagent` 的阶段按本手册执行。
> 脚本模板都在 `{engine.root}/engine/workflows/`：ZCode 用 `pipeline-generic.dwf.ts`（端到端，通用、免实例化）、`pipeline.dwf.ts`（端到端参考模板）、`design.dwf.ts`（设计单跑）与 `fix.dwf.ts`（修复单跑）；DSH 用 `dsh-design.js`（设计四阶段）、`dsh-code.js`（后端与前端并行）与 `dsh-fix.js`（修复）。

## 1. 能力探测（只在主会话执行）

探测决定入口能给用户哪些执行方式。两项能力分开判：

| 能力 | 客户端 | 怎么判 |
|------|--------|--------|
| 工作流 | ZCode | 下面三项全过（D1-D3） |
| 工作流 | DSH | 工具列表里有 `workflow` 工具 |
| 子代理 | ZCode | 工具列表里有 `Agent` |
| 子代理 | Codex | 工具列表里有 `spawn_agent`（也可在终端跑 `codex features list`，看 `multi_agent` 那一行的状态是否为 true） |
| 子代理 | Cursor | 工具列表里有子代理调用工具（`Task`） |
| 子代理 | DSH | 工具列表里有 `subagent` |

工具可能要先加载才出现在列表里（例如 ZCode 的延迟工具）：按名字查一次，查得到就算有。

ZCode 工作流的三项探测，逐项判定并记住不过的是哪一项：

| # | 探测项 | 怎么判 | 不过时的原因表述 |
|---|--------|--------|-----------------|
| D1 | 当前是主会话 | 若你是被 Agent 工具委派进入的子代理（系统提示会说明这一点），直接判不过 | "当前在子代理里执行，子代理不能启动工作流" |
| D2 | dynamic-workflows 技能已启用 | 本会话技能列表里有 `dynamic-workflows`（或 `dynamic-workflows:dynamic-workflows`） | "本会话没有启用 dynamic-workflows 技能——在 ZCode 设置里启用后开新会话" |
| D3 | CreateWorkflow 工具可用 | 按名字查 `CreateWorkflow`：返回工具定义 = 可用；返回未找到 = 不可用 | "本会话没有提供 CreateWorkflow 工具" |

- 某项能力探测不过 → 不提供对应的执行方式，并说明是哪一项不过、怎么恢复。不要说某个客户端"没有"这个能力——是这个会话此刻用不了。
- 用户在 ZCode 选了工作流模式 → 先加载 dynamic-workflows 技能再调用 CreateWorkflow（工具拒绝未加载的调用）。
- 子代理内不做探测、不降级告知：执行方式由入口（主会话）决定后传给执行方。

## 2. 执行方式选择协议（/pipeline 与 /design 的入口，主会话执行）

**所有用户交互都在入口（主会话）做完**，再进入执行。入口顺序：Profile 绑定 → 读执行注册表 → 判定启动模式 → 能力探测（§1）→ 执行方式选择题 → 计划确认。探测与选择题不得委派给子代理（子代理不能启动工作流，也不该向用户提问）。

按探测结果给选项：

| 探测结果 | 选项（默认推荐在前） |
|---------|---------------------|
| ZCode：有工作流，有子代理 | 工作流模式、多代理模式、会话编排模式 |
| DSH：有工作流，有子代理 | 多代理模式、工作流模式、会话编排模式 |
| 只有子代理（Codex、Cursor） | 多代理模式、会话编排模式 |
| 两项都没有 | 会话编排模式 |

三种执行方式：

- **工作流模式**：提交一段脚本，由工作流引擎编排子代理。ZCode 见 §3-§7，DSH 见 §9
- **多代理模式**：主会话自己编排，每个阶段组派一个子代理（§10）
- **会话编排模式**：现有会话内编排（/pipeline 经 pipeline agent，/design 直接按 design skill 步骤），行为与历史版本一致

DSH 默认推荐多代理：它的工作流不能跑命令、不能暂停等用户，门控同样要回到对话里做，两种方式拿到的并行是一样的。用户想要后台运行时再选工作流。

选择题怎么问：有提问工具就用提问工具；没有就把选项作为本轮回复，用户答复后下一轮接着走，不重复已完成的入口步骤。

> 边界：/validate 不设选择题（单次委派场景）；/fix 默认会话轨、不做模式选择题、不用多代理（它的目的是省 token，子代理各自独立消耗 token）；用户点名工作流时才走工作流轨（ZCode `fix.dwf.ts`、DSH `dsh-fix.js`）。

选择结果只影响**执行方式**；阶段输入/产物/落点、`{ws.index}` 状态写回协议在三种方式下完全一致。

## 3. 启动模式 ↔ 工作流机制映射（ZCode）

| 引擎启动模式（{engine.doc.pipeline-definition} §3） | 工作流机制 |
|------|-----------|
| 冷启动 | 新 run：**D0 需求澄清在主会话完成**（对话式澄清不适合无人值守），工作流脚本从 D1 起编排 |
| 断点续跑 | 优先 `ResumeWorkflowRun` 恢复该项目既有 run（`ListWorkflowRuns` 查找）；无可恢复 run 或工作区已偏离时按 `{ws.index}` 剩余阶段构建新脚本 |
| 增量 | `AmendWorkflow`：编辑既有 run 脚本按变更裁剪阶段后修订（命名的子代理缓存导入，未变阶段零 token 重放） |

**事实源纪律**：`{ws.index}` 是断点续跑唯一事实源；工作流 run 状态（completed/stopped/errored）仅是执行层视图，两者冲突时以 `{ws.index}` 为准重新裁剪。/design 单跑的断点续跑/增量同样按 `{ws.index}` 的 stages（requirement/api/interaction）裁剪，只用 design.dwf.ts 的对应阶段。

## 4. 脚本构建规则（ZCode）

执行注册表解析为引擎默认时，直接用通用工作流 `engine/workflows/pipeline-generic.dwf.ts`（见 §4.1，不用手工实例化）；入口计划若临时改过某阶段的 mode / asset / model，或项目需要本节之外的编排，再按参考模板手工实例化——/pipeline 用 `engine/workflows/pipeline.dwf.ts`，/design 用 `engine/workflows/design.dwf.ts`——顺序如下：

1. **注册表 persona 注入**：解析执行注册表后，将各阶段 asset（SKILL.md 分册 / agent 文件）正文作为子代理 system/persona；`mode: session` 的阶段不进工作流（留主会话执行）
2. **槽位替换**：模板中的 {ws.*}/{stack.*}/{conv.*} 等槽位按激活 profile 解析为实际路径
3. **args 声明**：`module`（必填）与 `requirement`（D0 澄清摘要）作为脚本参数
4. **编译验证**：固定逻辑（files/world 部分）可先经 `EvalWorkflowSnippet` 验证；完整脚本提交 `CreateWorkflow`，诊断时**编辑草稿文件后以 path 重交**，不整段重贴

### 4.1 通用工作流（免实例化，ZCode）

`engine/workflows/pipeline-generic.dwf.ts` 是可直接运行的完整脚本：文件头带 `zcode-workflow` 元数据块与参数声明，槽位不在脚本里写死，运行时由内嵌的解析器从项目仓解析。

- **参数**：`repo`（项目仓根绝对路径，必填）、`module`（必填）、`requirement`（D0 澄清摘要，冷启动必填）、`d0Report`（可选）、`scope`（`full` 默认 / `design-only` 到 Gate 1 止）、`warnPolicy`（`continue` 默认 / `pause`）、`engineRoot`（可选）
- **槽位解析**：读项目仓 `.claude/settings.json` 的 `ACTIVE_PROFILE` / `ACTIVE_STACKS`（为空时回退业务 profile 的 `depends`），用引擎自带的 manifest 读取器读各 `profile.yaml`：`workspace.*` / `knowledge.*` / `assets.*` 相对业务 profile 根，栈资产项目仓优先、缺失回退本地用户栈库（旧引擎根只读回退），解析经 `core.resolveStackFile`；代码根按栈的 `requires_env` 与 settings 的 env 值解析；引擎根按 manifest 的 `engine.version` 取插件缓存里版本最高的一份，或用 `APE_ENGINE_ROOT` / `engineRoot` 指定。项目仓未激活 profile 时脚本报错退出，不启动任何阶段
- **与参考模板的差别**：persona 不注入技能全文，而是给「槽位已解析的绑定块 + 方法论文件绝对路径 + 纪律」，由子代理自行读取；栈的 `build.command` 是任意 shell 命令串，由固定的执行器先切到仓根再执行（会话工作区不必是项目仓）；没有后端栈或前端栈时跳过对应分支，两栈都没有或 `scope=design-only` 时在 Gate 1 后结束
- **运行方式**：`CreateWorkflow` 以 `path` 直接提交，或复制到 `~/.zcode/workflows/`（全局）/ 项目 `.zcode/workflows/` 后用 `saved: { name }` 按名运行；入口的执行方式选择、计划确认与 WARN 策略仍在主会话做，结果经参数传入

## 5. Gate 语义映射（ZCode）

| 门控语义 | 工作流实现 |
|---------|-----------|
| PASS → 继续 | 门控子代理 typed result `verdict: "PASS"`，直接进入下一 phase |
| WARN → 用户确认后继续 | `hole()` 暂停，呈现 WARN 建议项；用户确认 proceed 后继续，确认记录由门控子代理写入报告 |
| FAIL → 阻断修复 | `hole()` 暂停；修复路径二选一——a) 用户指派修复后在同 run 内有界循环重跑本 Gate；b) 用户叫停（run 置 stopped），修复后 Resume 或 Amend |
| 门控报告 | 门控子代理按 validation skill 报告模板写 `{ws.reports}/{gate}-{module}-{date}.md` |

子代理执行中被门控/矛盾指令卡死时走 escalation（`ResolveWorkflowQuestion` 回答，脚本本身的缺陷走 AmendWorkflow）。

## 6. 状态回写与交付（ZCode）

- **每阶段归档即回写**：各阶段 ask 的指令中明确包含"产物归档后立即按 {engine.doc.pipeline-definition} §5 更新 {ws.index} 对应 stage/gates"（断电安全，run 中断不丢进度）
- **看板**：`artifact.board` 声明流水线阶段看板，每阶段 `report({stage, status}, ...)` 投射
- **交付**：run 结束发布交付报告 `artifact.markdown`（primary），`return` 按 dynamic-workflows 的 WorkflowReport 形态（conclusion / findings / verified / notCovered）
- **复用**：用户认可某次实例化脚本后可建议 `SaveWorkflow` 存为项目级 `.zcode/workflows/engine-pipeline.dwf.ts`（先征得同意）

## 7. 模型纪律

- 工作流的 `subagent_model`、persona 或 agent 选项里的 `model` **仅在用户明示时设置**（写用户给的名字）；不主动跨 provider 选模型
- 轻量判定类子代理若想换更轻模型，先问用户（模型/provider/节省量），得到肯定再写

## 8. 边界与降级

- **没有工作流工具的客户端**（Codex、Cursor、Claude Code）：不提供工作流模式；有子代理机制时可走多代理模式
- **注册表 mode: workflow 但能力探测不过**：入口改用多代理模式（有子代理时）或会话轨执行同一阶段，并向用户说明是哪一项探测不过
- **子代理不得再启动工作流**；需要拆分的子任务在工作流脚本里以更多子代理表达，或在会话里由入口再委派

## 9. DSH 工作流轨

DSH 自带 `workflow` 工具（默认组合里已启用）：提交一段 JavaScript 脚本，脚本里编排子代理，返回脚本的 JSON 结果。

### 9.1 脚本约定

- 脚本是纯 JavaScript 函数体：不用 TypeScript，不写 export，可用顶层 await，以 `return <JSON>` 结尾
- 提交参数：`meta`（`name` 短横线命名、`description`、可选 `whenToUse` 与 `phases`）、`script`、`args`（JSON 对象，脚本里用 `args` 取）、`run_in_background`
- 钩子只有五个：`agent(prompt, opts)`、`parallel(thunks)`、`pipeline(items, ...stages)`、`phase(title)`、`log(message)`
- `agent()`：给了 `opts.schema` 就返回校验过的对象（JSON Schema，只能用 type / properties / required / additionalProperties / items / enum / const / oneOf），否则返回子代理的最后一段文字；子代理失败时返回 `null`。其他选项：`label`、`phase`，以及 `provider` / `model`（仅在用户明示时设置）
- `parallel()`：零参数函数的数组，并发执行，等全部返回；`pipeline()`：每个条目独立流过各阶段，阶段之间不设屏障，阶段函数收到 `(prev, item, index)`
- 钩子用错会让整个脚本失败，不会变成 `null`。脚本里没有文件、网络、定时器和 Node 接口，活都由子代理干

### 9.2 门控与命令检查放在主会话

DSH 工作流不能跑命令、不能暂停等用户、不做日志和续跑。所以脚本只负责并行和上下文隔离，下面三件事留在主会话：

| 事项 | 做法 |
|------|------|
| Gate 1 | 设计段返回后，主会话执行 validation skill 的 Gate 1 并把判定告诉用户；非 PASS 时等用户决定 |
| 编译与测试 | 代码生成段返回后，主会话自己跑命令，按退出码判断 |
| Gate 2 | 同 Gate 1 |

### 9.3 模板与两段运行

| 入口 | 第一段 | 第二段 |
|------|--------|--------|
| /design | `engine/workflows/dsh-design.js`（D1→D4 串行） | 无 |
| /pipeline | `engine/workflows/dsh-design.js` | `engine/workflows/dsh-code.js`（后端与前端并行），Gate 1 通过后提交 |
| /fix | `engine/workflows/dsh-fix.js`（修复：文档与后端、前端并行；Step 1–3 已在主会话完成） | 无；轻量验证（Step 5）与写回交付（Step 6）回主会话 |

实例化步骤：

1. **槽位替换**：模板里的 {ws.*} / {stack.*} / {engine.cli} 按激活 profile 解析为实际路径；{engine.root} 是含 `skills/` 与 `engine/` 的目录（DSH 技能形态下是技能目录里的 `references/`）
2. **提交**：模板正文作为 `script`，文件头注释里的 META 作为 `meta`，`args` 传 `module` 与 `requirement`
3. **按需裁剪**：断点续跑与增量按 `{ws.index}` 裁剪——只保留未完成阶段的 `agent()` 调用
4. **前后台**：前台提交会阻塞本轮直到脚本结束；`run_in_background: true` 立即返回任务号，完成通知到达后再做主会话里的门控

启动条件：DSH 的系统提示要求用户明确要求才使用 workflow 工具——用户在入口选了工作流模式就是明确要求。

## 10. 多代理轨（子代理编排）

主会话是编排者，每个阶段组派一个子代理；子代理在独立上下文里干活并回报结果。没有脚本，全靠入口下指令，所以任何有子代理机制的客户端都能用。

### 10.1 各客户端怎么派生

| 客户端 | 派生 | 等待与并行 | 备注 |
|--------|------|-----------|------|
| ZCode | Agent 工具 | 发起后在后台运行，完成时通知主会话；同时发起多个即并行 | 可用 general-purpose 类型 |
| Codex | `spawn_agent` | `wait_agent` 等待；同时派生多个即并行 | 官方规定只在你明确要求时才派生——用户在入口选了多代理模式就是明确要求，派生指令里要写明。内置 `worker`（执行）与 `explorer`（只读） |
| Cursor | 子代理调用（`Task`） | 前台调用阻塞到返回；一条消息里发多个调用即并行 | 只读检查用 `readonly: true` 的代理 |
| DSH | `subagent` | `wait_agent` 等待；工具先返回子代理名字，完成时另有通知 | 嵌套深度与并发上限由 DSH 的设置决定 |

### 10.2 拓扑

/pipeline：

1. **设计 D1→D4**：一个子代理连续做完（后一阶段要接着前一阶段的上下文）
2. **Gate 1**：另派一个只读子代理，只查不改
3. **判定不是 PASS**：主会话向你报告并结束这一轮；你答复后下一轮继续
4. **后端与前端**：各派一个子代理，同时派生，等两个都返回
5. **编译与测试**：主会话自己跑命令，按退出码判断
6. **Gate 2**：只读子代理；不是 PASS 时同第 3 步
7. **交付报告**

/design 只做第 1-3 步，止步设计交付。

### 10.3 纪律

- **按注册表派生**：执行注册表里 `mode: subagent` 的阶段才派子代理，`mode: session` 的阶段留在主会话
- **指令自包含**：写清模块名、需求摘要、要读的资产文件路径（design 分册、validation skill、栈编排 agent 文件）、产物落点、状态写回要求。栈编排 agent 是文件，不是已注册的子代理类型——让子代理读文件照做，不把整篇贴进指令
- **子代理不向用户提问**：需要裁决就带着问题清单返回，由主会话转达
- **回写与核对**：产物归档和 `{ws.index}` 写回由子代理按阶段技能完成，主会话回收结果后核对
- **token**：各子代理独立消耗 token，并行省的是时间不是 token
