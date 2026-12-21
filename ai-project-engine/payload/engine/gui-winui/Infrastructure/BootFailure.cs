// 启动失败原因与文案键映射（engine-gui-update-check 00-decisions D-UC-9 / D-UC-10）：纯 C#，无 WinUI 依赖；
// 主项目与冒烟驱动（链接编译）共用。缺 engine-root 用独立文案键；缺 node / 端口超时沿用原 Shell.BootFailed。
namespace EngineGuiWinUI;

/// <summary>ServerHost.EnsureServerAsync 的结果（端口复用或 node 就绪=Started）。</summary>
public enum ServerStartResult
{
    Started,
    EngineRootMissing,
    NodeFailed,
    PortTimeout,
}

public static class BootFailure
{
    /// <summary>缺 engine-root 的文案键（提示用发布目录 / 安装包，不要直接运行构建输出 exe）。</summary>
    public const string NoEngineKey = "Shell.BootFailedNoEngine";

    /// <summary>缺 node / 端口超时的文案键（原 Shell.BootFailed，Node.js v18+ 提示）。</summary>
    public const string NodeKey = "Shell.BootFailed";

    /// <summary>启动结果 → 界面文案键；Started 返回空串（调用方不该取）。</summary>
    public static string KeyFor(ServerStartResult result) => result switch
    {
        ServerStartResult.EngineRootMissing => NoEngineKey,
        ServerStartResult.NodeFailed => NodeKey,
        ServerStartResult.PortTimeout => NodeKey,
        _ => "",
    };
}
