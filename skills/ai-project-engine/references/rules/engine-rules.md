# 引擎级规则（engine-rules）

> **层级**：L1 引擎核心，`.claude/rules/` 下**唯一常驻**规则文件。栈级规则（backend-rules / frontend-rules / selfcheck）与业务级规则由激活的 profile 经挂载机制加入，能力三层叠加：引擎 → 技术栈 → 业务。
> 三层拆分映射总表：`{engine.doc.profile-spec}` §5；profile 契约：`{engine.doc.profile-spec}`。

## 引擎根解析（常驻生效）

**引擎根** = 含 `engine-manifest.json` 的最近目录——复制模式下为项目仓根，插件模式下为插件 payload 目录。
手册与工具引用一律用 `{engine.*}` 槽位，不写死路径：

| 槽位 | 解析 |
|------|------|
| `{engine.root}` | 引擎根绝对路径 |
| `{engine.doc.<逻辑名>}` | manifest `docs` 表：逻辑名 → 引擎根相对路径（profile-spec / pipeline-definition / profile-command-spec / kb-bootstrap / extension-guide / engine-index 等） |
| `{engine.cli}` | manifest `tools.cli`（engine-cli 入口） |

解析失败处置：复制模式项目缺 manifest → 提示补齐（doctor D-14 WARN）；插件模式未定位 → 报「引擎根未定位」。

---

## 一、引擎运行纪律

- ER-01 **叠加原则**：引擎核心（.claude/ 与 engine/）静态文本中禁止出现任何 profile 专名与项目路径；分支逻辑禁止 `if profile == xxx` 式写法。
- ER-02 **槽位纪律**：执行路径上的路径/名词必须槽位化（{engine.*}/{ws.*}/{conv.*}/{kb.*}/{stack.*}/{slots.*}）；保留的参考示例必须以 `📎 参考示例（demo）` 标注，未标注的项目专名视为违规。方法论等示例密集文档可采用**文件级 📎 声明**（文档头部一次性声明全文示例性质，如 design/validation skill）。
- ER-03 **绑定第 0 步**：流水线各阶段（skill/agent）执行前必须完成 Profile 绑定——读 `profiles/{ACTIVE_PROFILE}/profile.yaml` 及依赖栈 manifest，替换槽位后执行；未激活 profile 时引导 `/profile use <name>`。
- ER-04 **文案自然性**：生成的**用户可见文案**（前端 UI 提示/toast/确认框/placeholder/空状态/按钮文字；后端面向用户的错误消息与业务提示）必须直白、有信息量、用户视角，禁三类 AI 味——① emoji/装饰符与感叹号堆叠滥入功能性文案；② 空洞夸赞与同义反复（如"太棒了""请确认您是否确定要…"）；③ 系统腔/翻译腔（如"操作成功完成""这是一个错误"——应说结果与下一步："已保存""名称已存在，请换一个"）。代码注释 / commit 信息 / 开发文档不在约束范围。判定语义归本条；具体禁令词表、正反例与自查项由各栈规则文件落地（Gate 2 经 GR-01 栈规则扫描执行）。

## 二、Gate 1 检查项（设计→代码门控）

> 由 validation skill 执行；检查对象为激活工作区 {ws.*} 的设计文档。
> **本表是 Gate 1 产物质量检查的唯一编号源**（G1-01~G1-11）；design skill 的阶段完成度预检使用 S 系列（S1~S8），见其 SKILL.md Gate 1 节，两套编号不混用。

- G1-01 架构文档是否与模块设计一致
- G1-02 PRD 是否覆盖所有业务场景和角色
- G1-03 API 设计是否完整（路径/请求/响应/错误码）
- G1-04 交互设计是否覆盖所有页面类型（列表/表单/详情/审批）
- G1-05 API 字段与交互规格字段是否对齐
- G1-06 状态机定义是否完整（状态/流转/触发条件）
- G1-07 枚举定义是否统一且无冲突（code+label 格式；API 引用的枚举均在枚举池有定义、无重复）
- G1-08 接口路径是否符合规范（/domain/resource/action）
- G1-09 设计文档 changelog 是否已填写
- G1-10 状态索引（{ws.index}）模块状态是否已更新
- G1-11 跨阶段模型一致性（API 领域对象 ↔ D2 领域模型；PageSpec Action ↔ API 接口）

## 三、门控流程规则（机制层）

> 原校验规则文件 G2-40/41/50~52/60~65 的**机制部分**上提至引擎；具体检查方法（mvn 命令、grep 模式、字段名）由激活栈规则提供。对照：G2-40→GR-01，G2-41→GR-02，G2-50→GR-03，G2-51/52→GR-04，G2-60~65→GR-05/06。

- GR-01 **代码提交前必须执行激活层规则扫描**：按激活链（引擎→栈→业务）枚举规则文件逐项检查，不允许跳过扫描直接提交；发现 CRITICAL 违规必须修复后才可提交。扫描范围：/feature、/pipeline、/validate 覆盖本次交付的全部代码；/fix 的轻量验证只覆盖本次改动的文件（范围外代码沿用上次 Gate 2 的结论，口径见 {engine.doc.pipeline-definition} §7.4），交付报告须注明未跑全量。
- GR-02 **代码变更必须编译通过**：编译命令由激活栈 manifest `stack.build.command` 提供（📎 node-nestjs-mongo 为 `npm run build`）；预有编译错误需先修复再继续。
- GR-03 **新增/修改接口必须补 E2E 测试**：覆盖完整链路（save → list → detail → update → delete）；新增子资源同样必须补测试。
- GR-04 **测试代码必须编译通过**；运行环境不可用时，至少确认测试代码编译通过且测试逻辑与 Controller 路径 + AO 字段一致。
- GR-05 **前后端契约必须逐一对齐**（跨栈契约，机制通用）：Action URL ↔ 接口路径、列表/表单/详情字段 ↔ VO/AO、字典 ↔ 枚举定义、子列表参数 ↔ AO 字段名；具体检查方法见两端栈规则（backend：node-rules NR 系列；vue：selfcheck F-01~07）。
- GR-06 **前后端对齐检查必须在标记前端任务完成前执行并记录结果**，不允许跳过记录。

## 四、门控判定语义

- **PASS** → 继续/交付；**WARN** → 列出建议项，用户确认后继续（确认记录写入报告）；**FAIL** → 阻断，修复后重跑本 Gate。
- 门控报告落 {ws.reports}，状态索引 gates 节记录最近一次结果（schema：`engine/06-engine-docset-design.md` §2.5）。
