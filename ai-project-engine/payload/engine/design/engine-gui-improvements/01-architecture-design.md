# engine-gui 能力增强 — 01 架构设计（D1）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-10-07 |
| 输入 | [00-requirement-clarification.md](00-requirement-clarification.md)（FR-W/D/C/F/H，决策 D-W1~6/D-H1） |
| 形态说明 | 单机工具（单用户、无角色分化），沿用引擎自研设计惯例（kb-bootstrap / engine-gui-redesign 先例）：功能结构 + 机制设计承载 D1，不套业务系统 BA/AA/FL 重型结构 |

## 1. 总体结构：五特性在三视图上的落位

```
┌─ engine-gui（Vue3 前端 + node server + Tauri 壳，均既有）──────────────────┐
│                                                                            │
│  列表页                                                                    │
│    顶栏「+ 新建项目」──────────────────────► FR-W 向导弹层（三步）           │
│    项目卡（不变）                                                            │
│                                                                            │
│  详情页                                                                    │
│    流水线条（doctor 徽章行下）─────────────────► FR-C 驾驶舱（读 INDEX）      │
│    状态与操作区：报告面板 WARN/FAIL 行 [修复] ──► FR-F 白名单修复             │
│    文档区：浏览态 [编辑] ────────────────────► FR-D 就地编辑保存              │
│    历史区（文档区上方新增分区）────────────────► FR-H 时间线                  │
│                                                                            │
│  server（新增三个 lib 模块，core/registry 契约零变更）                        │
│    lib/scaffold.js  FR-W 骨架模板 + 落地序列（纯函数，可单测）                 │
│    lib/pipeline.js  FR-C INDEX 阶段表解析（读 side，可单测）                  │
│    lib/history.js   FR-H jsonl 追加 + 读取（D-H1 GUI 侧存储）                │
│    lib/fixes.js     FR-F 修复动作白名单（code → handler 映射）                │
└────────────────────────────────────────────────────────────────────────────┘
```

## 2. FR-W 孵化向导：落地序列（机制设计）

### 2.1 新仓骨架（lib/scaffold.js 产出，全部模板内置、无外部依赖）

```
D:/Project/<name>/                    ← 目标父目录默认 D:\Project\，向导可改（原生对话框）
├── .git/                             ← D-W4：自动 git init（幂等，已存在则跳过）
├── CLAUDE.md                         ← 含「Profile 绑定」节（激活后由 activateCombo 重写）
├── engine 引用：无                    ← 独立仓不携带引擎（插件模式：栈资产由引擎挂载/复制进来）
├── .claude/
│   └── settings.json                 ← {env:{}} 空壳（activateCombo 会写入 ACTIVE_*）
├── profiles/<name>/
│   ├── profile.yaml                  ← business 骨架：name/type/title（title=向导项目名）
│   │                                    depends=[向导所选栈]；knowledge 节指向 ../knowledge/*
│   ├── CLAUDE.md                     ← knowledge inject 目标（C-04；/profile kb 蒸馏主战场）
│   ├── knowledge/                    ← 四节骨架（每节一句占位：待 /profile kb 蒸馏）
│   │   ├── business-concepts/index.md
│   │   ├── design-decisions/index.md
│   │   ├── service-pool/index.md
│   │   └── architecture-choices/index.md
│   └── workspace/
│       ├── INDEX.md                  ← D-W2：全阶段 pending + current=design（纯 frontmatter 形态）
│       ├── 00-architecture/idea.md   ← D-W5：向导"想法描述"种子（未填则 .gitkeep）
│       ├── 01-solution/（三池占位 + .gitkeep）
│       ├── 02-detailed/{prd,api,interaction}/ 05-reports/  ← 空目录 + .gitkeep
│       └──（stages 目录对齐 profile.yaml workspace.stages 契约）
```

**摆位决策（D-W7，含实施修正 D-W7a）**：knowledge/ 与 workspace/ 位于 **profiles/<name>/
之下**。原设计拟放项目仓根（对齐"迁出后形态"），实施时发现 core C-04/C-05 按
`profiles/<name>/<rel>` 解析（与引擎仓孵化形态同构 📎，实施期实测对照），仓根平铺会 FAIL 门禁——修正为 profile 相对
布局（profile.yaml 内的相对路径字符串不变）。**用户将来仍无需再动结构**：该布局即
04-asset-migration 定义的业务仓最终形态。

### 2.2 落地序列（server 编排，单向不可部分回滚——D-W6）

```
POST /api/projects/wizard
  ① 校验：name 合法（^[a-z][a-z0-9-]*$，与 CLI create 规则对齐）
          parentDir 存在且为目录；target = parentDir/name 不存在或为空目录
  ② scaffold.scaffoldProject(target, {name, title, stacks, idea})   ← 2.1 骨架落盘
  ③ git init（无 .git 时）
  ④ core.activateCombo(target, {business: name, stacks})             ← 复用既有组合激活
       ├─ 成功 → ⑤
       └─ 被拒（E-CMB-*）→ 返回报告（含修复指引），不删目录（D-W6）
  ⑤ registry.add(target, note)                                       ← 既有注册
  ⑥ history.append(id, 'wizard', {...})                              ← FR-H 联动
  ⑦ 返回 {ok, project, report}（前端跳转 #/project/:id，驾驶舱立即可读 INDEX）
```

栈清单来源：`GET /api/engine/catalog`（新端点）返回当前引擎随发栈（复用 core.readManifests
的 srcRootFor 引擎锚 + `selectableAsStack` 语义），向导第二步复用激活区同款多选 UI。

## 3. FR-C 流水线驾驶舱（lib/pipeline.js）

- **数据源**：项目仓 `workspace/INDEX.md` frontmatter 阶段表（C-10 松校验既有 schema）。
- **解析**（纯函数）：`parsePipeline(indexMd)` → `{current, stages: [{id, title, status, command}]}`；
  阶段全集与命令映射固化在 lib（D0-D4→`/design`，G1→`/validate`，B1-B7→`/feature`，G2→`/validate`），
  与 01-pipeline-definition.md 对齐；`current` = 首个非 complete 阶段。
- **降级**：INDEX 不存在 / frontmatter 不可解析 → `{current:null, reason}`，前端显示
  "无流水线索引——向导新建项目自动生成，或 /design 后生成"，不阻塞任何功能。
- **展示**：详情页 doctor 徽章行下方一条横向进度条（阶段点 + 当前阶段 chip + 下一步命令
  「复制」按钮）；文档区 INDEX 状态板维持既有渲染（数据同源不同视图）。

## 4. FR-D 文档可编辑（server 既有静态层旁路一个写端点）

- `PUT /api/projects/:id/doc`（body: `{path, content}`）——docs.js 既有读路径的对称写。
- **边界（安全三闸，全部 server 侧强制）**：
  1. 路径白名单：解析后必须落在项目仓的 `workspace/`、`knowledge/`、`profiles/`、
     `CLAUDE.md`、`engine/design/` 之内（`..`/绝对路径/符号链接逃逸一律 E-DOC-1）；
  2. 仅 `.md` / `.yaml`（骨架编辑场景， .json 不开放——避免误伤 settings/mounts）；
  3. 体积上限 512KB（E-DOC-2）。
- **写策略**：原子写（tmp + rename，对齐 core writeFileAtomic 风格）；单用户本机工具，
  **last-write-wins**，无版本对比（00 §5 非目标）；写成功后 history.append('doc-edit')。
- **前端**：文档浏览页头 [编辑] 切 textarea 编辑态（等宽字体）→ 保存（PUT）/取消；
  保存后重取文档刷新渲染（mermaid 代码块随之重渲）。

## 5. FR-F 体检修复一键化（lib/fixes.js 白名单）

- **映射在 GUI 侧**（core 报告契约不动，check.id 稳定）：

| 触发 | 来源 | 动作 | 端点 |
|------|------|------|------|
| `E-07` 环境变量缺失 | check C-08 / doctor | 表单（键预填、值输入）→ 写项目仓 `.claude/settings.json` env 节（读-合-原子写） | `POST /api/projects/:id/fix` `{code:'E-07', payload:{key,value}}` |
| 状态版本落后 | GUI 派生（engineVersionSource=created_with 且落后） | 一键重新激活（原组合幂等重放） | 既有 `POST /activate`（面板内按钮化） |
| 其余 WARN/FAIL | — | 无动作，仅展示修复指引文案（fixes.js 提供按 code 的指引表；无表项则不渲染按钮） | — |

- **执行纪律**：修复 handler 白名单注册制（fixes.js 导出 `HANDLERS`），端点只认白名单 code
  （未知 code → E-FIX-1）；修复完成自动重跑对应检查（E-07→check/doctor）并返回新报告，
  前端就地刷新报告面板；每次修复 history.append('fix')。
- **写盘边界**：E-07 仅触碰 `.claude/settings.json` 的 `env` 节（新键合并，不删既有键）。

## 6. FR-H 操作历史时间线（lib/history.js）

- **存储**（D-H1）：`~/.ai-project-engine/history/<projectId>.jsonl`，每行
  `{ts, action: wizard|activate|off|sync|fix|doc-edit, combo?, summary, reportDigest}`（report
  全文不重复存——引用当次返回值，摘要 + 状态即可回看；如需全文将来再落盘，见 04 建议）。
- **记录点**：server 侧 projectAction 包装器统一追加（activate/off/sync/wizard/fix/doc-edit
  六入口），core 无感知。
- **读取**：`GET /api/projects/:id/history?limit=50` 倒序返回；前端详情页新增「历史」分区：
  时间线（时间/动作 chip/组合/摘要），点击展开当次 reportDigest。
- **与既有面板关系**：报告面板仍是"最新一次"，历史区是"全量回看"；互不替代。

## 7. 影响面清单

| 层 | 变更 | 性质 |
|----|------|------|
| engine/cli core.js | **零变更**（复用 activateCombo/readManifests/srcRootFor/readEngineVersionDetail） | — |
| gui/lib | +scaffold.js +pipeline.js +history.js +fixes.js（四个新模块，纯 node 可单测） | 新增 |
| gui/server.js | +4 端点（wizard/catalog/fix/history）+ doc 写端点 + projectAction 历史包装 | 增强 |
| gui/src 前端 | +WizardModal 组件；DetailView 流水线条+历史分区；ReportPanel 修复按钮；DocsSection 编辑态 | 增强 |
| registry/docs.js | 不变 / 读侧不变（+写端点入 docs.js） | — |
| 测试 | scaffold/pipeline/fixes/history 单测 + wizard e2e（临时目录全链路：建仓→激活→注册→驾驶舱可读） | 新增 |
| Tauri 壳 / CI | 零变更（纯应用层特性） | — |

## 8. 风险与对策

| 风险 | 对策 |
|------|------|
| 向导写盘越界（path 拼接逃逸） | scaffold 仅接受已校验的 parentDir+name；server 侧 `isWithinRoot` 复检（E-WIZ-*） |
| 激活被门禁拒后留下"半成品仓" | D-W6 明确不删；报告面板 + 驾驶舱可见状态，修复后重放 activate 即可（幂等） |
| INDEX schema 演进（阶段增减） | pipeline.js 阶段表来自 01-pipeline-definition 单一事实源；未知阶段 id 容错跳过 |
| jsonl 无限增长 | 每项目上限 500 条滚动截断（history.append 内处理） |
| last-write-wins 覆盖他人编辑 | 单用户本机工具，接受（00 §5）；文档头保留 git 作为最终历史 |
