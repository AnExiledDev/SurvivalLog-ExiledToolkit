using System;
using System.Collections.Generic;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// A mod that can craft what an upgrade is short of. While one is set as <see cref="FurnitureUpgrades.Crafter"/>, the
/// upgrade screen has a button that hands it the upgrade. Every call comes on the game's main thread. Toolkit 0.52.0
/// and newer.
/// </summary>
public interface IUpgradeCrafter
{
    /// <summary>Whether the player can craft this item now, with no workbench open. Asked only for what an upgrade is short of.</summary>
    bool CanCraft(int itemId);

    /// <summary>Whether the upgrade with this <see cref="UpgradeOrder.Id"/> was handed over and is still being worked on.</summary>
    bool IsQueued(string id);

    /// <summary>The player pressed the button for this upgrade.</summary>
    void Queue(UpgradeOrder order);
}

/// <summary>An upgrade whose missing materials the player wants crafted.</summary>
/// <param name="Id">The same for the same step of the same piece, and different for any other.</param>
/// <param name="Name">The piece and the step, in the player's language.</param>
/// <param name="StillNeeds">
/// Everything the step costs, or null once it was bought or the piece is gone. Ask again each time you plan, with the
/// piece's map loaded.
/// </param>
public sealed record UpgradeOrder(string Id, string Name, Func<IReadOnlyList<ItemCount>?> StillNeeds);
