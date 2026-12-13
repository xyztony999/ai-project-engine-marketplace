// 错误短句怎么呈现（第二期，11-design-p2.md §3.5 / D-WN-15.9 / D-WN-15.10）：详情页壳、四个分区、报告面板共用。
//   · 服务端拒绝（EngineApiException，Local=false）→ Message 是服务端按当前语言给的短句：原样显示、不翻译、不截断；
//   · 引擎不可用（服务端拒绝且 StatusCode == 503）→ 状态面板文本 = PageList.EngineDown，副文本 = 服务端短句
//     （沿列表页口径，ProjectListViewModel.cs）；
//   · 其它异常（本机服务无响应 / 超时 / 载荷契约异常）→ 原始异常（类型、消息、栈首帧）写 ServerHost.Log，
//     界面给 Common.RequestFailed——不得静默，也不让英文堆栈消息直达界面。
//     载荷契约异常在 EngineApi.Deserialize 里已转成 EngineApiException（Local=true），据 Local 分流。
// 第一期的教训：catch (Exception) 只把异常消息赋给界面、不记日志，失败无任何痕迹（02-impl-pages.md §10.1）。
namespace EngineGuiWinUI;

internal static class FailureText
{
    /// <summary>嵌进上下文键的短句（如 Ops.KindFailed 的 {n2}、Activate.FailedToast 的 {n1}）。</summary>
    public static string Short(Exception e, string where) =>
        e is EngineApiException { Local: false } ae ? Rejected(ae, where) : Unexpected(e, where);

    /// <summary>状态面板用的 (文本, 副文本)：引擎不可用给「引擎不可用」+ 服务端短句；其它服务端拒绝给短句本身；
    /// 非服务端错误给 Common.RequestFailed（原始信息已进日志）。</summary>
    public static (string Text, string Sub) Panel(Exception e, string where) =>
        e switch
        {
            EngineApiException { Local: false, StatusCode: 503 } down => (S("PageList.EngineDown"), Rejected(down, where)),
            EngineApiException { Local: false } ae => (Rejected(ae, where), ""),
            _ => (Unexpected(e, where), ""),
        };

    /// <summary>非服务端异常的统一留痕：类型全名 + 消息 + 栈首帧（空 Message 的异常也能定位来源）。
    /// 调用方自己决定界面怎么显示时用它（如对话框弹出失败、分区装配失败——只记日志不改界面）。</summary>
    public static void LogUnexpected(Exception e, string where)
    {
        var stack = string.Join(" <- ", (e.StackTrace ?? "").Split('\n').Take(3).Select(l => l.Trim()));
        var tag = e is EngineApiException { Local: true } ? "客户端契约/参数" : "异常"; // i18n-ignore: 诊断日志（不上屏）
        ServerHost.Log($"{where}（{tag}）: [{e.GetType().FullName}] {e.Message} @ {stack}");
    }

    /// <summary>是不是「引擎不可用」的 503（页面级分流用）。</summary>
    public static bool IsEngineDown(Exception e) => e is EngineApiException { Local: false, StatusCode: 503 };

    // 服务端短句：界面原样显示；日志留一行（状态码 + 短句）备查
    private static string Rejected(EngineApiException ae, string where)
    {
        ServerHost.Log($"{where}（服务端拒绝）: [{ae.StatusCode}] {ae.Message}");
        return ae.Message;
    }

    // 非服务端错误：原文进日志（LogUnexpected），界面给通用句
    private static string Unexpected(Exception e, string where)
    {
        LogUnexpected(e, where);
        return S("Common.RequestFailed");
    }

    private static string S(string key) => LocalizationService.GetString(key);
}
