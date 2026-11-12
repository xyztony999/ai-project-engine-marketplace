# engine-gui 技术栈管理文档集

> 起因：improvements 轮后项目全周期已覆盖，技术栈仍是"黑盒选项"——用户问"客户端是否添加一个功能：
> 对技术栈进行管理？"。三项范围决策经选择题确认（全景+新建向导 / 新栈建引擎仓 / 独立视图）。

| # | 文档 | 阶段 | 内容 |
|---|------|------|------|
| 1 | [00-requirement-clarification.md](00-requirement-clarification.md) | D0 | 缺口 P1~P3、决策 D-S1~S6、FR-S1~S3、非目标、自检 |
| 2 | [01-architecture-design.md](01-architecture-design.md) | D1 | 视图落位、读侧数据流（usedBy/资产计数）、新建落地序列与槽位化模板、影响面/风险 |
| 3 | [02-api-contract.md](02-api-contract.md) | D2+D3 | stack-summary/detail/create 模型、三端点、E-STK-1~3、测试规划 |
| 4 | [03-interaction-design.md](03-interaction-design.md) | D4 | 栈卡/详情面板 PageSpec、两步新建向导、文件查看编辑复用链、反馈总表 |
| 5 | [04-gate1-report.md](04-gate1-report.md) | Gate 1 | PASS（适用子集，无遗留） |

**与既有资产关系**：栈文件编辑复用 FR-D（docs 端点白名单三闸）；新建向导复用孵化向导的弹层/校验
模式；core/registry 契约零变更；模板槽位化把 C-09 事故教训固化进生成器（新建即 check PASS）。
