// 本地化服务（D-WN-5 实施期机制替换，语义等价，如实记录）：
//   设计句=MRT Core resw + 显式 ResourceContext（QualifierValues["Language"]）。实施期 smoke-ui 实证：
//   本机 makepri（buildtools 10.0.26100.3916/.4654/.7705 与 Windows Kits 10.0.26100.0 四份逐一验证）
//   的 RESW/RESJSON indexer（mrmsupport.dll 承载）对任何合法输入一律产出 0 资源（RESFILES/PRI/EMBED 正常）
//   ——resw 路线在本机工具链不可达（最小复现与证据链见 02-impl-pages.md §5）。
//   替换机制=进程内 JSON 串表（Strings/{zh-CN,en-US}/Resources.json，EmbeddedResource 随程序集分发，
//   不依赖 makepri/PRI）；键与取值语义与 resw 完全一致，语言切换仍走显式 SetLanguage（本就绕开
//   #1687 PrimaryLanguageOverride），键集严格相等校验脚本随迁（tools/check-res-keys.mjs）。
// 语言键沿用服务端 settings.lang 三值（auto|zh-CN|en，server.js engine.js:37 实读）：
//   auto = 系统显示语言归一（zh*→zh-CN、其余→en-US，对齐 cli i18n normalizeLang 语义）；
//   en   = en-US（JSON 目录标签）。
// 代码侧字符串全经 GetString 取值（D-WN-5.2）；语言切换后外壳经 Frame 重新 Navigate 当前页刷新文案面。
namespace EngineGuiWinUI;

using System.Reflection;
using System.Text.Json;
using Windows.System.UserProfile;

internal static class LocalizationService
{
    private static readonly Dictionary<string, Dictionary<string, string>> Tables = new();
    private static readonly object Gate = new();

    /// <summary>服务端语言键：auto | zh-CN | en（settings.lang 同键，双客户端共用事实源）。</summary>
    public static string CurrentLang { get; private set; } = "auto";

    /// <summary>语言切换事件（外壳重建当前页与 chrome 文案）。</summary>
    public static event EventHandler? LanguageChanged;

    static LocalizationService()
    {
        foreach (var lang in new[] { "zh-CN", "en-US" })
        {
            try
            {
                var asm = typeof(LocalizationService).Assembly;
                // EmbeddedResource 默认逻辑名：EngineGuiWinUI.Strings.zh_CN.Resources.json（目录段 'zh-CN'
                // 的连字符在逻辑名中被替换为下划线——本机 GetManifestResourceNames 实证）
                var probe = $"Strings.{lang.Replace('-', '_')}.Resources.json";
                var name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(probe, StringComparison.Ordinal));
                if (name == null) continue;
                using var s = asm.GetManifestResourceStream(name);
                if (s == null) continue;
                var table = JsonSerializer.Deserialize<Dictionary<string, string>>(s) ?? new Dictionary<string, string>();
                Tables[lang] = table;
            }
            catch
            {
                Tables[lang] = new Dictionary<string, string>(); // 资源缺失→回退键名（界面上直接可观测）
            }
        }
    }

    /// <summary>按服务端语言键切换。重复设同值不重入。</summary>
    public static void SetLanguage(string lang)
    {
        lock (Gate)
        {
            if (lang == CurrentLang && Tables.Count > 0) return;
            CurrentLang = lang;
        }
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>语言键 → 串表目录标签；auto=系统显示语言归一（zh*→zh-CN、其余→en-US）。</summary>
    public static string Normalize(string lang)
    {
        if (lang == "zh-CN") return "zh-CN";
        if (lang == "en") return "en-US";
        var sys = "en-US";
        try { sys = GlobalizationPreferences.Languages.FirstOrDefault() ?? "en-US"; }
        catch { /* 受限环境回退 en-US */ }
        return sys.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en-US";
    }

    /// <summary>当前语言下取串；缺键回退键名本身（缺键在界面上直接可观测，键集校验脚本另护航）。
    /// 任何异常（含 WinRT 环境受限时的失败）不外抛——骨架期口径恢复：取串失败不阻断业务链。</summary>
    public static string GetString(string key)
    {
        try { return GetStringIn(Normalize(CurrentLang), key); }
        catch { return key; }
    }

    /// <summary>指定语言标签取串（语言无关场景用，如 SingleInstance 双语言窗口标题候选）。</summary>
    public static string GetStringIn(string tableLang, string key)
    {
        lock (Gate)
        {
            if (Tables.TryGetValue(tableLang, out var t) && t.TryGetValue(key, out var v)) return v;
            // 指定语言缺表/缺键 → zh-CN 兜底 → 键名
            if (tableLang != "zh-CN" && Tables.TryGetValue("zh-CN", out var z) && z.TryGetValue(key, out var zv)) return zv;
            return key;
        }
    }
}
