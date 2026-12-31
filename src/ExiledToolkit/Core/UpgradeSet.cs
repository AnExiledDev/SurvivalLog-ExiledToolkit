using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Upgrades;

/// <summary>Another upgrade that must be done first: this many steps of that track. Toolkit 0.48.0 and newer.</summary>
public sealed record UpgradeNeed(string Track, int Steps);

/// <summary>One upgrade the player pays for once. Toolkit 0.48.0 and newer.</summary>
/// <param name="Name">What the upgrade is called, such as "Second layer".</param>
/// <param name="Text">A sentence or two on what it adds.</param>
public sealed record UpgradeStep(Phrase Name, Phrase Text)
{
    /// <summary>What it costs, from the player's backpack and storage.</summary>
    public IReadOnlyList<ItemCount> Materials { get; init; } = Array.Empty<ItemCount>();

    /// <summary>The level it needs, read by <see cref="UpgradeSet.Level"/>. 0 needs none.</summary>
    public int Level { get; init; }

    /// <summary>Other upgrades that come first.</summary>
    public IReadOnlyList<UpgradeNeed> Needs { get; init; } = Array.Empty<UpgradeNeed>();
}

/// <summary>One line of upgrades, done in order, such as three layers one after another. Toolkit 0.48.0 and newer.</summary>
/// <param name="Id">Written into saves, so never change it. Small letters, digits and hyphens.</param>
/// <param name="Name">The heading on its row in the list.</param>
/// <param name="Icon">An svg element, drawn in the row's colour when it uses currentColor.</param>
/// <param name="Steps">New steps go at the end, so older saves keep their meaning.</param>
public sealed record UpgradeTrack(string Id, Phrase Name, string Icon, IReadOnlyList<UpgradeStep> Steps);

/// <summary>One line of the stats under the picture. Toolkit 0.48.0 and newer.</summary>
/// <param name="Id">Tells the stat apart from the others.</param>
/// <param name="Name">What it measures.</param>
/// <param name="Value">What it reads now, such as "+20%".</param>
/// <param name="Worth">Higher is better for the player. A step that lowers it shows the change as a cost.</param>
public sealed record UpgradeStat(string Id, Phrase Name, FilledPhrase Value, double Worth);

/// <summary>
/// One part of the picture: its image and a depth image of the same size (red * 256 + green, small is near), and where
/// it goes. The parts are listed back to front. Toolkit 0.48.0 and newer.
/// </summary>
public sealed record UpgradeLayer(string Name, string Image, string Depth, int X, int Y, int Width, int Height);

/// <summary>The furniture's picture, put together from the parts its upgrades show. Toolkit 0.48.0 and newer.</summary>
public sealed record UpgradePicture(int Width, int Height, IReadOnlyList<UpgradeLayer> Layers);

/// <summary>
/// A furniture the player can upgrade, piece by piece. Every mix of upgrades is a furniture row of its own, made when a
/// piece first needs it, so the game reads the right numbers everywhere without knowing about upgrades. Hand it to
/// <see cref="FurnitureUpgrades.Register"/>. Toolkit 0.48.0 and newer.
/// </summary>
public sealed class UpgradeSet
{
    /// <summary>The mod's plugin GUID.</summary>
    public string Guid { get; init; } = "";

    /// <summary>Written into saves, so never change it. Letters, digits, dots and hyphens.</summary>
    public string Id { get; init; } = "";

    /// <summary>The furniture's name, at the top of the screen.</summary>
    public Phrase Title { get; init; }

    /// <summary>
    /// The furniture row with no upgrades. The rows after it, <see cref="Combinations"/> in all, belong to the set, so
    /// the mod must keep those ids free.
    /// </summary>
    public int FirstFurnitureId { get; init; }

    /// <summary>
    /// The furniture row with no upgrades when it isn't at <see cref="FirstFurnitureId"/>, such as a furniture the game
    /// already has, or 0. A piece without upgrades is then never touched in a save, and nothing uses the row at
    /// <see cref="FirstFurnitureId"/>. Toolkit 0.53.0 and newer.
    /// </summary>
    public int BaseFurnitureId { get; init; }

    /// <summary>The same for the plant rows of a furniture that grows plants, or 0 when it has none.</summary>
    public int FirstPlantId { get; init; }

    /// <summary>The game furniture a save names in its place, so the save still loads without the mod.</summary>
    public int StockFurnitureId { get; init; }

    /// <summary>The game's plant row a save names in its place, when it has one.</summary>
    public int StockPlantId { get; init; }

    public IReadOnlyList<UpgradeTrack> Tracks { get; init; } = Array.Empty<UpgradeTrack>();

    /// <summary>The player's level that <see cref="UpgradeStep.Level"/> is checked against. Null when no step needs one.</summary>
    public Func<int>? Level { get; init; }

    /// <summary>That level in words, with {0} for the number: "Planting level {0}".</summary>
    public Phrase? LevelText { get; init; }

    /// <summary>The stats of a piece with these upgrades, always the same ones in the same order.</summary>
    public Func<UpgradeLevels, IReadOnlyList<UpgradeStat>> Stats { get; init; } = _ => Array.Empty<UpgradeStat>();

    public UpgradePicture? Picture { get; init; }

    /// <summary>The label on the picture of a finished piece, such as "Your rack". The title when it is null.</summary>
    public Phrase? Yours { get; init; }

    /// <summary>The names of the picture's parts a piece with these upgrades shows.</summary>
    public Func<UpgradeLevels, IReadOnlyList<string>> Shown { get; init; } = _ => Array.Empty<string>();

    /// <summary>
    /// Writes the furniture row (and the plant row) for this mix of upgrades at the ids it is handed. It can be called
    /// again for rows that are already there. False when it could not, and then the piece stays as it was.
    /// </summary>
    public Func<UpgradeLevels, bool> WriteRows { get; init; } = _ => false;

    /// <summary>A placed piece got an upgrade: its instance id, and its upgrades before and after. Runs on the main thread, on every player's game.</summary>
    public Action<long, UpgradeLevels, UpgradeLevels>? Changed { get; init; }

    /// <summary>True while the mod's uninstall setting is on: pieces are then saved as plain game furniture, upgrades and all marks gone.</summary>
    public Func<bool>? SavesAsStock { get; init; }

    /// <summary>How many mixes of upgrades there are, no upgrades included.</summary>
    public int Combinations => Tracks.Aggregate(1, (product, track) => product * (track.Steps.Count + 1));

    /// <summary>No upgrades.</summary>
    public UpgradeLevels Base => new(this, new int[Tracks.Count]);

    /// <summary>The upgrades of a furniture row, or null when the row is not one of this set's.</summary>
    public UpgradeLevels? LevelsOf(int furnitureId)
    {
        if (BaseFurnitureId > 0 && furnitureId == BaseFurnitureId) return Base;

        var code = furnitureId - FirstFurnitureId;

        return code < (BaseFurnitureId > 0 ? 1 : 0) || code >= Combinations ? null : FromCode(code);
    }

    /// <summary>The upgrades of a row the Toolkit saves, or null. A piece still on a separate base row saves itself.</summary>
    internal UpgradeLevels? SavedLevelsOf(int furnitureId) => BaseFurnitureId > 0 && furnitureId == BaseFurnitureId ? null : LevelsOf(furnitureId);

    /// <summary>The furniture row with no upgrades.</summary>
    internal int BaseRow => BaseFurnitureId > 0 ? BaseFurnitureId : FirstFurnitureId;

    /// <summary>Whether the two sets would both claim a furniture row.</summary>
    internal bool Overlaps(UpgradeSet other) =>
        FirstFurnitureId < other.FirstFurnitureId + other.Combinations && other.FirstFurnitureId < FirstFurnitureId + Combinations ||
        other.IsInRange(BaseRow) || IsInRange(other.BaseRow) || BaseRow == other.BaseRow;

    private bool IsInRange(int furnitureId) => furnitureId >= FirstFurnitureId && furnitureId < FirstFurnitureId + Combinations;

    /// <summary>Steps done on each named track. Names it doesn't know are skipped, and a number too high counts as all of them.</summary>
    public UpgradeLevels With(IEnumerable<KeyValuePair<string, int>> steps)
    {
        var done = new int[Tracks.Count];

        foreach (var (track, count) in steps)
        {
            var at = IndexOf(track);

            if (at >= 0) done[at] = Math.Clamp(count, 0, Tracks[at].Steps.Count);
        }

        return new UpgradeLevels(this, done);
    }

    internal int IndexOf(string track)
    {
        for (var at = 0; at < Tracks.Count; at++)
        {
            if (Tracks[at].Id == track) return at;
        }

        return -1;
    }

    private UpgradeLevels FromCode(int code)
    {
        var done = new int[Tracks.Count];

        for (var at = 0; at < done.Length; at++)
        {
            var size = Tracks[at].Steps.Count + 1;

            done[at] = code % size;
            code /= size;
        }

        return new UpgradeLevels(this, done);
    }

    /// <summary>Why the set can't be used, or null when it can.</summary>
    internal string? Problem()
    {
        if (string.IsNullOrEmpty(Guid)) return "it has no plugin GUID";

        if (!IsId(Id, allowDots: true)) return "its id can only have letters, digits, dots and hyphens";

        if (Tracks.Count == 0) return "it has no upgrades";

        if (FirstFurnitureId <= 0 || StockFurnitureId <= 0) return "it needs its first furniture id and a game furniture id";

        if (FirstPlantId > 0 != StockPlantId > 0) return "it needs both plant row ids or neither";

        if (Tracks.Aggregate(1L, (product, track) => Math.Min(int.MaxValue, product * (track.Steps.Count + 1))) > MostCombinations) return $"it has more than {MostCombinations} mixes of upgrades";

        if (BaseFurnitureId < 0 || BaseFurnitureId > 0 && IsInRange(BaseFurnitureId)) return "its base furniture id is one of the ids kept for its upgrades";

        if (BaseFurnitureId > 0 && FirstPlantId > 0) return "a furniture that grows plants can't have a separate base furniture id";

        foreach (var track in Tracks)
        {
            if (!IsId(track.Id, allowDots: false)) return $"the track id \"{track.Id}\" can only have letters, digits and hyphens";

            if (track.Steps.Count == 0) return $"the track {track.Id} has no steps";

            if (Tracks.Count(other => other.Id == track.Id) > 1) return $"two tracks are called {track.Id}";

            foreach (var need in track.Steps.SelectMany(step => step.Needs))
            {
                var at = IndexOf(need.Track);

                if (at < 0 || need.Steps < 1 || need.Steps > Tracks[at].Steps.Count) return $"the track {track.Id} needs {need.Steps} steps of {need.Track}, which there aren't";
            }
        }

        return null;
    }

    /// <summary>Whether a set registered again still means the same ids, so pieces already in the world stay right.</summary>
    internal bool HasSameRows(UpgradeSet other) =>
        FirstFurnitureId == other.FirstFurnitureId && BaseFurnitureId == other.BaseFurnitureId && FirstPlantId == other.FirstPlantId &&
        Tracks.Select(track => (track.Id, track.Steps.Count)).SequenceEqual(other.Tracks.Select(track => (track.Id, track.Steps.Count)));

    internal const int MostCombinations = 5000;

    private static bool IsId(string id, bool allowDots) =>
        id.Length > 0 && id.All(letter => letter is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' || (allowDots && letter == '.'));
}

/// <summary>How many steps of each track one piece of furniture has done. Never changes. Toolkit 0.48.0 and newer.</summary>
public sealed class UpgradeLevels : IEquatable<UpgradeLevels>
{
    private readonly UpgradeSet _set;
    private readonly int[] _done;

    internal UpgradeLevels(UpgradeSet set, int[] done)
    {
        _set = set;
        _done = done;
    }

    /// <summary>Steps done on this track, 0 when none are or there is no such track.</summary>
    public int this[string track] => _set.IndexOf(track) is >= 0 and var at ? _done[at] : 0;

    /// <summary>The furniture row for this mix.</summary>
    public int FurnitureId => Code is var code && code == 0 ? _set.BaseRow : _set.FirstFurnitureId + code;

    /// <summary>The plant row for this mix, or 0 when the furniture grows nothing.</summary>
    public int PlantId => _set.FirstPlantId == 0 ? 0 : _set.FirstPlantId + Code;

    /// <summary>The next step of this track, or null when it is finished.</summary>
    public UpgradeStep? Next(string track)
    {
        var at = _set.IndexOf(track);

        return at < 0 || _done[at] >= _set.Tracks[at].Steps.Count ? null : _set.Tracks[at].Steps[_done[at]];
    }

    /// <summary>The same mix with one more step of this track.</summary>
    public UpgradeLevels After(string track)
    {
        if (Next(track) == null) return this;

        var done = (int[])_done.Clone();

        done[_set.IndexOf(track)]++;

        return new UpgradeLevels(_set, done);
    }

    /// <summary>Which mix this is, counted up from no upgrades at 0.</summary>
    internal int Code
    {
        get
        {
            var code = 0;

            for (var at = _done.Length - 1; at >= 0; at--) code = code * (_set.Tracks[at].Steps.Count + 1) + _done[at];

            return code;
        }
    }

    public bool Equals(UpgradeLevels? other) => other != null && _set.Id == other._set.Id && _done.SequenceEqual(other._done);

    public override bool Equals(object? obj) => Equals(obj as UpgradeLevels);

    public override int GetHashCode() => Code;

    public override string ToString() => string.Join(",", _set.Tracks.Select((track, at) => track.Id + ":" + _done[at]));
}
