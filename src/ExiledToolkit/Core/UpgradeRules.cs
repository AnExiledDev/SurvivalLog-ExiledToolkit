using System;
using System.Linq;

namespace ExiledToolkit.Upgrades;

/// <summary>What stands between a piece and its next step.</summary>
internal enum UpgradeAnswer
{
    Ok,

    /// <summary>The screen was behind: that step is already done, or there is no such track.</summary>
    Stale,
    Locked,
    LacksMaterials,
}

/// <summary>Whether a step can be bought. The screen and the buying itself ask the same question here.</summary>
internal static class UpgradeRules
{
    /// <param name="stepsShown">How many steps of the track were done on the screen the player clicked.</param>
    /// <param name="have">How many of an item the player can spend.</param>
    public static UpgradeAnswer Check(UpgradeLevels levels, string track, int stepsShown, int level, Func<int, int> have)
    {
        var step = levels.Next(track);

        if (step == null || levels[track] != stepsShown) return UpgradeAnswer.Stale;

        if (level < step.Level || step.Needs.Any(need => !IsMet(levels, need))) return UpgradeAnswer.Locked;

        return step.Materials.Any(material => have(material.Id) < material.Count) ? UpgradeAnswer.LacksMaterials : UpgradeAnswer.Ok;
    }

    public static bool IsMet(UpgradeLevels levels, UpgradeNeed need) => levels[need.Track] >= need.Steps;
}
