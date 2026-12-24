using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using ExiledToolkit.Core;
using ExiledToolkit.Kit;

namespace ExiledToolkit;

/// <summary>Why a list of items from the settings can't be used: a line for the log, and the reason to show the player. Toolkit 0.49.0 and newer.</summary>
public sealed record ItemListProblem(string Log, FilledPhrase Reason);

/// <summary>
/// Items as the player writes them in a setting, id:count pairs ("20004:4, 20104:2"), and as the game's tables hold
/// them, each id once per piece. Toolkit 0.49.0 and newer.
/// </summary>
public static class ItemList
{
    /// <summary>The most different materials a recipe in the game asks for, so the crafting menu has room for them.</summary>
    public const int MostKinds = 7;

    /// <summary>The most of one item a list can ask for.</summary>
    public const int MostOfOne = 99;

    /// <summary>The word a list holds when it should have no items.</summary>
    public const string None = "none";

    /// <summary>Whether the player wrote <see cref="None"/>.</summary>
    public static bool IsNone(string? text) => (text ?? "").Trim().Equals(None, StringComparison.OrdinalIgnoreCase);

    /// <summary>The items in <paramref name="text"/>, each id once per piece, or why it can't be read.</summary>
    public static bool TryParse(string? text, out int[] pieces, [NotNullWhen(false)] out FilledPhrase? problem)
    {
        pieces = Array.Empty<int>();
        problem = null;

        var pairs = (text ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Trim()).Where(pair => pair.Length > 0).ToList();

        if (pairs.Count == 0)
        {
            problem = ItemListTexts.Empty.With();

            return false;
        }

        var counts = new Dictionary<int, int>();
        var order = new List<int>();

        foreach (var pair in pairs)
        {
            var parts = pair.Split(':');

            if (parts.Length != 2 || !int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) || !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count))
            {
                problem = ItemListTexts.NotAPair.With(pair);

                return false;
            }

            if (id <= 0 || count < 1 || count > MostOfOne)
            {
                problem = ItemListTexts.OutOfRange.With(pair, MostOfOne);

                return false;
            }

            if (!counts.ContainsKey(id)) order.Add(id);

            counts[id] = counts.TryGetValue(id, out var had) ? had + count : count;

            if (counts[id] > MostOfOne)
            {
                problem = ItemListTexts.TooManyOfOne.With(id, counts[id], MostOfOne);

                return false;
            }
        }

        if (order.Count > MostKinds)
        {
            problem = ItemListTexts.TooManyKinds.With(order.Count, MostKinds);

            return false;
        }

        pieces = order.SelectMany(id => Enumerable.Repeat(id, counts[id])).ToArray();

        return true;
    }

    /// <summary>A default list the mod itself writes, so one that doesn't parse is the mod's own mistake and throws.</summary>
    public static int[] Standard(string text) => TryParse(text, out var pieces, out var problem) ? pieces : throw new ArgumentException($"the default list '{text}' does not parse: {problem}", nameof(text));

    /// <summary>Pieces written back the way the settings hold them, "20102:3,20104:2", in the order they first appear.</summary>
    public static string Pairs(IEnumerable<int> pieces) => string.Join(",", Count(pieces).Select(item => FormattableString.Invariant($"{item.Id}:{item.Count}")));

    /// <summary>How many of each item there are, in the order they first appear.</summary>
    public static IReadOnlyList<ItemCount> Count(IEnumerable<int> pieces) => pieces.GroupBy(id => id).Select(group => new ItemCount(group.Key, group.Count())).ToArray();

    /// <summary>
    /// What taking something apart gives back: <paramref name="percent"/> of the pieces it was made from. Each item
    /// gives back its share rounded down, then ones whose share was rounded down give one more, in the order listed,
    /// until that share of all the pieces (at least one, unless the share is 0) is back. No item comes back more than
    /// it went in.
    /// </summary>
    public static int[] GivenBack(IReadOnlyList<int> pieces, int percent)
    {
        var share = Math.Clamp(percent, 0, 100);
        var items = Count(pieces);
        var back = items.Select(item => item.Count * share / 100).ToArray();
        var wanted = Math.Max(1, pieces.Count * share / 100);
        var total = back.Sum();

        for (var at = 0; at < items.Count && total < wanted; at++)
        {
            if (items[at].Count * share % 100 == 0) continue;

            back[at]++;
            total++;
        }

        return items.SelectMany((item, at) => Enumerable.Repeat(item.Id, back[at])).ToArray();
    }
}
