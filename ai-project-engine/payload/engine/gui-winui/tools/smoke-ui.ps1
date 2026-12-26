# 元素级冒烟（engine-gui-winui-native D-WN-9.3）：发布到独立目录 + FlaUI（UIA3）驱动隔离实例，
# 断言窗口标题/MenuBar/首启向导三步/列表空态文案（=resw 值）/设置与关于关键控件。退出码 0=通过。
# 覆盖边界（D-WN-9.3 如实）：不覆盖视觉项（Mica/明暗观感）与对话框交互细节——归真机清单（D-WN-9.4）。
#
# 与 smoke.ps1 的关系：同契约（独立目录/独立端口/隔离 HOME-USERPROFILE-TEMP/不触碰用户实例），
# 但驱动真实 UI——端口缺省 47797、Mutex 缺省 Global\engine-gui-winui-smoke-ui（与 smoke.ps1 的 47799 正交）。
#
# 用法：powershell -ExecutionPolicy Bypass -File engine\gui-winui\tools\smoke-ui.ps1 [-Port 47797] [-WorkDir <dir>] [-Keep] [-UcOnly] [-PfOnly] [-SmOnly]
#   -UcOnly：反向验证专用，向驱动透传 --uconly（只跑第九期 UC 段：版本检查与启动失败分因；D-UC-12）
#   -PfOnly：反向验证专用，向驱动透传 --pfonly（只跑 PF 段：自绘顶栏——品牌标题与顶栏主题钮、窗格脚部收起态引擎信息行隐藏）
#   -SmOnly：反向验证专用，向驱动透传 --smonly（只跑技术栈广场 SM 段 SM-01…SM-16；engine-stack-market D-SM-16/17）
param(
    [int]$Port = 47797,
    [string]$WorkDir = "",
    [switch]$Keep,
    [switch]$UcOnly,
    [switch]$PfOnly,
    [switch]$SmOnly
)

$ErrorActionPreference = "Stop"
$Proj = Split-Path -Parent $PSScriptRoot    # 工程根 engine/gui-winui（脚本在 tools/ 下，按脚本位置解析，不写死本机路径）
$Dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source)
if (-not $Dotnet) { $Dotnet = "C:\Program Files\dotnet\dotnet.exe" }
$DriverProj = Join-Path $Proj "tools\smoke-ui\SmokeUi.csproj"

# ---- 工作目录（独立目录，禁 bin/） ----
if (-not $WorkDir) { $WorkDir = Join-Path $env:TEMP ("engine-gui-smokeui-" + (Get-Date -Format "yyyyMMdd-HHmmss")) }
$WorkDir = [System.IO.Path]::GetFullPath($WorkDir)
if ($WorkDir -like "$Proj\bin*" -or $WorkDir -like "$Proj\obj*") { Write-Host "WorkDir 不得位于工程 bin/obj 下（用户 publish 目录保护）"; exit 2 }
if (Test-Path $WorkDir) { Remove-Item -Recurse -Force $WorkDir }
$PublishDir = Join-Path $WorkDir "publish"
$IsoHome = Join-Path $WorkDir "home"
$IsoTmp = Join-Path $WorkDir "tmp"
New-Item -ItemType Directory -Force -Path $PublishDir, $IsoHome, $IsoTmp | Out-Null

# ---- 前置：端口空闲（用户实例正交性） ----
try {
    $probe = New-Object Net.Sockets.TcpClient
    $t = $probe.ConnectAsync("127.0.0.1", $Port); $t.Wait(400) | Out-Null
    if ($probe.Connected) { Write-Host "前置失败：端口 $Port 已被占用——换 -Port 重跑"; exit 2 }
    $probe.Close()
} catch { }

# ---- 1. 独立目录发布 ----
Write-Host "[1/3] dotnet publish（独立目录）…"
& $Dotnet publish $Proj -c Release -o $PublishDir 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host "dotnet publish 失败（exit $LASTEXITCODE）"; exit 1 }

# ---- 2. 构建 FlaUI 驱动（dev-only，不进发布闭包） ----
Write-Host "[2/3] 构建 FlaUI 驱动…"
& $Dotnet build $DriverProj -c Release 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host "驱动构建失败（exit $LASTEXITCODE）"; exit 1 }

# ---- 3. 驱动断言 ----
Write-Host "[3/3] FlaUI 元素断言…"
$driverArgs = @(
    "--project", $DriverProj, "-c", "Release", "--",
    "--exe", (Join-Path $PublishDir "EngineGuiWinUI.exe"),
    "--port", $Port,
    "--mutex", "Global\engine-gui-winui-smoke-ui",
    "--home", $IsoHome,
    "--tmp", $IsoTmp,
    "--strings", (Join-Path $Proj "Strings")
)
if ($UcOnly) { $driverArgs += "--uconly" }
if ($PfOnly) { $driverArgs += "--pfonly" }
if ($SmOnly) { $driverArgs += "--smonly" }
& $Dotnet run @driverArgs
$exit = $LASTEXITCODE

if (-not $Keep) {
    Start-Sleep -Milliseconds 500
    Remove-Item -Recurse -Force $WorkDir -ErrorAction SilentlyContinue
    Write-Host "清理完成（-Keep 可保留排障）"
} else {
    Write-Host "保留工作目录（-Keep）: $WorkDir"
}
exit $exit
