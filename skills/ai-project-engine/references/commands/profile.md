---
description: 引擎 Profile 管理 — 创建/校验/激活/摘除业务与技术栈 profile。
---

# /profile

管理引擎的可插拔 profile（业务知识库 + 技术栈规范包）。契约：`{engine.doc.profile-spec}`；错误消息表 E-01~E-09：`{engine.doc.profile-command-spec}` §5。

用法：
- `/profile list` — 列出全部 profile 与当前激活链
- `/profile create <name> [--stack a,b]` — 生成 profile 骨架
- `/profile kb <name> --from <材料|--text ...>` — 知识库冷启动：从需求文档/痛点等材料生成 knowledge 四类 + workspace 初始化（可重复，增量合并）
- `/profile check [<name>]` — 契约校验（默认当前激活项）
- `/profile use <name>` — 激活（幂等）
- `/profile off` — 摘除激活，回到纯引擎态
- `/profile sync` — copy 模式下重新同步挂载

## 确定性子命令 → 委托 engine-cli

`list` / `check` / `use` / `off` / `sync` 为确定性操作，已代码化（零依赖，多仓 `--root` / `--json` / 退出码门禁）。
**执行方式：运行对应子命令并解读输出，禁止手工执行挂载/改写等文件操作**（幂等与原子性由工具保证）。
`{engine.cli}` = manifest `tools.cli` 指向的 engine-cli 入口（引擎根定位见 engine-rules.md「引擎根解析」）：

| 命令 | 运行 |
|------|------|
| `/profile list` | `node {engine.cli} list --json` |
| `/profile check [<name>]` | `node {engine.cli} check <name> --json`（name 可省，默认激活项） |
| `/profile use <name>` | `node {engine.cli} use <name>` |
| `/profile off` | `node {engine.cli} off` |
| `/profile sync` | `node {engine.cli} sync` |

解读纪律：
- 以 `--json` 输出为准：doctor/check 报告读 `checks[]{id,status,detail}` 与 `summary`/`verdict`；use 报告读 `status`/`mounts`/`overrides`/`warns`/`note`
- 退出码：`0` 成功 · `1` WARN · `2` FAIL（含 check 有 FAIL、use 被门禁或 E-06 冲突拒绝）· `3` 用法错误
- `use`/`off` 成功后提示用户**重启会话**生效；`use` 的 `warns`（E-07 环境变量缺失 / E-09 symlink 降级）需转述用户
- check 存在 FAIL 时门禁已内建（use 会拒绝），无需另行判断

## create <name> [--stack ...]（生成式，LLM 执行）

1. 校验名称 `^[a-z][a-z0-9-]*$` 且 `profiles/<name>` 不存在
2. 生成骨架（清单见 `{engine.doc.profile-command-spec}` §2：profile.yaml 模板 + CLAUDE.md 知识骨架 + knowledge/ 四目录 + workspace/ INDEX 模板）
3. --stack 写入 depends（默认 = 本地用户栈库（旧引擎根只读回退）+ 项目仓已有的全部技术栈 profile，可显式指定子集）；指定的栈还没安装时提示先 `/stack install <name>` 或到技术栈广场安装（引擎与插件不再预装栈）
4. 输出下一步指引（填 knowledge → 填 slots → /profile check → /profile use）

## kb <name> --from <材料路径|--text "粘贴文本"> [--stack a,b]（生成式，LLM 执行）

知识库冷启动：业务侧无现成 knowledge 时，用需求文档/痛点清单/访谈记录等材料由引擎提取生成。完整机制（提取映射表/分级缺口/增量合并三态/报告模板）：`{engine.doc.kb-bootstrap}`（01 机制设计 + 02 命令契约 + 03 交互流程）。

1. **前置**：`profiles/<name>` 存在；不存在且给了 `--stack` → 先执行 create 骨架；都不满足 → K-03。材料仅接受 .md/.txt（路径不存在/为空 → K-01）
2. **摄取**：逐份登记 `knowledge/source-index.md`（材料|类型|日期|覆盖维度|备注）；可提取量低于阈值（无业务对象线索或无角色/流程线索）→ K-02 终止
3. **生成**：按映射表提取 → knowledge 四类（格式=03-extension-guide §2，头部 kb-generated 元数据注释）+ workspace/INDEX.md 首批模块（status: todo）+ conventions 枚举池/选择服务池草稿（条目 status: draft）
   - 增量三态：引擎生成未改→可更新；人工修订→**永不覆盖**（新材料相关条目进冲突清单逐条人裁决，裁决落 ADR）；新条目→追加去重
   - 无英文名的对象生成英文标识并标 `⚠️假设`
4. **收口（分级）**：关键缺口（核心对象无状态机/角色职责不明/集成方式不明/命名纯假设）→ 开放问题清单**一次一个**逐个澄清，回答落 design-decisions ADR 并回填 knowledge；次要缺口 → `⚠️假设` 标注 + 汇总清单（可现场复核或留待 check C-11）
5. **报告**：生成统计/假设清单/剩余（挂起）开放问题/冲突裁决记录 + 下一步指引（/profile check → /profile use → /design）
6. **纪律**：不生成 BA/AA/FL（/design 职责）；不替代激活后的 D0 澄清；机制文本不含 profile 专名（ER-01）
