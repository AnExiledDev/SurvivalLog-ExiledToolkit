using System;
using System.Collections.Generic;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppAgentSaves = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.AgentSave>;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// Saves an upgraded piece as the game furniture it stands for and turns it back on load (see <see cref="UpgradeMarker"/>).
/// A piece's saves are hooked after they write their ids. The load is hooked where the game gathers a chapter's saves
/// before it creates anything. Moving furniture between chapters clones a save without its name, so the clone gets the
/// marker back. AgentManager.SaveGame keeps the list from the last load when nothing is alive, so the pieces in it are
/// turned back into game furniture there. Every target was checked in GameAssembly.dll: no relative jump or call in its
/// first 14 bytes.
/// </summary>
internal static class UpgradeSaves
{
    private const string IfMissed = "furniture upgrades may not save";
    private const string Saving = "saving an upgraded furniture";
    private const string Loading = "loading an upgraded furniture";

    private static readonly HashSet<string> MissingSets = new(StringComparer.Ordinal);

    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(UpgradeSaves), typeof(Furniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(UpgradeSaves), typeof(BagFurniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(UpgradeSaves), typeof(AgentManager), "DeduplicateAgentSavesForLoad", prefix: nameof(LoadUpgraded), consequence: IfMissed);
        hooks.Patch(typeof(UpgradeSaves), typeof(GameSaveManager), "CloneAgentSave", postfix: nameof(KeepMarkerOnClone), consequence: IfMissed);
        hooks.Patch(typeof(UpgradeSaves), typeof(AgentManager), "SaveGame", new[] { typeof(SaveChildData), typeof(int) }, postfix: nameof(ChapterAsStock), consequence: IfMissed);
    }

    private static void SaveAsStock(AgentSave __0)
    {
        if (__0 == null || FurnitureUpgrades.All.Count == 0) return;

        try
        {
            var fields = Read(__0);

            if (UpgradeMarker.ToStock(ref fields, FurnitureUpgrades.All)) Write(__0, fields);
        }
        catch (Exception ex)
        {
            _hooks?.Fail(Saving, ex);
        }
    }

    private static void ChapterAsStock(SaveChildData __0, int __1)
    {
        if (FurnitureUpgrades.All.Count == 0) return;

        try
        {
            Il2CppAgentSaves? list = null;

            if (__0?._ChapterAgentMap_k__BackingField?.TryGetValue(__1, out list) != true || list == null) return;

            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] is not { } save) continue;

                SaveAsStock(save);

                if (UpgradeMarker.IsLeftOver(save.Name, FurnitureUpgrades.All)) save.Name = null;
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail(Saving, ex);
        }
    }

    private static void LoadUpgraded(Il2CppAgentSaves __0)
    {
        if (__0 == null || FurnitureUpgrades.All.Count == 0) return;

        try
        {
            var config = GameSingleton.Existing<ConfigManager>();
            var unmarked = 0;

            for (var i = 0; i < __0.Count; i++)
            {
                if (__0[i] is not { } save) continue;

                if (UpgradeMarker.Read(save.Name) is { } mark) Load(config, save, mark);
                else if (LoadUnmarked(config, save)) unmarked++;
            }

            if (unmarked > 0) FurnitureUpgrades.Log($"loading {unmarked} upgraded furniture that had no marker in the save");
        }
        catch (Exception ex)
        {
            _hooks?.Fail(Loading, ex);
        }
    }

    /// <summary>
    /// A piece saved with its upgraded id and no marker gets its rows written, or becomes the game's furniture when they
    /// can't be, so the game doesn't drop it for an id with no row. True when the save was one of these.
    /// </summary>
    private static bool LoadUnmarked(ConfigManager? config, AgentSave save)
    {
        try
        {
            var fields = Read(save);

            if (UpgradeMarker.Unmarked(fields, FurnitureUpgrades.All) is not { } found) return false;

            if (FurnitureUpgrades.EnsureRows(config, found.Set, found.Levels)) return true;

            FurnitureUpgrades.Log($"{found.Set.Id} could not write the furniture for {found.Levels}, so that piece loads as a normal game one");
            UpgradeMarker.ToPlainStock(ref fields, found.Set);
            Write(save, fields);

            return true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail(Loading, ex);

            return false;
        }
    }

    private static void Load(ConfigManager? config, AgentSave save, UpgradeMarker.Mark mark)
    {
        try
        {
            // The mod that made it is gone or could not start. The piece loads as the game's furniture.
            if (FurnitureUpgrades.Find(mark.SetId) is not { } set)
            {
                if (MissingSets.Add(mark.SetId)) FurnitureUpgrades.Log($"no mod has the upgrades of {mark.SetId}, so its pieces load as normal game ones");

                return;
            }

            var levels = set.With(mark.Steps);

            // An id with no row would break the load, so the piece stays the game's furniture.
            if (!FurnitureUpgrades.EnsureRows(config, set, levels))
            {
                FurnitureUpgrades.Log($"{set.Id} could not write the furniture for {levels}, so that piece loads as a normal game one");

                return;
            }

            var fields = Read(save);

            UpgradeMarker.FromStock(ref fields, set, levels, mark.Swapped);
            Write(save, fields);
        }
        catch (Exception ex)
        {
            _hooks?.Fail(Loading, ex);
        }
    }

    private static void KeepMarkerOnClone(AgentSave __0, AgentSave __result)
    {
        try
        {
            if (__result != null && __0?.Name is { } name && name.StartsWith(UpgradeMarker.Start, StringComparison.Ordinal)) __result.Name = name;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping upgrades through a chapter move", ex);
        }
    }

    private static UpgradeMarker.Fields Read(AgentSave save) => new()
    {
        AgentConfigId = save.AgentConfigId,
        IsBagFurniture = save.IsBagFurniture,
        BagFurnitureConfigId = save.BagFurnitureConfigId,
        PlantFurnitureConfigId = save.PlantFurnitureConfigId,
        Name = save.Name,
    };

    private static void Write(AgentSave save, UpgradeMarker.Fields fields)
    {
        save.AgentConfigId = fields.AgentConfigId;
        save.BagFurnitureConfigId = fields.BagFurnitureConfigId;
        save.PlantFurnitureConfigId = fields.PlantFurnitureConfigId;
        save.Name = fields.Name;
    }
}
