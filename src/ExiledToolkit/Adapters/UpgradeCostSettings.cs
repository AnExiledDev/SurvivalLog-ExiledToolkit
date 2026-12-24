using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using ExiledToolkit.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// The config settings for what each upgrade costs: &lt;Setting&gt;Materials and &lt;Setting&gt;Level for every
/// <see cref="UpgradeOption"/>. Mod Manager shows the materials as a list of items. Toolkit 0.49.0 and newer.
/// </summary>
public sealed class UpgradeCostSettings
{
    private const string MaterialsKey = "Materials";
    private const string LevelKey = "Level";

    private readonly string _section;
    private readonly IReadOnlyList<UpgradeOption> _options;
    private readonly IReadOnlyList<(ConfigEntry<string> Materials, ConfigEntry<int> Level)> _entries;

    /// <summary>Adds the settings to the mod's config, two for each upgrade.</summary>
    /// <param name="levelName">The level the upgrades need, such as "Planting level".</param>
    /// <param name="topLevel">The highest that level goes.</param>
    public UpgradeCostSettings(ConfigFile config, string section, IReadOnlyList<UpgradeOption> options, Phrase levelName, int topLevel)
    {
        _section = section;
        _options = options;
        _entries = options.Select(option => (
            config.Bind(section, option.Setting + MaterialsKey, option.Materials, new ConfigDescription(UpgradeCostNotes.Materials(option.Name), null, "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={ItemList.MostKinds}", $"ModManager.MaxCount={ItemList.MostOfOne}")),
            config.Bind(section, option.Setting + LevelKey, option.Level, new ConfigDescription(UpgradeCostNotes.Level(option.Name, levelName), new AcceptableValueRange<int>(0, topLevel))))).ToArray();
        Entries = _entries.SelectMany(pair => new ConfigEntryBase[] { pair.Materials, pair.Level }).ToArray();
    }

    /// <summary>Every setting, for <see cref="LiveSettings.Watch(Action, ConfigEntryBase[])"/>.</summary>
    public IReadOnlyList<ConfigEntryBase> Entries { get; }

    /// <summary>What the config holds now, in the order of the options.</summary>
    public IReadOnlyList<UpgradeChoice> Read() => _entries.Select(pair => new UpgradeChoice(pair.Materials.Value, pair.Level.Value)).ToArray();

    /// <summary>
    /// The answer to Mod Manager's Problem question: why an upgrade can't use its materials list, in the game's
    /// language, "" when it can, and null when the setting isn't one of these. Every item counts as known until the
    /// game has loaded its tables.
    /// </summary>
    public string? Problem(string section, string key)
    {
        if (section != _section) return null;

        for (var at = 0; at < _options.Count; at++)
        {
            if (key == _options[at].Setting + LevelKey) return "";

            if (key != _options[at].Setting + MaterialsKey) continue;

            var items = GameSingleton.Existing<ConfigManager>()?._Config_Item_Dict;
            Func<int, bool> isItem = items != null && items.Count > 0 ? items.ContainsKey : _ => true;

            return UpgradeCost.Of(_entries[at].Materials.Value, _options[at], isItem).Problem?.Reason.Pick(GameLanguage.IsChinese()) ?? "";
        }

        return null;
    }
}
