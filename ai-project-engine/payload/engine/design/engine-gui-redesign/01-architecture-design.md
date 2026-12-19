# engine-gui 交互重设计 — 01 架构设计（D1）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-09-27 |
| 输入 | [00-requirement-clarification.md](00-requirement-clarification.md)（FR-R1~R5、决策 D-1/D-2/D-2a~c） |
| 形态说明 | 本模块为单机工具（单用户类型、无角色分化），按引擎自研设计惯例（kb-bootstrap 先例）以"功能结构 + 机制设计"承载 D1，不套用业务系统的 BA/AA/FL 三文档重型结构 |

> 📎 全文级参考实现声明（node-cli / electron-vue3 等栈实名）：本文为历史设计文档，正文出现的项目名与栈名均为当时真实排查记录的实名引用（非示例），按 C-09 文件级声明约定放行。

## 1. 总体结构：两级导航 + 全局设置

```
┌─ engine-gui（web 壳 + Electron 壳，前端不变框架纪律）─────────────┐
│                                                                    │
│  hash 路由（零依赖自实现，~30 行）                                   │
│  #/                 列表页（舰队总览）                               │
│  #/project/:id      项目详情页                                       │
│  #/settings         设置页（全局引擎位置）                           │
│                                                                    │
│  ┌─ 列表页 ────────────────────────────────────────────────────┐  │
│  │ 顶栏：engine 徽标（版本 + 引擎路径，点击 → 设置页）+ 添加表单 │  │
│  │ 项目卡（只读摘要：note/root/引擎版本/激活链/doctor 徽章）     │  │
│  │ 卡片整卡可点 → 详情页；角标「移除」（confirm）                 │  │
│  └──────────────────────────────────────────────────────────────┘  │
│  ┌─ 详情页 ────────────────────────────────────────────────────┐  │
│  │ 头部：返回 + note（内联编辑）+ root（可改绑 re-point）        │  │
│  │ 分区（非 Tab 切换数据，仅锚点滚动 + 局部操作区）：            │  │
│  │   ① 状态与操作：doctor/check/off/sync + 报告                 │  │
│  │   ② 激活：业务 profile 单选（可空）+ 技术栈多选 → 「应用」    │  │
│  │   ③ 文档：树 / 渲染 / 搜索 / INDEX 状态板（原样迁移）        │  │
│  └──────────────────────────────────────────────────────────────┘  │
│  ┌─ 设置页 ────────────────────────────────────────────────────┐  │
│  │ 引擎位置：路径输入 + 选择文件夹（桌面端）+ 校验 + 版本回显     │  │
│  └──────────────────────────────────────────────────────────────┘  │
└────────────────────────────────────────────────────────────────────┘
```

设计判断：详情页三个分区用**同页锚点滚动**而非 Tab——文档视图（③）体量大，
但"操作 → 看报告 → 翻文档佐证"是高频连续动作，Tab 切换会打断；锚点保留一览性。

## 2. 模块结构（改动面）

| 模块 | 现状 | 改造 |
|------|------|------|
| `www/app.js` | 单页卡片墙 + 详情面板叠放 | 重构为三视图 hash 路由；卡片只读化；激活区（业务单选+栈多选） |
| `www/index.html` / `style.css` | 单容器布局 | 三视图容器 + 详情页分区样式（沿用既有设计变量） |
| `server.js` | 静态路由 3 条 + API | 静态路由不变；新增 settings API；PATCH 扩展 root |
| `lib/registry.js` | projects.json 读写 | 不变（schema 不动） |
| `lib/engine.js`（**新增**） | — | 引擎位置解析与校验：探测默认（GUI 所在仓）→ 读 settings → 校验（engine-manifest.json 存在 = 引擎根标记）→ 动态 require core |
| `lib/docs.js` / `lib/md.js` | 文档域 | 原样迁移 |
| `desktop/main.js` / `preload.js` | Electron 壳 | 不变（内嵌/复用 server 逻辑照旧） |
| `../cli/lib/core.js` | use 仅 business；链=depends 传导 | **契约演进**：新增组合激活入口 + 挂载 src 双锚 + doctor/check 适配（§4） |

## 3. 引擎位置解耦（FR-R2）

### 3.1 解析次序

```
engineRoot = settings.engineRoot（用户显式设置）
          ?? 自动探测 = GUI 所在仓（向上找 engine-manifest.json，与现状等价）
```

### 3.2 校验规则（lib/engine.js）

| 规则 | 说明 |
|------|------|
| E-ROOT-1 | 路径存在且为目录 |
| E-ROOT-2 | 目录内存在 `engine-manifest.json`（引擎根标记，doctor D-14 同源依据） |
| E-ROOT-3 | `engine/cli/package.json` 可读（core 可加载性探测） |
| E-ROOT-4 | 三项任一不满足 → 拒绝设置并保留原值（HTTP 400 + 明细） |

校验通过后回显 `engineVersion`（优先 engine-manifest 的 `engine.version`，回退 cli/package.json）。

### 3.3 core 动态加载

`server.js` 启动/设置变更时经 `lib/engine.js` 拿到 core 模块：
`require(path.join(engineRoot, 'engine', 'cli', 'lib', 'core'))`。
**GUI 自身代码不再静态依赖 `../cli`**（现状 `server.js:9` 硬编码移除）——GUI 与引擎版本解耦，
为 P3 打包链的双壳分发（GUI 可指向任意一份引擎仓）补上最后一块。

## 4. 激活模型演进：栈直选（FR-R4，决策 D-2）

### 4.1 现状机制（core.useProfile）

```
链 = [ ...business.depends（栈，传导） , business ]
挂载层序：栈 → 业务（后者覆盖前者，E-06 冲突预检，幂等重跑=重建）
ACTIVE_PROFILE=business，ACTIVE_STACKS=depends
```

### 4.2 目标机制（组合激活）

```
组合 = { business: string | null, stacks: string[] }
链   = [ ...stacks（直选集合 ∪ 业务 depends，见 4.3 排序） , business? ]
纯栈态：business=null → ACTIVE_PROFILE=''，ACTIVE_STACKS=[...stacks]
```

- 纯栈态是**新增的合法状态**：ACTIVE_PROFILE 空 + ACTIVE_STACKS 非空。
  现状 doctor D-03/D-05 把 active='' 一律判"纯引擎态"，需区分三态：
  纯引擎态（active='' 且 stacks=[]）/ 纯栈态（active='' 且 stacks≠[]）/ 业务态（active≠''）。
- 挂载计划、E-06 预检、清理重建、幂等语义**原样复用**（4.2 只改"链的构造来源"）。

### 4.3 栈集合构成与排序（决策 D-2a 落地）

```
最终栈序列 = 业务 depends（保持 manifest 声明序） ⊕ 直选栈（GUI 勾选序）
去重保序：depends 在前，直选增量在后
```

理由：depends 序是 manifest 作者声明的层序（覆盖关系敏感，D-06 现有 warn 依据），
直选栈追加在后，跨层同名覆盖规则（后者胜）不破坏业务链内的既定覆盖。

### 4.4 挂载 src 双锚（引擎栈跨仓挂载）

> **实施修正（2026-09-27）**：实施时发现 core 已内建等价机制——`readManifests` 的 bundled 回退合并
> （引擎随发 techstack 并入项目 manifest 视图）+ `srcRootFor` 资产根回退（mount/sync/doctor D-08~D-11
> 全链路已走"项目仓优先、引擎根回退"）。**故不引入 `engine://` 显式锚**：mounts 记录格式不变、
> 存量仓零迁移，跨仓语义由既有回退机制承载。另修复：profiles/ 不存在的 .claude/-only 轻仓
> 此前不走 bundled 合并（readManifests 提前返回），已改为空集续走合并——轻仓可直选引擎栈。

用户语义"自由选择**引擎内的**技术栈"→ 栈选项来源含引擎仓。现状 mounts 记录
`src` 一律项目仓相对路径（`profiles/<name>/<rel>`），跨仓后引入锚定前缀：

| src 形态 | 锚定 | 来源 |
|---------|------|------|
| `profiles/<name>/<rel>`（无前缀，现状） | 项目仓（解析时 srcRootFor 回退引擎根） | 项目自带 profile（业务/自研栈）或引擎随发栈 |

- `expectedMounts` / `syncMounts` / doctor D-08~D-11 的路径解析与 `isWithinRoot` 校验
  增加引擎锚分支（src 解析到 engineRoot 内同样做包含校验，防路径逃逸）。
  ——实施修正：由既有 srcRootFor 回退承载（见 4.4 修正块），路径校验语义不变。
- 兼容性：无前缀记录语义不变，存量仓（gitid 等）零迁移。

### 4.5 选项来源（GUI 激活区）

```
业务 profile 候选 = 项目仓 profiles/ 中 type=business（现状 listProfiles 逻辑）
技术栈候选       = 引擎仓 profiles/ 中 type=techstack（新增，经 engine:// 锚定）
                 ∪ 项目仓 profiles/ 中 type=techstack（自研栈，如 gitid 的 node-cli）
                 ——去重，标注来源徽标（引擎 / 本仓）
```

### 4.6 doctor / check 适配点

| 检查项 | 现状判定 | 直选态判定 |
|--------|---------|-----------|
| D-03/D-04 一致性 | 不变 | 不变（mounts ↔ settings 双源对账逻辑与激活来源无关） |
| D-05 激活链 manifest 有效 | active='' → "纯引擎态，跳过" | 三态：纯引擎态跳过；纯栈态校验 stacks 链；业务态校验全链 |
| D-06 depends 覆盖 | 集合+顺序一致才 pass | 改为**包含判定**：depends ⊆ stacks 即 pass（顺序不一致降 warn，语义同现状） |
| C 系（check） | 对 business 逐项 | 纯栈态对栈链逐项（business=null 时链=stacks）；其余不变 |

## 5. 项目位置改绑（FR-R3）

`PATCH /api/projects/:id {note?, root?}`：root 变更走 `validateRoot`（引擎仓锚定，与 POST 同规），
成功后注册项其余字段不变，总览/详情即时重读。**改绑不触碰项目仓内容**（只改注册表指针）。

## 6. 数据与状态分布（不变原则重申）

| 数据 | 事实源 | GUI 态度 |
|------|--------|---------|
| 激活态/挂载 | 项目仓（.claude/ 双状态文件） | 实时读取（doctor 对账），GUI 不缓存 |
| 注册表 | ~/.ai-project-engine/projects.json | 仅路径与备注（+ 本期起仍是仅此两项） |
| 引擎设置 | ~/.ai-project-engine/settings.json（**新增**） | 仅 engineRoot 一项 |
| profile 清单 | 项目仓/引擎仓 profiles/ | 实时枚举 |

## 7. 兼容与迁移

1. **存量注册表零迁移**：projects.json schema 不变。
2. **存量激活态零迁移**：无前缀 src 语义不变；D-05/D-06 判定放宽只影响直选态，存量业务态结论不变。
3. **CLI 语义兼容**：`engine-cli use <business>` 原样保留（等价于组合激活 {business, stacks=depends}）；
   新增组合入口供 GUI 与 CLI 共用（CLI 形态 `use --stacks a,b [--with <business>|--pure]`，契约见 02）。
4. **Electron 壳零改动**：preload/IPC/单实例锁不动；设置页的目录选择复用既有 pickDirectory。

## 8. 实施影响面（设计先行，实施另排期）

| 资产 | 改动 |
|------|------|
| `engine/gui/www/*` | 三视图重构（路由/卡片只读化/详情分区/激活区） |
| `engine/gui/server.js` | settings API + PATCH root + 经 lib/engine.js 动态取 core |
| `engine/gui/lib/engine.js` | 新增（引擎位置解析/校验/加载） |
| `engine/cli/lib/core.js` | 组合激活、src 双锚、D-05/D-06 三态/包含判定、C 系纯栈链 |
| `engine/cli/bin/engine-cli.js` | use 子命令扩展 --stacks（可选，随 core 契约） |
| `engine/02-profile-spec.md` | §1 激活语义增补（纯栈态/组合激活/src 双锚） |
| `engine/gui/test/*` + `engine/cli/test/*` | 新增用例（见 02 §6） |
| `engine/gui/README.md` / `engine/INDEX.md` | 实施完成后更新 |
