# doc-center 数据同步 — 00 短决策

| 属性 | 值 |
|------|-----|
| 模块 | doccenter-sync（engine-cli doccenter 命令 + 设计流水线联动） |
| 版本 | v1.0（引擎 0.5.2） |
| 状态 | 已确认 |
| 日期 | 2026-11-11 |

> 需求原话（2026-11-11）：design/pipeline 里 D1-D4 变更领域架构时，也要同步修改项目 profiles 里的 doc-center.json，让客户端领域视图读到最新领域划分。

## 背景缺口

GUI 领域视图数据源 = 项目仓 `profiles/<name>/doc-center.json`（老契约位置）。`gui/lib/doccenter.js` 读取语义：**已有文件原样使用（项目数据优先，保护手工编辑）；仅缺失时**从设计文档快照（`gui/lib/domains.js`）合成并落盘（带 `_generated` 标记）。因此 `/design` 变更领域架构后文件停留在旧划分——刷新手段只剩"手工删除文件"。

## 决策

| # | 决策 | 内容 | 理由 |
|---|------|------|------|
| DC-1 | 刷新入口 = `engine-cli doccenter [name] [--force]` | CLI 懒加载 `gui/lib/doccenter` 并绑定 core，复用同一合成器/载荷构造/原子写（单一契约实现，CLI 与 GUI 永不分叉）；仅支持激活 profile（领域快照按激活链发现源文件） | 确定性操作归 CLI（与 use/off/sync 同惯例）；技能/工作流子代理可执行 |
| DC-2 | 覆盖纪律 | 带 `_generated`（机器生成）/缺失/损坏 → 重写；无标记（手工编辑）→ 默认 WARN 跳过（exit 1），`--force` 才覆盖；裸仓无可合成架构 → 不落盘（与 GUI 同纪律） | 与文件内既有承诺一致（"可手工编辑原样生效"），防误吞人工调整 |
| DC-3 | 触发点 = 条件式、跟随领域语义 | design SKILL.md 新增「领域视图同步」总则；d1（G5/Step5 归档）、d2（领域建模落盘）条件触发（"领域划分/领域模型有变时"）；pipeline agent 检查点第 3 条；两张工作流模板 D1/D2 ask 注入同指令；01-pipeline-definition §5 增行 | 不给 D3/D4 加无条件步骤——它们通常不动领域划分；Gate 检查不扩（同步是义务不是门控） |

## 验证

cli e2e（doccenter.test.js：生成/重写/手工保护/--force/名称与激活约束）+ gui 回归 + 全量 `node --test`。
