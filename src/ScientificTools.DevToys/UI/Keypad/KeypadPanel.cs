using DevToys.Api;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.UI.Shared;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.Keypad;

/// <summary>
/// Keypad of a tool. The tools only choose the layout: drawing, theme and angle unit are handled here.
/// </summary>
internal sealed class KeypadPanel
{
    private readonly KeypadTarget _target;
    private readonly ISettingsProvider _settingsProvider;
    private readonly IThemeListener _themeListener;
    private readonly Func<KeypadLayout> _getLayout;
    private readonly IUIWebView _view;

    /// <summary>
    /// Initializes a new instance of the <see cref="KeypadPanel"/> class. Nothing is drawn before <see cref="Render"/>.
    /// </summary>
    /// <param name="id">The identifier of the web view.</param>
    /// <param name="target">The tool whose inputs are edited.</param>
    /// <param name="settingsProvider">Gives the angle unit.</param>
    /// <param name="themeListener">Gives the theme.</param>
    /// <param name="getLayout">Gets the layout to draw, at each rendering.</param>
    public KeypadPanel(string id, KeypadTarget target, ISettingsProvider settingsProvider, IThemeListener themeListener, Func<KeypadLayout> getLayout)
    {
        _view = WebView(id);
        _target = target;
        _settingsProvider = settingsProvider;
        _themeListener = themeListener;
        _getLayout = getLayout;
    }

    /// <summary>
    /// Gets the element to display.
    /// </summary>
    public IUIElement Element => _view;

    /// <summary>
    /// Draws the keypad with the current layout, angle unit and theme.
    /// </summary>
    public void Render()
        => _view.RenderHTML(KeypadHtmlBuilder.Build(
            _getLayout(),
            _target,
            _settingsProvider.GetSetting(SharedSettings.AngleUnit),
            darkTheme: _themeListener.ActualAppTheme == ApplicationTheme.Dark));
}
