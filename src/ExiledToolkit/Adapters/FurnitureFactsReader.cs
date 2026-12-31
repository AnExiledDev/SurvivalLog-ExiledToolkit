using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;

namespace ExiledToolkit.Game;

/// <summary>The reads that need the game's config tables. Main thread only.</summary>
public static partial class FurnitureFacts
{
    /// <summary>The furniture an item places, or 0 when it places none. Never throws.</summary>
    public static int FurnitureOf(ConfigManager config, int itemId)
    {
        try
        {
            return config._Config_Item_Dict is { } items && items.TryGetValue(itemId, out var item) && item != null
                ? item._TargetFurnitureID_k__BackingField
                : 0;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    /// <summary>
    /// What a furniture does, in the language the game shows: its size, what each action on it gives and costs you, and
    /// its power, storage, rest and defence numbers. Empty for an id the game doesn't have. Never throws. The names come
    /// from the game's tables, so keep the lines until the language changes and don't ask every frame.
    /// </summary>
    public static IReadOnlyList<FurnitureLine> Lines(ConfigManager config, int furnitureId)
    {
        try
        {
            if (config._Config_Furniture_Dict is not { } table || !table.TryGetValue(furnitureId, out var furniture) || furniture == null)
            {
                return Array.Empty<FurnitureLine>();
            }

            return Lines(Read(config, furniture), key => GameNames.Translate(config, key), GameLanguage.IsChinese());
        }
        catch (Exception)
        {
            return Array.Empty<FurnitureLine>();
        }
    }

    private static Row Read(ConfigManager config, Config_Furniture furniture)
    {
        var row = new Row
        {
            SlotType = furniture._SlotType_k__BackingField,
            Actions = ReadActions(config, furniture),
            PowerCost = furniture._PowerCost_k__BackingField,
            ColdRate = furniture._ColdRate_k__BackingField,
            RestoreCoeff = furniture._RestoreCoeff_k__BackingField,
            DefReduceCoeff = furniture._DefReduceCoeff_k__BackingField,
            MaxHealth = furniture._FurnitureHPMax_k__BackingField,
        };

        if (config._Config_FurnitureElectrical_Dict is { } electricals &&
            electricals.TryGetValue(furniture._ElectricalFurnitureID_k__BackingField, out var electrical) && electrical != null)
        {
            row = row with
            {
                ElectricalType = electrical._ElectricalType_k__BackingField,
                BasePower = electrical._BasePower_k__BackingField,
                InjectPower = electrical._InjectPower_k__BackingField,
                Capacity = electrical._Capacity_k__BackingField,
            };
        }

        if (config._Config_Bag_Dict is { } bags && bags.TryGetValue(furniture._BagId_k__BackingField, out var bag) &&
            bag?._Size_k__BackingField is { Count: >= 2 } size)
        {
            row = row with { BagWidth = size[0], BagHeight = size[1] };
        }

        return row;
    }

    private static IReadOnlyList<Action> ReadActions(ConfigManager config, Config_Furniture furniture)
    {
        var actions = new List<Action>();

        if (furniture._FurnitureFunc_k__BackingField is not { } ids || config._Config_FurnitureFunc_Dict is not { } table) return actions;

        for (var i = 0; i < ids.Count; i++)
        {
            if (!table.TryGetValue(ids[i], out var func) || func == null) continue;

            actions.Add(new Action(
                func._BtnName_k__BackingField ?? "",
                func._PreviewAttrDelta_k__BackingField,
                func._DailyMax_k__BackingField,
                func._VisibilityConditionSetId_k__BackingField != 0));
        }

        return actions;
    }
}
