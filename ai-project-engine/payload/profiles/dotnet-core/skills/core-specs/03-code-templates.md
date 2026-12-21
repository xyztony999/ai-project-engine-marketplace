# 03 — 代码模板

> 📎 全文级参考示例声明（参考实现）：本文中的项目路径、文件名与标识符仅为参考示例，执行以项目实际为准。
> **槽位**：`{Product}`=产品名（激活业务 profile 名转 PascalCase）；`{product}`=其小写形态；`{CORE_ROOT}`=代码根（环境变量 `CORE_ROOT`，约定 `dotnet/Core`）。

## 1. 解决方案与项目文件

`{CORE_ROOT}/{Product}.Core.sln` 包含两个项目。可用 `dotnet new sln` / `dotnet new classlib` / `dotnet new xunit` 生成后再按下面要点调整（不要运行会改动仓库外依赖锁的安装命令；`dotnet add package` 仅改本项目 csproj，可用）。

`src/{Product}.Core/{Product}.Core.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>12.0</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>{Product}.Core</RootNamespace>
    <AssemblyName>{Product}.Core</AssemblyName>
    <InvariantGlobalization>false</InvariantGlobalization>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.Data.Sqlite" Version="8.0.*" />
  </ItemGroup>
</Project>
```

`tests/{Product}.Core.Tests/{Product}.Core.Tests.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>12.0</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.*" />
    <PackageReference Include="xunit" Version="2.9.*" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.*" />
    <PackageReference Include="coverlet.collector" Version="6.0.*" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\{Product}.Core\{Product}.Core.csproj" />
  </ItemGroup>
</Project>
```

> 版本号取 NuGet 可还原的稳定版本；如还原失败，先确认本机 NuGet 缓存/网络并选择已有版本，不要跳过还原。

## 2. JSON 约定

- 持久化 JSON 列与导入导出格式使用 **camelCase**、省略 null：

```csharp
public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};
```

- 枚举按字符串序列化（与 D3 契约约定的字面量一致），使用 `[JsonConverter(typeof(JsonStringEnumConverter))]` 或自定义转换器；注意大小写与原约定一致。
- 未知字段忽略、缺失字段用默认值。

## 3. SQLite 存储模板

```csharp
public sealed class Database
{
    private readonly string _path;
    public Database(string path) { _path = path; }

    public SqliteConnection Open()
    {
        var conn = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        }.ToString());
        conn.Open();
        return conn;
    }

    public T InTransaction<T>(Func<SqliteConnection, SqliteTransaction, T> work)
    {
        using var conn = Open();
        using var tx = conn.BeginTransaction();
        try
        {
            var result = work(conn, tx);
            tx.Commit();
            return result;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
```

- 迁移：按 D3 §4 的表定义 `CREATE TABLE IF NOT EXISTS ...` 建表；对已有库补齐缺失列（检查 `PRAGMA table_info(<table>)`，缺列则 `ALTER TABLE ... ADD COLUMN ...` 并按 D3 声明回填）。
- 事务写操作覆盖 D3 §4 列出的全部写操作不变量（互斥、级联、重排、恢复等）。
- 所有 SQL 用参数化命令，禁止拼接用户输入。

## 4. HTTP 传输模板（D3 契约声明外部调用时使用）

- 使用 `SocketsHttpHandler`/`HttpClientHandler`；是否自动重定向按 D3 契约（需要逐跳记录时 `AllowAutoRedirect = false` 手动实现，总超时用一个 `CancellationTokenSource.CancelAfter(timeoutMs)` 覆盖整条链）。
- 证书校验默认开启；仅当调用方显式传入跳过参数时才放行（`ServerCertificateCustomValidationCallback = (_,_,_,_) => true`）。
- 客户端证书：`X509Certificate2(certPath, passphrase)` 挂到 `handler.SslOptions.ClientCertificates`；非 HTTPS 使用 TLS 配置时抛出与契约一致的中文错误。
- 响应：捕获状态码、响应头（保持原始键名/大小写策略与 D3 约定一致）、响应体字节（文本/二进制按 Content-Type 判定，二进制保留原始字节供另存）、耗时、大小、重定向链（按需）、`Set-Cookie` 等事件（按需）。
- 取消：按业务标识注册 `CancellationTokenSource`，取消时抛出/返回「已取消」；同一标识重复发起时自动取消上一次（若 D3 如此约定）。
- 错误文案与契约保持一致。

## 5. 测试模板

- xUnit `[Fact]`/`[Theory]`；每个纯函数模块对应一个 C# 测试类（如 `XxxParserTests`、`XxxFormatterTests`、`XxxValidatorTests`——按 D3 契约 §3 清单命名）。
- 用例保持输入/期望值等价于既有 xUnit 用例（若有，位于 `tests/{Product}.Core.Tests`）；测试不得访问真实网络、不得读写用户目录（用临时目录/内存 SQLite 或临时文件并在 Dispose 清理）。
- 数据兼容测试：用临时目录创建 D3 §4 的新 schema 库验证读写；若 D3 声明旧库兼容，按旧 schema 建库验证可读并保持列值；若有版本化备份/导出格式，验证导出→导入往返一致。
