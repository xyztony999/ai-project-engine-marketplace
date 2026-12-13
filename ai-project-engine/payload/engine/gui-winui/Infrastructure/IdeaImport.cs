// 想法文件校验与字段建议（第五期，14-design-p5.md §4.6 / §4.7 纯逻辑平移清单）：
// ideaImport.mjs 的 validateFile / toKebab / firstHeading / suggestFromImport 逐函数平移。
// 静态纯函数，只依赖串表取串（错误短句与 Vue 同源：gui.wiz.file* 三键 → AddWiz.File*）。
// 平移要点（14-design-p5.md §4.6/§4.7）：
//   · NAME_RE 全工程只此一份（与两个向导、服务端校验同规 ^[a-z][a-z0-9-]{1,31}$）；
//   · 「为空」判定与 JS trim() 同集：.NET 的 string.Trim() 不去 BOM 字符 \uFEFF，而 JS 去——
//     空白集显式补 \uFEFF（只有 BOM 的文件应当判为空；bom-only 回归面）；
//   · FileTooLarge 的 {n1}：字节数 ÷1024÷1024 保留一位小数、四舍五入远离零（JS toFixed(1) 行为，
//     .NET 缺省 ToEven 会差 0.1——显式 MidpointRounding.AwayFromZero）；
//   · toKebab / firstHeading 对 null 输入返回空串，不抛（idea-import.test.js:46-47、:58 同语义）。
namespace EngineGuiWinUI;

using System.Globalization;
using System.Text.RegularExpressions;

public static partial class IdeaImport
{
    /// <summary>文件选择对话框的扩展名过滤（ideaImport.mjs:6 的 IMPORT_ACCEPT 同值）。</summary>
    public const string ImportAccept = ".md,.markdown,.txt";

    /// <summary>1MB 上限（D-WI-1）：超长文档给直白报错而非静默截断。</summary>
    public const long MaxImportBytes = 1024 * 1024;

    /// <summary>kebab-case 项目/栈名规约——与 StackWizardViewModel / IncubateWizardViewModel、
    /// 服务端 lib/stack-scaffold.js / lib/scaffold.js 五处同规，全工程只此一份 Regex。</summary>
    public static readonly Regex NameRe = new("^[a-z][a-z0-9-]{1,31}$", RegexOptions.Compiled);

    private static readonly Regex ExtRe = new(@"\.(md|markdown|txt)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex HeadingRe = new(@"^\s*#{1,6}\s+(.+?)\s*$", RegexOptions.Compiled);
    private static readonly Regex NonKebabRe = new("[^a-z0-9]+", RegexOptions.Compiled);

    /// <summary>校验待导入文件（文件名 + 字节数 + 已读文本）。顺序与 JS 一致不能换（ideaImport.mjs:17-28）：
    /// 扩展名 → 体积 → 空内容。Message 是取好串的直白报错（JS t() 同语义）。</summary>
    public static (bool Ok, string Message) ValidateFile(string fileName, long byteSize, string? text)
    {
        if (!ExtRe.IsMatch(fileName ?? ""))
            return (false, S("AddWiz.FileTypeUnsupported"));
        if (byteSize > MaxImportBytes)
            return (false, S("AddWiz.FileTooLarge", ToFixed1(byteSize / 1024d / 1024d)));
        if (JsTrim(text).Length == 0)
            return (false, S("AddWiz.FileEmpty"));
        return (true, "");
    }

    /// <summary>kebab 归一（ideaImport.mjs:34-41）：裁剪 → 小写 → 非 [a-z0-9] 连续段换成 - → 去首尾 -
    /// → 截 32 字符 → 再去尾部 - → 过 NameRe 才返回，否则空串（绝不产生无效项目名建议）。</summary>
    public static string ToKebab(string? raw)
    {
        var s = NonKebabRe.Replace(JsTrim(raw).ToLowerInvariant(), "-").Trim('-');
        if (s.Length > 32) s = s[..32];
        s = s.TrimEnd('-');
        return NameRe.IsMatch(s) ? s : "";
    }

    /// <summary>首个 Markdown 标题行文本（去 # 与空白；先去文本开头的 \uFEFF；按 \r?\n 行切再逐行匹配，
    /// 不用多行模式——14-design-p5.md §4.7）。无标题返回空串。</summary>
    public static string FirstHeading(string? text)
    {
        var body = text ?? "";
        if (body.Length > 0 && body[0] == '\uFEFF') body = body[1..];
        foreach (var line in body.Split("\n"))
        {
            var m = HeadingRe.Match(line.TrimEnd('\r'));
            if (m.Success) return m.Groups[1].Value;
        }
        return "";
    }

    /// <summary>导入建议（ideaImport.mjs:60-65）：name = 标题转 kebab 优先，文件名（去扩展名）转 kebab 兜底，
    /// 都推导不出合法名 null；title = 首行标题原文，没有 null（不用文件名当显示名——kebab 串不人类可读）。
    /// 注意标题转不出合法名时显示名仍取标题原文、项目名落回文件名（idea-import.test.js:67-71）。</summary>
    public static (string? Name, string? Title) SuggestFromImport(string? fileName, string? text)
    {
        var heading = FirstHeading(text);
        var baseName = ExtRe.Replace(fileName ?? "", "");
        var name = ToKebab(heading);
        if (name.Length == 0) name = ToKebab(baseName);
        return (name.Length > 0 ? name : null, heading.Length > 0 ? heading : null);
    }

    /// <summary>JS String.prototype.trim() 的同集裁剪：.NET 的 IsWhiteSpace 集合 + \uFEFF
    /// （ECMAScript 把 ZWNBSP 归 WhiteSpace；.NET 不归——BOM-only 文件因此要判为空）。</summary>
    public static string JsTrim(string? s)
    {
        var v = (s ?? "").Trim();
        return v.Trim('\uFEFF');
    }

    // toFixed(1) 的对应物：保留一位小数、四舍五入远离零（ AwayFromZero），不变文化（小数点恒 .）
    private static string ToFixed1(double v) =>
        Math.Round(v, 1, MidpointRounding.AwayFromZero).ToString("F1", CultureInfo.InvariantCulture);

    private static string S(string key, params object?[] args)
    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)
            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
