using ExiledToolkit.Core;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using Xunit;

namespace ExiledToolkit.Tests;

public sealed class UpgradeCostTests
{
    private static readonly UpgradeOption[] Options =
    {
        new("layers", "Second", new Phrase("Second layer", "第二层"), new Phrase("More room.", "更多空间。"), "20106:6, 20361:4", 2),
        new("layers", "Third", new Phrase("Third layer", "第三层"), new Phrase("Even more room.", "空间更大。"), "20106:3", 4),
        new("soil", "Compost", new Phrase("Compost", "堆肥土"), new Phrase("Grows faster.", "生长更快。"), "15501:10", 0, new UpgradeNeed("layers", 1)),
    };

    private static UpgradeCosts Costs(string second = "20106:6, 20361:4", int level = 2, Func<int, bool>? isItem = null) =>
        new(Options, new[] { new UpgradeChoice(second, level), new UpgradeChoice("20106:3", 4), new UpgradeChoice("15501:10", 0) }, isItem ?? (_ => true));

    [Fact]
    public void A_list_counts_each_item_and_adds_up_one_listed_twice()
    {
        Assert.True(ItemList.TryParse("20004:2; 20104:1, 20004:3", out var pieces, out _));
        Assert.Equal(new[] { new ItemCount(20004, 5), new ItemCount(20104, 1) }, ItemList.Count(pieces));
        Assert.Equal("20004:5,20104:1", ItemList.Pairs(pieces));
    }

    [Theory]
    [InlineData("", "it lists no materials")]
    [InlineData("planks", "'planks' is not written as item id:count")]
    [InlineData("20004:0", "'20004:0' needs an item id above 0 and a count from 1 to 99")]
    [InlineData("20004:100", "'20004:100' needs an item id above 0 and a count from 1 to 99")]
    [InlineData("20004:60, 20004:40", "item 20004 is listed 100 times, more than 99")]
    [InlineData("1:1,2:1,3:1,4:1,5:1,6:1,7:1,8:1", "it lists 8 different materials, more than the 7 a recipe can show")]
    public void A_list_that_cannot_be_used_says_why(string text, string why)
    {
        Assert.False(ItemList.TryParse(text, out var pieces, out var problem));
        Assert.Empty(pieces);
        Assert.Equal(why, problem.En);
    }

    [Theory]
    [InlineData("20004:5,20104:3", 50, "20004:3,20104:1")]
    [InlineData("20004:1", 1, "20004:1")]
    [InlineData("20004:5,20104:3", 100, "20004:5,20104:3")]
    [InlineData("20004:5,20104:3", 250, "20004:5,20104:3")]
    [InlineData("20004:5,20104:3", 0, "")]
    public void Taking_something_apart_gives_back_its_share(string made, int percent, string back) =>
        Assert.Equal(back, ItemList.Pairs(ItemList.GivenBack(ItemList.Standard(made), percent)));

    [Fact]
    public void The_steps_of_a_track_carry_what_the_player_set()
    {
        var costs = Costs("20104:7", level: 9);

        Assert.Equal(new[] { "Second layer", "Third layer" }, costs.Steps("layers").Select(step => step.Name.En));
        Assert.Equal(new[] { new ItemCount(20104, 7) }, costs.Steps("layers")[0].Materials);
        Assert.Equal(9, costs.Steps("layers")[0].Level);
        Assert.Empty(costs.Steps("layers")[0].Needs);
        Assert.Equal(new UpgradeNeed("layers", 1), Assert.Single(Assert.Single(costs.Steps("soil")).Needs));
        Assert.Empty(costs.Problems);
    }

    [Fact]
    public void None_makes_an_upgrade_free()
    {
        var costs = Costs(" None ");

        Assert.Empty(costs.Steps("layers")[0].Materials);
        Assert.Empty(costs.Problems);
    }

    [Theory]
    [InlineData("planks", "the materials 'planks' cannot be used: 'planks' is not written as item id:count", "这份清单无法读取（「planks」没有写成「物品编号:数量」），这项升级会改用默认材料。")]
    [InlineData("20106:1, 999:1", "the materials '20106:1, 999:1' cannot be used: the game has no item 999", "游戏里没有物品 999，这项升级会改用默认材料。")]
    public void A_bad_list_falls_back_to_the_default_and_says_so(string text, string log, string reason)
    {
        var costs = Costs(text, isItem: id => id != 999);
        var (option, problem) = Assert.Single(costs.Problems);

        Assert.Equal("Second", option.Setting);
        Assert.Equal(log, problem.Log);
        Assert.Equal(reason, problem.Reason.Zh);
        Assert.Equal(new[] { new ItemCount(20106, 6), new ItemCount(20361, 4) }, costs.Steps("layers")[0].Materials);
    }

    [Fact]
    public void A_piece_gives_back_a_share_of_the_upgrades_it_has_and_no_others()
    {
        var set = Rack.Set();
        var costs = Costs();

        Assert.Empty(costs.GivenBack(set.Base, 50));
        Assert.Equal("20106:3,20361:2", ItemList.Pairs(costs.GivenBack(set.Levels(layers: 1), 50)));
        Assert.Equal("20106:4,20361:2,15501:5", ItemList.Pairs(costs.GivenBack(set.Levels(layers: 2, soil: 1), 50)));
        Assert.Empty(costs.GivenBack(set.Levels(layers: 2, soil: 1), 0));
    }

    [Fact]
    public void The_setting_descriptions_name_the_upgrade_and_its_level_in_both_languages()
    {
        Assert.Equal(
            "What the Compost upgrade costs, written as item id:count pairs split by commas. none makes it free. Up to 7 different items, up to 99 of each. A list the game cannot use falls back to the default, and LogOutput.log says why.\n" +
            "升级「堆肥土」所需的材料，写成「物品id:数量」，用逗号隔开。写 none 表示免费。最多 7 种物品，每种最多 99 个。游戏用不了的清单会改用默认值，原因写在 LogOutput.log 里。",
            UpgradeCostNotes.Materials(Options[2].Name));
        Assert.Equal(
            "The Planting level the Compost upgrade needs. 0 needs none.\n升级「堆肥土」需要的种植等级。0 表示没有要求。",
            UpgradeCostNotes.Level(Options[2].Name, new Phrase("Planting level", "种植等级")));
    }
}
