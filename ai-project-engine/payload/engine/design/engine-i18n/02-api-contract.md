# engine 双语国际化 — 02 契约与字典规范（D2+D3）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-12 |
| 输入 | 00（FR-I1~I4）+ 01（双 dict 架构） |
| 结论速览 | **零新端点、零新依赖、零表结构**；契约面=settings 扩一键 + CLI 扩一旗标/一环境变量 + 字典 key 规范 |

## 1. PRD 完备性口径（D2）

G/T/N 三层对本轮的映射（无业务事务流，非功能为主）：

| 层 | 内容 | 落点 |
|----|------|------|
| G（目标） | 双语交付：GUI 界面与 CLI 输出中英可切 | FR-I1/I2 |
| T（事务） | 语言偏好读写与生效（settings.lang CRUD、--lang 解析） | FR-I3，§2/§3 |
| N（非功能） | 完整性机械防线、zh 逐字搬运纪律、切换即时生效、bundle 体积上界 | FR-I4 + 01 §4 R2/R4/R5 |

**领域建模（DDD）：N/A**。无新业务实体/聚合根；`lang` 是设置标量（沿 theme/onboarded 同类），无状态机（三值互斥无流转语义）、无枚举池新增（auto/zh-CN/en 在 §2 内联定义，属设置值非业务枚举）。故 doccenter 同步不触发（无领域划分/模型变更）。

## 2. settings.lang 契约（GUI）

| 项 | 契约 |
|----|------|
| 键名 | `lang`（settings.json 顶层，与 engineRoot/defaultParentDir/theme/onboarded 并列；字段只增不删） |
| 值域 | `'auto' \| 'zh-CN' \| 'en'`；缺省 `auto` |
| GET /api/settings | settings 对象含 `lang`（engineInfo() 增透出；缺省补 `auto`） |
| PUT /api/settings | 接受 `lang`；非法值 → `400 {ok:false, error: t('gui.settings.langInvalid')}`（错误串随服务端语言） |
| 归一化 | gui/lib/engine.js：非三值 → `'auto'`（沿 theme 非法回退先例）；旧 settings 文件无 lang 键 → 读侧补 auto，不回写 |
| 消费方 | 浏览器（解析链入口）+ server（API 错误串/降级页语言） |

## 3. CLI 语言契约

| 项 | 契约 |
|----|------|
| `--lang <zh\|en>` | 全局选项（与 --root/--json 并列）；非法值 → 用法错误（退出码 3，报错串用当前链解析语言）；缺省=走环境链 |
| `ENGINE_LANG` | 环境变量，值域同上（`zh`/`en` 前缀归一） |
| 解析链 | 旗标 > ENGINE_LANG > LANG/LC_ALL/LANGUAGE > `Intl.DateTimeFormat().resolvedOptions().locale` > `zh-CN`（01 §2.2） |
| GUI server 初始化 | 启动按 settings.lang（auto→环境链）；PUT lang 热更新——core 经进程内 require 共享同一 i18n 模块态 |

## 4. CLI 输出契约（JSON 面不变）

| 项 | 契约 |
|----|------|
| JSON 结构 | **字段名只增不删纪律不变**；本轮零新增字段（lang 不进报告对象——它是运行参数非报告事实） |
| 报告值 | title/detail/reason/error 等人类可读值随语言；D-/C- 检查 id、E-STK 等错误码、status/pass|warn|fail、verdict、退出码 0/1/2/3 **全部不动**——机器对账锚点是 id 不是文案 |
| 渲染层 | bin renderList/renderReport/renderAction 的标签串（"汇总:"/"依赖链:"等）→ t()；mark 符号 ✓/⚠/✗ 不动 |
| USAGE/help | 全文经 t()（双语各自完整排版，不做逐行拼接） |

## 5. 字典 key 规范（两端同构）

| 规则 | 内容 |
|------|------|
| 命名 | 扁平点分：`<端>.<区域>.<条目>[.<变体>]`。CLI 端 `cli.usage` / `cli.args.*` / `cli.render.*` / `cli.doctor.d01.title` / `cli.check.c04.detail.skip` / `cli.stack.*` / `cli.pack.*`；GUI 端 `gui.nav.*` / `gui.list.*` / `gui.detail.*` / `gui.settings.*` / `gui.stacks.*` / `gui.wizard.*` / `gui.onboard.*` / `gui.confirm.*` / `gui.toast.*` / `gui.history.*` / `gui.domains.*` / `gui.docs.*` / `gui.fallback.*` |
| 变体 | 同一条目多措辞场景用语义变体后缀（`.ok`/`.err`/`.skip`），禁止运行时拼 key |
| 插值 | `{name}` 占位符 + `t(key, { name: v })`；占位符缺失原样保留（可见标记）；无复数机制 |
| zh 纪律 | zh 值=现状逐字搬运（含全角标点/空格），借机改文案属违规（R4） |
| en 纪律 | en 值为自然英文；禁 CJK 字符（测试强制）；术语对齐既有英文产出（profile/activation/mount/stack 等，不做发明） |
| 完整性 | 两语言 keyset 严格相等 + 值非空（node --test 强制，缺一即红） |

## 6. 错误码 / 约束核对

- 无新增 E-xx 业务错误码；settings.lang 非法=400（HTTP 面）、--lang 非法=退出码 3（CLI 面），均沿既有错误通道。
- api_spec/栈规约：本轮为引擎自有轮（无激活 profile，见 00 决策记录），契约对齐对象=engine/cli README 计划①契约节 + GUI REST 既有注册表——以上均零破坏性变更。

## 7. 测试规划

| 层 | 用例 |
|----|------|
| cli/test/i18n.test.js 新建 | keyset 相等/值非空/en 无 CJK；resolveLang 链（旗标>env>LANG>Intl>兜底，逐级 mock）；插值（含缺参原样保留）；--lang 非法退出码 3；en 抽样（usage 首行、doctor 汇总行、一条 C 检查 detail） |
| cli/test/helper.js | mkRepo 进程钉扎 `initLang('zh-CN')`——既有 81 断言零改动（R1） |
| gui/test/i18n.test.js 新建 | 完整性同构三检；resolveLocale 链（显式>auto→navigator mock>兜底）；t() 响应式语义（换 store.lang 后 t() 结果变化——以纯函数视角验证依赖读取路径） |
| 既有 gui 测试（39 基线） | lang 缺省 auto 下行为不变；timefmt 断言不动（显式参数既存） |
| Gate 2 追加 | rg 硬编码中文残留扫描（src/views+components+bin+lib 对照豁免清单 01 §5）；vite build；真机 en/zh 双语目检清单（§03 反馈总表） |

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-11-12 | 初稿：settings.lang 契约 + CLI --lang/ENGINE_LANG + JSON 面不变声明 + key 规范六条 + 测试规划 |
