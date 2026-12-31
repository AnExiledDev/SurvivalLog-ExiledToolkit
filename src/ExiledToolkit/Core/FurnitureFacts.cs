using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Game;

/// <summary>One line about a furniture: "Do Yoga" and "Morale +12, Stamina -10".</summary>
public sealed record FurnitureLine(string Label, string Value);

/// <summary>What a furniture does, as lines ready to show. Toolkit 0.53.0 and newer.</summary>
public static partial class FurnitureFacts
{
    private const string DetailKey = "ConstantText_Text_SR_Web_FurnitureDetail_";

    private const int Solar = 2, Fuel = 3, Crank = 4, Battery = 5, Wind = 8, Lightning = 9;

    /// <summary>A storage keeps food at 0.2 without being a fridge, so only a real rating is worth a line.</summary>
    private const float LowestFreezerRating = 1f;

    /// <summary>The numbers the lines come from, straight from the game's tables.</summary>
    internal sealed record Row
    {
        public int SlotType { get; init; }

        public IReadOnlyList<Action> Actions { get; init; } = Array.Empty<Action>();

        public float PowerCost { get; init; }

        public int ElectricalType { get; init; }

        public float BasePower { get; init; }

        public float InjectPower { get; init; }

        public float Capacity { get; init; }

        public int BagWidth { get; init; }

        public int BagHeight { get; init; }

        public float ColdRate { get; init; }

        public float RestoreCoeff { get; init; }

        public float DefReduceCoeff { get; init; }

        public int MaxHealth { get; init; }
    }

    /// <summary>Something you can do at a furniture. Changes is the game's text, such as "Morale:+12;Stamina:-10".</summary>
    internal sealed record Action(string NameKey, string? Changes, int DailyMax, bool IsConditional);

    /// <summary>
    /// The size, then each action that gives you something, then the numbers. Text is the game's text for a key, null when
    /// it has none; a line whose words are missing is left out.
    /// </summary>
    internal static IReadOnlyList<FurnitureLine> Lines(Row row, Func<string, string?> text, bool isChinese)
    {
        var lines = new List<FurnitureLine>();

        void Add(int label, string? value)
        {
            if (value != null && text(DetailKey + label) is { } words && !lines.Any(line => line.Label == words)) lines.Add(new FurnitureLine(words, value));
        }

        Add(0, row.SlotType > 0 ? text("SlotType_Name_" + row.SlotType) : null);

        foreach (var action in row.Actions)
        {
            if (action.IsConditional || text(action.NameKey) is not { } name || ChangesOf(action.Changes, text, isChinese) is not { } changes) continue;

            var line = new FurnitureLine(name, action.DailyMax == 1 && text(DetailKey + 34) is { } daily ? $"{changes} ({daily})" : changes);

            if (!lines.Contains(line)) lines.Add(line);
        }

        Add(13, Watts(row.PowerCost));

        if (row.ElectricalType is Solar or Fuel or Wind) Add(18, Watts(row.BasePower));
        if (row.ElectricalType is Crank or Lightning) Add(19, Watts(row.InjectPower));
        if (row.ElectricalType == Battery && row.Capacity > 0) Add(5, Number(row.Capacity));
        if (row.BagWidth > 0 && row.BagHeight > 0) Add(3, $"{row.BagWidth} x {row.BagHeight}");
        if (row.ColdRate >= LowestFreezerRating) Add(16, Number(row.ColdRate));
        if (row.RestoreCoeff > 0) Add(2, Percent(row.RestoreCoeff));

        if (row.MaxHealth > 0 && row.DefReduceCoeff > 0)
        {
            Add(26, Number(row.MaxHealth));
            Add(27, Percent(row.DefReduceCoeff));
        }

        return lines;
    }

    /// <summary>"Morale +12, Stamina -10", or null for an action that only costs you something.</summary>
    internal static string? ChangesOf(string? changes, Func<string, string?> text, bool isChinese)
    {
        var parts = new List<string>();
        var givesSomething = false;

        foreach (var change in (changes ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var split = change.Split(':');

            if (split.Length != 2 || StatKey(split[0].Trim()) is not { } key || text(key) is not { } stat) continue;

            var amount = split[1].Trim();

            givesSomething |= amount.StartsWith("+", StringComparison.Ordinal);
            parts.Add($"{stat} {amount}");
        }

        return givesSomething ? JoinTexts.List(isChinese, parts) : null;
    }

    private static string? StatKey(string stat)
    {
        var id = stat switch
        {
            "Satiety" => 1,
            "Morale" => 2,
            "Stamina" => 3,
            "Vitality" => 4,
            "MaxSatiety" => 101,
            "MaxMorale" => 102,
            "MaxStamina" => 103,
            "MaxVitality" => 104,
            _ => 0,
        };

        return id == 0 ? null : "AttributeStandard_Des_" + id;
    }

    private static string? Watts(float power) => power > 0 ? Number(power) + " W" : null;

    private static string Percent(float share) => Number(share * 100) + "%";

    private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
