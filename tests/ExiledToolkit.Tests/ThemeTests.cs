using System.Reflection;
using Jint;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>theme.js in a real script engine: the mods' windows in the colours of the picked style.</summary>
public class ThemeTests
{
    private readonly Engine _engine = new();

    public ThemeTests()
    {
        _engine.Execute(Read("ExiledToolkit.Tests.ThemeFake.js"));
        _engine.Execute(Read("ExiledToolkit.theme.js"));
        Run("var mod = add(page, 'th-panel-style', '.th{background:#17130f;color:#f4efe6;border-radius:6px}#fade{color:#ffc933}');" +
            "var game = add(page, '', '.game{color:#ffc933}');");
    }

    private static string Read(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    private void Run(string script) => _engine.Execute(script);

    private string Text(string script) => _engine.Evaluate(script).ToString();

    private void Set(string theme) => Run($"window.__exiledtoolkittheme.set('{theme}'); flush();");

    [Fact]
    public void Nothing_changes_until_a_theme_is_set()
    {
        Assert.Contains("#17130f", Text("shown(page)"));
        Assert.Equal("0", Text("watchers.length"));
    }

    [Fact]
    public void A_theme_swaps_the_mods_colours_and_leaves_the_games_and_the_mods_own_text_alone()
    {
        Set("NightRadio");

        Assert.Contains("#fade{color:#5df08c}", Text("shown(page)"));
        Assert.DoesNotContain("#17130f", Text("shown(page)"));
        Assert.Contains(".game{color:#ffc933}", Text("shown(page)"));
        Assert.Contains("#17130f", Text("mod.textContent"));
    }

    [Fact]
    public void Taking_the_theme_off_puts_every_page_back()
    {
        var before = Text("shown(page)");

        Set("ColdSnap");
        Set("");

        Assert.Equal(before, Text("shown(page)"));
        Assert.Equal("2", Text("page.head.childNodes.length"));
        Assert.Equal("0", Text("watchers.length"));
    }

    [Fact]
    public void A_mod_that_adds_or_changes_its_styles_later_is_themed_once_and_it_settles()
    {
        Set("NightRadio");
        Run("add(page, 'fh-panel-style', '.fh{color:#ffc933}'); var turns = flush();");

        Assert.Contains(".fh{color:#5df08c}", Text("shown(page)"));
        Assert.NotEqual("-1", Text("turns"));

        Run("mod.textContent = '.th{color:#ffc933}.new{top:0}'; tell(mod, [], []); watchers.forEach(function (w) { if (w.target === page.head) (w.queue = w.queue || []).push({ target: mod, addedNodes: [], removedNodes: [] }); }); flush();");

        Assert.Contains(".th{color:#5df08c}.new{top:0}", Text("shown(page)"));
    }

    [Fact]
    public void A_style_tag_the_mod_takes_out_takes_its_copy_along()
    {
        Set("Journal");
        Run("page.head.removeChild(mod); flush();");

        Assert.Equal("1", Text("page.head.childNodes.length"));
    }

    [Fact]
    public void A_page_opened_later_is_themed_when_it_loads()
    {
        Set("NightRadio");
        Run("var late = makeDoc(); add(late, 'x-style', '.x{color:#ffc933}'); document.listeners.load({ target: { tagName: 'IFRAME', contentDocument: late } });");

        Assert.Contains(".x{color:#5df08c}", Text("shown(late)"));
    }

    /// <summary>Dark ink on one of the game's dark panels could not be read.</summary>
    [Fact]
    public void The_paper_theme_leaves_lines_on_the_games_dark_panels_alone()
    {
        Run("add(page, 'slip-style', '.slip{color:#d9cfc0}');");

        Set("Journal");
        Assert.Contains(".slip{color:#d9cfc0}", Text("shown(page)"));

        Set("NightRadio");
        Assert.DoesNotContain(".slip{color:#d9cfc0}", Text("shown(page)"));
    }

    [Fact]
    public void An_unknown_theme_is_no_theme()
    {
        Set("Neon");

        Assert.Contains("#17130f", Text("shown(page)"));
    }
}
