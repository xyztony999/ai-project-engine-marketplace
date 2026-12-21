// server 子进程生命周期（D-WN-3，语义平移历轮：探活→复用｜spawn→轮询≤20s；server.js 零变更）：
//   端口探活 → 占用复用｜spawn node gui/server.js --port <p>（CREATE_NO_WINDOW）→ 150ms 轮询 ≤20s；
//   收尸双保险：优雅 Kill（MainWindow.Closed 调 Shutdown）+ Job Object KILL_ON_JOB_CLOSE 兜强杀崩溃
//   （Infrastructure/JobObject.cs，144B 结构体修正版）。
// 启动失败分因（engine-gui-update-check D-UC-10）：返回 ServerStartResult（BootFailure.cs）——
//   server.js 缺失=EngineRootMissing（发布目录外直接跑 bin exe 之类）；node spawn 抛异常=NodeFailed；
//   20s 端口未就绪=PortTimeout；成功/端口复用=Started。
// 端口参数化（D-WN-3.2）：Program.Main 经 LaunchOptions 解析 --port 注入（缺省 47730），冒烟隔离用。
namespace EngineGuiWinUI;

using System.Diagnostics;

internal static class ServerHost
{
    public const string Host = "127.0.0.1";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(20);

    public static int Port { get; private set; } = LaunchOptions.DefaultPort;
    public static Process? Child { get; private set; }

    public static void Configure(int port) => Port = port;

    // 诊断日志（对齐历轮：%TEMP%/engine-gui-winui.log；隔离冒烟经 TEMP 环境注入自然落隔离目录）
    public static void Log(string msg)
    {
        try
        {
            var f = Path.Combine(Path.GetTempPath(), "engine-gui-winui.log");
            File.AppendAllText(f, $"[{DateTimeOffset.Now.ToUnixTimeSeconds()}] {msg}{Environment.NewLine}");
        }
        catch { /* 日志失败不阻断 */ }
    }

    public static bool IsPortInUse()
    {
        try
        {
            using var c = new System.Net.Sockets.TcpClient();
            var task = c.ConnectAsync(Host, Port);
            if (!task.Wait(TimeSpan.FromMilliseconds(400))) return false;
            return c.Connected;
        }
        catch { return false; }
    }

    // 端口占用 → 复用既有实例；未占用 → spawn + 等待就绪。返回非 Started 即壳侧错误态（按原因分流文案）。
    public static async Task<ServerStartResult> EnsureServerAsync(CancellationToken ct)
    {
        if (IsPortInUse())
        {
            Log($"端口 {Host}:{Port} 已被占用 → 复用既有 server 实例");
            return ServerStartResult.Started;
        }

        // exe 相对定位：engine-root/engine/gui/server.js（engine-root=引擎根镜像 + engine=模块目录，
        // 使 gui/lib 三级上溯=engine-root 命中 engine-manifest.json，gui→cli 相对 require 与 DC_DIR 同仓库）
        var serverJs = Path.Combine(AppContext.BaseDirectory, "engine-root", "engine", "gui", "server.js");
        if (!File.Exists(serverJs))
        {
            Log($"server.js 缺失: {serverJs}（发布闭包损坏，或直接运行了构建输出目录？）");
            return ServerStartResult.EngineRootMissing;
        }

        var psi = new ProcessStartInfo
        {
            FileName = "node",
            Arguments = $"\"{serverJs}\" --port {Port}",
            UseShellExecute = false,
            CreateNoWindow = true, // CREATE_NO_WINDOW 0x08000000
            WorkingDirectory = Path.GetDirectoryName(serverJs)!,
        };
        try
        {
            Child = Process.Start(psi);
        }
        catch (Exception e)
        {
            Log($"server spawn 失败: {e.Message}（PATH 中无 node.exe？）");
            Child = null;
            return ServerStartResult.NodeFailed;
        }
        Log($"server 已 spawn: node {serverJs} --port {Port} (pid {Child!.Id})");

        if (!JobObject.AssignKillOnClose(Child))
        {
            Log("Job Object 绑定失败——强杀父进程时子进程可能残留（优雅关闭不受影响）");
        }

        return await WaitPortAsync(ct);
    }

    private static async Task<ServerStartResult> WaitPortAsync(CancellationToken ct)
    {
        var start = DateTimeOffset.UtcNow;
        while (DateTimeOffset.UtcNow - start < WaitTimeout)
        {
            ct.ThrowIfCancellationRequested();
            if (IsPortInUse()) return ServerStartResult.Started;
            await Task.Delay(150, ct);
        }
        Log("server 未在 20s 内就绪（node 未安装或启动失败）——窗口将显示错误态");
        return ServerStartResult.PortTimeout;
    }

    // 优雅收尸（MainWindow.Closed）：杀子进程（含进程树）。Job Object 另兜崩溃/强杀路径（D-WN-3.3）。
    public static void Shutdown()
    {
        var c = Child;
        Child = null;
        if (c == null) return;
        try
        {
            if (!c.HasExited) c.Kill(entireProcessTree: true);
            Log("server 子进程已终止");
        }
        catch (Exception e)
        {
            Log($"server 终止失败（Job Object 兜底）: {e.Message}");
        }
    }
}
