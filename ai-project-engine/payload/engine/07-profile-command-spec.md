# 07 — /profile 命令完整规格

> 📎 全文级参考示例声明：文中出现的具体栈名与演示名（demo 等）均为示例，非引擎核心的运行时依赖。

| 属性 | 值 |
|------|-----|
| 模块 | engine |
| 版本 | v2.2 |
| 状态 | 稳定 |
| 日期 | 2026-11-12 |
| 前置 | profile 契约（02-profile-spec.md §4 激活机制/§6 check 门禁）；/profile 命令概览。本文档给出**可直接落盘**的完整规格 |

---

## 1. .claude/commands/profile.md 目标全文

````markdown
---
description: 引擎 Profile 管理 — 创建/校验/激活/摘除业务与技术栈 profile。
---

# /profile

管理引擎的可插拔 profile（业务知识库 + 技术栈规范包）。

用法：
- `/profile list` — 列出全部 profile 与当前激活链
- `/profile create <name> [--stack a,b]` — 生成 profile 骨架
- `/profile kb <name> --from <材料|--text ...>` — 知识库冷启动（可重复，增量合并）
- `/profile check [<name>]` — 契约校验（默认当前激活项）
- `/profile use <name>` — 激活（幂等）
- `/profile off` — 摘除激活，回到纯引擎态
- `/profile sync` — copy 模式下重新同步挂载

## 通用前置
读取 .claude/settings.json 的 env.ACTIVE_PROFILE / ACTIVE_STACKS 作为当前态；
挂载事实源 = .claude/.profile-mounts.json（缺失时按"链接指向 profiles/ 的项"兜底识别）。

## list
合并三源列出 profile：项目仓 profiles/*/profile.yaml、本地用户栈库（默认 ~/.ai-project-engine/stacks/）、旧引擎根只读回退（legacy）；
输出表格：名称|类型|title|depends|是否激活（来源与落点细分看 --json 的 origin/location：project/library/engine）。
项目仓无 profiles/ 目录时仍会列出本地栈库与旧版内置栈；三源都为空 → 提示先 /profile create。

## create <name> [--stack ...]
1. 校验名称 ^[a-z][a-z0-9-]*$ 且 profiles/<name> 不存在
2. 生成骨架（清单见本文 §2）
3. --stack 写入 depends（默认全部技术栈）
4. 输出下一步指引（填 knowledge → 填 slots → check → use）

## kb <name> --from <材料|--text ...> [--stack a,b]
知识库冷启动（完整机制见 kb-bootstrap 设计集 `{engine.doc.kb-bootstrap}`，见 §8）。

## check [<name>（默认 ACTIVE_PROFILE；未激活报错 E-02）]
执行 C-01~C-11（见本文 §5 错误消息表 + 02-profile-spec §6），
输出：逐项结果 + 汇总 PASS/WARN/FAIL。存在 FAIL → 提示禁止 use。

## use <name>
1. 前置：check 无 FAIL（跳过则先执行 check）
2. 按本文 §3 操作序列执行（幂等：先清理旧挂载）
3. 输出激活报告（D4 §2.1 模板）+ 提示重启会话

## off
清理全部挂载与注入行，清空 ACTIVE_PROFILE/ACTIVE_STACKS，写回 mounts 文件为空态。

## sync
按 mounts 记录逐条处理：copy 模式下内容与源不一致的记录重新复制，一致的（含只差换行符的）不重写；symlink 模式目标不是链接时重建链接。
源文件在项目仓和本地用户栈库（旧引擎根只读回退）都找不到的记录会被跳过，已挂载的文件原样保留；结果报 `partial`、退出码 2，并列出跳过的记录。
常见原因是这条记录用到的栈还没安装（引擎和插件不再预装技术栈）：到技术栈广场或运行 `stack install <name>` 装进本地栈库后再 sync，按 doctor 的 D-08 提示处理。
````

## 2. /profile create 骨架清单

```
profiles/<name>/
├── profile.yaml          # 按 D3 §2.4 模板预填：name/title/depends；knowledge+workspace+slots 留 TODO 占位
├── CLAUDE.md             # 知识注入骨架：四类知识 index 引用 + "待填写"标记
├── knowledge/
│   ├── business-concepts/index.md   # 模板：对象表(对象|英文|定义)+单据状态机表+角色表
│   ├── design-decisions/index.md    # 模板：ADR 表(编号|决策|影响)
│   ├── service-pool/index.md        # 模板：标识|路径|域|返回结构
│   └── architecture-choices/index.md# 模板：领域划分表+技术栈版本表
├── rules/.gitkeep        # 业务规则（可空）
├── skills/.gitkeep       # 业务技能（可空）
└── workspace/
    ├── INDEX.md          # 按 engine/06-engine-docset-design.md §2.5 schema 生成空 modules + pipeline 导航
    ├── 00-architecture/  # .gitkeep
    ├── 01-solution/common-spec/  # .gitkeep
    ├── 02-detailed/{prd,api,interaction}/  # .gitkeep
    └── 05-reports/       # .gitkeep
```

## 3. /profile use 操作序列（幂等，D3 §4.1 的可执行版）

```
1. 解析目标链 L = [profiles/<name>] + depends 递归（栈在前）
   失败 → E-03/E-04/E-05
2. 清理旧挂载：读 mounts 文件，逐项删除 dst（symlink 删链接；copy 删文件），
   清空根 CLAUDE.md Profile 绑定区的 @import 行
3. 逐层挂载（层序 = L 逆序，先栈后业务）：
   对 manifest 的 assets.{skills,agents,rules,commands} 每项：
     dst = .claude/<dir>/<item 名>
     已存在且非本机制挂载 → E-06 冲突
     尝试 symlink；失败（Windows 无权限）→ 降级 copy 并记 mode
4. 写 settings.json：ACTIVE_PROFILE=<name>；ACTIVE_STACKS=<栈列表>
5. 校验各栈 requires_env → 缺失收集为 WARN（附示例修复命令）
6. 重写根 CLAUDE.md Profile 绑定区（模板见 §4）：
   @import 顺序 = 栈 inject（如有）→ 业务 inject
7. 写 .claude/.profile-mounts.json（schema 见 §6）
8. 输出激活报告；提示重启会话
```

## 4. 模板全文

### 4.1 根 CLAUDE.md「Profile 绑定区」（激活时重写）

> 📎 模板中 `demo` 仅为演示名（本仓库默认**无激活 profile**；初始态该区显示"未激活——运行 /profile use <name>，或 /profile create <name> 接入新项目"）。

````markdown
## Profile 绑定

当前激活：**demo**（business）+ node-nestjs-mongo, vue3-engine（techstack）

@profiles/demo/CLAUDE.md

> 引擎各阶段执行前，按 skills 内「Profile 绑定」节完成槽位替换（manifest：profiles/demo/profile.yaml）。
> 切换/摘除：/profile use <name> / /profile off
````

### 4.2 引擎 skill 头部「Profile 绑定」节（统一插入 design/validation 等引擎 skills）

````markdown
## Profile 绑定（执行本 skill 前的第 0 步）

1. 读 .claude/settings.json：env.ACTIVE_PROFILE / ACTIVE_STACKS。
   未激活 → 终止并提示：请先运行 /profile use <name>。
2. 读 profiles/{ACTIVE_PROFILE}/profile.yaml 及 ACTIVE_STACKS 各栈 manifest。
3. 将本 skill 正文中的槽位替换为 manifest 值后执行：
   | 槽位 | 来源 |
   |------|------|
   | {ws.architecture}/{ws.prd}/{ws.api}/{ws.interaction}/{ws.reports} | workspace.stages.* |
   | {ws.index} | workspace.index |
   | {conv.enum_pool}/{conv.common_enums}/{conv.select_pool} | workspace.conventions.* |
   | {kb.*} | knowledge.sections |
   | {stack.build_cmd} | techstack.stack.build.command |
   | {stack.code_root}/{stack.frontend_root} | env BACKEND_ROOT/FRONTEND_ROOT |
   | {slots.*} | business.slots |
4. 正文含「📎 参考示例（demo）」标注的区块仅助理解，不作为执行依据。
````

## 5. 错误消息表

| # | 触发条件 | 消息（含修复指引） | 级别 |
|---|---------|-------------------|------|
| E-01 | manifest 不存在/不可解析/apiVersion 不支持 | `profile <name> 缺少有效 profile.yaml（apiVersion 1）— 参照契约 §2 修复` | FAIL |
| E-02 | 未激活即执行 check（无参）/use 依赖操作 | `无激活 profile — /profile use <name> 或 /profile check <name>` | FAIL |
| E-03 | depends 引用不存在 | `依赖缺失：<stack> — 检查 profiles/ 目录或 manifest depends 拼写` | FAIL |
| E-04 | 依赖环 | `依赖成环：<链路> — 业务 profile 只能依赖 techstack` | FAIL |
| E-05 | business 依赖 business | `<x> 是 business 类型，不可被依赖` | FAIL |
| E-06 | 挂载名冲突（非本机制文件占位） | `.claude/<dir>/<name> 已存在且非挂载产物 — 冲突详情见激活报告` | FAIL |
| E-07 | requires_env 缺失 | `环境变量 <VAR> 未配置 — 示例：settings.json env 节添加 "<VAR>": "<路径>"` | WARN |
| E-08 | knowledge/conventions 引用文件缺失 | `<path> 不存在 — 先填充或修正 manifest 引用` | FAIL |
| E-09 | symlink 失败降级 copy | `符号链接不可用，已降级为复制模式 — profile 资产更新后需 /profile sync` | WARN |

## 6. .profile-mounts.json Schema

```json
{
  "apiVersion": 1,
  "active": "demo",
  "stacks": ["node-nestjs-mongo", "vue3-engine"],
  "mounts": [
    { "layer": "business", "src": "profiles/demo/skills/business-code", 
      "dst": ".claude/skills/business-code", "mode": "symlink | copy" }
  ],
  "claudemd_imports": ["@profiles/demo/CLAUDE.md"],
  "created_with": "apiVersion 1",
  "ts": "ISO-8601"
}
```

**兜底规则**：文件缺失/损坏时，按".claude/{skills,agents,rules,commands}/ 下符号链接指向 profiles/ 的项"识别并清理（Linux/macOS 可靠；Windows copy 模式无法可靠识别，要求保留本文件——/profile use 幂等重跑可重建一致性）。

## 7. 幂等性与一致性

| 场景 | 保证 |
|------|------|
| use 同名重跑 | 先清理后重建，结果一致（修复手段） |
| use 中途中断 | mounts 文件最后写 → 下次 use 视为全新挂载，无半挂载态残留 |
| 多会话并发 use | 后写者胜；激活报告提示"检测到 ACTIVE_PROFILE 变更来自其他会话时重启" |
| copy 模式资产漂移 | /profile sync 全量重复制 |
| sync 遇到源文件缺失 | 该记录跳过、已挂载的目标不动，其余记录照常同步，结果报 `partial` |
| 副本与源只差换行符 | 不算漂移：doctor 的 D-11 不报，sync 不重写 |

## 8. kb 子命令（知识库冷启动）

> 完整规格：`engine/design/kb-bootstrap/`（00 需求澄清 / 01 机制设计 / 02 命令契约 / 03 交互流程 / 04 Gate1 报告 PASS）。本节仅收口命令族索引。

- 命令：`/profile kb <name> --from <材料路径|--text "粘贴文本"> [--stack a,b]`
- 生命周期位置：create（骨架）→ **kb（可重复，增量）** → check → use → design
- 产物：knowledge 四类（含 source-index.md 溯源）+ workspace/INDEX.md 首批模块 + conventions 草稿（status: draft）
- 关键语义：增量三态合并（人工修订永不覆盖，冲突人裁决落 ADR）；关键缺口开放问题逐个澄清，次要缺口 ⚠️假设 + C-11 WARN 兜底
- 错误码：K-01 材料无效 / K-02 可提取量低于阈值 / K-03 profile 不存在且无 --stack / K-04 名称非法
- 配套修订：02-profile-spec §6 C-11；03-extension-guide §1 第 2 步双路径

## 更新记录

| 版本 | 日期 | 更新说明 |
|------|------|---------|
| v1.1 | 2026-08-17 | 增量设计：命令全文、create 骨架、绑定区/绑定节模板、错误消息表、mounts schema、幂等语义 |
| v2.0 | 2026-08-17 | §4.1 示例标注为演示名；初始态定义（无激活 profile 时的绑定区文案） |
| v2.1 | 2026-08-18 | 新增 §8 kb 子命令索引；§1 目标全文同步 kb；check 范围 C-01~C-11 |
| v2.2 | 2026-11-12 | 开源版：脱离设计集编号独立成文（07）；演示名更换为 demo、栈示例换 node-nestjs-mongo；--stack 默认值对齐"默认全部技术栈" |
| v2.3 | 2026-12-21 | sync 语义对齐实现：symlink 模式目标不是链接时重建（原文"no-op"已过时）；源文件缺失的记录跳过且已挂载目标不动（结果 partial、退出码 2）；§7 保证表补一行 |
| v2.4 | 2026-12-21 | 内容比对忽略文本文件的 CRLF/LF 差异（D-11 不再因换行符报漂移）；sync 对内容一致的记录不再重写，只重新复制有变化的 |
| v2.5 | 2026-12-26 | 技术栈改为独立栈仓 + 本地用户栈库按需安装：§1 list 合并三源（项目仓 / 本地栈库 / 旧引擎根只读回退）；sync 源表述改为项目仓和本地用户栈库（旧引擎根回退），常见原因改为「栈未安装」（技术栈广场或 `stack install <name>`） |
