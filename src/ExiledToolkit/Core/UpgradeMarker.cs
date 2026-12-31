using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// How an upgraded piece is saved: as the game furniture it stands for, with its upgrades in the save's name field,
/// which the game only uses for the player. A save made this way loads without the Toolkit or the mod, as the game's
/// furniture. The upgrades are written by track name, so a mod can add steps and tracks later.
/// </summary>
internal static class UpgradeMarker
{
    public const string Start = "ExiledToolkit.Upgrades|";

    private const char Placed = 'a';
    private const char Packed = 'b';
    private const char Planted = 'c';

    /// <summary>The fields of one furniture save the swap reads and writes.</summary>
    public struct Fields
    {
        public int AgentConfigId;
        public bool IsBagFurniture;
        public int BagFurnitureConfigId;
        public int PlantFurnitureConfigId;
        public string? Name;
    }

    /// <summary>What a marker says: whose piece it is, its steps by track, and which ids were swapped.</summary>
    public sealed record Mark(string SetId, IReadOnlyDictionary<string, int> Steps, string Swapped);

    /// <summary>Swaps a piece's ids for the game's and marks the save. False when it is none of these sets' or already has a name.</summary>
    public static bool ToStock(ref Fields save, IEnumerable<UpgradeSet> sets)
    {
        if (!string.IsNullOrEmpty(save.Name)) return false;

        foreach (var set in sets)
        {
            var swapped = "";
            UpgradeLevels? levels = null;

            if (set.SavedLevelsOf(save.AgentConfigId) is { } placed)
            {
                levels = placed;
                save.AgentConfigId = set.StockFurnitureId;
                swapped += Placed;
            }

            if (save.IsBagFurniture && set.SavedLevelsOf(save.BagFurnitureConfigId) is { } packed)
            {
                levels = packed;
                save.BagFurnitureConfigId = set.StockFurnitureId;
                swapped += Packed;
            }

            if (levels == null) continue;

            if (set.FirstPlantId > 0 && save.PlantFurnitureConfigId >= set.FirstPlantId && save.PlantFurnitureConfigId < set.FirstPlantId + set.Combinations)
            {
                save.PlantFurnitureConfigId = set.StockPlantId;
                swapped += Planted;
            }

            save.Name = set.SavesAsStock?.Invoke() == true ? null : Start + set.Id + "|" + levels + "|" + swapped;

            return true;
        }

        return false;
    }

    /// <summary>Reads a marker, or null when the name is not one.</summary>
    public static Mark? Read(string? name)
    {
        if (name == null || !name.StartsWith(Start, StringComparison.Ordinal)) return null;

        var parts = name.Substring(Start.Length).Split('|');

        if (parts.Length != 3) return null;

        var steps = new Dictionary<string, int>();

        foreach (var entry in parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = entry.Split(':');

            if (pair.Length == 2 && int.TryParse(pair[1], NumberStyles.None, CultureInfo.InvariantCulture, out var count)) steps[pair[0]] = count;
        }

        return new Mark(parts[0], steps, parts[2]);
    }

    /// <summary>
    /// Turns a marked save back into the upgraded piece and takes the marker off. An id that no longer reads as the
    /// one that was written, because something else changed the save, is left alone.
    /// </summary>
    public static void FromStock(ref Fields save, UpgradeSet set, UpgradeLevels levels, string swapped)
    {
        if (swapped.Contains(Placed) && save.AgentConfigId == set.StockFurnitureId) save.AgentConfigId = levels.FurnitureId;

        if (swapped.Contains(Packed) && save.IsBagFurniture && save.BagFurnitureConfigId == set.StockFurnitureId) save.BagFurnitureConfigId = levels.FurnitureId;

        if (swapped.Contains(Planted) && save.PlantFurnitureConfigId == set.StockPlantId) save.PlantFurnitureConfigId = levels.PlantId;

        save.Name = null;
    }

    /// <summary>
    /// The upgrades of a piece saved with its upgraded id and no name, or null when it is none of these sets'. The swap
    /// should never let one through. If a write ever misses it, the id has no furniture row in a game that was just
    /// started, and the game drops the piece. A save with a name is left alone, like <see cref="ToStock"/> does.
    /// </summary>
    public static (UpgradeSet Set, UpgradeLevels Levels)? Unmarked(Fields save, IEnumerable<UpgradeSet> sets)
    {
        if (!string.IsNullOrEmpty(save.Name)) return null;

        foreach (var set in sets)
        {
            if (set.SavedLevelsOf(save.AgentConfigId) is { } placed) return (set, placed);

            if (save.IsBagFurniture && set.SavedLevelsOf(save.BagFurnitureConfigId) is { } packed) return (set, packed);
        }

        return null;
    }

    /// <summary>
    /// Turns an unmarked upgraded piece into the game furniture it stands for, with no marker, for when its rows can't be
    /// written. It loses its upgrades but stays in the home.
    /// </summary>
    public static void ToPlainStock(ref Fields save, UpgradeSet set)
    {
        ToStock(ref save, new[] { set });
        save.Name = null;
    }

    /// <summary>Whether this save still carries a marker its mod wants gone, because its uninstall setting is on.</summary>
    public static bool IsLeftOver(string? name, IEnumerable<UpgradeSet> sets) =>
        Read(name) is { } mark && sets.Any(set => set.Id == mark.SetId && set.SavesAsStock?.Invoke() == true);
}
