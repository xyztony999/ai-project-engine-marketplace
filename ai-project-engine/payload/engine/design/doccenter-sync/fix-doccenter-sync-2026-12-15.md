# 修复报告 — doccenter-sync — 2026-12-15

## 问题与根因

在业务项目里更新架构后，DSH 技能执行 `references/engine/cli` 的 `doccenter`，退出码 2，`doc-center.json` 没有按新的领域模型重写。期望是这条命令按当前设计文档再生成领域视图数据。

源码仓和完整插件 payload 里都有 `engine/gui/lib/domains.js`。缺文件的是精简技能包：`dsh-skill.js` 的复制清单只带了 `engine/cli/`，而 `doccenter.js` 用相对路径加载 `engine/gui/lib` 下的合成器。

## 改了什么

- `engine/cli/lib/dsh-skill.js`：精简包增加 `domains.js`、`docs.js`、`doccenter.js`、`md.js`、`registry.js`、`stack-scaffold.js`。GUI 前端、server 与 design 文档仍不进入这个包。
- `engine/cli/test/pack.test.js`：市场打包测试断言上述 6 个文件进入 DSH 技能的 `references/engine/gui/lib/`。
- 版本 `1.1.2` → `1.1.3`：`engine-manifest.json`、`engine/cli/package.json`、`engine/gui/package.json`。
- 设计文档未改。`engine/INDEX.md` 的 doccenter-sync 条目追加了本记录，status 仍为 complete。

## 验证

1. 编译：CLI 无构建步骤。对 `dsh-skill.js` 做了 `node --check`。
2. 受影响测试：`engine/cli` 下 `node --test` 102/102 通过（发布工作流的同一道门禁），含 pack 测试里新增的文件存在断言，以及版本三处同步断言。
3. 范围内规则扫描：改动文件无 profile 专名，无 CRITICAL。
4. 契约核对：无接口变更，未做。

## 没验证什么

- `engine/gui` 全量测试未跑。
- 全量规则扫描、覆盖率未跑。要升级用 `/validate`。
- 本机已安装的 `~/.agents/skills/ai-project-engine` 是旧包副本。市场发布完成后需要重新安装或刷新技能，这次修复才会在项目里生效。

## 待跟进

- 出问题的那个项目的 `doc-center.json` 要在新技能生效后重新执行 `doccenter`，本次未改那个项目。
