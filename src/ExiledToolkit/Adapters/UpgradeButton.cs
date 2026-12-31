using System;
using ExiledToolkit.Game;
using ExiledToolkit.Lights;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// Opens the upgrade screen or the color picker when the player's character reaches a furniture whose button was pressed. The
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
        hooks.Patch(typeof(UpgradeButton), typeof(AE_OpenPlantPanel), "Run", prefix: nameof(OpenScreen), consequence: "the Upgrade and Colors buttons on furniture open nothing");
    }

    private static bool OpenScreen(EffectBtArgs __0, ref bool __result)
    {
        try
        {
            if (__0 == null) return true;

            var run = EffectBtArgsExtension.GetAttackerAndTarget(__0);

            var button = run.Item4?.ID;

            if (button != FurnitureUpgrades.ButtonId && button != FurnitureColors.ButtonId) return true;

            __result = true;

            // A robot, a companion or a friend's character can run the action too. The screen is only for this player.
            // The action has no end of its own, so when the screen can't open, it is ended instead.
            if (run.Item1 is { } character && run.Item2 is { } furniture && character.InstanceId == GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetLeadingRoleId())
            {
                if (button == FurnitureColors.ButtonId) FurnitureColors.Pressed(furniture.InstanceId);
                else if (!FurnitureUpgrades.Open(furniture.InstanceId)) FurnitureUpgrades.Runner?.NotOpened(furniture.InstanceId);
            }

            return false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("opening a furniture button's screen", ex);

            return true;
        }
    }
}
