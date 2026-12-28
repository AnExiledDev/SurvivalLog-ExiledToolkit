using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// Opens the upgrade screen when the player's character reaches a furniture whose Upgrade button was pressed. The
/// button's action ends in the game's step that opens the planting screen, and that step is told which action it runs
/// for, so ours is caught there. The target was checked in GameAssembly.dll: no relative jump or call in its first 14
/// bytes.
/// </summary>
internal static class UpgradeButton
{
    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;
        hooks.Patch(typeof(UpgradeButton), typeof(AE_OpenPlantPanel), "Run", prefix: nameof(OpenUpgrades), consequence: "the Upgrade button on furniture opens nothing");
    }

    private static bool OpenUpgrades(EffectBtArgs __0, ref bool __result)
    {
        try
        {
            if (__0 == null) return true;

            var run = EffectBtArgsExtension.GetAttackerAndTarget(__0);

            if (run.Item4?.ID != FurnitureUpgrades.ButtonId) return true;

            __result = true;

            // A robot, a companion or a friend's character can run the action too. The screen is only for this player.
            // The action has no end of its own, so when the screen can't open, it is ended instead.
            if (run.Item1 is { } character && run.Item2 is { } furniture && character.InstanceId == GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetLeadingRoleId() && !FurnitureUpgrades.Open(furniture.InstanceId)) FurnitureUpgrades.Runner?.NotOpened(furniture.InstanceId);

            return false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("opening the upgrade screen", ex);

            return true;
        }
    }
}
