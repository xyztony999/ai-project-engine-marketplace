# 共享核心栈 — 后端规则（backend-rules）

> 📎 全文级参考示例声明（参考实现）：本文中的路径/名称仅为示例，执行以项目实际为准。
> **层级**：L2 技术栈 profile 规则，随栈激活挂载生效。Gate 2 等价规则集。
> **槽位**：`{Product}`=产品名（激活业务 profile 名转 PascalCase）；`{CORE_ROOT}`=代码根（环境变量 `CORE_ROOT`，约定 `dotnet/Core`）。

## 🔴 CRITICAL（阻断）

| # | 规则 | 检查方法 |
|---|------|---------|
| CORE-R1 | 构建与测试门禁全绿：`dotnet build {CORE_ROOT}/{Product}.Core.sln --nologo && dotnet test {CORE_ROOT}/{Product}.Core.sln --nologo --no-build` 退出码 0，无失败/跳过的关键用例 | 运行命令并记录退出码与测试汇总 |
| CORE-R2 | 数据模型一致：D3 数据模型（§4）列出的每张表、列、默认值、JSON 列结构在 SQLite 实现中逐项落地；D3 声明的旧库兼容/迁移可直读旧数据 | 对照 D3 §4 逐列核对；运行迁移/兼容测试（若有旧库基线） |
| CORE-R3 | 持久化安全：写操作事务化（D3 列出的互斥、级联、重排、恢复等）；全部 SQL 参数化，禁止拼接用户输入；迁移不破坏既有数据 | 对照 D3 事务/不变量清单；`grep` 审查 SQL 拼接与事务边界 |
| CORE-R4 | 业务语义等价：D3 契约 §3 列出的规则、计算与纯函数（导入导出、解析、格式化、校验等）均有 C# 实现与 xUnit 用例且通过；既有 xUnit 用例（若有）回归通过 | 逐项核对 D3 契约 §3 清单 → 测试覆盖映射 |
| CORE-R5 | 红线：无遥测/崩溃上报/云同步/外发统计（D2/D3 明确声明的外部调用除外）；不把口令/token/Cookie/证书口令写入日志或错误文案；TLS 校验默认开启，仅调用方显式传入时才跳过 | `grep -rniE "telemetry|sentry|analytics|appcenter" {CORE_ROOT}/src` 无命中；审查错误消息与日志语句 |
| CORE-R6 | 分层边界：`{Product}.Core` 不引用任何 UI/平台专用框架（WinUI/Avalonia/WPF/Electron）；只依赖 Microsoft.Data.Sqlite、System.Text.Json 与 BCL（或 D3 契约明确允许的包） | `grep -rnE "WinUI|Avalonia|System\.Windows|Electron" {CORE_ROOT}/src` 无命中；核对 csproj PackageReference |
| CORE-R7 | 三平台可运行：依赖包支持 `win-x64`、`linux-arm64`、`linux-x64`，无仅 Windows/仅 x64 的原生依赖 | 核对 csproj PackageReference 与 RID 资产；检查 SQLite bundle 是否含三平台 |
| CORE-R8 | 写操作事务与不变量：D3 契约列出的写操作事务边界与不变量（唯一性、级联、顺序连续、覆盖恢复等）逐条落地 | 对照 D3 契约与实现；运行对应存储测试 |
| CORE-R9 | 取消与并发：异步接口（`Task`/`ValueTask` + `CancellationToken`）；同一业务标识重复发起时的取消语义按 D3 契约；Core 不阻塞在 `.Result`/`.Wait()` | `grep -rnE "\.Result\b|\.Wait\(" {CORE_ROOT}/src` 无命中；审查取消实现 |

## 🟡 WARNING（建议项）

| # | 规则 | 检查方法 |
|---|------|---------|
| CORE-W1 | 测试覆盖：每个模块有对应测试类；关键服务（存储/服务/导入导出/迁移）有正常+异常路径用例 | 统计测试类与用例数并对照映射清单 |
| CORE-W2 | 用户可见错误消息为中文、说清原因与出路，不直接暴露 .NET 堆栈或系统术语（engine-rules ER-04） | 抽查异常消息与 `{Product}Exception` 构造处 |
| CORE-W3 | 公开类型/方法有 XML 注释或清晰中文说明；无 TODO/占位实现 | `grep -rnE "TODO|NotImplementedException|throw new NotSupportedException\(\"待" {CORE_ROOT}/src` 无命中 |

## 自检命令（G2 可复现证据）

```bash
dotnet build {CORE_ROOT}/{Product}.Core.sln --nologo
dotnet test {CORE_ROOT}/{Product}.Core.sln --nologo --no-build
grep -rniE "telemetry|sentry|analytics|appcenter" {CORE_ROOT}/src || true
grep -rnE "WinUI|Avalonia|System\.Windows|Electron" {CORE_ROOT}/src || true
grep -rnE "\.Result\b|\.Wait\(" {CORE_ROOT}/src || true
```
