using ExiledToolkit.Core;
using Jint;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>
/// dock.js exactly as the plugin embeds it, run in Jint on a fake HUD frame. The game's tool column holds a hidden
/// one-time buff button, the phone and the bag; mods put their buttons at the top, in whatever order they loaded.
/// </summary>
public class DockTests
{
    private readonly Engine _engine = new();

    public DockTests()
    {
        _engine.Execute(Resource("ExiledToolkit.Tests.DockFake.js"));
        _engine.Execute("var buff = button('buff'); buff.style.display = 'none'; button('phone'); button('bag');");
        _engine.Execute(Resource("ExiledToolkit.dock.js"));
    }

    private void Run(string statements) => _engine.Execute(statements);

    private string Place(string name) => _engine.Evaluate($"placeOf('{name}')").AsString();

    private bool IsDocked() => _engine.Evaluate("isDocked()").AsBoolean();

    /// <summary>Each mod puts its button on top of the column as it loads; this load order is deliberately not the dock order.</summary>
    private void AddModButtons() => Run("button('defense', 40, true); button('bank', 20, true); button('trap', 10, true); button('farm', 30, true); tick();");

    [Fact]
    public void Past_four_buttons_the_last_four_stay_in_the_first_column_and_the_rest_fill_a_column_to_the_right_top_down()
    {
        AddModButtons();

        Assert.True(IsDocked());
        Assert.Equal("2:1", Place("trap"));
        Assert.Equal("2:2", Place("bank"));
        Assert.Equal("1:1", Place("farm"));
        Assert.Equal("1:2", Place("defense"));
        Assert.Equal("1:3", Place("phone"));
        Assert.Equal("1:4", Place("bag"));
    }

    [Fact]
    public void A_hidden_button_takes_no_slot_and_one_that_shows_goes_after_the_tagged_mod_buttons()
    {
        AddModButtons();
        Run("buff.style.display = ''; tick();");

        Assert.Equal("2:1", Place("trap"));
        Assert.Equal("2:2", Place("bank"));
        Assert.Equal("2:3", Place("farm"));
        Assert.Equal("1:1", Place("defense"));
        Assert.Equal("1:2", Place("buff"));
        Assert.Equal("1:4", Place("bag"));
    }

    [Fact]
    public void A_mod_that_arranges_the_buttons_gets_every_layout_and_the_dock_takes_them_back_after()
    {
        AddModButtons();
        Run("column.isConnected = true; var seen = []; __exiledtoolkitdock.arrange(function (c) { seen.push(c === column); return true; });");

        Assert.False(IsDocked());
        Assert.Equal("-", Place("trap"));
        Assert.Equal("true", _engine.Evaluate("seen.join()").AsString());

        Run("__exiledtoolkitdock.refresh();");
        Assert.Equal("true,true", _engine.Evaluate("seen.join()").AsString());

        Run("__exiledtoolkitdock.arrange(null);");
        Assert.True(IsDocked());
        Assert.Equal("2:1", Place("trap"));
    }

    [Theory]
    [InlineData("function () { asked++; return false; }")]
    [InlineData("function () { asked++; throw new Error('broken'); }")]
    public void The_dock_lays_out_a_page_the_arranger_passes_on_or_fails_on(string arranger)
    {
        AddModButtons();
        Run($"column.isConnected = true; var asked = 0; __exiledtoolkitdock.arrange({arranger});");

        Assert.Equal(1, _engine.Evaluate("asked").AsNumber());
        Assert.True(IsDocked());
        Assert.Equal("2:1", Place("trap"));
    }

    [Fact]
    public void A_button_goes_in_the_group_it_names_else_the_one_for_its_mod()
    {
        Run("var own = button('own'); own.setAttribute('data-etk-group', 'people'); var trap = button('trap'); trap.classList.add('th-hud-btn'); trap.etkKind = 'trap'; var odd = button('odd'); odd.etkKind = '';");

        Assert.Equal("people|defense|", _engine.Evaluate("[own, trap, odd].map(__exiledtoolkitdock.group).join('|')").AsString());
    }

    [Fact]
    public void A_ninth_button_starts_a_third_column()
    {
        AddModButtons();
        Run("buff.style.display = ''; button('extra1', 50, true); button('extra2', 60, true); tick();");

        Assert.Equal("2:1", Place("trap"));
        Assert.Equal("2:4", Place("defense"));
        Assert.Equal("3:1", Place("extra1"));
        Assert.Equal("1:1", Place("extra2"));
        Assert.Equal("1:4", Place("bag"));
    }

    [Fact]
    public void Four_buttons_or_fewer_are_left_to_the_game_and_a_docked_column_lets_go_when_buttons_leave()
    {
        Run("button('trap', 10, true); tick();");

        Assert.False(IsDocked());
        Assert.Equal("-", Place("trap"));

        Run("button('bank', 20, true); button('farm', 30, true); tick();");

        Assert.True(IsDocked());

        Run("column.removeChild(find('farm')); tick();");

        Assert.False(IsDocked());
        Assert.Equal("-", Place("trap"));
        Assert.Equal("-", Place("bag"));
    }

    [Fact]
    public void The_dock_style_never_overrides_the_inline_display_none_that_hides_the_column_in_plan_mode()
    {
        AddModButtons();

        Assert.True(IsDocked());
        Assert.DoesNotContain("!important", _engine.Evaluate("hud.getElementById('etk-dock-style').textContent").AsString());
    }

    // ===== The HUD button size =====

    private string Zoom() => _engine.Evaluate("String(column.style.zoom || '')").AsString();

    private void SetSize(int percent) => Run("column.isConnected = true; " + ButtonSize.SetScript(percent));

    [Fact]
    public void A_button_size_draws_the_whole_column_at_that_size_at_once_and_back_at_the_games_size_at_100()
    {
        AddModButtons();

        SetSize(80);
        var small = Zoom();
        SetSize(100);

        Assert.Equal(("0.8", ""), (small, Zoom()));
        Assert.Equal("1:4", Place("bag"));
    }

    [Fact]
    public void The_games_own_column_of_four_or_fewer_buttons_is_drawn_at_the_button_size_too()
    {
        SetSize(120);

        Assert.False(IsDocked());
        Assert.Equal("1.2", Zoom());
    }

    /// <summary>The HUD page is rebuilt when the game reloads it; its new column must come up at the size already set.</summary>
    [Fact]
    public void A_new_column_in_place_of_the_last_is_drawn_at_the_size_already_set()
    {
        SetSize(80);

        Run("column = hud.createElement('div'); button('phone'); button('bag'); tick();");

        Assert.Equal("0.8", Zoom());
    }

    private string Bottom() => _engine.Evaluate("String(column.style.bottom || '')").AsString();

    /// <summary>
    /// The column's zoom scales its bottom offset too, so the offset is set to cancel it out: the lowest button sits the
    /// same height above the screen's bottom (96 page pixels) at every size and never drops onto the quick actions bar.
    /// </summary>
    [Theory]
    [InlineData(80, "120px")]
    [InlineData(100, "96px")]
    [InlineData(120, "80px")]
    public void The_column_sits_96_pixels_up_at_every_button_size(int percent, string bottom)
    {
        AddModButtons();

        SetSize(percent);

        Assert.Equal(bottom, Bottom());
    }

    [Fact]
    public void The_games_own_column_of_four_or_fewer_buttons_is_lifted_too()
    {
        SetSize(80);

        Assert.False(IsDocked());
        Assert.Equal("120px", Bottom());
    }

    [Theory]
    [InlineData(10, "0.5")]
    [InlineData(400, "1.5")]
    public void A_button_size_outside_50_to_150_is_drawn_at_the_nearest_end(int percent, string zoom)
    {
        SetSize(percent);

        Assert.Equal(zoom, Zoom());
    }

    [Fact]
    public void Loading_the_script_twice_keeps_one_dock()
    {
        _engine.Execute(Resource("ExiledToolkit.dock.js"));

        Assert.Equal(1, (int)_engine.Evaluate("intervals.length").AsNumber());
    }

    private static string Resource(string name)
    {
        using var stream = typeof(DockTests).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
