# AI Project Engine — 引擎手册

AI 工程化引擎：从需求到代码的端到端流水线。**纯引擎仓**——业务知识库以 profile 形式接入，一次激活一个。

```
引擎核心(流水线 D0-D4/B1-B7/F1-F4/Gate门控/状态追踪)          ← .claude/ + engine/
   ⊕ 技术栈Profile(×N：本地用户栈库〔技术栈广场按需安装〕/ 项目仓 techstack) ← ~/.ai-project-engine/stacks/ · profiles/
   ⊕ 业务Profile(未来项目)                                      ← profiles/{name}/，一次激活一个
```

## 文档导航

| 文档 | 内容 |
|------|------|
| [manual/](manual/README.md) | **操作手册**（8 章：上手/概念/命令/工作台/接项目/技术栈/工作流/维护——面向使用者与维护者，随插件分发、工作台文档页可读） |
| [01-pipeline-definition.md](01-pipeline-definition.md) | 流水线阶段定义 / 门控语义 / 启动模式判定算法 / INDEX schema / 状态更新协议 |
| [02-profile-spec.md](02-profile-spec.md) | Profile 契约（manifest schema / 槽位绑定 / 激活机制 / 规则分层 / check 门禁） |
| [03-extension-guide.md](03-extension-guide.md) | 接入指南（新项目七步 / 知识库编写规范 / slots 指引 / 新栈契约 / 历史恢复） |
| [05-workflow-adapter.md](05-workflow-adapter.md) | 执行方式适配（工作流与多代理：能力探测、选择协议、ZCode / DSH 工作流轨、多代理轨） |
| [06-engine-docset-design.md](06-engine-docset-design.md) | engine/ 文档集内容设计（INDEX schema 形式化 / 接入指南规格） |
| [07-profile-command-spec.md](07-profile-command-spec.md) | /profile 命令完整规格（命令全文 / 骨架清单 / 激活序列 / mounts schema） |
| [INDEX.md](INDEX.md) | 引擎自身模块状态索引 |
| design/ | 引擎设计文档集（kb-bootstrap / plugin-ization / engine-gui-* 等批次设计集）——设计过程记录，实施依据 |

## 快速入口

- **接入新项目** → 03-extension-guide.md §1（七步）
- **演进流水线/门控** → 01-pipeline-definition.md
- **接入新技术栈** → 03-extension-guide.md §4（写进独立栈仓 `ai-project-engine-stacks`，或本地用户栈库自建）
- **profile 管理客户端** → `node engine/cli/bin/engine-cli.js help`（doctor/list；见 `engine/cli/README.md`）

> 老版「文档中心」已于 2026-11-09 复活（`engine/doc-center/`）并接入工作台：工作台「文档视图」与 `/doc-center/` 独立页（完整功能视图）双入口。
