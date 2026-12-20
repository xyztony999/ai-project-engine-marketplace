// 孵化向导 VM（第五期，14-design-p5.md §4.5 / §4.6 / §4.7）：字段、校验、目录、预览值、想法导入与创建。
// 校验逐函数平移 WizardSteps.vue:28-30：Step1Ok = 项目名合法 && 创建位置非空。
// 想法导入三态（D-P5-8，WizardSteps.vue:70-101 逐语义）：为空直接填 / 已有内容三选 / 校验不过报错不动原文；
// 文件校验与建议推导在 IdeaImport（纯函数），三选确认对话框由控件调 ConfirmDialog 多选形态——
// VM 不持 UI 引用，导入的「框已有内容」分支由控件把现有文本传进来（ApplyImport）。
// InfoBarSeverity（CreateOutcome.NoticeSeverity）与 JsonValueKind（wizard 响应裁剪）——本文件缺 using 曾致整工程编译失败（23-impl-p4.md §5.5）
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;
namespace EngineGuiWinUI;
public sealed class IncubateWizardViewModel{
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
    public string ParentDir {
 get;
 set;
 }
 = "";
    public string Idea {
 get;
 set;
 }
 = "";
    public string Note {
 get;
 set;
 }
 = "";
    public string NameError {
 get;
 set;
 }
 = "";
    /// <summary>引擎目录（GET /api/engine/catalog 的 stacks）。清单读不出来时 = 空数组 + CatalogError 短句。</summary>    
public List<CatalogStack> Catalog {
 get;
 private set;
 }
 = new();
    public string? CatalogError {
 get;
 private set;
 }
    /// <summary>目录请求是否已返回（未返回时进第 2 步显示加载态，14-design-p5.md §4.9）。</summary>    
public bool CatalogLoaded {
 get;
 private set;
 }
    public HashSet<string> SelectedStacks {
 get;
 }
 = new(StringComparer.Ordinal);
    /// <summary>这是开源项目（D-OS-24）：默认不勾；勾上后多一步选许可证。</summary>
    public bool OpenSource {
 get;
 set;
 }
    /// <summary>所选许可证：MIT（缺省）或 Apache-2.0。</summary>
    public string License {
 get;
 set;
 }
 = "MIT";
    /// <summary>版权人（写进 LICENSE 版权行）；初值取引擎目录的 gitUserName。</summary>
    public string CopyrightHolder {
 get;
 set;
 }
 = "";
    /// <summary>一句话简介（写进 README 第一段；可选）。</summary>
    public string Tagline {
 get;
 set;
 }
 = "";
    /// <summary>引擎目录响应里的本机 git 用户名（读不到或未返回时为 null）。</summary>
    public string? GitUserName {
 get;
 private set;
 }
    /// <summary>版权人合法：去首尾空白后非空、不超过 200 字、不含换行或控制字符（与 E-WIZ-8 同口径）。</summary>
    public bool HolderOk {
        get {
            if (CopyrightHolder.Length == 0) return false;
            foreach (var ch in CopyrightHolder) {
                if (ch < 0x20 || ch == 0x7f || ch == '\u2028' || ch == '\u2029') return false;
            }
            var trimmed = CopyrightHolder.Trim();
            return trimmed.Length > 0 && trimmed.Length <= 200;
        }
    }
    /// <summary>一句话简介初值：想法描述的第一行（换行归一、去首尾空白、截到 120 字；与 Vue firstLine 同口径）。</summary>
    public string TaglineFromIdea()
    {
        var first = (Idea ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')[0].Trim();
        return first.Length > 120 ? first[..120] : first;
    }
    /// <summary>项目名非空且合法；错误行只在「非空且不合法」时显示（WizardSteps.vue:30、:142）。</summary>    
public bool NameOk => Name.Length > 0 && IdeaImport.NameRe.IsMatch(Name);
    public bool Step1Ok => NameOk && ParentDir.Trim().Length > 0;
    /// <summary>第 1 步取数：defaultParentDirEffective 预填创建位置（取不到留空，WizardSteps.vue:32-35）。</summary>    
public async Task LoadSettingsAsync()    {
        try        {
            var s = await Services.Api.GetSettingsAsync();
            if (ParentDir.Length == 0) ParentDir = s.DefaultParentDirEffective ?? "";
        }
        catch {
 /* 手填（Vue onMounted 同语义：catch 空块） */
 }
    }
    private bool _catalogStarted;
    /// <summary>第 1 步取数：引擎目录（WizardSteps.vue:36-40；失败 CatalogError = CatalogFailed 代短句）。    /
// CatalogLoaded 只在响应到达后置真——目录未返回时进第 2 步，CatalogLine() 给加载态（设计 §4.9）。</summary>    
public async Task LoadCatalogAsync()    {
        if (_catalogStarted) return;
        _catalogStarted = true;
        try        {
            var c = await Services.Api.GetEngineCatalogAsync();
            Catalog = c.Stacks ?? new List<CatalogStack>();
            var gn = c.GitUserName?.Trim() ?? "";
            GitUserName = gn.Length > 0 ? gn : null;
            CatalogError = null;
        }
        catch (EngineApiException ex)        {
            Catalog = new List<CatalogStack>();
            GitUserName = null;
            CatalogError = S("AddWiz.CatalogFailed", ex.Message);
        }
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "引擎目录读取"); // i18n-ignore: 诊断日志（不上屏）
            Catalog = new List<CatalogStack>();
            GitUserName = null;
            CatalogError = S("AddWiz.CatalogFailed", S("Common.RequestFailed"));
        }
        finally        {
            CatalogLoaded = true;
        }
    }
    /// <summary>第 2 步的说明/空态文本：目录未返回 → 加载态文案；目录为空 → CatalogEmpty 代入    /
//（失败时 n1 = 冒号键 + CatalogFailed 代短句，WizardSteps.vue:179；标点取串 P6 表 B-8）；有栈 → 空串（走列表）。</summary>    
public string CatalogLine()    {
        if (!CatalogLoaded) return S("Common.Loading");
        if (Catalog.Count > 0) return "";
        return S("AddWiz.CatalogEmpty", CatalogError == null ? "" : S("Common.Colon") + CatalogError);
    }
    /// <summary>第 3 步预览五行（WizardSteps.vue:188-194 逐行）：键文本、值文本、值是否等宽。
    /// 「将注册」的备注原文不裁剪（14-design-p5.md §2.8 AddWiz.NoteSuffix 注）。</summary>
    public IReadOnlyList<(string Key, string Value, bool Mono)> PreviewRows()
    {
        var target = ParentDir.Trim().TrimEnd('\\', '/') + "\\" + Name.Trim();
        var activate = SelectedStacks.Count > 0
            ? S("AddWiz.ActivateCombo", Name.Trim(), string.Join(S("Common.ListSeparator"), SelectedStacks))
            : S("AddWiz.ActivateNone"); // 清单分隔符取串（P6 表 B-8）
        var register = S("AddWiz.RegisterValue", Note.Length > 0 ? S("AddWiz.NoteSuffix", Note) : "");
        var rows = new List<(string Key, string Value, bool Mono)>
        {
            (S("Wizard.WillCreate"), target, true),
            (S("AddWiz.Skeleton"), S("AddWiz.SkeletonValue", Name.Trim()), false),
            (S("AddWiz.WillActivate"), activate, false),
            (S("AddWiz.WillRegister"), register, false),
            (S("AddWiz.EngineDir"), S("AddWiz.EngineDirNote"), false),
        };
        // 开源开关打开时追加两行（D-OS-24）：开源文件、许可证 / 版权人
        if (OpenSource)
        {
            rows.Add((S("AddWiz.OsFiles"), S("AddWiz.OsFilesValue"), false));
            rows.Add((S("AddWiz.OsRow"), S("AddWiz.OsRowValue", License, CopyrightHolder.Trim()), false));
        }
        return rows;
    }
    // ---- 想法导入（D-P5-8；WizardSteps.vue:70-101 同构）----    
// 流程编排（选择文件 → 读 → 校验 → 三选确认 → 应用 → 建议提示）在 IncubateWizard 控件——    // 三选要弹 ConfirmDialog（需要 XamlRoot），VM 只持数据；这里只提供应用与建议两个入口。    /
// <summary>应用一次选定的导入动作（action = replace | append；调用方已做过「已有内容三选」并排除取消）。    /
// replace = 覆盖；append = 现有裁剪后 + 两个换行 + 导入裁剪后（WizardSteps.vue:84-85）。</summary>    
public void ApplyImportText(string incoming, string action)    {
        Idea = action == "append"            ? $"{IdeaImport.JsTrim(Idea)}\n\n{incoming}"            : incoming;
    }
    /// <summary>字段建议（WizardSteps.vue:94-101）：项目名为空且建议出了合法名 → 填入；显示名为空且首行    /
// 标题非空 → 填入标题原文；已填的字段一律不动。返回「已按导入内容建议 …」串（无建议空串）。</summary>    
public string Suggest(string fileName, string text)    {
        var (name, title) = IdeaImport.SuggestFromImport(fileName, text);
        var hinted = new List<string>();
        if (name != null && Name.Trim().Length == 0) {
 Name = name;
 hinted.Add(S("AddWiz.ProjectName"));
 }
        if (title != null && Title.Trim().Length == 0) {
 Title = title;
 hinted.Add(S("Wizard.DisplayName"));
 }
        return hinted.Count > 0 ? S("AddWiz.Suggested", string.Join(S("Common.ListSeparator"), hinted)) : ""; // 清单分隔符取串（P6 表 B-8）
    }

    /// <summary>创建结果：Ok=true 时 ProjectId 可用（跳详情用）；失败 Error = 服务端短句或兜底人话。</summary>
    public sealed record CreateOutcome(bool Ok, string? ProjectId, string? Notice, InfoBarSeverity NoticeSeverity, string? Error);
    /// <summary>POST /api/projects/wizard（WizardSteps.vue:103-126 同构；六个字段由 API 侧裁剪）。    /
// refused → CreatedRefused（Warning，手动关）；零栈 → Created 代 SkeletonOnly；有 report → AndActivated。</summary>    
public async Task<CreateOutcome> CreateAsync(CancellationToken ct = default)    {
        try        {
            WizardOpenSource? os = OpenSource ? new WizardOpenSource(true, License, CopyrightHolder, Tagline) : null;
            var r = await Services.Api.RunWizardAsync(Name, Title, ParentDir, Idea, Note, SelectedStacks.ToList(), os, ct);
            var refused = r.Report is {
 }
 rep && rep.TryGetProperty("status", out var st) && st.ValueKind == JsonValueKind.String && st.GetString() == "refused";
            // 开源开关打开时，成功与拒绝两个分支的提示后面都接「，已生成开源架子」（D-OS-24）
            var notice = (refused                ? S("AddWiz.CreatedRefused")                : S("AddWiz.Created", r.Report != null ? S("AddWiz.AndActivated") : S("AddWiz.SkeletonOnly"), r.Project?.Root ?? "")) + (OpenSource ? S("AddWiz.CreatedOs") : "");
            return new CreateOutcome(true, r.Project?.Id, notice, refused ? InfoBarSeverity.Warning : InfoBarSeverity.Success, null);
        }
        catch (EngineApiException ex)        {
            if (!ex.Local) return new CreateOutcome(false, null, null, InfoBarSeverity.Error, ex.Message);
            FailureText.LogUnexpected(ex, "孵化创建（载荷契约）"); // i18n-ignore: 诊断日志（不上屏）
return new CreateOutcome(false, null, null, InfoBarSeverity.Error, S("Wizard.CreateFailed"));
        }
        catch (Exception ex)        {
            FailureText.LogUnexpected(ex, "孵化创建"); // i18n-ignore: 诊断日志（不上屏）
return new CreateOutcome(false, null, null, InfoBarSeverity.Error, S("Wizard.CreateFailed"));
        }
    }
    private static string S(string key, params object?[] args)    {
        var s = LocalizationService.GetString(key);
        for (var i = 0; i < args.Length; i++)            s = s.Replace("{n" + (i + 1) + "}", args[i]?.ToString() ?? "");
        return s;
    }
}
