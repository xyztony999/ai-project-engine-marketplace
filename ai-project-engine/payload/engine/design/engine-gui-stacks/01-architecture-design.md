# engine-gui 技术栈管理 — 01 架构设计（D1）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-10-07 |
| 输入 | [00-requirement-clarification.md](00-requirement-clarification.md)（FR-S1~S3，决策 D-S1~S6） |
| 形态说明 | 单机工具，沿用引擎自研惯例（功能结构 + 机制设计） |

## 1. 总体结构

```
┌─ engine-gui ──────────────────────────────────────────────────────┐
│  顶栏：新增「技术栈」导航（#/stacks，与引擎徽标并排）                  │
│                                                                    │
│  #/stacks ── StacksView（独立视图）                                  │
│    栈卡 grid（FR-S1）── 点卡 ──► 栈详情面板（FR-S2，视图内展开）        │
│    [+ 新建技术栈] ────────► StackWizardModal（FR-S3，两步）           │
│    栈文件渲染/编辑 ── 复用引擎仓注册项的 docs 端点（D-S6，零新文件 IO）  │
│                                                                    │
│  server（一个新 lib，三新端点，core/registry 契约零变更）              │
│    lib/stack-scaffold.js  栈骨架模板（槽位化，D-S5）                  │
│    GET /api/stacks        清单（manifest + 资产计数 + usedBy）        │
│    GET /api/stacks/:name  详情（manifest + 文件树 + usedBy）          │
│    POST /api/stacks       新建落地（骨架 + check 回显，不激活 D-S4）    │
└────────────────────────────────────────────────────────────────────┘
```

## 2. FR-S1/S2 数据流（读侧）

- **栈全集**：`core.readManifests(engineRoot)`（getCore 的 engineSelfRoot）过滤 `type==='techstack'`。
- **资产计数**：扫 `engineRoot/profiles/<name>/` 一级子目录（rules/skills/agents）文件数（轻量 readdir，
  不做深树——详情才展树）。
- **usedBy**：遍历 registry 各项目 `core.readActivation(root)` 的 stacks 并集（settingsStacks ∪ mountsStacks）
  → `{id, note, root}` 列表。项目不可读（error 行）跳过。
- **详情文件树**：复用 docs.collectMd 的遍历语义扫 `profiles/<name>/` 全部文件（含 .yaml）。
- **文件查看/编辑（D-S6）**：栈视图持引擎仓注册项 id（overview 中 root === engine.effectiveRoot 的条目；
  未注册 → 详情区提示"先注册引擎仓"并给一键注册按钮——registry.add + validateRoot 既有能力）。
  查看走 `GET /api/projects/:engineId/doc?path=profiles/<name>/...`，编辑复用 FR-D 全套（白名单三闸不变）。

## 3. FR-S3 新建向导（lib/stack-scaffold.js）

### 3.1 落盘序列（POST /api/stacks）

```
① 校验：name 合法（^[a-z][a-z0-9-]{1,31}$，E-STK-2）且引擎仓 profiles/<name>/ 不存在（E-STK-1）
② stackScaffold.scaffoldStack(engineRoot, {name, title, layers, requiresEnv})
③ core.checkProfile(engineRoot, name) → 报告随响应回显（应 PASS；WARN 仅 C-08 requires_env 提示属正常）
④ 返回 {ok, stack, check}；不激活、不写任何项目仓（D-S4）
```

### 3.2 骨架模板（全部槽位化——正文零栈专名，D-S5）

```
engineRoot/profiles/<name>/
├── profile.yaml          # techstack 契约：name/title/type=techstack/depends=[]
│                         #   stack.layers=[向导所选]、requires_env=[向导所填]
│                         #   assets.rules=[rules/<layer>-rules.md] skills=[skills/<name>-specs]
│                         #   （按 layers 生成；backend/frontend 皆可，多选则多文件）
├── rules/<layer>-rules.md      # 模板：层级声明（"L2 技术栈 profile"，无专名）+ 三节占位
│                               #   （编码规约/目录结构/构建与门禁——每节一句"待补充"）
└── skills/<name>-specs/SKILL.md  # frontmatter（name/description 槽位）+ 正文骨架（规约索引/使用时机）
```

- 模板措辞硬编码"本栈/该栈"，**不出现 <name> 字面量**——新建即过 C-09（槽位化事故的根治性防复发）。
- requires_env 空 → 省略该键（C-08 无 warn 路径）；非空 → C-08 warn 属预期（提示去项目侧配置）。

## 4. 影响面

| 层 | 变更 | 性质 |
|----|------|------|
| core.js / registry | **零变更** | — |
| gui/lib | +stack-scaffold.js（模板纯函数，可单测） | 新增 |
| gui/server.js | +3 端点（stacks 清单/详情/新建） | 增强 |
| 前端 | +StacksView.vue +StackWizardModal.vue；App 顶栏导航；router 加 stacks 视图 | 增强 |
| 测试 | stack-scaffold 单测（骨架/名字/占用/**模板无专名自检**）+ stacks e2e（清单/详情/新建/check PASS/重名） | 新增 |
| Tauri/CI | 零变更 | — |

## 5. 风险与对策

| 风险 | 对策 |
|------|------|
| 写引擎仓（栈资产属引擎所有权） | 仅新建（不删不改既有）；名字白名单 + 占用预检；引擎根经 E-ROOT 校验链 |
| 手滑建错栈 | 无删除 UI（本期非目标）——引擎仓 git 兜底（栈资产在版本控制内） |
| usedBy 计算慢（N 项目 × readActivation） | 注册表规模个位~十位；与 overview 同复杂度（实测 27ms/6 仓） |
| 引擎仓未注册时栈编辑不可用 | 详情区一键注册（提示 + 按钮），注册后编辑链路自然可用 |
