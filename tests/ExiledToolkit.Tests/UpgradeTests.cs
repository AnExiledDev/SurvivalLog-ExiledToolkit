using ExiledToolkit.Core;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using Jint;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>A furniture with two layers to add, a soil step that needs one of them, and nothing else.</summary>
internal static class Rack
{
    public const int Plank = 20106;
    public const int Rod = 20361;

    public static UpgradeSet Set(int plank = 6, Func<bool>? savesAsStock = null, UpgradePicture? picture = null, params ItemCount[] more) => new()
    {
        Guid = "com.test.rack",
        Id = "test.rack",
        Title = new Phrase("Rack", "架子"),
        Yours = new Phrase("Your rack", "你的架子"),
        FirstFurnitureId = 5000,
        FirstPlantId = 7000,
        StockFurnitureId = 60009,
        StockPlantId = 20,
        LevelText = new Phrase("Planting level {0}", "种植等级 {0}"),
        SavesAsStock = savesAsStock,
        Picture = picture,
        Tracks = new[]
        {
            new UpgradeTrack("layers", new Phrase("Layers", "层数"), "<svg/>", new[]
            {
                new UpgradeStep(new Phrase("Second layer", "第二层"), new Phrase("More room.", "更多空间。")) { Level = 2, Materials = new[] { new ItemCount(Plank, plank), new ItemCount(Rod, 4) }.Concat(more).ToArray() },
                new UpgradeStep(new Phrase("Third layer", "第三层"), new Phrase("Even more room.", "空间更大。")) { Level = 4 },
            }),
            new UpgradeTrack("soil", new Phrase("Soil", "土壤"), "<svg/>", new[]
            {
                new UpgradeStep(new Phrase("Compost", "堆肥土"), new Phrase("Grows faster.", "生长更快。")) { Needs = new[] { new UpgradeNeed("layers", 1) } },
            }),
        },
        Stats = levels => new[]
        {
            new UpgradeStat("spaces", new Phrase("Spaces", "格数"), new Phrase("{0}", "{0}").With(4 * (levels["layers"] + 1)), levels["layers"]),
            new UpgradeStat("power", new Phrase("Power", "用电"), new Phrase("{0}", "{0}").With(levels["layers"]), -levels["layers"]),
        },
        Shown = levels => levels["layers"] > 0 ? new[] { "Back", "Front" } : new[] { "Back" },
    };

    public static UpgradeLevels Levels(this UpgradeSet set, int layers = 0, int soil = 0) =>
        set.With(new Dictionary<string, int> { ["layers"] = layers, ["soil"] = soil });
}

/// <summary>A furniture the game already has, whose upgraded rows sit somewhere else.</summary>
internal static class Generator
{
    public const int Row = 40004;

    public static UpgradeSet Set(int row = Row, int first = 6000, string id = "test.generator", int firstPlant = 0, Func<bool>? savesAsStock = null) => new()
    {
        Guid = "com.test.generator",
        Id = id,
        Title = new Phrase("Generator", "发电机"),
        FirstFurnitureId = first,
        BaseFurnitureId = row,
        FirstPlantId = firstPlant,
        StockFurnitureId = row,
        StockPlantId = firstPlant > 0 ? 20 : 0,
        SavesAsStock = savesAsStock,
        Tracks = new[]
        {
            new UpgradeTrack("power", new Phrase("Power", "功率"), "<svg/>", new[]
            {
                new UpgradeStep(new Phrase("Blades", "叶片"), new Phrase("More power.", "更多电力。")),
                new UpgradeStep(new Phrase("Gearbox", "齿轮箱"), new Phrase("More power.", "更多电力。")),
            }),
        },
    };

    public static UpgradeLevels At(UpgradeSet set, int power) => set.With(new Dictionary<string, int> { ["power"] = power });
}

public class SeparateBaseRowTests
{
    [Fact]
    public void Without_upgrades_it_is_the_games_row_and_with_them_a_row_of_its_own()
    {
        var set = Generator.Set();

        Assert.Null(set.Problem());
        Assert.Equal(new[] { Generator.Row, 6001, 6002 }, Enumerable.Range(0, 3).Select(power => Generator.At(set, power).FurnitureId));
        Assert.Equal(new[] { 0, 1, 2 }, new[] { Generator.Row, 6001, 6002 }.Select(id => set.LevelsOf(id)!["power"]));
    }

    [Theory]
    [InlineData(Generator.Row - 1)]
    [InlineData(Generator.Row + 1)]
    [InlineData(6000)]
    [InlineData(6003)]
    public void Its_neighbours_and_the_unused_first_row_are_not_its_furniture(int id) => Assert.Null(Generator.Set().LevelsOf(id));

    [Fact]
    public void A_piece_without_upgrades_is_never_touched_in_a_save()
    {
        var sets = new[] { Generator.Set() };
        var placed = new UpgradeMarker.Fields { AgentConfigId = Generator.Row };
        var packed = new UpgradeMarker.Fields { AgentConfigId = 1, IsBagFurniture = true, BagFurnitureConfigId = Generator.Row };

        Assert.False(UpgradeMarker.ToStock(ref placed, sets));
        Assert.False(UpgradeMarker.ToStock(ref packed, sets));
        Assert.Null(placed.Name);
        Assert.Null(packed.Name);
        Assert.Null(UpgradeMarker.Unmarked(placed, sets));
        Assert.Null(UpgradeMarker.Unmarked(packed, sets));
    }

    [Fact]
    public void An_upgraded_piece_is_saved_as_the_games_and_comes_back_upgraded()
    {
        var set = Generator.Set();
        var save = new UpgradeMarker.Fields { AgentConfigId = 6002 };

        Assert.True(UpgradeMarker.ToStock(ref save, new[] { set }));
        Assert.Equal(Generator.Row, save.AgentConfigId);

        var mark = UpgradeMarker.Read(save.Name)!;

        UpgradeMarker.FromStock(ref save, set, set.With(mark.Steps), mark.Swapped);
        Assert.Equal(6002, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Fact]
    public void Uninstalling_saves_an_upgraded_piece_as_the_games_with_no_mark()
    {
        var save = new UpgradeMarker.Fields { AgentConfigId = 6001 };

        Assert.True(UpgradeMarker.ToStock(ref save, new[] { Generator.Set(savesAsStock: () => true) }));
        Assert.Equal(Generator.Row, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Fact]
    public void Neighbouring_game_rows_can_both_have_upgrades_but_no_row_can_have_two_sets()
    {
        var set = Generator.Set();

        Assert.False(set.Overlaps(Generator.Set(row: Generator.Row - 1, first: 6100, id: "other")));
        Assert.True(set.Overlaps(Generator.Set(row: Generator.Row, first: 6100, id: "other")));
        Assert.True(set.Overlaps(Generator.Set(row: 6001, first: 6100, id: "other")));
        Assert.True(Generator.Set(row: 6001, first: 6100, id: "other").Overlaps(set));
        Assert.True(set.Overlaps(Generator.Set(row: 1, first: 6002, id: "other")));
    }

    [Fact]
    public void A_base_row_among_the_upgraded_ones_or_with_plants_is_a_problem()
    {
        Assert.NotNull(Generator.Set(row: 6001).Problem());
        Assert.NotNull(Generator.Set(firstPlant: 7000).Problem());
    }

    [Fact]
    public void Moving_the_base_row_while_the_game_runs_is_not_the_same_set() =>
        Assert.False(Generator.Set().HasSameRows(Generator.Set(row: Generator.Row - 1)));
}

public class UpgradeSetTests
{
    [Fact]
    public void Every_mix_of_upgrades_has_a_row_of_its_own_and_reads_back_from_it()
    {
        var set = Rack.Set();
        var mixes = from layers in Enumerable.Range(0, 3) from soil in Enumerable.Range(0, 2) select set.Levels(layers, soil);
        var ids = mixes.Select(mix => mix.FurnitureId).ToList();

        Assert.Equal(6, set.Combinations);
        Assert.Equal(Enumerable.Range(5000, 6), ids.OrderBy(id => id));
        Assert.All(mixes, mix => Assert.Equal(mix, set.LevelsOf(mix.FurnitureId)));
        Assert.Equal(5000, set.Base.FurnitureId);
    }

    [Theory]
    [InlineData(4999)]
    [InlineData(5006)]
    public void Rows_beside_the_sets_own_are_not_its_furniture(int id) => Assert.Null(Rack.Set().LevelsOf(id));

    [Fact]
    public void The_plant_row_moves_with_the_furniture_row()
    {
        var levels = Rack.Set().Levels(2, 1);

        Assert.Equal(levels.FurnitureId - 5000, levels.PlantId - 7000);
    }

    [Fact]
    public void A_finished_track_stays_where_it_is()
    {
        var full = Rack.Set().Levels(2, 1);

        Assert.Null(full.Next("layers"));
        Assert.Equal(full, full.After("layers"));
    }

    [Fact]
    public void A_good_set_has_no_problem() => Assert.Null(Rack.Set().Problem());

    [Fact]
    public void A_need_no_piece_can_ever_meet_is_a_problem()
    {
        var step = new UpgradeStep(new Phrase("A", "A"), new Phrase("A", "A")) { Needs = new[] { new UpgradeNeed("water", 1) } };
        var set = new UpgradeSet { Guid = "g", Id = "a", FirstFurnitureId = 1, StockFurnitureId = 2, Tracks = new[] { new UpgradeTrack("soil", new Phrase("A", "A"), "", new[] { step }) } };

        Assert.Contains("water", set.Problem());
    }

    [Fact]
    public void New_prices_keep_the_rows_but_a_new_step_does_not()
    {
        var set = Rack.Set();
        var longer = new UpgradeSet { FirstFurnitureId = 5000, FirstPlantId = 7000, Tracks = new[] { set.Tracks[0], set.Tracks[1] with { Steps = new[] { set.Tracks[1].Steps[0], set.Tracks[1].Steps[0] } } } };

        Assert.True(set.HasSameRows(Rack.Set(plank: 99)));
        Assert.False(set.HasSameRows(longer));
    }
}

public class UpgradeRulesTests
{
    private readonly UpgradeSet _set = Rack.Set();

    private UpgradeAnswer Check(string track, int level = 5, int layers = 0, int shown = 0, int planks = 6) =>
        UpgradeRules.Check(_set.Levels(layers), track, shown, level, item => item == Rack.Plank ? planks : 100);

    [Fact]
    public void A_step_with_everything_it_needs_can_be_bought() => Assert.Equal(UpgradeAnswer.Ok, Check("layers"));

    [Fact]
    public void One_plank_short_is_not_enough() => Assert.Equal(UpgradeAnswer.LacksMaterials, Check("layers", planks: 5));

    [Fact]
    public void The_level_has_to_be_reached()
    {
        Assert.Equal(UpgradeAnswer.Locked, Check("layers", level: 1));
        Assert.Equal(UpgradeAnswer.Ok, Check("layers", level: 2));
    }

    [Fact]
    public void The_upgrade_before_it_has_to_be_done()
    {
        Assert.Equal(UpgradeAnswer.Locked, Check("soil"));
        Assert.Equal(UpgradeAnswer.Ok, Check("soil", layers: 1));
    }

    [Fact]
    public void A_click_on_an_old_screen_never_buys_the_step_after_it() => Assert.Equal(UpgradeAnswer.Stale, Check("layers", layers: 1, shown: 0));

    [Fact]
    public void An_unknown_track_buys_nothing() => Assert.Equal(UpgradeAnswer.Stale, Check("roof"));
}

public class UpgradeMarkerTests
{
    private static UpgradeMarker.Fields Placed(UpgradeLevels levels) => new() { AgentConfigId = levels.FurnitureId, PlantFurnitureConfigId = levels.PlantId };

    private static void Load(ref UpgradeMarker.Fields save, UpgradeSet set)
    {
        var mark = UpgradeMarker.Read(save.Name)!;

        UpgradeMarker.FromStock(ref save, set, set.With(mark.Steps), mark.Swapped);
    }

    [Fact]
    public void A_placed_piece_is_saved_as_game_furniture_and_comes_back_upgraded()
    {
        var set = Rack.Set();
        var save = Placed(set.Levels(2, 1));

        Assert.True(UpgradeMarker.ToStock(ref save, new[] { set }));
        Assert.Equal((60009, 20), (save.AgentConfigId, save.PlantFurnitureConfigId));

        Load(ref save, set);
        Assert.Equal((set.Levels(2, 1).FurnitureId, set.Levels(2, 1).PlantId), (save.AgentConfigId, save.PlantFurnitureConfigId));
        Assert.Null(save.Name);
    }

    [Fact]
    public void A_packed_piece_keeps_its_upgrades_and_the_package_itself_is_left_alone()
    {
        var set = Rack.Set();
        var save = new UpgradeMarker.Fields { AgentConfigId = 42, IsBagFurniture = true, BagFurnitureConfigId = set.Levels(1).FurnitureId };

        Assert.True(UpgradeMarker.ToStock(ref save, new[] { set }));
        Assert.Equal((42, 60009), (save.AgentConfigId, save.BagFurnitureConfigId));

        Load(ref save, set);
        Assert.Equal((42, set.Levels(1).FurnitureId), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    [Fact]
    public void A_save_keeps_its_upgrades_when_a_later_version_adds_tracks_in_front()
    {
        var set = Rack.Set();
        var save = Placed(set.Levels(1, 1));

        UpgradeMarker.ToStock(ref save, new[] { set });

        var newer = new UpgradeSet
        {
            Id = set.Id, FirstFurnitureId = 5000, FirstPlantId = 7000, StockFurnitureId = 60009, StockPlantId = 20,
            Tracks = new[] { new UpgradeTrack("roof", new Phrase("R", "R"), "", set.Tracks[0].Steps) }.Concat(set.Tracks).ToList(),
        };

        Load(ref save, newer);

        var levels = newer.LevelsOf(save.AgentConfigId)!;
        Assert.Equal((0, 1, 1), (levels["roof"], levels["layers"], levels["soil"]));
    }

    [Fact]
    public void Uninstalling_saves_plain_furniture_with_no_mark()
    {
        var set = Rack.Set(savesAsStock: () => true);
        var save = Placed(set.Levels(2));

        Assert.True(UpgradeMarker.ToStock(ref save, new[] { set }));
        Assert.Equal(60009, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Fact]
    public void Only_a_mark_whose_mod_is_being_uninstalled_is_left_over()
    {
        var save = Placed(Rack.Set().Levels(1));

        UpgradeMarker.ToStock(ref save, new[] { Rack.Set() });

        Assert.False(UpgradeMarker.IsLeftOver(save.Name, new[] { Rack.Set() }));
        Assert.True(UpgradeMarker.IsLeftOver(save.Name, new[] { Rack.Set(savesAsStock: () => true) }));
    }

    [Theory]
    [InlineData(60009, null)]
    [InlineData(5001, "Somebody")]
    public void Other_furniture_and_named_saves_are_not_touched(int id, string? name)
    {
        var save = new UpgradeMarker.Fields { AgentConfigId = id, Name = name };

        Assert.False(UpgradeMarker.ToStock(ref save, new[] { Rack.Set() }));
        Assert.Equal((id, name), (save.AgentConfigId, save.Name));
    }

    [Fact]
    public void A_piece_saved_with_its_upgraded_id_and_no_mark_is_found_with_its_upgrades()
    {
        var set = Rack.Set();
        var found = UpgradeMarker.Unmarked(Placed(set.Levels(2, 1)), new[] { set });

        Assert.NotNull(found);
        Assert.Same(set, found.Value.Set);
        Assert.Equal(set.Levels(2, 1), found.Value.Levels);
    }

    [Fact]
    public void A_packed_piece_saved_with_its_upgraded_id_is_found_too()
    {
        var set = Rack.Set();
        var save = new UpgradeMarker.Fields { AgentConfigId = 42, IsBagFurniture = true, BagFurnitureConfigId = set.Levels(1).FurnitureId };

        Assert.Equal(set.Levels(1), UpgradeMarker.Unmarked(save, new[] { set })?.Levels);
    }

    [Theory]
    [InlineData(60009, null)]
    [InlineData(4999, null)]
    [InlineData(5001, "Somebody")]
    public void Game_furniture_other_ids_and_named_saves_are_not_unmarked_pieces(int id, string? name) =>
        Assert.Null(UpgradeMarker.Unmarked(new UpgradeMarker.Fields { AgentConfigId = id, Name = name }, new[] { Rack.Set() }));

    [Fact]
    public void A_marked_save_is_left_to_the_marker()
    {
        var set = Rack.Set();
        var save = Placed(set.Levels(1));

        UpgradeMarker.ToStock(ref save, new[] { set });

        Assert.Null(UpgradeMarker.Unmarked(save, new[] { set }));
    }

    [Fact]
    public void An_unmarked_piece_whose_rows_cannot_be_written_becomes_plain_game_furniture()
    {
        var set = Rack.Set();
        var save = Placed(set.Levels(2, 1));

        UpgradeMarker.ToPlainStock(ref save, set);

        Assert.Equal((60009, 20), (save.AgentConfigId, save.PlantFurnitureConfigId));
        Assert.Null(save.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("HydroponicsExpanded.Station|Small|a")]
    [InlineData("ExiledToolkit.Upgrades|test.rack")]
    public void Other_names_are_not_marks(string? name) => Assert.Null(UpgradeMarker.Read(name));
}

public class UpgradeWireTests
{
    [Fact]
    public void News_of_an_upgrade_reads_back() =>
        Assert.Equal(new UpgradeWire.News(-12345678901, 5003), UpgradeWire.ReadNews(UpgradeWire.Write(new UpgradeWire.News(-12345678901, 5003))));

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("x|2")]
    [InlineData("1|2|3")]
    public void Anything_else_is_ignored(string body) => Assert.Null(UpgradeWire.ReadNews(System.Text.Encoding.UTF8.GetBytes(body)));
}

/// <summary>upgrades.js as the plugin embeds it, on UpgradesFake.js, fed by the real UpgradePage and heard by the real UpgradeCommand.</summary>
public class UpgradePageTests
{
    private readonly Engine _engine = new();
    private readonly UpgradeSet _set = Rack.Set();

    public UpgradePageTests()
    {
        _engine.Execute(Resource("ExiledToolkit.Tests.UpgradesFake.js"));
        _engine.Execute(Resource("ExiledToolkit.look.js"));
        _engine.Execute(Resource("ExiledToolkit.upgrades.js"));
    }

    private static UpgradeView View(int planks = 6, int level = 5) => new(item => item == Rack.Plank ? "Plank <b>" : "Rod", item => $"Res/{item}.png", item => item == Rack.Plank ? planks : 9, level);

    private void Open(UpgradeLevels? levels = null, UpgradeView? view = null, bool isChinese = false, UpgradeSet? set = null) =>
        Call(UpgradePage.Open(UpgradePage.Data(set ?? _set, levels ?? _set.Base, view ?? View(), isChinese)));

    private void Update(UpgradeLevels levels, bool hasBought) => Call(UpgradePage.Update(UpgradePage.Data(_set, levels, View(), false), hasBought));

    private void Call(string expression) => _engine.Execute(UpgradePage.Global + "." + expression);

    private string Text(string expression) => _engine.Evaluate($"String({expression})").AsString();

    private string Html(string part) => Text($"html('{part}')");

    private List<UpgradeCommand> Heard()
    {
        var heard = Enumerable.Range(0, (int)_engine.Evaluate("posted.length").AsNumber()).Select(i => UpgradeCommand.Parse(Text($"posted[{i}]"))).ToList();

        _engine.Execute("posted.length = 0");

        return heard;
    }

    [Fact]
    public void It_says_it_is_ready_once_installed() => Assert.Equal(new UpgradeCommand[] { new UpgradeCommand.Ready() }, Heard());

    [Fact]
    public void A_step_shows_its_cost_what_the_player_has_and_what_changes()
    {
        Open();

        var step = Html(".xu-det");

        Assert.Contains("Second layer", step);
        Assert.Contains("6 / 6", step);
        Assert.Contains("9 / 4", step);
        Assert.Contains("Spaces</em><b>4 &rarr; <u class=\"\">8", step);
        Assert.Contains("Power</em><b>0 &rarr; <u class=\"worse\">1", step);
        Assert.Contains("Planting level 5", Html(".xu-top"));
        Assert.Contains("0 of 3 upgrades", Html(".xu-top"));
    }

    [Fact]
    public void Names_are_shown_as_text_not_as_html()
    {
        Open();

        Assert.Contains("Plank &lt;b&gt;", Html(".xu-det"));
    }

    [Fact]
    public void A_Chinese_game_gets_Chinese()
    {
        Open(isChinese: true);

        Assert.Contains("第二层", Html(".xu-det"));
        Assert.Contains("种植等级 2", Html(".xu-det"));
    }

    [Fact]
    public void The_button_buys_the_picked_step_once_until_the_game_answers()
    {
        Open();
        Heard();

        _engine.Execute("click('.gbtn'); click('.gbtn')");
        Assert.Equal(new UpgradeCommand[] { new UpgradeCommand.Buy("layers", 0) }, Heard());
        Assert.Contains("disabled", Html(".xu-det"));

        Update(_set.Levels(1), hasBought: true);
        _engine.Execute("click('.gbtn')");
        Assert.Equal(new UpgradeCommand[] { new UpgradeCommand.Buy("layers", 1) }, Heard());
    }

    [Fact]
    public void The_button_works_again_when_the_game_never_answers()
    {
        Open();
        Heard();

        _engine.Execute("click('.gbtn'); fireTimers(); click('.gbtn')");

        Assert.Equal(2, Heard().Count);
    }

    private static UpgradeView Crafts(UpgradeView view, bool isQueued, params int[] items) => view with { CanCraft = items.Contains, IsQueued = _ => isQueued };

    [Fact]
    public void Missing_materials_a_crafting_mod_can_make_are_asked_for_once()
    {
        Open(view: Crafts(View(planks: 5), false, Rack.Plank));
        Heard();

        _engine.Execute("click('.xu-make'); click('.xu-make')");

        Assert.Equal(new UpgradeCommand[] { new UpgradeCommand.Make("layers", 0) }, Heard());
    }

    [Fact]
    public void A_queued_step_says_so_and_cannot_be_queued_again()
    {
        Open(view: Crafts(View(planks: 5), true, Rack.Plank));
        Heard();
        _engine.Execute("click('.xu-make')");

        Assert.Empty(Heard());
        Assert.Contains("Queued. Craft it at the workbench.", Html(".xu-det"));
        Assert.Contains(">Queued<", Html(".xu-list"));
    }

    [Fact]
    public void The_craft_button_only_shows_when_something_missing_can_be_made()
    {
        Open(view: View(planks: 5));
        Assert.DoesNotContain("xu-make", Html(".xu-det"));

        // The rods can be made, but there are enough of them.
        Open(view: Crafts(View(planks: 5), false, Rack.Rod));
        Assert.DoesNotContain("xu-make", Html(".xu-det"));

        Open(view: Crafts(View(planks: 6), false, Rack.Plank, Rack.Rod));
        Assert.DoesNotContain("xu-make", Html(".xu-det"));
    }

    [Fact]
    public void The_crafting_mod_is_only_asked_about_materials_that_are_short()
    {
        var asked = new List<int>();

        Open(view: View(planks: 5) with { CanCraft = item => { asked.Add(item); return true; } });

        Assert.Contains(Rack.Plank, asked);
        Assert.DoesNotContain(Rack.Rod, asked);
    }

    [Fact]
    public void Missing_materials_that_cannot_be_made_are_named()
    {
        var view = View(planks: 5) with { Have = _ => 0 };

        Open(view: Crafts(view, false, Rack.Rod));

        Assert.Contains("The workbench can't make: Plank &lt;b&gt;<", Html(".xu-det"));
    }

    [Fact]
    public void Several_materials_that_cannot_be_made_are_listed_the_way_the_language_does()
    {
        const int Glue = 903;
        var set = Rack.Set(more: new ItemCount(Glue, 1));
        var view = View() with { ItemName = item => item == Glue ? "Glue" : "Rod", Have = _ => 0 };

        Open(view: Crafts(view, false, Rack.Plank), isChinese: true, set: set, levels: set.Base);

        Assert.Contains("Rod\u3001Glue", Html(".xu-det"));
    }

    [Fact]
    public void Materials_for_a_locked_step_can_be_crafted_ahead()
    {
        Open(view: Crafts(View(planks: 5, level: 1), false, Rack.Plank));
        Heard();
        _engine.Execute("click('.xu-make')");

        Assert.Equal(new UpgradeCommand[] { new UpgradeCommand.Make("layers", 0) }, Heard());
    }

    [Fact]
    public void A_step_that_is_locked_or_too_dear_sends_nothing()
    {
        Open(view: View(planks: 5));
        Heard();
        _engine.Execute("click('.gbtn')");
        Assert.Contains("Need materials", Html(".xu-det"));

        Open(view: View(level: 1));
        _engine.Execute("click('.gbtn')");
        Assert.Contains("Locked", Html(".xu-det"));

        Assert.Empty(Heard());
    }

    [Fact]
    public void A_locked_step_names_the_upgrade_it_waits_for_and_the_pick_survives_an_update()
    {
        Open();
        _engine.Execute("click('[data-t]', 'soil')");
        Assert.Contains("class=\"lock\"", Html(".xu-det"));
        Assert.Contains("Second layer", Html(".xu-det"));

        Update(_set.Levels(1), hasBought: false);
        Assert.Contains("Compost", Html(".xu-det"));
        Assert.Contains("class=\"lock ok\"", Html(".xu-det"));
    }

    [Fact]
    public void Only_a_buy_flashes_the_picture()
    {
        Open();
        Update(_set.Base, hasBought: false);
        Assert.DoesNotContain("done", Text("screen().querySelector('.xu-pic').className"));

        Update(_set.Levels(1), hasBought: true);
        Assert.Contains("done", Text("screen().querySelector('.xu-pic').className"));
    }

    [Fact]
    public void A_finished_track_has_no_button()
    {
        Open(_set.Levels(2));

        Assert.Contains("Fully upgraded", Html(".xu-det"));
        Assert.DoesNotContain("gbtn", Html(".xu-det"));
        Assert.Equal("Your rack", Text("screen().querySelector('.tag').textContent"));
    }

    [Fact]
    public void A_track_shows_the_materials_its_next_step_needs()
    {
        Open();

        Assert.Equal("2", Text("(html('.xu-list').match(/class=\"needs\"[^]*?<\\/span>/)[0].match(/<img/g) || []).length"));

        Update(_set.Levels(2), hasBought: true);

        Assert.DoesNotContain("needs", Html(".xu-list"));
    }

    [Fact]
    public void The_same_data_again_writes_nothing()
    {
        Open();

        _engine.Execute("var drawn = screen().querySelector('.xu-list'); drawn.innerHTML = 'left alone'");
        Update(_set.Base, hasBought: false);
        Assert.Equal("left alone", Html(".xu-list"));

        Update(_set.Levels(1), hasBought: false);
        Assert.NotEqual("left alone", Html(".xu-list"));
    }

    [Fact]
    public void The_screen_shrinks_to_fit_a_small_window_both_ways()
    {
        _engine.Execute("resizeTo(1600, 408)");
        Open();
        Assert.Equal("0.5", Text("screen().style.zoom"));

        _engine.Execute("resizeTo(355, 940)");
        Assert.Equal("0.25", Text("screen().style.zoom"));
    }

    [Fact]
    public void Closing_takes_the_screen_away_and_says_so_once()
    {
        Open();
        Heard();

        _engine.Execute("click('.xu-x')");
        Call(UpgradePage.Close);

        Assert.Equal(new UpgradeCommand[] { new UpgradeCommand.Closed() }, Heard());
        Assert.Equal("null", Text("screen()"));
    }

    [Fact]
    public void The_nearest_part_shows_whatever_order_the_parts_come_in()
    {
        // Red is far and listed last, green is near.
        _engine.Execute("pixelsOf = { 'green.png': [0,200,0,255], 'green_d.png': [1,0,0,255], 'red.png': [200,0,0,255], 'red_d.png': [2,0,0,255] }");

        var set = Rack.Set(picture: new UpgradePicture(1, 1, new[] { new UpgradeLayer("Front", "green.png", "green_d.png", 0, 0, 1, 1), new UpgradeLayer("Back", "red.png", "red_d.png", 0, 0, 1, 1) }));

        Open(set.Base, set: set);

        Assert.Equal("200,0,0,255", Text("canvas('now').painted"));
        Assert.Equal("0,200,0,255", Text("canvas('next').painted"));
    }

    [Fact]
    public void Picking_another_track_does_not_paint_the_same_picture_again()
    {
        _engine.Execute("pixelsOf = { 'a.png': [1,1,1,255], 'a_d.png': [1,0,0,255] }");

        var set = Rack.Set(picture: new UpgradePicture(1, 1, new[] { new UpgradeLayer("Back", "a.png", "a_d.png", 0, 0, 1, 1) }));

        Open(set.Base, set: set);
        _engine.Execute("click('[data-t]', 'soil'); click('[data-t]', 'layers')");

        Assert.Equal("1", Text("canvas('now').paints"));
    }

    [Fact]
    public void A_missing_picture_is_logged_and_the_screen_still_works()
    {
        var set = Rack.Set(picture: new UpgradePicture(1, 1, new[] { new UpgradeLayer("Back", "gone.png", "gone_d.png", 0, 0, 1, 1) }));

        Heard();
        Open(set.Base, set: set);

        Assert.Contains(Heard(), command => command is UpgradeCommand.Diagnostic { Text: var text } && text.Contains("gone.png"));
        Assert.Contains("Second layer", Html(".xu-det"));
    }

    [Theory]
    [InlineData("slmod|toolkitupgrades|buy|layers")]
    [InlineData("slmod|toolkitupgrades|buy|layers|-1")]
    [InlineData("slmod|other|ready")]
    public void A_message_that_makes_no_sense_is_unknown(string message) => Assert.IsType<UpgradeCommand.Unknown>(UpgradeCommand.Parse(message));

    private static string Resource(string name)
    {
        using var stream = typeof(UpgradePageTests).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
