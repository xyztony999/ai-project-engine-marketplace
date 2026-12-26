# /fix 报告：Deck-Loop D-11 漂移与领域视图旧域卡（2026-12-26）

> 入口：用户反馈 Deck-Loop doctor 报 D-11，领域视图出现 `~~渠道偏好域~~（退役 v1.3）` 与 `~~AI 网关域~~（退役 v1.3）` 两个模块。
> 范围：引擎 `engine/gui/lib/domains.js` + `doccenter.js`（领域视图解析/生成器）与下游项目 `D:/Project/deck-loop` 的挂载同步/doc-center 重建。

## 问题 1：Deck-Loop D-11「profiles/vue3-engine/skills/frontend-specs → .claude/skills/frontend-specs（内容与源不一致）」

- 现场：`engine-cli doctor --root D:/Project/deck-loop` → 13 pass / 0 warn / 1 fail（D-11）。
- 根因：旧版客户端随发栈的 `skills/frontend-specs` 带有 `.gitkeep`（0 字节）；迁入独立栈仓时删除了 `.gitkeep`（D-SM-5）。
  Deck-Loop 的 copy 挂载目录 `.claude/skills/frontend-specs/` 仍保留该 `.gitkeep`，而 D-11 的目录指纹包含文件名；
  6 个正文文件忽略 CRLF 差异后与本地栈库 `vue3-engine` 源完全一致（逐文件校验 same）。
- 修复：`node engine/cli/bin/engine-cli.js sync --root D:/Project/deck-loop` → `synced`，`updated: 1`（frontend-specs 目录重新复制，去掉多余 `.gitkeep`）、`unchanged: 7`、`skipped: 0`；复跑 doctor → **PASS 14/14**（D-01~D-14 全过）。
- 备注：Deck-Loop 工作区在本轮前已有 16 个文件的未提交改动（挂载/设置内容更新）；本轮 sync 只更新了 `frontend-specs` 挂载目录（删 `.gitkeep`、正文换行统一），并重建了 `profiles/deck-loop/doc-center.json`，未 commit。

## 问题 2：领域视图出现两个退役模块

- 现场：`profiles/deck-loop/doc-center.json`（`_generated.version: 3`，2026-11-25 生成）的 `module-docs.domains` 含
  `~~渠道偏好域~~（退役 v1.3）`、`~~AI 网关域~~（退役 v1.3）`；`domains.js` 解析 `domain-model.md` 的域清单表时把
  设计文档中保留的 ~~划除~~ 退役行当作现行域；对象表里的 `~~ChannelPreference~~（移除 v1.3）`、`GenerationTask（退役 v1.3）`、
  `UsageRecord（AI 网关域）` 也进入对象/聚合根。
- 修复：
  1. `engine/gui/lib/domains.js`：新增 `retiredMarkup`（`~~` / `退役` / `移除`）与 `domainKey`；先收集退役域集合；
     域清单表跳过退役上下文行；对象清单表跳过名称/归属域为退役标记或属于退役域的行（聚合根由对象行派生，一并去掉）；
     `parseDataModel` 聚合行也跳过划除/退役项。
  2. `engine/gui/lib/doccenter.js`：`GENERATOR_VERSION` 3 → 4，旧机器生成 `doc-center.json`（version < 4）在下次访问时自动重合成升级，手编文件（无 `_generated`）仍原样保留。
  3. Deck-Loop 重新生成：`node engine/cli/bin/engine-cli.js doccenter --root D:/Project/deck-loop --json`
     → `status: written`、`domains: 4`（创作迭代域（核心）= 素材品牌域 / 话术域 / 账号域；旧域已消失），`_generated.version = 4`。
- 测试：`engine/gui/test/domains.test.js` 新增「~~划除~~ / 退役 / 移除 的域与对象不进快照」用例；`funcview.test.js` 的生成器版本断言 3→4。
- 验证：`cd engine/gui && node --test test/domains.test.js test/funcview.test.js` 3/3 pass；`cd engine/gui && node --test` **93/93 pass**；
  Deck-Loop `domains.snapshot` 输出域 4 个、regions 4 个、无 `~~/退役/移除` 名称；Deck-Loop doc-center.json 重建后 domains/domainDetails 均为 4 个现行域。

## 没验证什么

- 没跑 WinUI 整包冒烟/真机领域页视觉验收（只验证快照与 doc-center.json 数据；GUI 领域页读的就是该数据源）。
- 没 commit/push 引擎仓与 Deck-Loop（按用户指令再提交）。
- 全量规则扫描、覆盖率未跑。

## 发版建议

`engine/gui/lib/**` 属 engine-root 闭包（下载链路/领域视图源），按 `RELEASING.md` 需随引擎线与客户端线发版：
建议引擎 `v1.2612.3.2`（1.2612.3.1 的 minor fix）与客户端下一版 `client-v1.2612.3.3`（客户端当前 1.2612.3.2）；Deck-Loop 的 D-11/doc-center 修复已直接落到项目工作区，无需等发版。
