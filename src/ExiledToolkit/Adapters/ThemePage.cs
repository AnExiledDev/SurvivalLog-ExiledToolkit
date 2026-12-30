using ExiledToolkit.Core;
using ExiledToolkit.Web;

namespace ExiledToolkit.Adapters;

/// <summary>
/// theme.js in the game's root document and the theme it was last given, sent again each time the script is put back
/// after the web view reloads.
/// </summary>
internal sealed class ThemePage
{
    private readonly WebPage _page;
    private string _theme = HudStyle.WindowsScript(HudStyle.DefaultStyle, HudStyle.DefaultThemeWindows);
    private bool _hasInstalled;

    public ThemePage(WebPage page) => _page = page;

    public void Install()
    {
        _page.Install();
        _hasInstalled = true;
        _page.Send(_theme);
    }

    /// <summary>Before the first install there is no page to send it to; the install sends it.</summary>
    public void Set(string style, bool themeWindows)
    {
        _theme = HudStyle.WindowsScript(style, themeWindows);

        if (_hasInstalled) _page.Send(_theme);
    }
}
