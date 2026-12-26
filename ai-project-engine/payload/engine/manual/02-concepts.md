# 02 核心概念

> 五个概念读懂引擎：流水线、profile 三层、槽位、状态索引、门控。读完日常使用不迷路。

## 1. 流水线：需求到代码的固定旅程

```
D0 需求澄清 → D1 架构 → D2 PRD → D3 API → D4 交互 → [Gate 1]
→ B1-B7 后端代码 → F1-F4 前端代码 → [Gate 2] → 交付
```

- 每个阶段的**输入是上一阶段的产物**（D3 吃 D2 的领域模型，D4 只吃 D3 的 API 文档）
- **B 和 F 互相独立**——后端不依赖前端产物，可以并行（ZCode 工作流模式会自动并行，见第 7 章）
- 阶段定义/产物落点的唯一事实源：[engine/01-pipeline-definition.md](../01-pipeline-definition.md)

## 2. profile 三层：引擎的插拔知识体系

| 层 | 是什么 | 谁维护 | 例子 |
|----|--------|--------|------|
| L1 引擎 | 流水线机制 + 设计方法论（本插件） | 引擎维护者 | design/validation 技能、门控规则 |
| L2 技术栈 | 某套技术规范包（type=techstack） | 独立栈仓（官方/社区）+ 本地用户栈库（按需安装/自建） | 一个 Java 微服务栈、一个 Node 单体栈 📎（官方栈在独立栈仓 `ai-project-engine-stacks`，装进本地栈库后使用） |
| L3 业务 | 某个项目的知识库 + 工作区约定 | 项目自己 | `profiles/<你的项目>/` |

激活 = 把 L2+L3 挂载进当前会话：**一次激活一个业务 profile + 若干技术栈**。
规则的叠加顺序也是这个顺序（引擎 ⊕ 栈 ⊕ 业务）。

技术栈的来源是独立栈仓与本地用户栈库（`%USERPROFILE%/.ai-project-engine/stacks/`）：引擎和插件不再内置任何栈，缺栈先装（客户端「技术栈广场」或 `stack install <name>`）；项目仓里的 `profiles/<name>/` 只放业务 profile 与本项目自建栈，项目仓同名栈优先于本地栈库。

## 3. 槽位：文档里的占位符

引擎资产是静态文本，不写死任何项目路径。文档里看到的 `{ws.api}`、`{stack.api_spec}`、`{engine.cli}`
都是**槽位**——执行时按激活 profile 的 manifest 替换（`{ws.*}`=工作区路径，`{stack.*}`=栈配置，
`{engine.*}`=引擎根/手册/工具）。所以同一套技能可以在任何项目上跑。

## 4. 状态索引 INDEX.md：断点续跑的事实源

每个项目的工作区有一份 `INDEX.md`，机器读写：

- `modules`：每个模块六个阶段（requirement/api/interaction/backend/frontend/validation）+ 两个门控的状态
- **断点续跑**：任何命令重入时读它，跳过已完成阶段
- 每阶段产物归档后立即写回（断电安全）——中断了不丢进度

## 5. 门控 Gate：质量关卡

| Gate | 位置 | 查什么 | 判定 |
|------|------|--------|------|
| Gate 1 | D4 之后、代码之前 | 设计产物质量（架构一致性/PRD 覆盖/API 完整/契约对齐等 G1-01~11） | PASS 过 / WARN 确认过 / FAIL 修了重跑 |
| Gate 2 | 代码之后、交付之前 | 代码规则扫描 + 编译 + 测试 + 前后端契约对齐 | 同上 |

- 检查项编号唯一源：`.claude/rules/engine-rules.md`（G1 系列 + GR 系列）
- 门控报告落 `workspace` 的 reports 目录，是一次快照

## 6. 领域视图数据（doc-center.json）

工作台的领域视图/功能视图读项目仓 `profiles/<项目>/doc-center.json`。引擎生成器只在该文件**缺失**时
自动合成；`/design` 变更领域架构后会运行 `engine-cli doccenter` 刷新它（手工编辑过的文件会提示并等
`--force`）。细节见 [03 命令手册](03-commands.md)的 doccenter 节。

## 7. 项目文档、发布与安全铁律（DR-01~DR-04 + ER-04/ER-05）

引擎规则第五节与两条项目铁律，适用于所有接入项目（含引擎仓自己）：

- **RELEASING.md（DR-01）**：涉及发版的项目都要有一份发版规则（仓库根或 `docs/RELEASING.md`）——
  哪些改动才发版、版本号规则、发版前检查、打 tag / 部署步骤、验证与回滚
- **开源发布前检查（DR-02）**：开源项目发版前必须有 `LICENSE`、`CONTRIBUTING.md`，README 顶部有开源 badge（License；有 CI / Release 的补对应徽章）
- **功能调整同步文档（DR-03）**：改了用户可见功能、命令、参数、页面、接口或部署方式，同一交付里把 README 和对应文档一起更新
- **设计变更同步领域视图（DR-04）**：/design 阶段改了领域划分、DDD 归类、聚合根/领域对象或库表映射后，运行 `engine-cli doccenter` 刷新 `doc-center.json`
- **人话文案（ER-04）**：所有指引、提示、警告与用户可见文案都用人话写，说清结果与下一步；禁 emoji/感叹号堆砌、空洞夸赞、系统腔/翻译腔
- **敏感信息零明文、零入库（ER-05）**：服务器地址/端口、账号密码、token/密钥、Cloudflare wrangler 配置等不得写进代码/文档/测试，也不得进 git 或推送远端；只放本地 git-ignored 配置或环境变量 / Secrets
