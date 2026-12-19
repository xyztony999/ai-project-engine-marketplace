---
name: android-specs
description: Android（Java）应用编码规约与生成模板统一技能——推荐架构的 Java 映射、线协议与内部接口契约规约、代码模板、Material 3 与现代 Android UI 规范（随栈激活挂载）
---

# Android（Java）应用栈 — 代码规格（android-specs）

> **层级**：L2 技术栈 profile skills，随栈激活挂载。配套规则正文：本栈 `rules/android-rules.md`（Gate 2 等价规则集，激活后位于 `.claude/rules/`）。
> **性质**：强制规约，所有使用本栈的代码必须遵循。文中 `{module}`（Gradle 模块名，默认 `app`）、`{applicationId}`、`{ANDROID_ROOT}` 为占位符（业务 profile / 工程配置替换）；📎 标记处为通用示例。

**使用方式**：设计或生成代码时，按当前任务类型引用对应专题文件。

## 文件清单

| 文件 | 主题 |
|------|------|
| [01-architecture.md](01-architecture.md) | 应用架构：技术栈矩阵、推荐架构的 Java 映射（UI 层 / 数据层 / 纯 Java 协议层）、包结构、UDF、线程与生命周期、权限流程 |
| [02-api-conventions.md](02-api-conventions.md) | 契约设计规约：引擎 D3 各章在本栈的含义、线协议（传输帧）设计规约、Java 内部接口规约、错误码与枚举、权限能力清单（design skill D3 引用 `{stack.api_spec}`） |
| [03-patterns.md](03-patterns.md) | 代码模板：UiState + ViewModel + LiveData、边到边 Activity、列表、底部选择弹层、BLE 扫描封装、广播启停时序（纯 Java）与广播适配层、纯 Java 编解码、单元测试、Robolectric 用法（平台适配层与界面的自动化测试） |
| [04-ui-specs.md](04-ui-specs.md) | UI 规范：Material 3 主题与色彩角色、边到边布局、组件映射表（D4 组件推断以此为准）、尺寸间距、无障碍、深色与动态取色、自适应、文案规范 |

## 快速定位

- 划分包结构 / 决定某段代码放哪层 → [01-architecture.md](01-architecture.md)
- 做契约设计（D3）或核对线协议帧表 → [02-api-conventions.md](02-api-conventions.md)
- 写 ViewModel / Activity / 列表 / BLE 封装 / 单元测试 → [03-patterns.md](03-patterns.md)
- 写涉及启停先后顺序的平台逻辑（先停后启、替换、兜底）→ [03-patterns.md](03-patterns.md) §6（时序放纯 Java 类）与 §9（可测性）
- 写 Robolectric 测试 / 权限流程测试 / 界面测试 → [03-patterns.md](03-patterns.md) §9（替身的能力边界与写法要点，含实测得到的键名）
- 做交互设计（D4）、选组件、写布局 → [04-ui-specs.md](04-ui-specs.md)
- 收尾合规检查 → `rules/android-rules.md` §9
