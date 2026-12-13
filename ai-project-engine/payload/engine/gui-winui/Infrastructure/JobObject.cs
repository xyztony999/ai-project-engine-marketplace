// Win32 Job Object（KILL_ON_JOB_CLOSE）——强杀回收根治（D-WN-3.3，缺陷2）。
//
// 结构体按官方 winnt.h JOBOBJECT_EXTENDED_LIMIT_INFORMATION 布局重写（Gate 1 WARN 修订已并入）：
//   JOBOBJECT_BASIC_LIMIT_INFORMATION 在前（含 LimitFlags），
//   IO_COUNTERS 第二，
//   四个 SIZE_T（ProcessMemoryLimit/JobMemoryLimit/PeakProcessMemoryUsed/PeakJobMemoryUsed）。
//   官方结构【没有】UELimitFlags 成员——上轮壳的错误布局（IoInfo 排前 + IoCounters 误用 + UIntPtr
//   UELimitFlags 幻影成员）marshal 232 字节 ≠ 内核唯一接受的 144 字节 → SetInformationJobObject
//   必败（GLE=24 ERROR_BAD_LENGTH）→ 子进程从未入任何 job → 强杀壳后 node 残留。
//   修正布局自然对齐 marshal=144（x64，gate1 本机实测内核唯一接受值，QueryInformationJobObject
//   returnLength=144 端到端复证）。
//
// 绑定改用 Process.Handle（CreateProcess 返回的全权限句柄）替代 OpenProcess-by-PID（消除句柄权限面失败源）；
// 失败路径记录 Marshal.GetLastWin32Error 数字进日志（冒烟可断言、真机可诊断）。
// job 句柄刻意不关闭：KILL_ON_JOB_CLOSE 随句柄终结触发——壳进程无论以何种方式退出（含强杀/崩溃），
// 内核自动终结 job 内子进程；优雅路径（Window.Closed → Kill(entireProcessTree)）保留为第一保险。
namespace EngineGuiWinUI;

using System.Diagnostics;
using System.Runtime.InteropServices;

internal static class JobObject
{
    private const int JobObjectExtendedLimitInformationClass = 9; // JobObjectExtendedLimitInformation
    private const uint JobObjectLimitKillOnJobClose = 0x0000_2000;

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount;
        public ulong ReadTransferCount, WriteTransferCount, OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimitInformation
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimitInformation
    {
        public BasicLimitInformation BasicLimitInformation; // winnt.h：基本限止在前
        public IoCounters IoInfo;                           // 第二
        public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed; // 四 SIZE_T
        // 无 UELimitFlags 成员（官方结构没有；多写一个 uint 即 152 字节被内核拒——gate1 WARN 修订）
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateJobObjectW(IntPtr lpJobAttributes, string? lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(IntPtr hJob, int infoClass, ref ExtendedLimitInformation lpInfo, int cbSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    /// <summary>把子进程绑入 KILL_ON_JOB_CLOSE job。成功后 job 句柄刻意不关（兜强杀/崩溃路径）。</summary>
    public static bool AssignKillOnClose(Process child)
    {
        var job = CreateJobObjectW(IntPtr.Zero, null);
        if (job == IntPtr.Zero)
        {
            LogWin32("CreateJobObjectW");
            return false;
        }
        var info = new ExtendedLimitInformation();
        info.BasicLimitInformation.LimitFlags = JobObjectLimitKillOnJobClose;
        if (!SetInformationJobObject(job, JobObjectExtendedLimitInformationClass, ref info, Marshal.SizeOf<ExtendedLimitInformation>()))
        {
            LogWin32("SetInformationJobObject");
            CloseHandle(job);
            return false;
        }
        if (!AssignProcessToJobObject(job, child.Handle)) // 全权限句柄（CreateProcess 返回），不经 OpenProcess
        {
            LogWin32("AssignProcessToJobObject");
            CloseHandle(job);
            return false;
        }
        return true; // job 句柄保留至壳进程退出（KILL_ON_JOB_CLOSE 兜底）
    }

    private static void LogWin32(string api) =>
        ServerHost.Log($"Job Object {api} 失败 (Win32 {Marshal.GetLastWin32Error()})");
}
