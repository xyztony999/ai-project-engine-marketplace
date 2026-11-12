# engine 双语国际化 — 01 架构设计（D1）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-12 |
| 输入 | 00-requirement-clarification.md（D-I1~I7 / FR-I1~I4） |
| 形态 | 增量架构：零新端点、零新依赖、零表结构；字典层插入既有渲染路径 |

## 1. 总体架构

两个同构 dict 模块分置两端（D-I4），共享同一套机制语义（t/插值/解析链/完整性校验），各自独立演化：

```
┌─ engine/cli（CommonJS，CLI + GUI server 共用）────────────┐
│ lib/i18n.js          t(key,params)·initLang·resolveLang   │
│ lib/lang/zh-CN.js    CLI/server 输出字典（keyset 与 en 相等）│
│ lib/lang/en.js                                            │
│   消费方：bin/engine-cli.js（渲染层）、lib/core.js 等     │
│   （报告值构造点）、gui/server.js（API 错误串+降级页）    │
└──────────────────────────────────────────────────────────┘
┌─ engine/gui 浏览器端（ESM .mjs，vite 打包）───────────────┐
│ src/i18n.mjs         t(key,params)·resolveLocale·响应式    │
│ src/lang/zh-CN.mjs   界面 chrome 字典（keyset 与 en 相等）  │
│ src/lang/en.mjs                                           │
│   消费方：5 视图 + 12 组件 + store(toast/confirm) + App   │
└──────────────────────────────────────────────────────────┘
```

**不跨仓引用**：浏览器 bundle 只进 gui/src（构建边界）；server 直连 cli/lib（既有架构，lib/engine.js 动态取 core 同一先例）。

## 2. 机制设计

### 2.1 t() 纯函数（两端同构）

- `t(key, params)`：`dict[key]` 查找 → `{name}` 插值替换 → 缺 key 回退 zh 值 → 仍缺返回 key 本身（测试保证不出现——keyset 相等 + 引用侧机械扫描）。
- 格式化是展示关切，t() 绝不抛错（沿 D-L2 防御语义）；params 缺失占位符原样保留（可见标记）。
- **无复数机制**：本场景文案无复数形态需求，数字一律 `{n}` 内联（D-I1）。

### 2.2 语言解析链（D-I2）

| 端 | 优先级链 | 兜底 |
|----|---------|------|
| CLI | `--lang zh\|en` 旗标 → `ENGINE_LANG` 环境变量 → `LANG`/`LC_ALL`/`LANGUAGE` 检测 → `Intl.DateTimeFormat().resolvedOptions().locale` | `zh-CN` |
| GUI 浏览器 | settings.lang=`zh-CN`/`en`（显式）→ `auto` 时 `navigator.language` | `zh-CN` |
| GUI server（API 错误串/降级页） | settings.lang 显式值 → `auto` 时同 CLI 环境链 | `zh-CN` |

归一规则：`zh` 前缀 → zh-CN 字典；其余 → en 字典；非法 `--lang` 值 → 用法错误（退出码 3，同既有参数错误语义）。

### 2.3 状态与持久化

| 端 | 机制 |
|----|------|
| CLI | 进程内模块态：bin 入口 `initLang(preference)` 一次；lib 函数经 t() 取当前字典（core 被 GUI server 进程内 require 时由 server 初始化） |
| GUI server | 启动读 settings.lang 初始化；`PUT /api/settings` 改 lang 时热更新（沿 coreState 热换先例） |
| GUI 浏览器 | store.lang 响应式（'auto'/'zh-CN'/'en'）+ resolvedLocale 派生；持久化双写=settings.lang（PUT /api/settings）+ localStorage `engine-gui-lang`（启动免闪，沿 theme 先例）；App 启动 syncLang 与 refreshOverview 合流 |

### 2.4 响应式切换（D-I6）

t() 在模板/计算属性执行期间访问 store.lang（reactive 属性读取即依赖收集）→ 切语言后全部引用点重渲，免重启免刷新。旧 `store.msgText` 兼容位不动（已不渲染）。

## 3. 接线点清单

### 3.1 CLI 轨（B，含 GUI server 侧）

| # | 文件 | 改动 |
|---|------|------|
| B1 | `cli/lib/i18n.js` + `lib/lang/{zh-CN,en}.js` | 新建：机制 + 两字典 |
| B2 | `cli/bin/engine-cli.js` | --lang 解析；USAGE/help/renderList/renderReport/renderAction/parseArgs 报错 → t() |
| B3 | `cli/lib/core.js` | 报告值构造点（title/detail/reason/error/使用指引）→ t()；字段名与 D-/C- id 不动 |
| B4 | `cli/lib/{pack,stack,codex,doccenter,yaml}.js` | 各自用户可见串 → t()（yaml.js 解析报错面向使用者，译） |
| B5 | `gui/lib/engine.js` | settings 归一化扩 lang 键（非法值回退 auto，沿 theme 先例） |
| B6 | `gui/server.js` | PUT /api/settings lang 键（校验+透传）；启动/热更新 initLang；FALLBACK_PAGE 经 t()；API 400 错误串 → t() |
| B7 | `cli/test/i18n.test.js` 新建 + helper 钉扎 | 完整性（keyset 相等/值非空/en 无 CJK）+ 解析链 + 插值 + en 抽样；既有测试经 helper initLang('zh-CN') 断言零改动 |

### 3.2 GUI 轨（F）

| # | 文件 | 改动 |
|---|------|------|
| F1 | `gui/src/i18n.mjs` + `src/lang/{zh-CN,en}.mjs` | 新建：机制 + 两字典 |
| F2 | `gui/src/store.js` | lang 状态 + applyLang/syncLang（双写沿 theme）；toast/confirm 默认串 → t() |
| F3 | 5 视图（App/ListView/DetailView/SettingsView/StacksView/StackDetailView）+ 12 组件 | 硬编码中文 → t()；模板内插值串参数化 |
| F4 | `gui/src/SettingsView.vue` | 语言三选控件（auto/zh-CN/en）+ 当前解析值提示（auto 模式） |
| F5 | `gui/src/timefmt.mjs` | 零改动（显式参数已在）——调用侧接 resolvedLocale |
| F6 | `gui/test/i18n.test.js` 新建 | 完整性 + 解析链 + 响应式切换语义；`vite build` 过 |

## 4. 影响面与风险

| # | 风险 | 处置 |
|---|------|------|
| R1 | 既有 cli 测试 81 例断言中文串，全量改写成本高 | D-I5：helper 层钉扎 zh-CN，断言零改动；en 覆盖走抽样 + 完整性测试 |
| R2 | 抽取遗漏（硬编码串漏网） | 双防线：en 无 CJK 字典测试（拦字典内）+ Gate 2 rg 残留扫描 views/components（拦字典外，对照豁免清单） |
| R3 | 切换不生效（t() 在非响应式上下文调用，如模块顶层常量） | 约定：t() 只在 render/computed/事件回调内调用；扫描阶段识别模块级常量串并改为调用点求值 |
| R4 | zh 文案被借机改写造成 diff 噪声 | 纪律：zh 值=现状逐字搬运（含全角标点），改文案另立轮次；review 时 zh 字典 diff 仅允许"搬运" |
| R5 | bundle 体积增量 | 两字典全量打包（不懒加载，切换零延迟）：估 +25KB 源码 / gzip +8KB 级，91KB→100KB 级，可接受；超预期则在 Gate 2 复议 |
| R6 | server 与浏览器语言不一致（auto 各自检测） | 接受：server 串仅 API 错误/降级页边缘面；手动设 lang 后两端一致（settings 同源） |

## 5. 豁免清单（承接 D-L3 并增补）

D-L3 五项沿用（detail dump ISO / addedAt / generatedAt / 其余 slice 位 / 服务端 summary）。增补：

| # | 项 | 理由 |
|---|-----|------|
| X-1 | Tauri 窗口标题「engine 工作台 — 跨项目 profile 管理」 | 原生壳静态文案，运行时改标题需 Tauri API 链路，收益低；含品牌名 |
| X-2 | profile.yaml title / 业务仓 .claude/ 资产文案 | 业务仓内容非引擎界面（D-I3 非目标） |
| X-3 | mermaid 渲染的文档内容 / docs 视图正文 | markdown 文档内容（另立轮次） |
| X-4 | 品牌专名（ai-project-engine / engine-cli / engine-gui / 引擎仓命令名） | 专有名词不译 |

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-11-12 | 初稿：双 dict 架构 + 解析链/持久化/响应式语义 + B/F 接线清单 + 六风险 + 豁免增补四项 |
