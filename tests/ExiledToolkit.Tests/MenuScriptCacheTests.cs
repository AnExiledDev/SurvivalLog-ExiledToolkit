using ExiledToolkit.Core;
using ExiledToolkit.Kit;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>
/// The Mods menu and the game menu buttons are checked four times a second by every game that runs the Toolkit. The
/// script is made again only when something on it changed, and every mod is still asked whether its entry is wanted
/// each time. With the translation tests, since a translation change is one of the things that makes it again.
/// </summary>
[Collection(nameof(TranslationTests))]
public sealed class MenuScriptCacheTests : IDisposable
{
    private static readonly MenuItem Loot = new("loot.run", "Loot all", "全部搜刮", "Loot this store", "搜刮这家店", "", 300);
    private static readonly MenuItem Unpack = new("unpack.run", "Unpack all", "", "Unpack packages", "", "", 200);
    private static readonly GameMenuItem Mods = new("mm.mods", "MODS", "模组", GameMenuSpot.PauseTop, 100, "");
    private static readonly GameMenuItem Backup = new("sb.now", "Back up now", "", GameMenuSpot.PauseBottom, 300, "");

    private readonly MenuBoard _menu = new();
    private readonly GameMenuBoard _game = new();

    public MenuScriptCacheTests()
    {
        Translation.Use("en", null);
        _menu.Put(Loot);
        _menu.Put(Unpack);
        _game.Put(Mods);
        _game.Put(Backup);
    }

    public void Dispose() => Translation.Use("en", null);

    [Fact]
    public void Nothing_changed_gives_back_the_same_script_without_making_it_again()
    {
        var first = _menu.Pending(false, _ => true);
        var again = _menu.Pending(false, _ => true);
        var gameFirst = _game.Pending(false, _ => true);
        var gameAgain = _game.Pending(false, _ => true);

        Assert.Same(first, again);
        Assert.Same(gameFirst, gameAgain);
    }

    [Fact]
    public void Every_entry_is_still_asked_in_order_each_time()
    {
        var asked = new List<string>();

        _menu.Pending(false, id => { asked.Add(id); return true; });
        _menu.Pending(false, id => { asked.Add(id); return true; });

        Assert.Equal(new[] { "unpack.run", "loot.run", "unpack.run", "loot.run" }, asked);
    }

    [Fact]
    public void A_mod_that_hides_its_entry_makes_the_script_again()
    {
        _menu.Shown(_menu.Pending(false, _ => true)!);
        _game.Shown(_game.Pending(false, _ => true)!);

        var menu = _menu.Pending(false, id => id != "loot.run");
        var game = _game.Pending(false, id => id != "sb.now");

        Assert.Contains("\"id\":\"loot.run\",\"label\":\"Loot all\",\"title\":\"Loot this store\",\"icon\":\"\",\"order\":300,\"wanted\":false", menu);
        Assert.Contains("\"id\":\"sb.now\",\"label\":\"Back up now\",\"spot\":\"bottom\",\"order\":300,\"accent\":\"\",\"wanted\":false", game);
    }

    [Fact]
    public void An_added_or_removed_entry_makes_the_script_again()
    {
        _menu.Shown(_menu.Pending(false, _ => true)!);
        _game.Shown(_game.Pending(false, _ => true)!);

        _menu.Put(Loot with { Label = "Loot the lot" });
        _game.Remove("sb.now");

        Assert.Contains("Loot the lot", _menu.Pending(false, _ => true));
        Assert.DoesNotContain("sb.now", _game.Pending(false, _ => true));

        _menu.Remove("loot.run");

        Assert.DoesNotContain("loot.run", _menu.Pending(false, _ => true));
    }

    [Fact]
    public void A_language_change_makes_the_script_again()
    {
        _menu.Shown(_menu.Pending(false, _ => true)!);
        _game.Shown(_game.Pending(false, _ => true)!);

        Assert.Contains("全部搜刮", _menu.Pending(true, _ => true));
        Assert.Contains("模组", _game.Pending(true, _ => true));
    }

    [Fact]
    public void A_new_translation_makes_the_script_again()
    {
        _menu.Shown(_menu.Pending(false, _ => true)!);
        _game.Shown(_game.Pending(false, _ => true)!);

        Translation.Use("ko-KR", new Dictionary<string, TranslatedText> { ["Loot all"] = new("모두 약탈"), ["MODS"] = new("모드") });

        Assert.Contains("모두 약탈", _menu.Pending(false, _ => true));
        Assert.Contains("모드", _game.Pending(false, _ => true));
    }

    [Fact]
    public void A_show_rule_that_throws_partway_leaves_no_old_script_behind()
    {
        _menu.Shown(_menu.Pending(false, _ => true)!);

        // Unpack is asked first and says no, then Loot's rule throws.
        Assert.Throws<InvalidOperationException>(() => _menu.Pending(false, id => id == "loot.run" ? throw new InvalidOperationException() : false));

        var script = _menu.Pending(false, id => id == "loot.run");

        Assert.Contains("\"id\":\"unpack.run\",\"label\":\"Unpack all\",\"title\":\"Unpack packages\",\"icon\":\"\",\"order\":200,\"wanted\":false", script);
    }
}
