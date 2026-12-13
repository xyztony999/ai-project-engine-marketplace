// 状态面板（第二期跨期复用件）：加载 / 空 / 失败三态（11-design-p2.md §4.10）。契约：
//   Prefix   AutomationId 前缀（{Prefix}State / {Prefix}StateText / {Prefix}StateSubText）
//   State    None（整块收起）| Loading | Empty | Failed
//   Text     空态文案 / 失败文本；加载态留空时用缺省 Common.Loading
//   SubText  失败态的可选副文本（如引擎不可用时的服务端短句）
// 状态与文案由调用方在代码侧赋值（分区/页面都是代码驱动，不走绑定）。
namespace EngineGuiWinUI;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

public enum PanelState { None, Loading, Empty, Failed }

public sealed partial class StatePanel : UserControl
{
    private static Style Hint => (Style)Application.Current.Resources["HintTextBlockStyle"];
    private static Style Critical => (Style)Application.Current.Resources["CriticalTextBlockStyle"];

    public StatePanel()
    {
        InitializeComponent();
        ApplyIds();
        ApplyState();
    }

    private string _prefix = "";
    /// <summary>AutomationId 前缀（宿主分区/页面名，如 Pipeline / Ops / Activate / History / Detail）。</summary>
    public string Prefix
    {
        get => _prefix;
        set { _prefix = value ?? ""; ApplyIds(); }
    }

    private PanelState _state;
    public PanelState State
    {
        get => _state;
        set { _state = value; ApplyState(); }
    }

    private string _text = "";
    public string Text
    {
        get => _text;
        set { _text = value ?? ""; ApplyState(); }
    }

    private string _subText = "";
    public string SubText
    {
        get => _subText;
        set { _subText = value ?? ""; ApplyState(); }
    }

    /// <summary>一次设齐失败态（文本 + 副文本）。</summary>
    public void Fail(string text, string subText = "")
    {
        _text = text ?? "";
        _subText = subText ?? "";
        _state = PanelState.Failed;
        ApplyState();
    }

    /// <summary>一次设齐加载态。</summary>
    public void Load()
    {
        _state = PanelState.Loading;
        ApplyState();
    }

    /// <summary>一次设齐空态。</summary>
    public void Empty(string text)
    {
        _text = text ?? "";
        _subText = "";
        _state = PanelState.Empty;
        ApplyState();
    }

    private void ApplyIds()
    {
        AutomationProperties.SetAutomationId(this, _prefix + "State");
        AutomationProperties.SetAutomationId(StateText, _prefix + "StateText");
        AutomationProperties.SetAutomationId(SubTextBlock, _prefix + "StateSubText");
    }

    // UserControl 缺省没有自动化对等项：{Prefix}State 要能按 AutomationId 查到（AutomationContainer.cs 头注）
    protected override AutomationPeer OnCreateAutomationPeer() => new ContainerAutomationPeer(this);

    private void ApplyState()
    {
        switch (_state)
        {
            case PanelState.None:
                Visibility = Visibility.Collapsed;
                return;
            case PanelState.Loading:
                Visibility = Visibility.Visible;
                Ring.Visibility = Visibility.Visible;
                StateText.Text = _text.Length > 0 ? _text : S("Common.Loading");
                StateText.Style = Hint;
                break;
            case PanelState.Empty:
                Visibility = Visibility.Visible;
                Ring.Visibility = Visibility.Collapsed;
                StateText.Text = _text;
                StateText.Style = Hint;
                break;
            default: // Failed
                Visibility = Visibility.Visible;
                Ring.Visibility = Visibility.Collapsed;
                StateText.Text = _text;
                StateText.Style = Critical;
                break;
        }
        // 失败态才有副文本（且非空才出）
        var showSub = _state == PanelState.Failed && _subText.Length > 0;
        SubTextBlock.Text = showSub ? _subText : "";
        SubTextBlock.Visibility = showSub ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string S(string key) => LocalizationService.GetString(key);
}
