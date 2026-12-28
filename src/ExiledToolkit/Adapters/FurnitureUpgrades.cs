using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ExiledToolkit.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;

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

    private const int PlantButton = 1610;
    private const string ButtonIcon = "../../Res/icon/icon_line_upgrade.png";
    private const string BackingField = "_k__BackingField";

    private static readonly Dictionary<string, UpgradeSet> Sets = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Dictionary<int, UpgradeLevels>> Made = new(StringComparer.Ordinal);
    private static readonly HashSet<IntPtr> OurButtonRows = new();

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

        if (problem == null && Sets.Values.Any(other => other.Id != set.Id && Overlaps(other, set))) problem = "its furniture ids belong to another mod's upgrades";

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
    /// game loads its tables afresh or a setting changes their numbers.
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
    public static int BaseId(int furnitureId) => SetOf(furnitureId)?.FirstFurnitureId ?? furnitureId;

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
    public static bool WriteButton(ConfigManager config)
    {
        var buttons = config?._Config_FurnitureFunc_Dict;
        var actions = config?._Config_Action_Dict;

        if (config == null || buttons == null || actions == null) return false;

        if (!buttons.ContainsKey(PlantButton) || buttons[PlantButton] is not { } stockButton) return false;

        if (!actions.ContainsKey(PlantButton) || actions[PlantButton] is not { } stockAction) return false;

        var hasButton = buttons.ContainsKey(ButtonId);
        var hasAction = actions.ContainsKey(ButtonId);

        if (hasButton && !OurButtonRows.Contains(buttons[ButtonId].Pointer) || hasAction && !OurButtonRows.Contains(actions[ButtonId].Pointer)) return false;

        WriteButtonText(config);

        if (hasButton && hasAction) return true;

        var action = new Config_Action();

        // The action is the game's "plant" one, which walks the player over and then runs the step UpgradeButton hooks.
        CopyAll(stockAction, action);
        action._ID_k__BackingField = ButtonId;
        action._Name_k__BackingField = Key("Button");
        action._Name_Local_k__BackingField = UpgradeTexts.Button.Zh;
        action._NameDoing_k__BackingField = Key("Doing");
        action._NameDoing_Local_k__BackingField = UpgradeTexts.Doing.Zh;
        action._WebIcon_k__BackingField = ButtonIcon;
        action._FmodPath_k__BackingField = "";
        actions[ButtonId] = action;
        OurButtonRows.Add(action.Pointer);

        var button = new Config_FurnitureFunc();
        var run = new Il2CppInts();

        run.Add(ButtonId);
        CopyAll(stockButton, button);
        button._ID_k__BackingField = ButtonId;
        button._BtnName_k__BackingField = Key("Button");
        button._BtnName_Local_k__BackingField = UpgradeTexts.Button.Zh;
        button._BtnTips_k__BackingField = Key("ButtonTip");
        button._BtnTips_Local_k__BackingField = UpgradeTexts.ButtonTip.Zh;
        button._BtnIcon_k__BackingField = ButtonIcon;
        button._ActionIds_k__BackingField = run;
        buttons[ButtonId] = button;
        OurButtonRows.Add(button.Pointer);

        Claims.AddedRows(Plugin.Guid, nameof(Config_Action), new[] { ButtonId });
        Claims.AddedRows(Plugin.Guid, nameof(Config_FurnitureFunc), new[] { ButtonId });

        return true;
    }

    internal static UpgradeSet? SetOf(int furnitureId)
    {
        foreach (var set in Sets.Values)
        {
            if (furnitureId >= set.FirstFurnitureId && furnitureId < set.FirstFurnitureId + set.Combinations) return set;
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

    private static void WriteButtonText(ConfigManager config)
    {
        if (GameText.Of(config) is not { } text) return;

        text.Write(Key("Button"), UpgradeTexts.Button);
        text.Write(Key("ButtonTip"), UpgradeTexts.ButtonTip);
        text.Write(Key("Doing"), UpgradeTexts.Doing);
    }

    private static string Key(string part) => "ExiledToolkit_Upgrade_" + part;

    private static bool Overlaps(UpgradeSet one, UpgradeSet other) =>
        one.FirstFurnitureId < other.FirstFurnitureId + other.Combinations && other.FirstFurnitureId < one.FirstFurnitureId + one.Combinations;

    private static void CopyAll(object from, object to)
    {
        foreach (var property in to.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.CanRead && property.CanWrite && property.Name.EndsWith(BackingField, StringComparison.Ordinal)) property.SetValue(to, property.GetValue(from));
        }
    }
}
