// 壳进程原生调试输出采集（dev-only 诊断，驱动参数 --dbgout <文件>）：WinUI 的布局环追踪
// （DebugSettings.LayoutCycleTracing，App.xaml.cs 开在 High）只写原生调试输出与崩溃转储，托管侧的
// UnhandledException 拿不到明细。本类以调试器身份拉起壳进程（DEBUG_ONLY_THIS_PROCESS：只接管壳自己，
// 它起的 node 不入调试），泵调试事件，把 OutputDebugString 文本逐行落文件。
// 其余调试事件一律放行：异常原样交还进程自己的处理（DBG_EXCEPTION_NOT_HANDLED），壳进程的行为与不被调试时一致。
// 注意：调试器进程退出会连带结束被调试进程——驱动收尾本来就按 PID 强杀壳，不新增任何退出路径。
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

internal static class ShellDebugger
{
    private const uint DEBUG_ONLY_THIS_PROCESS = 0x00000002;
    private const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
    private const uint DBG_CONTINUE = 0x00010002;
    private const uint DBG_EXCEPTION_NOT_HANDLED = 0x80010001;
    private const int EXCEPTION_DEBUG_EVENT = 1;
    private const int EXIT_PROCESS_DEBUG_EVENT = 5;
    private const int OUTPUT_DEBUG_STRING_EVENT = 8;
    private const uint INFINITE = 0xFFFFFFFF;

    /// <summary>把每个调试事件的种类也落文件（排查采集工具自身用；环境变量 SMOKEUI_DBG_EVENTS=1 打开）。</summary>
    internal static bool EventTrace { get; } = Environment.GetEnvironmentVariable("SMOKEUI_DBG_EVENTS") == "1";

    /// <summary>以调试器身份拉起壳进程并开始采集；返回的 Process 供驱动按 PID 收尾与探活（用法同 Process.Start）。
    /// env 的 null 值 = 从壳进程环境里摘掉该变量。
    /// 创建与等待必须在同一条线程（Windows 只让创建被调试进程的线程等它的调试事件）——所以整件事都在泵线程上做，
    /// 这里只等「进程已创建」这个结果。</summary>
    public static Process Start(string exe, string args, IDictionary<string, string?> env, string outFile)
    {
        var created = new ManualResetEventSlim(false);
        Process? shell = null;
        Exception? error = null;
        new Thread(() =>
        {
            IntPtr hProcess = IntPtr.Zero;
            var pid = 0;
            try
            {
                (hProcess, pid) = CreateDebuggee(exe, args, env);
                shell = Process.GetProcessById(pid);
            }
            catch (Exception e)
            {
                error = e;
            }
            finally
            {
                created.Set();
            }
            if (hProcess != IntPtr.Zero) Pump(hProcess, pid, outFile); // 创建成功后留在这条线程泵事件，直到壳进程退出
        })
        { IsBackground = true, Name = "ShellDebugPump" }.Start();
        created.Wait();
        if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
        return shell!;
    }

    private static (IntPtr hProcess, int pid) CreateDebuggee(string exe, string args, IDictionary<string, string?> env)
    {
        var envBlock = BuildEnvBlock(env);
        var si = new STARTUPINFO { cb = Marshal.SizeOf<STARTUPINFO>() };
        // SMOKEUI_SHELL_STARTPOS="x,y"（物理像素）：壳窗口从第一帧起出生在这个位置——出生点所在的屏决定窗口的首个 DPI，
        // 之后被挪到屏外时沿用该 DPI。布局环复现用：系统缩放 125% 的会话里也能拿到「从启动起就在 150% 下排版」的壳
        //（等壳出来再挪过去会先按 125% 排一版，块高按设备像素取整，两版不是同一篇文档的几何）
        if (Environment.GetEnvironmentVariable("SMOKEUI_SHELL_STARTPOS") is { Length: > 0 } pos
            && pos.Split(',') is [var px, var py] && int.TryParse(px, out var sx) && int.TryParse(py, out var sy))
        {
            si.dwX = sx; si.dwY = sy; si.dwFlags |= 0x00000004; // STARTF_USEPOSITION
        }
        try
        {
            if (!CreateProcessW(exe, new StringBuilder($"\"{exe}\" {args}"), IntPtr.Zero, IntPtr.Zero, false,
                    DEBUG_ONLY_THIS_PROCESS | CREATE_UNICODE_ENVIRONMENT, envBlock, null, ref si, out var pi))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "以调试器身份拉起壳进程失败");
            CloseHandle(pi.hThread); // 泵线程不持有线程句柄；进程句柄随泵线程结束关闭
            return (pi.hProcess, pi.dwProcessId);
        }
        finally
        {
            Marshal.FreeHGlobal(envBlock); // CreateProcess 返回后环境块已被复制，可释放
        }
    }

    private static void Pump(IntPtr hProcess, int pid, string outFile)
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); // ANSI 调试串按系统代码页解码
            var ansi = Encoding.GetEncoding(0);
            if (EventTrace) File.AppendAllText(outFile, $"{DateTime.Now:HH:mm:ss.fff} [{pid}] 调试事件泵就位{Environment.NewLine}", Encoding.UTF8);
            while (true)
            {
                if (!WaitForDebugEvent(out var ev, INFINITE))
                {
                    File.AppendAllText(outFile, $"{DateTime.Now:HH:mm:ss.fff} [{pid}] WaitForDebugEvent 返回 false（Win32 错误 {Marshal.GetLastWin32Error()}）{Environment.NewLine}", Encoding.UTF8);
                    break;
                }
                var status = DBG_CONTINUE;
                var exited = false;
                switch (ev.dwDebugEventCode)
                {
                    case OUTPUT_DEBUG_STRING_EVENT:
                        var bytes = ev.u.nDebugStringLength * (ev.u.fUnicode != 0 ? 2 : 1);
                        if (bytes > 0 && bytes <= 1 << 20)
                        {
                            var buf = new byte[bytes];
                            if (ReadProcessMemory(hProcess, ev.u.lpDebugStringData, buf, (IntPtr)buf.Length, out var read) && read.ToInt32() > 0)
                            {
                                var text = (ev.u.fUnicode != 0 ? Encoding.Unicode : ansi).GetString(buf, 0, read.ToInt32()).TrimEnd('\0', '\r', '\n');
                                if (text.Length > 0)
                                    File.AppendAllText(outFile, $"{DateTime.Now:HH:mm:ss.fff} [{ev.dwProcessId}] {text}{Environment.NewLine}", Encoding.UTF8);
                            }
                        }
                        break;
                    case EXCEPTION_DEBUG_EVENT:
                        status = DBG_EXCEPTION_NOT_HANDLED;
                        break;
                    case EXIT_PROCESS_DEBUG_EVENT:
                        exited = true;
                        break;
                }
                ContinueDebugEvent(ev.dwProcessId, ev.dwThreadId, status);
                if (EventTrace) File.AppendAllText(outFile, $"{DateTime.Now:HH:mm:ss.fff} [{pid}] 事件 {ev.dwDebugEventCode}（线程 {ev.dwThreadId}）{Environment.NewLine}", Encoding.UTF8);
                if (exited)
                {
                    GetExitCodeProcess(hProcess, out var code);
                    File.AppendAllText(outFile, $"{DateTime.Now:HH:mm:ss.fff} [{pid}] 壳进程退出 exit=0x{code:X8}{Environment.NewLine}", Encoding.UTF8);
                    break;
                }
            }
        }
        catch (Exception e)
        {
            try { File.AppendAllText(outFile, $"调试事件泵异常: {e.Message}{Environment.NewLine}", Encoding.UTF8); } catch { /* 采集失败不得影响驱动 */ }
        }
        finally
        {
            CloseHandle(hProcess);
        }
    }
    // 环境块：当前环境叠加覆写，键名不区分大小写排序（CreateProcess 的要求），键=值\0 … \0\0
    private static IntPtr BuildEnvBlock(IDictionary<string, string?> overrides)
    {
        var map = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
            map[(string)e.Key] = (string?)e.Value ?? "";
        foreach (var kv in overrides)
        {
            if (kv.Value == null) map.Remove(kv.Key);
            else map[kv.Key] = kv.Value;
        }
        var sb = new StringBuilder();
        foreach (var kv in map) sb.Append(kv.Key).Append('=').Append(kv.Value).Append('\0');
        sb.Append('\0');
        return Marshal.StringToHGlobalUni(sb.ToString());
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct STARTUPINFO
    {
        public int cb;
        public string? lpReserved, lpDesktop, lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_INFORMATION
    {
        public IntPtr hProcess, hThread;
        public int dwProcessId, dwThreadId;
    }

    // DEBUG_EVENT：事件码 / 进程 / 线程 + 联合体（x64 最大成员 = EXCEPTION_DEBUG_INFO 160 字节，整体 176 字节）
    [StructLayout(LayoutKind.Sequential)]
    private struct DEBUG_EVENT
    {
        public int dwDebugEventCode, dwProcessId, dwThreadId;
        public DEBUG_EVENT_UNION u;
    }

    [StructLayout(LayoutKind.Explicit, Size = 160)]
    private struct DEBUG_EVENT_UNION
    {
        [FieldOffset(0)] public IntPtr lpDebugStringData;   // OUTPUT_DEBUG_STRING_INFO
        [FieldOffset(8)] public ushort fUnicode;
        [FieldOffset(10)] public ushort nDebugStringLength;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcessW(string lpApplicationName, StringBuilder lpCommandLine, IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes, bool bInheritHandles, uint dwCreationFlags, IntPtr lpEnvironment, string? lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo, out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WaitForDebugEvent(out DEBUG_EVENT lpDebugEvent, uint dwMilliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ContinueDebugEvent(int dwProcessId, int dwThreadId, uint dwContinueStatus);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, [Out] byte[] lpBuffer, IntPtr nSize, out IntPtr lpNumberOfBytesRead);

    [DllImport("kernel32.dll")]
    private static extern bool GetExitCodeProcess(IntPtr hProcess, out uint lpExitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);
}
