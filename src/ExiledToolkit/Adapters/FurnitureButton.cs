using System;
using System.Collections.Generic;
using System.Reflection;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;

namespace ExiledToolkit.Game;

/// <summary>
/// A button on furniture that walks the player over and then opens a screen of ours. It and its action are copies of the
/// game's "plant" ones, whose last step <see cref="Upgrades.UpgradeButton"/> hooks.
/// </summary>
internal sealed class FurnitureButton
{
    private const int PlantButton = 1610;
    private const string BackingField = "_k__BackingField";

    private readonly int _id;
    private readonly string _keys;
    private readonly string _icon;
    private readonly Phrase _name;
    private readonly Phrase _tip;
    private readonly Phrase _doing;
    private readonly HashSet<IntPtr> _ourRows = new();

    public FurnitureButton(int id, string keys, string icon, Phrase name, Phrase tip, Phrase doing)
    {
        _id = id;
        _keys = keys;
        _icon = icon;
        _name = name;
        _tip = tip;
        _doing = doing;
    }

    /// <summary>Writes the rows once and the text every time. False when the game lacks the rows it copies or another mod holds the id.</summary>
    public bool Write(ConfigManager? config)
    {
        var buttons = config?._Config_FurnitureFunc_Dict;
        var actions = config?._Config_Action_Dict;

        if (config == null || buttons == null || actions == null) return false;

        if (!buttons.ContainsKey(PlantButton) || buttons[PlantButton] is not { } stockButton) return false;

        if (!actions.ContainsKey(PlantButton) || actions[PlantButton] is not { } stockAction) return false;

        var hasButton = buttons.ContainsKey(_id);
        var hasAction = actions.ContainsKey(_id);

        if (hasButton && !_ourRows.Contains(buttons[_id].Pointer) || hasAction && !_ourRows.Contains(actions[_id].Pointer)) return false;

        WriteText(config);

        if (hasButton && hasAction) return true;

        var action = new Config_Action();

        CopyAll(stockAction, action);
        action._ID_k__BackingField = _id;
        action._Name_k__BackingField = _keys + "Button";
        action._Name_Local_k__BackingField = _name.Zh;
        action._NameDoing_k__BackingField = _keys + "Doing";
        action._NameDoing_Local_k__BackingField = _doing.Zh;
        action._WebIcon_k__BackingField = _icon;
        action._FmodPath_k__BackingField = "";
        actions[_id] = action;
        _ourRows.Add(action.Pointer);

        var button = new Config_FurnitureFunc();
        var run = new Il2CppInts();

        run.Add(_id);
        CopyAll(stockButton, button);
        button._ID_k__BackingField = _id;
        button._BtnName_k__BackingField = _keys + "Button";
        button._BtnName_Local_k__BackingField = _name.Zh;
        button._BtnTips_k__BackingField = _keys + "ButtonTip";
        button._BtnTips_Local_k__BackingField = _tip.Zh;
        button._BtnIcon_k__BackingField = _icon;
        button._ActionIds_k__BackingField = run;
        buttons[_id] = button;
        _ourRows.Add(button.Pointer);

        Claims.AddedRows(Plugin.Guid, nameof(Config_Action), new[] { _id });
        Claims.AddedRows(Plugin.Guid, nameof(Config_FurnitureFunc), new[] { _id });

        return true;
    }

    /// <summary>
    /// Ends the player's button action on this piece. The action is a copy of planting, which has no end of its own
    /// (During -1), and the planting screen ends it when it closes: Reducer_Web_PlantPanel.RA_Close sends BreakCurAction,
    /// and LeadingRole.CloseBtBag breaks the current action and stops the walk. This does the same for the player's
    /// character only, and only while that button's action on this piece is still the one running, so anything the player
    /// started since is left alone.
    /// </summary>
    public static void EndAction(int buttonId, long instanceId)
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();

        if (world?._AgentManager is not { } agents) return;

        var roleId = agents.GetLeadingRoleId();
        var current = world._ActionManager?.GetActionSource(roleId)?.CurrentAction;

        if (current == null || current.ActionId != buttonId || current.TargetId != instanceId || agents.GetAgent(roleId) is not { } role) return;

        AgentTools.GetAgentComponent<ActionComponent>(role)?.BreakCurrentAction();
        AgentTools.GetAgentComponent<TransformComponent>(role)?.StopMove();
    }

    private void WriteText(ConfigManager config)
    {
        if (GameText.Of(config) is not { } text) return;

        text.Write(_keys + "Button", _name);
        text.Write(_keys + "ButtonTip", _tip);
        text.Write(_keys + "Doing", _doing);
    }

    private static void CopyAll(object from, object to)
    {
        foreach (var property in to.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.CanRead && property.CanWrite && property.Name.EndsWith(BackingField, StringComparison.Ordinal)) property.SetValue(to, property.GetValue(from));
        }
    }
}
