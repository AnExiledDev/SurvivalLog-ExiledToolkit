using System;
using System.Collections.Generic;
using ExiledToolkit.Adapters;
using ExiledToolkit.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using UnityEngine;
using Il2CppCosts = Il2CppSystem.Collections.Generic.Dictionary<int, int>;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// The upgrade screen and the buying behind it. The screen is sent its data when it opens, after a buy and when a mod
/// changes the set, never on a timer. In a shared home only the host opens it, and the friends' games are told what the
/// piece became.
/// </summary>
internal sealed class UpgradeRunner
{
    private const string Window = "exiledtoolkit.upgrades";
    private const string NewsChannel = Plugin.Guid + ".upgraded";
    private const string Sound = "event:/UI/put_suliao";
    private const int MaxReported = 20;

    private readonly WebPage _page;
    private readonly PageMailbox _mailbox = PageInbox.Listen(UpgradeCommand.Prefix);
    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();

    /// <summary>The piece on the screen, or null while it is closed.</summary>
    private long? _shown;
    private IntPtr _world;

    /// <summary>A piece whose Upgrade button ran while its screen could not open. Its action is ended on the next frame.</summary>
    private long? _unopened;

    public UpgradeRunner(Action<string> log)
    {
        _log = log;
        _page = new WebPage(typeof(Plugin).Assembly, "ExiledToolkit.upgrades.js", UpgradePage.Global, UpgradeCommand.NoScriptMessage, log) { Name = "upgrade screen", CheckOffset = 0.7, ToolkitScripts = new[] { WebPage.Look } };
        OtherPlayers.Listen(NewsChannel, HearNews);
    }

    private sealed record Scene(BattleLogicWorld World, AgentManager Agents, ItemManager Items, ConfigManager Config);

    private sealed record Piece(Furniture Furniture, UpgradeSet Set, UpgradeLevels Levels);

    public void Tick(float now)
    {
        if (_unopened is { } unopened)
        {
            _unopened = null;
            EndButtonAction(unopened);
        }

        // No page script and no messages in a game with no upgradable furniture.
        if (FurnitureUpgrades.All.Count == 0) return;

        _page.KeepInstalled(now);

        while (_mailbox.TryTake(out var message)) Handle(UpgradeCommand.Parse(message));

        if (_shown == null) return;

        // A load or a quit to the title takes the piece away under the screen.
        if (GameSingleton.Pointer<BattleLogicWorld>() != _world || Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public bool Open(long instanceId)
    {
        if (OtherPlayers.IsGuest || Ready() is not { } scene || Find(scene, instanceId) is not { } piece) return false;

        if (!_page.Call(UpgradePage.Open(Data(scene, piece)))) return false;

        _shown = instanceId;
        _world = GameSingleton.Pointer<BattleLogicWorld>();
        InputGate.Opened(Window);

        return true;
    }

    /// <summary>
    /// The player's Upgrade action reached this piece but the screen did not open, so the action is ended next frame.
    /// It isn't ended right away because the game is still running that action's step.
    /// </summary>
    public void NotOpened(long instanceId) => _unopened = instanceId;

    /// <summary>The mod changed this set, such as its materials, while the screen may be showing it.</summary>
    public void Refresh(string setId)
    {
        if (_shown is { } shown && Ready() is { } scene && Find(scene, shown) is { } piece && piece.Set.Id == setId) Show(scene, piece, hasBought: false);
    }

    private void Handle(UpgradeCommand command)
    {
        switch (command)
        {
            case UpgradeCommand.Ready:
                Closed();
                break;
            case UpgradeCommand.NoScript:
                Closed();
                _page.Install();
                break;
            case UpgradeCommand.Closed:
                Closed();
                break;
            case UpgradeCommand.Buy buy:
                if (_shown is { } shown) Buy(shown, buy.Track, buy.StepsShown);

                break;
            case UpgradeCommand.Make make:
                if (_shown is { } asked) Make(asked, make.Track, make.StepsShown);

                break;
            case UpgradeCommand.Diagnostic diagnostic:
                LogOnce("upgrade screen: " + diagnostic.Text);
                break;
            case UpgradeCommand.Unknown unknown:
                LogOnce("unknown message from the upgrade screen: " + unknown.Text);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, null);
        }
    }

    private void HearNews(PlayerMessage message)
    {
        if (!OtherPlayers.IsGuest || UpgradeWire.ReadNews(message.Body) is not { } news) return;

        if (OtherPlayers.LocalIdOf(news.Furniture) is not { } instanceId || Ready() is not { } scene || Find(scene, instanceId) is not { } piece) return;

        if (piece.Set.LevelsOf(news.FurnitureId) is { } levels && !levels.Equals(piece.Levels) && FurnitureUpgrades.EnsureRows(scene.Config, piece.Set, levels)) Apply(scene, piece, levels);
    }

    private void Buy(long instanceId, string track, int stepsShown)
    {
        if (Ready() is not { } scene) return;

        // Gone since the screen opened: taken apart, or packed by someone else.
        if (Find(scene, instanceId) is not { } piece)
        {
            if (_shown == instanceId) Close();

            return;
        }

        var payer = Payer(scene);
        var answer = UpgradeRules.Check(piece.Levels, track, stepsShown, LevelOf(piece.Set), item => scene.Items.GetCostableItemCount(payer, item));

        if (answer != UpgradeAnswer.Ok)
        {
            // The screen was behind, so it gets what is true now.
            if (_shown == instanceId) Show(scene, piece, hasBought: false);

            return;
        }

        var after = piece.Levels.After(track);

        // The rows come before the paying, so a mod that can't write them costs the player nothing.
        if (!FurnitureUpgrades.EnsureRows(scene.Config, piece.Set, after))
        {
            LogOnce($"{piece.Set.Id} could not write the furniture for {after}, so nothing was bought");

            if (_shown == instanceId) Show(scene, piece, hasBought: false);

            return;
        }

        Pay(scene, payer, piece.Levels.Next(track)!);
        ApplyForEveryone(scene, piece, after);
    }

    /// <summary>Hands a step to the crafting mod, then shows the step as queued.</summary>
    private void Make(long instanceId, string track, int stepsShown)
    {
        if (Ready() is not { } scene || Find(scene, instanceId) is not { } piece) return;

        if (FurnitureUpgrades.Crafter is { } crafter && piece.Levels[track] == stepsShown && piece.Levels.Next(track) is { } step)
        {
            var isChinese = GameLanguage.IsChinese();
            var name = piece.Set.Title.Pick(isChinese) + ": " + step.Name.Pick(isChinese);

            Try("handing an upgrade to the crafting mod", () => crafter.Queue(new UpgradeOrder(OrderId(piece, track), name, () => StillNeeds(instanceId, track, stepsShown))));
        }

        Show(scene, piece, hasBought: false);
    }

    private static string OrderId(Piece piece, string track) => $"{piece.Furniture.InstanceId}:{track}:{piece.Levels[track]}";

    private static IReadOnlyList<ItemCount>? StillNeeds(long instanceId, string track, int stepsDone) =>
        Ready() is { } scene && Find(scene, instanceId) is { } piece && piece.Levels[track] == stepsDone ? piece.Levels.Next(track)?.Materials : null;

    /// <summary>Applies upgrades nobody pays for. Only the host's game can, like buying.</summary>
    public bool Give(long instanceId, UpgradeLevels levels)
    {
        if (OtherPlayers.IsGuest || Ready() is not { } scene || Find(scene, instanceId) is not { } piece) return false;

        if (levels.Equals(piece.Levels) || piece.Set.LevelsOf(levels.FurnitureId) == null || !FurnitureUpgrades.EnsureRows(scene.Config, piece.Set, levels)) return false;

        ApplyForEveryone(scene, piece, levels);

        return true;
    }

    private void ApplyForEveryone(Scene scene, Piece piece, UpgradeLevels after)
    {
        var instanceId = piece.Furniture.InstanceId;

        Apply(scene, piece, after);

        if (OtherPlayers.IsHost) OtherPlayers.SendToEveryone(NewsChannel, UpgradeWire.Write(new UpgradeWire.News(instanceId, after.FurnitureId)));
    }

    private static void Pay(Scene scene, long payer, UpgradeStep step)
    {
        var costs = new Il2CppCosts();

        foreach (var material in step.Materials) costs[material.Id] = (costs.ContainsKey(material.Id) ? costs[material.Id] : 0) + material.Count;

        if (costs.Count > 0) scene.Items.BatchCostItems(payer, costs, true);
    }

    /// <summary>Makes the piece what it became, in place, so its crops and its spot in the queue stay.</summary>
    private void Apply(Scene scene, Piece piece, UpgradeLevels after)
    {
        var instanceId = piece.Furniture.InstanceId;

        piece.Furniture._AgentConfigId_k__BackingField = after.FurnitureId;

        Try("telling a mod its furniture was upgraded", () => piece.Set.Changed?.Invoke(instanceId, piece.Levels, after));
        Try("updating the power panel after an upgrade", () =>
        {
            scene.Agents.InvalidateHomeElecCache();
            scene.World._PowerManager?.ForceUpdatePanel();
        });
        Try("playing the upgrade sound", () => EventDispatcherTools.NotifyGlobal<string, long, string>(EnumNotify_Fmod.Fmod_Play2dAction, Sound, instanceId, ""));

        if (_shown == instanceId) Show(scene, piece with { Levels = after }, hasBought: true);
    }

    private void Show(Scene scene, Piece piece, bool hasBought) => _page.Call(UpgradePage.Update(Data(scene, piece), hasBought));

    private string Data(Scene scene, Piece piece)
    {
        var payer = Payer(scene);
        var view = new UpgradeView(
            item => GameNames.ItemName(scene.Config, item) ?? "#" + item,
            item => Icon(scene.Config, item),
            item => scene.Items.GetCostableItemCount(payer, item),
            LevelOf(piece.Set))
        {
            CanCraft = item => Ask(crafter => crafter.CanCraft(item)),
            IsQueued = track => Ask(crafter => crafter.IsQueued(OrderId(piece, track))),
        };

        return UpgradePage.Data(piece.Set, piece.Levels, view, GameLanguage.IsChinese());
    }

    /// <summary>The crafting mod's answer. No when there is no such mod or it fails, so the screen still opens.</summary>
    private bool Ask(Func<IUpgradeCrafter, bool> question)
    {
        var answer = false;

        if (FurnitureUpgrades.Crafter is { } crafter) Try("asking the crafting mod about an upgrade", () => answer = question(crafter));

        return answer;
    }

    private static string Icon(ConfigManager config, int item)
    {
        var row = config.Get_Config_Item(item);

        return WebIcons.Icons.Resolve(GameNames.NonEmpty(row?.WebIcon) ?? GameNames.NonEmpty(row?.Icon)) ?? "";
    }

    private static int LevelOf(UpgradeSet set) => set.Level?.Invoke() ?? 0;

    private static long Payer(Scene scene) => scene.Agents.GetLeadingRoleId();

    private static Scene? Ready()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();

        return world?._AgentManager is { } agents && world._ItemManager is { } items && config != null ? new Scene(world, agents, items, config) : null;
    }

    private static Piece? Find(Scene scene, long instanceId)
    {
        var furniture = scene.Agents.GetAgent(instanceId)?.TryCast<Furniture>();

        if (furniture == null || furniture.IsDead) return null;

        return FurnitureUpgrades.SetOf(furniture.AgentConfigId) is { } set && set.LevelsOf(furniture.AgentConfigId) is { } levels ? new Piece(furniture, set, levels) : null;
    }

    private void Close()
    {
        _page.Call(UpgradePage.Close);
        Closed();
    }

    /// <summary>Every way the screen closes ends here: its X, Esc, a load, the piece going away, the page reloading.</summary>
    private void Closed()
    {
        if (_shown is { } shown) EndButtonAction(shown);

        _shown = null;
        InputGate.Closed(Window);
    }

    /// <summary>
    /// Ends the player's Upgrade action on this piece. The action is a copy of planting, which has no end of its own
    /// (During -1), and the planting screen ends it when it closes: Reducer_Web_PlantPanel.RA_Close sends BreakCurAction,
    /// and LeadingRole.CloseBtBag breaks the current action and stops the walk. This does the same for the player's
    /// character only, and only while the Upgrade action on this piece is still the one running, so anything the player
    /// started since is left alone.
    /// </summary>
    private void EndButtonAction(long instanceId) => Try("ending the Upgrade action", () =>
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();

        if (world?._AgentManager is not { } agents) return;

        var roleId = agents.GetLeadingRoleId();
        var current = world._ActionManager?.GetActionSource(roleId)?.CurrentAction;

        if (current == null || current.ActionId != FurnitureUpgrades.ButtonId || current.TargetId != instanceId || agents.GetAgent(roleId) is not { } role) return;

        AgentTools.GetAgentComponent<ActionComponent>(role)?.BreakCurrentAction();
        AgentTools.GetAgentComponent<TransformComponent>(role)?.StopMove();
    });

    private void Try(string doing, Action run)
    {
        try
        {
            run();
        }
        catch (Exception ex)
        {
            LogOnce($"{doing} failed: {ex}");
        }
    }

    private void LogOnce(string message)
    {
        if (_reported.Count < MaxReported && _reported.Add(message)) _log(message);
    }
}
