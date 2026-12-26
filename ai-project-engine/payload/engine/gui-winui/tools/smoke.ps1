# 发布态隔离冒烟（engine-gui-winui-native D-WN-3/D-WN-9）。退出码 0=通过，任一断言失败非 0 退出并打印失败项。
#
# 契约（D-WN-9）：
#   1. dotnet publish 到独立目录（-WorkDir，绝不写用户 publish 目录；内建守卫拒绝 bin/ 下目录）；
#   2. 隔离 USERPROFILE/HOME/TEMP + --port（-Port，缺省 47799）+ --mutex-name（缺省 Global\engine-gui-winui-smoke）
#      ——与用户正跑实例（47730/Global\engine-gui-winui）完全正交：端口不同不探活复用其服务、Mutex 不同不触发聚焦退出；
#   3. 壳进程存活断言；
#   4. 服务端口 ≤20s 就绪断言；
#   5. 全新用户路径断言（缺陷1 回归）：GET /api/settings → ok:true 且 source:"auto" 且 effectiveRoot==<publishDir>；
#      onboarded=false（首启向导将触发）；GET /api/projects → {ok:true,projects:[]}；GET /api/overview → 200 {ok:true}（不再 503）；
#   6. 强杀回收断言（缺陷2 回归）：定位壳 spawn 的 node 子进程 PID → taskkill /F 壳 PID → ≤5s 内该 node 退出
#      （Job KILL_ON_JOB_CLOSE 兜底生效）；
#   7. 隔离断言：settings.json 落在隔离家目录（PUT theme 后落盘验证），且用户真实 settings.json 未被触碰；
#   8. 壳日志断言：本次会话日志段无失败类行（绑定失败/spawn 失败/未在 20s 内就绪/失败 (Win32）；
#   9. 收尾清理临时目录与发布目录（-Keep 保留排障）。
#
# 用法：powershell -ExecutionPolicy Bypass -File engine\gui-winui\tools\smoke.ps1 [-Port 47799] [-MutexName ...] [-WorkDir <dir>] [-Keep]
param(
    [int]$Port = 47799,
    [string]$MutexName = "Global\engine-gui-winui-smoke",
    [string]$WorkDir = "",
    [switch]$Keep
)

$ErrorActionPreference = "Stop"
$Proj = Split-Path -Parent $PSScriptRoot    # 工程根 engine/gui-winui（脚本在 tools/ 下，按脚本位置解析，不写死本机路径）
$Dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source)
if (-not $Dotnet) { $Dotnet = "C:\Program Files\dotnet\dotnet.exe" }

$failures = New-Object System.Collections.Generic.List[string]
function Fail([string]$msg) { $failures.Add($msg); Write-Host "  [FAIL] $msg" }
function Pass([string]$msg) { Write-Host "  [ok] $msg" }

# 壳窗口屏幕外放置（2026-12-12 用户反馈：冒烟窗口抢前台干扰干活）。Add-Type 失败只退回「窗口照常显示」，不影响断言。
if (-not ("SmokeWin" -as [type])) {
    Add-Type @"
using System;
using System.Runtime.InteropServices;
public class SmokeWin {
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
  [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
}
"@
}

# ---- 工作目录（独立目录，禁 bin/） ----
if (-not $WorkDir) { $WorkDir = Join-Path $env:TEMP ("engine-gui-smoke-" + (Get-Date -Format "yyyyMMdd-HHmmss")) }
$WorkDir = [System.IO.Path]::GetFullPath($WorkDir)
if ($WorkDir -like "$Proj\bin*" -or $WorkDir -like "$Proj\obj*") { Write-Host "WorkDir 不得位于工程 bin/obj 下（用户 publish 目录保护）"; exit 2 }
if (Test-Path $WorkDir) { Remove-Item -Recurse -Force $WorkDir }
$PublishDir = Join-Path $WorkDir "publish"
$IsoHome = Join-Path $WorkDir "home"
$IsoTmp = Join-Path $WorkDir "tmp"
New-Item -ItemType Directory -Force -Path $PublishDir, $IsoHome, $IsoTmp | Out-Null
Write-Host "smoke 工作目录: $WorkDir（发布目录=$PublishDir，隔离家目录=$IsoHome，端口=$Port，Mutex=$MutexName）"

# ---- 前置：端口必须空闲（用户实例正交性） ----
$portBusy = $false
try {
    $probe = New-Object Net.Sockets.TcpClient
    $t = $probe.ConnectAsync("127.0.0.1", $Port); $t.Wait(400) | Out-Null
    $portBusy = $probe.Connected; $probe.Close()
} catch { $portBusy = $false }
if ($portBusy) { Write-Host "前置失败：端口 $Port 已被占用——换 -Port 重跑"; exit 2 }

# ---- 前置：用户真实 settings.json 快照（隔离断言的对照面） ----
$realSettings = Join-Path $env:USERPROFILE ".ai-project-engine\settings.json"
$realHashBefore = $null
if (Test-Path $realSettings) { $realHashBefore = (Get-FileHash $realSettings -Algorithm SHA256).Hash }

# ---- 1. 独立目录发布 ----
Write-Host "[1/6] dotnet publish（独立目录）…"
& $Dotnet publish $Proj -c Release -o $PublishDir 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { Fail("dotnet publish 失败（exit $LASTEXITCODE）"); exit 1 }
if (-not (Test-Path (Join-Path $PublishDir "EngineGuiWinUI.exe"))) { Fail("发布目录无 EngineGuiWinUI.exe"); exit 1 }
if (-not (Test-Path (Join-Path $PublishDir "engine-root/engine-manifest.json"))) { Fail("发布闭包无 engine-root/engine-manifest.json（D-WN-4 引擎闭包缺清单）") }
# engine-stack-market D-SM-16/D-SM-17：去内置后发布闭包不得再带 engine-root/profiles（官方栈在独立栈仓，按需安装到本地用户栈库）
if (Test-Path (Join-Path $PublishDir "engine-root/profiles")) { Fail("发布闭包仍含 engine-root/profiles（D-SM-16 去内置：不得再内置技术栈）") } else { Pass("发布闭包无 engine-root/profiles（技术栈来自独立栈仓 + 本地用户栈库）") }
$sizeMb = [math]::Round((Get-ChildItem $PublishDir -Recurse | Measure-Object Length -Sum).Sum / 1MB, 1)
Write-Host "  发布闭包 $sizeMb MB"

$shellPid = 0
try {
    # ---- 2. 隔离环境启动壳 ----
    Write-Host "[2/6] 隔离环境启动壳（--port $Port --mutex-name $MutexName）…"
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = Join-Path $PublishDir "EngineGuiWinUI.exe"
    $psi.Arguments = "--port $Port --mutex-name `"$MutexName`""
    $psi.UseShellExecute = $false
    $psi.EnvironmentVariables["USERPROFILE"] = $IsoHome
    $psi.EnvironmentVariables["HOME"] = $IsoHome
    $psi.EnvironmentVariables["TEMP"] = $IsoTmp
    $psi.EnvironmentVariables["TMP"] = $IsoTmp
    $shell = [System.Diagnostics.Process]::Start($psi)
    $shellPid = $shell.Id

    # ---- 2.5 壳窗口移到屏幕外（不抢焦点）----
    # 冒烟断言全走 HTTP 与进程/日志，窗口在不在屏幕上无关；HWND_BOTTOM + SWP_NOACTIVATE 保证不遮挡、不抢焦点。
    try {
        $hwnd = [IntPtr]::Zero
        $swWin = [System.Diagnostics.Stopwatch]::StartNew()
        while ($swWin.Elapsed.TotalSeconds -lt 10 -and $hwnd -eq [IntPtr]::Zero) {
            Start-Sleep -Milliseconds 200
            $shell.Refresh()
            if ($shell.MainWindowHandle -ne 0) { $hwnd = $shell.MainWindowHandle }
        }
        if ($hwnd -ne [IntPtr]::Zero) {
            $vx = [SmokeWin]::GetSystemMetrics(76)   # SM_XVIRTUALSCREEN
            $vw = [SmokeWin]::GetSystemMetrics(78)   # SM_CXVIRTUALSCREEN
            [void][SmokeWin]::SetWindowPos($hwnd, [IntPtr]1, $vx + $vw + 80, 100, 0, 0, 0x11)  # SWP_NOSIZE|SWP_NOACTIVATE, HWND_BOTTOM
        }
    } catch { }

    # ---- 3. 进程存活断言（4s 后仍在=未因 Mutex/启动参数自发退出） ----
    Start-Sleep -Seconds 4
    if ($shell.HasExited) { Fail("壳进程已自发退出（exit $($shell.ExitCode)）——单实例/启动参数问题") } else { Pass("壳进程存活 (pid $shellPid)") }

    # ---- 4. 服务端口就绪断言（≤20s） ----
    Write-Host "[3/6] 等待服务端口就绪（≤20s）…"
    $ready = $false
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt 20 -and -not $shell.HasExited) {
        try {
            $c = New-Object Net.Sockets.TcpClient
            $t = $c.ConnectAsync("127.0.0.1", $Port); $t.Wait(300) | Out-Null
            $ready = $c.Connected; $c.Close()
        } catch { $ready = $false }
        if ($ready) { break }
        Start-Sleep -Milliseconds 150
    }
    if ($ready) { Pass("127.0.0.1:$Port 就绪（$([int]$sw.Elapsed.TotalMilliseconds)ms）") } else { Fail("服务端口未在 20s 内就绪") }

    # ---- 5. 全新用户路径断言（缺陷1 回归） ----
    Write-Host "[4/6] 全新用户路径断言（source=auto / overview 200 / projects 空）…"
    $settings = Invoke-RestMethod -Uri "http://127.0.0.1:$Port/api/settings" -Method Get -TimeoutSec 10
    if ($settings.ok -ne $true) { Fail("GET /api/settings ok!=true") } else { Pass("GET /api/settings ok:true") }
    if ($settings.settings.source -ne "auto") { Fail("settings.source=$($settings.settings.source) != auto（自动探测未命中）") } else { Pass("settings.source=auto") }
    $eff = $settings.settings.effectiveRoot
    # 实施期布局修正（D-WN-4 生效链勘误，见 01-impl-skeleton.md）：selfRoot()=gui/lib 三级上溯=
    # engine-root（引擎闭包包根），非原设计的 <publishDir> 本体——断言对准随发引擎闭包的根。
    $expectedEngineRoot = (Join-Path $PublishDir "engine-root").TrimEnd('\')
    if (-not $eff) { Fail("effectiveRoot 为空") }
    elseif ($eff.TrimEnd('\').ToLowerInvariant() -ne $expectedEngineRoot.ToLowerInvariant()) {
        Fail("effectiveRoot=$eff != 引擎闭包根=$expectedEngineRoot")
    } else { Pass("effectiveRoot==engine-root 闭包根（引擎闭包自动探测命中）") }
    if ($settings.settings.ok -ne $true) { Fail("settings.ok!=true（引擎解析失败: $($settings.settings.error)）") } else { Pass("settings.ok=true（engine-cli 版本 $($settings.settings.engineVersion)）") }
    # 全新用户首启路径（D-WN-4.3/D-WN-6.6）：onboarded=false → 壳侧首启向导将触发（smoke-ui 驱动 UI 断言）
    if ($settings.settings.onboarded -eq $false) { Pass("settings.onboarded=false（首启向导将触发——全新用户路径）") } else { Fail("settings.onboarded=$($settings.settings.onboarded) != false（全新用户不应已完成向导）") }

    $projects = Invoke-RestMethod -Uri "http://127.0.0.1:$Port/api/projects" -Method Get -TimeoutSec 10
    if ($projects.ok -and $projects.projects.Count -eq 0) { Pass("GET /api/projects → ok:true, projects:[]") } else { Fail("GET /api/projects 形状不符（隔离家目录应为空注册表）") }

    # 全新用户本地栈库为空（engine-stack-market D-SM-16/D-SM-17）：GET /api/stacks → ok:true 且 stacks:[]
    $stacks = Invoke-RestMethod -Uri "http://127.0.0.1:$Port/api/stacks" -Method Get -TimeoutSec 10
    if ($stacks.ok -and @($stacks.stacks).Count -eq 0) { Pass("全新用户 GET /api/stacks → ok:true, stacks:[]（官方栈不预装）") } else { Fail("全新用户 GET /api/stacks 形状不符（应 ok:true 且 stacks:[]，隔离本地栈库初始为空）") }

    $overview = Invoke-RestMethod -Uri "http://127.0.0.1:$Port/api/overview" -Method Get -TimeoutSec 15
    if ($overview.ok -eq $true) { Pass("GET /api/overview → 200 ok:true（不再 503）") } else { Fail("GET /api/overview ok!=true") }

    # ---- 7. 隔离断言：PUT 落盘到隔离家目录 ----
    $put = Invoke-RestMethod -Uri "http://127.0.0.1:$Port/api/settings" -Method Put -Body '{"theme":"dark"}' -ContentType "application/json" -TimeoutSec 10
    $isoSettings = Join-Path $IsoHome ".ai-project-engine\settings.json"
    if (Test-Path $isoSettings) {
        $content = Get-Content $isoSettings -Raw
        if ($content -match '"dark"') { Pass("settings.json 落在隔离家目录且 theme=dark") } else { Fail("隔离 settings.json 无 theme=dark: $content") }
    } else { Fail("隔离家目录无 settings.json（写入落到了别处？）") }
    if (Test-Path $realSettings) {
        $realHashAfter = (Get-FileHash $realSettings -Algorithm SHA256).Hash
        if ($realHashAfter -ne $realHashBefore) { Fail("用户真实 settings.json 被触碰（hash 变化）——隔离失效") } else { Pass("用户真实 settings.json 未被触碰") }
    } else { Pass("用户真实 settings.json 不存在（本就未触碰）") }

    # ---- 6. 强杀回收断言（缺陷2 回归） ----
    Write-Host "[5/6] 强杀回收断言（taskkill /F 壳 → node ≤5s 退出）…"
    Start-Sleep -Seconds 1
    $nodeChildren = @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$shellPid" | Where-Object { $_.Name -eq "node.exe" })
    if ($nodeChildren.Count -eq 0) { Fail("未找到壳 spawn 的 node 子进程") }
    else {
        $nodePids = $nodeChildren | ForEach-Object { $_.ProcessId }
        Pass("node 子进程: $($nodePids -join ', ')（Job 绑定应已生效）")
        # taskkill /F = 任务管理器「结束进程」等价强杀；优雅路径（Window.Closed）不经过
        taskkill /F /PID $shellPid | Out-Null
        $deadline = [System.Diagnostics.Stopwatch]::StartNew()
        $allGone = $false
        while ($deadline.Elapsed.TotalSeconds -lt 5) {
            $alive = @($nodePids | Where-Object { Get-Process -Id $_ -ErrorAction SilentlyContinue })
            if ($alive.Count -eq 0) { $allGone = $true; break }
            Start-Sleep -Milliseconds 200
        }
        if ($allGone) { Pass("壳强杀后 node 子进程 ≤5s 全部回收（job 兜底生效，缺陷2 根治）") }
        else { Fail("壳强杀后 node 残留超过 5s: $(@($nodePids | Where-Object { Get-Process -Id $_ -ErrorAction SilentlyContinue }) -join ', ')") }
    }

    # ---- 8. 壳日志断言（负面） ----
    $logFile = Join-Path $IsoTmp "engine-gui-winui.log"
    if (Test-Path $logFile) {
        $bad = Select-String -Path $logFile -Pattern "绑定失败|spawn 失败|未在 20s 内就绪|失败 \(Win32 |GET /api/settings 失败|PUT /api/settings 失败" -SimpleMatch:$false
        if ($bad) { Fail("壳日志含失败类行：`n$($bad | ForEach-Object { $_.Line } | Select-Object -First 5)") }
        else { Pass("壳日志无失败类行（绑定失败/spawn 失败/未就绪/Win32 错误码全零命中）") }
    } else { Fail("隔离 TEMP 无壳日志 engine-gui-winui.log") }
}
finally {
    # 收尾：确保冒烟壳与 node 不残留（只按本脚本启动的 PID，绝不触碰用户实例）
    if ($shellPid -gt 0) {
        $stillAlive = Get-Process -Id $shellPid -ErrorAction SilentlyContinue
        if ($stillAlive) { taskkill /F /T /PID $shellPid 2>&1 | Out-Null }
        Get-CimInstance Win32_Process -Filter "ParentProcessId=$shellPid" -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -eq "node.exe" } | ForEach-Object { taskkill /F /PID $_.ProcessId 2>&1 | Out-Null }
    }
    if (-not $Keep) {
        Start-Sleep -Milliseconds 500
        Remove-Item -Recurse -Force $WorkDir -ErrorAction SilentlyContinue
        Write-Host "[6/6] 清理完成（-Keep 可保留排障）"
    } else {
        Write-Host "[6/6] 保留工作目录（-Keep）: $WorkDir"
    }
}

Write-Host ""
if ($failures.Count -gt 0) {
    Write-Host "冒烟失败（$($failures.Count) 项）："
    $failures | ForEach-Object { Write-Host "  - $_" }
    exit 1
}
Write-Host "冒烟通过：隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言 全部成立。"
exit 0
