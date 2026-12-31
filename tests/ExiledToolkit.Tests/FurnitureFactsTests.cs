using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using Xunit;

namespace ExiledToolkit.Tests;

public class FurnitureFactsTests
{
    private static readonly Dictionary<string, string> Words = new()
    {
        ["ConstantText_Text_SR_Web_FurnitureDetail_0"] = "Furniture Slot",
        ["ConstantText_Text_SR_Web_FurnitureDetail_2"] = "Stamina Recovery",
        ["ConstantText_Text_SR_Web_FurnitureDetail_3"] = "Storage Capacity",
        ["ConstantText_Text_SR_Web_FurnitureDetail_5"] = "Power Capacity",
        ["ConstantText_Text_SR_Web_FurnitureDetail_13"] = "Power Consumption",
        ["ConstantText_Text_SR_Web_FurnitureDetail_16"] = "Freezer Rating",
        ["ConstantText_Text_SR_Web_FurnitureDetail_18"] = "Continuous Output",
        ["ConstantText_Text_SR_Web_FurnitureDetail_19"] = "Output per Use",
        ["ConstantText_Text_SR_Web_FurnitureDetail_26"] = "Max Durability",
        ["ConstantText_Text_SR_Web_FurnitureDetail_27"] = "Damage Reduction",
        ["ConstantText_Text_SR_Web_FurnitureDetail_34"] = "Daily",
        ["SlotType_Name_2"] = "Medium",
        ["AttributeStandard_Des_1"] = "Satiety",
        ["AttributeStandard_Des_2"] = "Morale",
        ["AttributeStandard_Des_3"] = "Stamina",
        ["AttributeStandard_Des_103"] = "Max Stamina",
        ["Yoga"] = "Do Yoga",
        ["Repair"] = "Repair",
    };

    private static string? Text(string key) => Words.GetValueOrDefault(key);

    private static string[] Lines(FurnitureFacts.Row row, bool isChinese = false) =>
        FurnitureFacts.Lines(row, Text, isChinese).Select(line => $"{line.Label}: {line.Value}").ToArray();

    private static FurnitureFacts.Row WithAction(string? changes, int dailyMax = 0, bool isConditional = false, string name = "Yoga") =>
        new() { Actions = new[] { new FurnitureFacts.Action(name, changes, dailyMax, isConditional) } };

    [Fact]
    public void A_yoga_mat_shows_its_size_and_what_yoga_gives_and_costs()
    {
        var row = WithAction("Morale:+12;Stamina:-10", dailyMax: 1) with { SlotType = 2 };

        Assert.Equal(new[] { "Furniture Slot: Medium", "Do Yoga: Morale +12, Stamina -10 (Daily)" }, Lines(row));
    }

    [Fact]
    public void An_action_you_can_repeat_does_not_say_daily() =>
        Assert.Equal(new[] { "Do Yoga: Max Stamina +2" }, Lines(WithAction("MaxStamina:+2")));

    [Theory]
    [InlineData("Satiety:-5;Stamina:-10")]
    [InlineData("")]
    [InlineData(null)]
    public void An_action_that_gives_nothing_is_left_out(string? changes) => Assert.Empty(Lines(WithAction(changes, name: "Repair")));

    [Fact]
    public void An_action_you_still_have_to_earn_is_left_out() => Assert.Empty(Lines(WithAction("Morale:+20", isConditional: true)));

    [Fact]
    public void A_stat_the_game_has_no_word_for_is_left_out_and_the_rest_stays() =>
        Assert.Equal(new[] { "Do Yoga: Morale +5" }, Lines(WithAction("Luck:+3;Morale:+5")));

    [Fact]
    public void Two_actions_with_the_same_words_make_one_line()
    {
        var action = new FurnitureFacts.Action("Yoga", "Morale:+5", 0, false);

        Assert.Single(Lines(new FurnitureFacts.Row { Actions = new[] { action, action } }));
    }

    [Fact]
    public void Chinese_puts_its_own_comma_between_the_changes() =>
        Assert.Equal(new[] { "Do Yoga: Morale +12、Stamina -10" }, Lines(WithAction("Morale:+12;Stamina:-10"), isChinese: true));

    [Theory]
    [InlineData(2, "Continuous Output: 12.5 W")]
    [InlineData(3, "Continuous Output: 12.5 W")]
    [InlineData(8, "Continuous Output: 12.5 W")]
    [InlineData(4, "Output per Use: 40 W")]
    [InlineData(5, "Power Capacity: 1000")]
    public void A_generator_or_battery_shows_the_number_it_works_by(int type, string expected) =>
        Assert.Equal(new[] { expected }, Lines(new FurnitureFacts.Row { ElectricalType = type, BasePower = 12.5f, InjectPower = 40, Capacity = 1000 }));

    [Fact]
    public void Storage_shows_its_grid_and_only_a_real_fridge_shows_a_freezer_rating()
    {
        var box = new FurnitureFacts.Row { BagWidth = 6, BagHeight = 4, ColdRate = 0.2f };

        Assert.Equal(new[] { "Storage Capacity: 6 x 4" }, Lines(box));
        Assert.Equal(new[] { "Storage Capacity: 6 x 4", "Freezer Rating: 5" }, Lines(box with { ColdRate = 5 }));
    }

    [Fact]
    public void A_bed_a_door_and_an_appliance_show_their_numbers()
    {
        Assert.Equal(new[] { "Stamina Recovery: 125%" }, Lines(new FurnitureFacts.Row { RestoreCoeff = 1.25f }));
        Assert.Equal(new[] { "Max Durability: 300", "Damage Reduction: 20%" }, Lines(new FurnitureFacts.Row { MaxHealth = 300, DefReduceCoeff = 0.2f }));
        Assert.Equal(new[] { "Power Consumption: 3 W" }, Lines(new FurnitureFacts.Row { PowerCost = 3 }));
    }

    [Fact]
    public void Durability_alone_says_nothing_about_a_plain_furniture() => Assert.Empty(Lines(new FurnitureFacts.Row { MaxHealth = 100 }));
}
