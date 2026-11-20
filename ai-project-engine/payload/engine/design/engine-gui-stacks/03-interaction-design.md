# engine-gui 技术栈管理 — 03 交互设计（D4）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-10-07 |
| 输入 | [02-api-contract.md](02-api-contract.md) |
| 纪律 | 既有设计变量/组件语言；双主题已覆盖（零额外主题工作） |

> 📎 全文级参考实现声明（react-vite-web 等栈实名）：本文为历史设计文档，正文界面示意中的栈/项目名均为当时真实实现的实名引用（非示例），按 C-09 文件级声明约定放行。

## 1. 导航与页面结构

```
顶栏：engine 徽标 · ☾/☀ · [技术栈]（#/stacks 链接胶囊，全局可见）
#/stacks ── StacksView
  头部：标题「技术栈」+ 引擎版本徽标 + [+ 新建技术栈]（primary）
  栈卡 grid（FR-S1）：名称/标题 + layers 徽章 + requires_env 计数 + 资产计数行 + usedBy chips
  点卡 → 详情面板（卡下方整行展开，再点收起）
  [+ 新建技术栈] → StackWizardModal（两步）
```

## 2. 栈卡与详情（FR-S1/S2）

```
┌─ react-vite-web ─────────────── React 19 + Vite 前端 ─┐
│ [backend·frontend]  env 2 · 规则 1 · 技能 1 · 代理 0    │
│ 使用：TinyPost · debateTimer（+1）                       │
└──────────────────────────────────────────────────────┘
 ▼ 展开详情：
    manifest 键值卡（name/title/type/depends/layers/requires_env/assets 引用）
    资产树（按 rules/skills/agents 分组的文件列表，点击 → 右侧只读渲染）
    使用方列表（项目名 + root，点击跳 #/project/:id）
    文件区头：[编辑]（engineProjectId 存在时；走 FR-D 编辑弹层——textarea + 保存/取消）
    engineProjectId=null：提示条「引擎仓未注册到工作台——[立即注册]」（注册后可看/编辑文件）
```

- 文件渲染复用 docs 端点（html 白名单产物 + mermaid）；编辑保存走 PUT doc，成功后重取渲染。
- 引擎不可用（503）：视图级降级条「引擎不可用——到设置页检查引擎位置」。

## 3. 新建技术栈向导（FR-S3，两步）

### 步骤一：信息

```
栈名*   [vue2-…………]（kebab-case 实时校验）
显示名  [Vue 2 传统前端……………………]（可空 = 用栈名）
分层    ☑ backend ☐ frontend（复选，全不选默认 backend）
环境变量 [NODE_ENV, MY_ROOT……]（逗号分隔大写下划线，可空）
```

### 步骤二：预览确认

```
将在引擎仓创建：  <engineRoot>/profiles/<name>/
  ├── profile.yaml（type=techstack, layers=[…], requires_env=[…]/省略）
  ├── rules/<layer>-rules.md（槽位化模板，三节占位）
  └── skills/<name>-specs/SKILL.md（规约索引骨架）
不激活、不触碰任何项目仓；创建后即刻 check 校验。
```

- 确认 → 「创建中…」→ 成功：关弹层 + 清单刷新 + 新栈卡高亮 + 全局消息「已创建，check PASS/带 N WARN」；
  check 有 WARN（requires_env）→ 消息附「到项目侧激活时按 E-07 表单补环境变量」。
- 失败（E-STK-*）弹层内联红字，可改名重试。
- 成功后详情面板自动展开新栈（看到骨架文件）。

## 4. 关键流与反馈

| 流 | 步骤 | 失败分支 |
|----|------|---------|
| 看栈 → 改规约 | 顶栏[技术栈] → 点卡 → 点 rules 文件 → [编辑] → 改 → 保存 | 引擎仓未注册 → 提示条一键注册；E-DOC → 编辑态保留 |
| 新栈从想法到可用 | [+新建] → 两步 → check PASS → 回项目激活区即见新栈 | E-STK-1/2/3 内联重试 |
| 溯源使用方 | 栈卡 usedBy chips → 点项目名 → 跳详情页 | 项目已移除 → 清单刷新后自然消失 |

反馈总表（新增交互）：新建确认（创建中…/成功消息含 check 概要/失败内联）、文件保存（保存中…/已保存/E-DOC 保留编辑态）、注册引擎仓（按钮转注册中…/成功后文件区激活）。

## 交互 v2 增补（2026-11-12，frontend-design 评审轮，用户选定独立详情页案）

原手风琴形态（点卡在卡下展开详情面板）与项目「列表→详情」语法不一致，且展开态不进 URL（刷新丢失、无法深链）、长文件挤在列表内、滚动位置跳变。改为：

- **列表页 `#/stacks`**：纯卡网格（minmax(420px,1fr)，与项目 #cards 同节奏），点卡 → `#/stacks/:name`；新建完成直达详情页。
- **详情页 `#/stacks/:name`**：`← 技术栈列表` back-link + 栈名/分层/env/资产数 chips + 两栏（资产树+使用方｜文件查看编辑）；页面自取 `/api/stacks`（摘要）+ `/api/stacks/:name`（files/usedBy）；窗口标题随路由联动；未知栈名出「技术栈不存在」空态。D-S6 文件端点复用不变。
- 手风琴专属 CSS（.stack-block / 负 margin 补偿）移除，新增 .stack-grid/.stack-head。
