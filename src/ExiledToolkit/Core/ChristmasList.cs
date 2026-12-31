using System;
using System.Collections.Generic;

namespace ExiledToolkit.Core;

/// <summary>A Christmas look a mod gives one of its pieces: the furniture id, its normal model and its Christmas one.</summary>
internal sealed record ChristmasEntry(int FurnitureId, string ResName, string ChristmasResName);

/// <summary>
/// The game's Christmas DLC row has two lists that go together by position: furniture ids and the models they get.
/// This puts the mods' pieces on them.
/// </summary>
internal static class ChristmasList
{
    /// <summary>
    /// Adds the looks that are missing and takes out the ones whose furniture shows another model right now, because the
    /// game finds a look by the model the furniture row names. Returns whether the lists changed. Pairs the game or
    /// another mod put there are left alone. New ones go in front, because the game uses the first pair it finds for a
    /// model, and it may already have one for a furniture row that a mod gave its own model. Lists of different lengths are too, since their pairs can't be told apart.
    /// </summary>
    /// <param name="modelOf">The model a furniture row names, or null when there is no such row.</param>
    public static bool Fit(List<int> ids, List<string> names, IEnumerable<ChristmasEntry> looks, Func<int, string?> modelOf)
    {
        if (ids.Count != names.Count) return false;

        var hasChanged = false;

        foreach (var look in looks)
        {
            var at = names.IndexOf(look.ChristmasResName);
            var fits = modelOf(look.FurnitureId) == look.ResName;

            if (fits == at >= 0) continue;

            if (fits)
            {
                ids.Insert(0, look.FurnitureId);
                names.Insert(0, look.ChristmasResName);
            }
            else
            {
                ids.RemoveAt(at);
                names.RemoveAt(at);
            }

            hasChanged = true;
        }

        return hasChanged;
    }
}
