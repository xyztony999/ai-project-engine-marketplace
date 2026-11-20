# Gate 2 验证报告 — 代码→交付门控

**模块**：engine-gui-stacks（技术栈管理：全景视图 + 栈详情 + 新建向导）
**检查时间**：2026-10-07
**扫描路径**：engine/gui/（lib/stack-scaffold.js + server 三端点 + StacksView/StackWizardModal + 测试）；core/registry 零变更
**执行口径**：引擎自研适用子集（同前四轮）；当前引擎仓为纯引擎态，C-09 无激活对象（天然满足）

> 📎 全文级参考实现声明（react-vite-web 等栈实名）：本文为历史验证报告，正文出现的栈/项目名均为当时真实实现的实名引用（非示例），按 C-09 文件级声明约定放行。

## 引擎机制层

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| GR-01 纯净性 | 模板/新代码零 profile 专名 | PASS | stack-scaffold 模板槽位化（单测断言资产正文零栈专名——D-S5 落进测试）；新前端/端点代码无专名；引擎仓纯引擎态 |
| GR-02 编译 | Vite + node --check | PASS | 32 模块 ✓ built；server/lib 语法全过 |
| GR-03 E2E | 新能力端到端 | PASS | 单测：骨架完整性/槽位化断言/E-STK 分支/**新建即 checkProfile PASS**（真 core 旁证）；e2e：真栈清单/详情/404/E-STK-1/2；真机：清单三栈含 usedBy 派生（react-vite-web=2 与注册表一致）、详情 10 文件、engineProjectId 就位 |
| GR-04 契约对齐 | AL 子集 | PASS | 三端点 vs 02 §2；栈卡/详情/表单字段 vs §1.1~1.3；layers/env 枚举一致；文件查看编辑复用 docs 端点（D-S6 兑现，零新文件 IO） |

## 实施期偏差（闭环记录）

| # | 偏差 | 处置 |
|---|------|------|
| C-1 | 错误文案首版缺 E-STK 码前缀（契约"文案含要素"） | 已补前缀；e2e 断言锁定 |
| C-2 | 单测初版把 profile.yaml 的 name 字段也当槽位化违规 | 断言收窄到资产模板正文（profile.yaml 的 name 是 C-02 要求的合法标识） |

## 测试与验证汇总

| 项 | 结果 |
|----|------|
| gui | 16/16（+2 新：stack-scaffold 单测、stacks e2e） |
| cli | 81/81（零变更回归） |
| 构建 | Vite 32 模块 ✓；Tauri/CI 零变更 |
| 真机 | 客户端运行中：清单/详情/引擎仓注册项联动实测通过 |

## 总结

**判定**：PASS（待用户确认交付）

遗留（不阻塞）：栈禁用/重命名/删除（D-S1 明确本期非目标）；新建正向路径的 e2e 落盘用例刻意省略
（避免测试写真实引擎仓，由单测 + 真 core checkProfile 旁证覆盖）。
