# 02 — 工程模板（双端桌面客户端）

> 📎 全文级参考示例声明（参考实现）：本文中的项目路径、文件名与包版本仅为参考示例，执行以可还原版本为准。
> **槽位**：`{Product}`=产品名（激活业务 profile 名转 PascalCase，如 `foo-bar` → `FooBar`）；`{DESKTOP_ROOT}`=客户端代码根（环境变量 `DESKTOP_ROOT`，约定 `dotnet/Clients`）；`{CORE_ROOT}`=核心库代码根（环境变量 `CORE_ROOT`，约定 `dotnet/Core`）。

## 1. 解决方案布局

```
{DESKTOP_ROOT}/                         # dotnet/Clients
├── {Product}.Clients.sln
├── tasks.md
└── src/
    ├── {Product}.App.Shared/            # net8.0 平台无关表现层（ViewModel/状态/命令/服务编排）
    │   └── {Product}.App.Shared.csproj  # 引用 {Product}.Core
    ├── {Product}.WinUI/                 # WinUI 3 应用（Windows x64）
    │   ├── {Product}.WinUI.csproj       # net8.0-windows10.0.19041.0
    │   ├── app.manifest
    │   └── App.xaml / App.xaml.cs / MainWindow.xaml ...
    └── {Product}.Avalonia/              # Avalonia 11 应用（Linux arm64/x64）
        ├── {Product}.Avalonia.csproj    # net8.0
        ├── Program.cs / App.axaml / App.axaml.cs / MainWindow.axaml ...
```

- 解决方案默认配置（`Debug|Any CPU` 或等价）必须能直接 `dotnet build {DESKTOP_ROOT}/{Product}.Clients.sln --nologo` 通过：WinUI 项目需要 x64 平台时，在 sln 配置映射中把默认配置映射到 `x64`（或通过 `Directory.Build.props`/项目属性统一），不得要求额外 `-p:Platform` 参数。
- 两个 UI 项目只引用 `{Product}.App.Shared`（传递引用 `{Product}.Core`），不相互引用。
- 构建与测试门禁（仓根执行，必须绿）：`dotnet build {DESKTOP_ROOT}/{Product}.Clients.sln --nologo && dotnet test {DESKTOP_ROOT}/{Product}.Clients.sln --nologo --no-build`；共享表现层测试项目必须包含在解决方案内并随门禁运行。

## 2. 项目文件模板

`{Product}.App.Shared.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>12.0</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>{Product}.App.Shared</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.2.*" />
    <ProjectReference Include="..\..\..\Core\src\{Product}.Core\{Product}.Core.csproj" />
  </ItemGroup>
</Project>
```

`{Product}.WinUI.csproj`（非打包、自包含；如构建报缺失工具/属性，按错误信息微调但保持非打包自包含目标）：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>
    <TargetPlatformMinVersion>10.0.17763.0</TargetPlatformMinVersion>
    <RootNamespace>{Product}.WinUI</RootNamespace>
    <ApplicationManifest>app.manifest</ApplicationManifest>
    <Platforms>x64</Platforms>
    <RuntimeIdentifiers>win-x64</RuntimeIdentifiers>
    <UseWinUI>true</UseWinUI>
    <WindowsPackageType>None</WindowsPackageType>
    <WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained>
    <!-- 发布必需：false 时 dotnet publish 输出缺少 {Product}.WinUI.pri，Release 产物启动崩溃（0xc000027b） -->
    <EnableMsixTooling>true</EnableMsixTooling>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.WindowsAppSDK" Version="1.6.*" />
    <PackageReference Include="Microsoft.Windows.SDK.BuildTools" Version="10.0.26100.*" />
    <ProjectReference Include="..\{Product}.App.Shared\{Product}.App.Shared.csproj" />
  </ItemGroup>
</Project>
```

`{Product}.Avalonia.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>12.0</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>{Product}.Avalonia</RootNamespace>
    <AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Avalonia" Version="11.1.*" />
    <PackageReference Include="Avalonia.Desktop" Version="11.1.*" />
    <PackageReference Include="Avalonia.Themes.Fluent" Version="11.1.*" />
    <ProjectReference Include="..\{Product}.App.Shared\{Product}.App.Shared.csproj" />
  </ItemGroup>
</Project>
```

> 所有包版本取 NuGet 可还原的稳定版本（优先本机缓存已有版本）；不得引入远程资源包/遥测包。

## 3. 共享表现层模式

- 采用 MVVM：`ViewModelBase`（`ObservableObject`）、命令（`RelayCommand`/`AsyncRelayCommand`）、服务容器在应用启动时组合（简单手写工厂即可，不强求 DI 框架）。
- ViewModel 只依赖 `{Product}.Core` 的公开服务接口与 DTO；错误统一捕获 `{Product}Exception`/`OperationCanceledException` 并转为用户可见提示。
- 平台壳负责：窗口生命周期、文件对话框（实现 `IFileDialogService`）、剪贴板、主题资源；其余逻辑留在 Shared。
- 耗时操作可取消：取消使用 Core 提供的取消接口（按业务标识）；UI 反映进行中/已完成/已取消状态，取消后保留已完成结果（按 D3 契约）。
- 首次启动调用 Core 完成初始化（建库/迁移/默认数据）；退出前不丢未保存内容需有提示或明确不保存语义（按 PageSpec）。

## 4. 发布命令（RID 参考，非构建门禁）

```bash
# Windows x64（WinUI 3，非打包自包含）
dotnet publish {DESKTOP_ROOT}/src/{Product}.WinUI/{Product}.WinUI.csproj -c Release -r win-x64 --self-contained true
# Linux arm64
dotnet publish {DESKTOP_ROOT}/src/{Product}.Avalonia/{Product}.Avalonia.csproj -c Release -r linux-arm64 --self-contained true
# Linux x64
dotnet publish {DESKTOP_ROOT}/src/{Product}.Avalonia/{Product}.Avalonia.csproj -c Release -r linux-x64 --self-contained true
```

- 发布/打包脚本与安装形态（Windows 压缩包/安装器，Linux 包/压缩包）由 D1/D4 设计文档约定，代码生成阶段至少保证上述 publish 命令可用（环境具备对应 RID 资产时）。
