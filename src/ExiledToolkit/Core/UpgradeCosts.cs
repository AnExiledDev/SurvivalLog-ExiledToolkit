using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Core;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Upgrades;

/// <summary>One upgrade as the mod ships it, with a cost the player can change in the settings. Toolkit 0.49.0 and newer.</summary>
/// <param name="Track">The id of the track it is a step of. The steps of a track are listed in the order they are done.</param>
/// <param name="Setting">Its name in the config file, before "Materials" and "Level". Never change it, or players lose what they set.</param>
/// <param name="Name">What the upgrade is called.</param>
/// <param name="Text">A sentence or two on what it adds.</param>
/// <param name="Materials">What it costs by default, as item id:count pairs.</param>
/// <param name="Level">The level it needs by default. 0 needs none.</param>
/// <param name="Need">Another upgrade that must be done first.</param>
public sealed record UpgradeOption(string Track, string Setting, Phrase Name, Phrase Text, string Materials, int Level, UpgradeNeed? Need = null);

/// <summary>What the player set for one upgrade. Toolkit 0.49.0 and newer.</summary>
public sealed record UpgradeChoice(string Materials, int Level);

/// <summary>What one upgrade costs: each piece of its materials, and why the player's list could not be used. Toolkit 0.49.0 and newer.</summary>
public sealed record UpgradeCost(IReadOnlyList<int> Materials, ItemListProblem? Problem)
{
    /// <summary>The player's list, or the default when it can't be read or names an item the game doesn't have. "none" makes the upgrade free.</summary>
    public static UpgradeCost Of(string? text, UpgradeOption option, Func<int, bool> isItem)
    {
        if (ItemList.IsNone(text)) return new UpgradeCost(Array.Empty<int>(), null);

        if (!ItemList.TryParse(text, out var materials, out var problem)) return Default(problem.En, UpgradeTexts.Unreadable.With(problem));

        if (materials.FirstOrDefault(id => !isItem(id)) is var missing and > 0) return Default($"the game has no item {missing}", UpgradeTexts.NoSuchItem.With(missing));

        return new UpgradeCost(materials, null);

        UpgradeCost Default(string log, FilledPhrase reason) => new(ItemList.Standard(option.Materials), new ItemListProblem($"the materials '{text}' cannot be used: {log}", reason));
    }
}

/// <summary>
/// What every upgrade of a furniture costs with the player's settings: the steps for its <see cref="UpgradeTrack"/>s, and
/// the materials a piece gives back when it is taken down. Toolkit 0.49.0 and newer.
/// </summary>
public sealed class UpgradeCosts
{
    private readonly IReadOnlyList<UpgradeChoice> _choices;

    /// <param name="options">Every upgrade, track by track.</param>
    /// <param name="choices">What the player set for each, in the same order.</param>
    /// <param name="isItem">Whether the game has this item.</param>
    public UpgradeCosts(IReadOnlyList<UpgradeOption> options, IReadOnlyList<UpgradeChoice> choices, Func<int, bool> isItem)
    {
        if (options.Count != choices.Count) throw new ArgumentException($"{options.Count} upgrades have {choices.Count} choices", nameof(choices));

        Options = options;
        _choices = choices;
        Costs = options.Select((option, at) => UpgradeCost.Of(choices[at].Materials, option, isItem)).ToArray();
    }

    public IReadOnlyList<UpgradeOption> Options { get; }

    /// <summary>One for each of <see cref="Options"/>, in the same order.</summary>
    public IReadOnlyList<UpgradeCost> Costs { get; }

    /// <summary>The upgrades that keep their default materials because the player's list can't be used, and why.</summary>
    public IEnumerable<(UpgradeOption Option, ItemListProblem Problem)> Problems =>
        Options.Select((option, at) => (option, Costs[at].Problem)).Where(pair => pair.Problem != null).Select(pair => (pair.option, pair.Problem!));

    /// <summary>The steps of a track, for its <see cref="UpgradeTrack"/>.</summary>
    public IReadOnlyList<UpgradeStep> Steps(string track) => At(track).Select(at => new UpgradeStep(Options[at].Name, Options[at].Text)
    {
        Materials = ItemList.Count(Costs[at].Materials),
        Level = _choices[at].Level,
        Needs = Options[at].Need is { } need ? new[] { need } : Array.Empty<UpgradeNeed>(),
    }).ToArray();

    /// <summary>
    /// The share of every upgrade on a piece that it gives back when it is taken down, each item once per piece. Put it
    /// in the furniture row's RemoveGet, after what the piece itself gives back.
    /// </summary>
    public IReadOnlyList<int> GivenBack(UpgradeLevels levels, int percent)
    {
        var spent = Options.Select(option => option.Track).Distinct()
            .SelectMany(track => At(track).Take(levels[track]))
            .SelectMany(at => Costs[at].Materials)
            .ToArray();

        return spent.Length == 0 ? spent : ItemList.GivenBack(spent, percent);
    }

    private IEnumerable<int> At(string track) => Enumerable.Range(0, Options.Count).Where(at => Options[at].Track == track);
}
