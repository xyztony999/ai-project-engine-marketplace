// 本地化时间（第二期跨期复用件，D-WN-16 / 11-design-p2.md §4.8）：历史分区的行首时间。
// timefmt.mjs:17-27 的对应物——存储是 UTC ISO（lib/history.js 落盘带 Z），显示为「本地时区 + 界面语言短格式」。
// 防御回退同 Vue：空值 → 空串；解析不了 → 原串（格式化是展示关切，绝不因显示层抛错）。
//
// 格式串按两种界面语言各钉一条，与 JS `Intl.DateTimeFormat(locale, {dateStyle:'short', timeStyle:'short'})`
// 的输出逐字对齐（设计轮实测样本：zh-CN「2026/12/11 02:25」、en「12/11/26, 2:25 AM」，11-design-p2.md §10.2）：
//   · zh-CN → yyyy/M/d HH:mm（中间一个空格）
//   · en    → M/d/yy, h:mm tt（逗号 + 空格）
// 不用 .NET 文化数据自带的短日期短时间：同一时刻 zh-CN 一致，但 en-US 的短日期是四位年份、没有逗号
// （「12/11/2026 2:25 AM」），与 JS 的输出不同。冒烟驱动按同一对格式串自算期望值。
//
// 取本地时间一律 DateTimeOffset.ToLocalTime()——不要直接截 UTC 串（Vue 修过的 8 小时偏差，
// HistorySection.vue:37 注释）。
namespace EngineGuiWinUI;

using System.Globalization;

internal static class LocalTime
{
    private const string ZhFormat = "yyyy/M/d HH:mm";
    private const string EnFormat = "M/d/yy, h:mm tt";

    /// <summary>UTC ISO 串 → 本地时区 + 当前界面语言的短格式。</summary>
    public static string Format(string? iso)
    {
        if (string.IsNullOrEmpty(iso)) return "";
        try
        {
            // 不变文化解析：只认 ISO 8601 形态，不受系统区域设置影响；缺时区偏移的串按本地时间（与 JS Date 同）
            if (!DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var utc))
                return iso;
            var local = utc.ToLocalTime();
            var lang = LocalizationService.Normalize(LocalizationService.CurrentLang);
            return local.ToString(lang == "zh-CN" ? ZhFormat : EnFormat, CultureInfo.InvariantCulture);
        }
        catch (Exception e)
        {
            ServerHost.Log($"时间格式化失败（原串显示）: [{e.GetType().Name}] {e.Message} @ {iso}");
            return iso;
        }
    }
}
