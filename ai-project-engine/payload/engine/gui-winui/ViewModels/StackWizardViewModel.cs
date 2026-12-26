// 新建技术栈向导 VM（第五期，14-design-p5.md §4.3 / §4.7）：字段、校验、预览值与创建。
// 校验逐函数平移 StackWizardModal.vue:19-25：NAME_RE / ENV_RE；环境变量按 [,，\s]+ 切分（中文逗号也算
// 分隔符）、裁剪、去空；Step1Ok = NameOk && EnvOk；EffLayers 空则 ["backend"]。
// 界面（对话框两步、错误条、按钮态）在 StackWizardDialog——VM 只出数据与一个 CreateAsync。
namespace EngineGuiWinUI;
using System.Text.Json;
using System.Text.RegularExpressions;
public sealed class StackWizardViewModel{
    private static readonly Regex EnvRe = new("^[A-Z][A-Z0-9_]*$", RegexOptions.Compiled);
    public string Name {
 get;
 set;
 }
 = "";
    public string Title {
 get;
 set;
 }
 = "";
    public string EnvText {
 get;
 set;
 }
 = "";
    public bool LayerBackend {
 get;
 set;
 }
 = true;
  // backend 初始勾选（Vue layers ref(['backend'])）
        public bool LayerFrontend { get;
        set;
        }
    /// <summary>// <summary>栈名非空且合法（错误行只在「非空且不合法」时显示——Vue v-if="name && !nameOk"）。</summary>    
public bool NameOk => Name.Length > 0 && IdeaImport.NameRe.IsMatch(Name);
    /// <summary>环境变量全合法才过；空列表 = 合法（StackWizardModal.vue:23 every 语义——不填环境变量是    /
// 正常路径，照抄 every 空集为真。错误行的「列表非空才显示」在对话框 UpdateValidation 里另有    /
/// EnvList.Count &gt; 0 条件，不靠本属性承担——冒烟 F7 抓获：初版多塞了 Count &gt; 0，不填环境变量
    /// // Step1Ok 恒假、下一步点不动，设计 F7「不填环境变量」流程走不通（24-impl-p5.md §12 登记）。</summary>    
public bool EnvOk => EnvList.All(k => EnvRe.IsMatch(k));
    public bool Step1Ok => NameOk && EnvOk;
    /// <summary>环境变量列表：按 [,，\s]+ 切分、裁剪、去空（StackWizardModal.vue:22）。</summary>    
    public List<string> EnvList => Regex.Split(EnvText, "[,，\\s]+") // i18n-ignore: 数据解析（不上屏）
        .Select(s => s.Trim())
        .Where(s => s.Length > 0)
        .ToList();
/// <summary>生效分层：全不选默认 backend（StackWizardModal.vue:25）。</summary>    
public List<string> EffLayers    {
        get        {
            var layers = new List<string>();
            if (LayerBackend) layers.Add("backend");
            if (LayerFrontend) layers.Add("frontend");
            return layers.Count > 0 ? layers : new List<string> {
 "backend" }
;
        }
    }
    /// <summary>预览五行（StackWizardModal.vue:80-86 逐行）：键文本、值文本、值是否等宽。</summary>    
public IReadOnlyList<(string Key, string Value, bool Mono)> PreviewRows()    {
        var envPart = EnvList.Count > 0 ? S("StackWiz.RequiresEnvLine", string.Join(", ", EnvList)) : S("StackWiz.NoRequiresEnv");
        var rules = string.Join(" + ", EffLayers.Select(l => $"rules/{l}-rules.md"));
        return new (string, string, bool)[]        {
            (S("Wizard.WillCreate"), S("StackWiz.PathPreview", Name.Trim()), true),            (S("StackWiz.ManifestKey"), S("StackWiz.ManifestValue", string.Join(", ", EffLayers), envPart), false),            (S("StackWiz.AssetTemplates"), S("StackWiz.AssetTemplatesValue", rules), false),            (S("StackWiz.TemplateWording"), S("StackWiz.SlotizedNote"), false),            (S("StackWiz.NotActivated"), S("StackWiz.NotActivatedNote"), false),        }
;
    }
    /// <summary>创建结果：Ok=true 时 CreatedName/Notice 可用；失败 Error = 服务端短句或兜底人话。</summary>    
public sealed record CreateOutcome(bool Ok, string? CreatedName, string? Notice, string? Error);
    /// <summary>POST /api/stacks。非服务端错误（连接中断、超时）→ Wizard.CreateFailed 兜底人话——创建是    /
// 有落盘副作用的写操作，请求超时不等于没建成，这句话要用户先去目标位置看一眼再重试（D-P5-11）。</summary>    
public async Task<CreateOutcome> CreateAsync(CancellationToken ct = default)    {
        try        {
            var r = await Services.Api.CreateStackAsync(Name.Trim(), Title.Trim(), EffLayers, EnvList, ct);
            var verdict = r.Check.TryGetProperty("verdict", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            var warn = 0;
            if (r.Check.TryGetProperty("summary", out var summary) && summary.TryGetProperty("warn", out var w) && w.ValueKind == JsonValueKind.Number)                warn = (int)Math.Round(w.GetDouble());
            var notice = S("StackWiz.CreatedToast", r.Name, verdict, warn > 0 ? S("StackWiz.CheckWarnNote", warn) : S("StackWiz.CheckAllGreen"));
            return new CreateOutcome(true, r.Name, notice, null);
        }
        catch (EngineApiException ex)        {
            // 服务端短句原样显示（E-STK 系；E-STK-1 走 srv.stackScaffold.nameTaken，中英随服务端语言——照原样；
            //   引擎仓储点已改本地用户栈库，D-SM-13.5）            
if (!ex.Local) return new CreateOutcome(false, null, null, ex.Message);
            FailureText.LogUnexpected(ex, "新建技术栈（载荷契约）"); // i18n-ignore: 诊断日志（不上屏）
return new CreateOutcome(false, null, null, S("Wizard.CreateFailed"));
        }
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "新建技术栈"); // i18n-ignore: 诊断日志（不上屏）
return new CreateOutcome(false, null, null, S("Wizard.CreateFailed"));
        }
    }
    private static string S(string key, params object?[] args)    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
