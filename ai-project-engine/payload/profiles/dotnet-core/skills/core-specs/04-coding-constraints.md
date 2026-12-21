# 04 — 编码约束

> 📎 全文级参考示例声明（参考实现）：本文中的项目路径、文件名与标识符仅为参考示例，执行以项目实际为准。
> **槽位**：`{Product}`=产品名（激活业务 profile 名转 PascalCase）；`{CORE_ROOT}`=代码根（环境变量 `CORE_ROOT`，约定 `dotnet/Core`）。

## 1. 语言与工程

- `net8.0` / C# 12 / nullable enable / implicit usings enable；文件内 `using` 排序清晰。
- 一个类型一个文件；`record` 用于不可变 DTO，可变聚合/服务用 `class`。
- 公开 API 提供 XML 文档或清晰中文注释；不写无意义注释。
- 不使用 `dynamic`、`unsafe`、`Thread.Abort`、`.Result`/`.Wait()`。

## 2. 依赖纪律

- 允许依赖：BCL（`System.Net.Http`、`System.Text.Json`、`System.IO`、`System.Security.Cryptography` 等）、`Microsoft.Data.Sqlite`、测试包（xUnit 等）。
- 禁止依赖：任何 UI 框架（WinUI、Avalonia、WPF、WinForms）、Electron 相关、遥测/日志上报 SDK、云服务 SDK。
- 禁止引入不支持 `linux-arm64`/`linux-x64`/`win-x64` 的原生库。

## 3. 安全与红线

- 不实现任何遥测、崩溃上报、云同步、自动更新检查或外发统计；网络请求仅限 D2/D3 明确声明的外部调用。
- token、密码、Cookie、客户端证书口令不写入日志/错误消息/临时文件；错误消息使用中文可读文案（与契约一致的语义）。
- TLS 证书校验默认开启，仅当调用方（UI 用户显式开关）传入跳过参数时才跳过。
- 文件读写路径由调用方注入（对话框选择或默认数据路径），不遍历用户目录。

## 4. 行为等价纪律

- 业务规则与纯函数逻辑以 D3 契约 §3 清单与 `tests/{Product}.Core.Tests` 既有用例（若有）为准，不自行改变语义：
  - 领域规则：状态流转、不变量、计算与校验逐条落地
  - 解析与格式化：按契约约定的语法与边界行为
  - 导入导出（若有）：外部格式解析、导出文本、备份往返
  - 长任务/批处理（若有）：串行/中止/中间结果与回写语义按 D3 契约
- 涉及日期的行为保持 D3 约定的格式（如本地时间字符串 `YYYY-MM-DD HH:MM:SS`）。
- ID 生成按 D3 契约（自增主键或契约约定格式的字符串 ID）。
- 若 D3 声明与旧版本兼容：旧数据迁移、默认路径、数据格式逐项对齐。

## 5. 错误处理

- 业务错误统一抛出 `{Product}Exception(code, message)`（或 D3 契约定义的类型），`message` 为中文用户可读；内部异常（如 SQLite 错误）包装后保留内层信息供调试但不进入用户文案。
- 校验失败尽早失败（空输入、非法格式、文件不存在等），错误消息与契约语义一致。
- 取消抛 `OperationCanceledException`（或契约定义），UI 侧可区分取消与失败。
