using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// Furniture the player can improve with materials. A mod hands over its furniture's upgrades (<see cref="UpgradeSet"/>)
/// and puts <see cref="ButtonId"/> on the furniture row, and gets the upgrade screen, the buying and the saving. What
/// an upgrade does stays with the mod, in the rows it writes and in <see cref="UpgradeSet.Changed"/>. Main thread only.
/// Toolkit 0.48.0 and newer.
/// </summary>
public static class FurnitureUpgrades
{
    /// <summary>The Upgrade button, for a furniture row's FurnitureFunc list. One button and one action serve every mod.</summary>
    public const int ButtonId = 990001;

    private static readonly FurnitureButton Button = new(ButtonId, "ExiledToolkit_Upgrade_", "../../Res/icon/icon_line_upgrade.png", UpgradeTexts.Button, UpgradeTexts.ButtonTip, UpgradeTexts.Doing);

    private static readonly Dictionary<string, UpgradeSet> Sets = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Dictionary<int, UpgradeLevels>> Made = new(StringComparer.Ordinal);

    /// <summary>
    /// The mod that crafts what an upgrade is short of, or null, which leaves its button off the upgrade screen. The
    /// last mod to set it wins. Toolkit 0.52.0 and newer.
    /// </summary>
    public static IUpgradeCrafter? Crafter { get; set; }

    internal static Action<string> Log { get; set; } = _ => { };

    internal static UpgradeRunner? Runner { get; set; }

    internal static IReadOnlyCollection<UpgradeSet> All => Sets.Values;

    /// <summary>
    /// Adds a furniture, or replaces the one with the same id, such as after a change of its materials in the settings.
    /// False when the set can't be used; the log says why.
    /// </summary>
    public static bool Register(UpgradeSet set)
    {
        if (set == null) throw new ArgumentNullException(nameof(set));

        var problem = set.Problem();

        if (problem == null && Sets.TryGetValue(set.Id, out var old) && !old.HasSameRows(set)) problem = "its ids or tracks changed while the game runs";

        if (problem == null && Sets.Values.Any(other => other.Id != set.Id && other.Overlaps(set))) problem = "its furniture ids belong to another mod's upgrades";

        if (problem != null)
        {
            Log($"the upgrades of {set.Id} from {set.Guid} can't be used: {problem}");

            return false;
        }

        Sets[set.Id] = set;
        Runner?.Refresh(set.Id);

        return true;
    }

    /// <summary>
    /// The mixes of upgrades that need a row, no upgrades first. A mod writes the rows of all of them again when the
    /// game loads its tables afresh or a setting changes their numbers. With a <see cref="UpgradeSet.BaseFurnitureId"/>
    /// the first one is that furniture's row, which the mod may not be the one to write.
    /// </summary>
    public static IReadOnlyList<UpgradeLevels> RowsInUse(string setId)
    {
        if (!Sets.TryGetValue(setId, out var set)) return Array.Empty<UpgradeLevels>();

        var rows = new List<UpgradeLevels> { set.Base };

        if (Made.TryGetValue(setId, out var made)) rows.AddRange(made.Values.Where(levels => levels.Code != 0));

        return rows;
    }

    /// <summary>The upgrades a furniture row stands for, or null when it is not an upgradable furniture.</summary>
    public static UpgradeLevels? LevelsOf(int furnitureId) => SetOf(furnitureId)?.LevelsOf(furnitureId);

    /// <summary>
    /// The row the furniture had with no upgrades, or the id it was handed for any other furniture. A mod that
    /// remembers furniture by its row should remember this one, since every upgrade changes the row.
    /// </summary>
    public static int BaseId(int furnitureId) => SetOf(furnitureId)?.BaseRow ?? furnitureId;

    /// <summary>Shows the upgrade screen for a placed piece. False when it isn't one that can be upgraded.</summary>
    public static bool Open(long instanceId) => Runner?.Open(instanceId) == true;

    /// <summary>
    /// Gives a placed piece this mix of upgrades for free, such as from a cheat. False when it isn't one that can be
    /// upgraded, it already has them, or this is a friend's game.
    /// </summary>
    public static bool Give(long instanceId, UpgradeLevels levels) => Runner?.Give(instanceId, levels) == true;

    /// <summary>
    /// Gives every placed piece of a furniture all its upgrades for free, for a mod's cheat. Returns how many got some
    /// and how many stand in the world, or null when no save is loaded. Toolkit 0.49.0 and newer.
    /// </summary>
    public static (int Upgraded, int Placed)? GiveAll(string setId)
    {
        var furnitures = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAllFurnitures();

        if (furnitures == null || Find(setId) is not { } set) return null;

        var full = set.With(set.Tracks.Select(track => new KeyValuePair<string, int>(track.Id, track.Steps.Count)));
        var placed = new List<long>();

        for (var at = 0; at < furnitures.Count; at++)
        {
            if (furnitures[at] is { } furniture && set.LevelsOf(furniture._AgentConfigId_k__BackingField) != null) placed.Add(furniture.InstanceId);
        }

        return (placed.Count(id => Give(id, full)), placed.Count);
    }

    /// <summary>
    /// Writes the button and its action into the game's tables. Call it with the mod's own rows, each time they are
    /// written. False when the game lacks the rows it copies or another mod holds the id, and then leave the button off.
    /// </summary>
    public static bool WriteButton(ConfigManager config) => Button.Write(config);

    internal static UpgradeSet? SetOf(int furnitureId)
    {
        foreach (var set in Sets.Values)
        {
            if (set.LevelsOf(furnitureId) != null) return set;
        }

        return null;
    }

    internal static UpgradeSet? Find(string setId) => Sets.TryGetValue(setId, out var set) ? set : null;

    /// <summary>Makes sure the rows of this mix are in the game's tables. False when the mod could not write them.</summary>
    internal static bool EnsureRows(ConfigManager? config, UpgradeSet set, UpgradeLevels levels)
    {
        if (config?._Config_Furniture_Dict is not { } furniture) return false;

        if (!furniture.ContainsKey(levels.FurnitureId) && (!set.WriteRows(levels) || !furniture.ContainsKey(levels.FurnitureId))) return false;

        if (!Made.TryGetValue(set.Id, out var made)) Made[set.Id] = made = new Dictionary<int, UpgradeLevels>();

        made[levels.Code] = levels;

        return true;
    }
}
