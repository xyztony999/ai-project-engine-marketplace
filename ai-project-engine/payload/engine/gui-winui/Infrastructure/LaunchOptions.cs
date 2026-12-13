// 启动参数（D-WN-3.4 冒烟隔离）：--port <n> 与 --mutex-name <name>。
// 缺省值=用户日常形态（47730 + Global\engine-gui-winui）；smoke.ps1 以独立端口与 Mutex 名启动隔离实例，
// 与用户正跑实例（47730/Global\engine-gui-winui）完全正交——端口不同不会探活复用其服务、Mutex 不同不触发聚焦退出。
namespace EngineGuiWinUI;

internal sealed record LaunchOptions(int Port, string MutexName)
{
    public const int DefaultPort = 47730;
    public const string DefaultMutexName = @"Global\engine-gui-winui";

    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        var port = DefaultPort;
        var mutex = DefaultMutexName;
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (args[i] == "--port" && int.TryParse(args[i + 1], out var p) && p is > 0 and < 65536)
                port = p;
            else if (args[i] == "--mutex-name" && !string.IsNullOrWhiteSpace(args[i + 1]))
                mutex = args[i + 1];
        }
        return new LaunchOptions(port, mutex);
    }
}
