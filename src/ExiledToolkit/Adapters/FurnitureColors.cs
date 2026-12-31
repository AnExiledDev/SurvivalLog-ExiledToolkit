using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace ExiledToolkit.Lights;

/// <summary>What a furniture row's picker shows. See <see cref="ColorRequest"/> for the fields.</summary>
public sealed record FurnitureColorKind(Phrase Title, IReadOnlyList<ColorPart> Parts, LightLook Default)
{
    public bool HasLights { get; init; } = true;
}

/// <summary>A mod's furniture with colors. The mod draws the looks and saves them.</summary>
/// <param name="Guid">The mod's plugin id.</param>
/// <param name="KindOf">What a furniture row can color, or null when the row isn't this mod's.</param>
/// <param name="LookOf">The look a placed piece has, or null while it has the default.</param>
/// <param name="Changed">A placed piece, by its instance id, got this look, from this player or a friend.</param>
public sealed record FurnitureColorSet(string Guid, Func<int, FurnitureColorKind?> KindOf, Func<long, LightLook?> LookOf, Action<long, LightLook> Changed);

/// <summary>
/// Furniture the player can color. A mod registers its set once and puts <see cref="ButtonId"/> on its furniture rows,
/// and gets the Colors button, the picker, and every change sent to the other players. Main thread only. Toolkit 0.55.0
/// and newer.
/// </summary>
public static class FurnitureColors
{
    /// <summary>The Colors button, for a furniture row's FurnitureFunc list. One button and one action serve every mod.</summary>
    public const int ButtonId = 990002;

    private const string NewsChannel = Plugin.Guid + ".colors";

    /// <summary>Seconds between two sends of the same drag to friends.</summary>
    private const float SendGap = 0.3f;

    /// <summary>Seconds between two looks at whether the piece still stands, while its picker is open.</summary>
    private const float StandsGap = 0.5f;

    private static readonly FurnitureButton Button = new(ButtonId, "ExiledToolkit_Colors_", "../../Res/icon/icon_line_tool_96.png", ColorTexts.Button, ColorTexts.ButtonTip, ColorTexts.Doing);
    private static readonly List<FurnitureColorSet> Sets = new();
    private static readonly Dictionary<long, LightLook> Unsent = new();

    private static long? _shown;
    private static long? _unopened;
    private static float _nextSend;
    private static float _nextStands;

    /// <summary>Adds a mod's furniture, or replaces what the same mod added before.</summary>
    public static void Register(FurnitureColorSet set)
    {
        if (set == null) throw new ArgumentNullException(nameof(set));

        Sets.RemoveAll(old => old.Guid == set.Guid);
        Sets.Add(set);
        ColorPicker.Runner?.Use();
    }

    /// <summary>
    /// Writes the button and its action into the game's tables. Call it with the mod's own rows, each time they are
    /// written. False when the game lacks the rows it copies or another mod holds the id, and then leave the button off.
    /// </summary>
    public static bool WriteButton(ConfigManager config) => Button.Write(config);

    /// <summary>Opens the picker for a placed piece. False when it can't be colored or the picker can't show now.</summary>
    public static bool Open(long instanceId)
    {
        if (Find(instanceId) is not var (set, kind)) return false;

        var request = new ColorRequest(kind.Title, kind.Parts, set.LookOf(instanceId) ?? kind.Default, kind.Default, look => Chosen(set, instanceId, look))
        {
            HasLights = kind.HasLights,
            Closed = () => Closed(instanceId),
        };

        if (!ColorPicker.Open(request)) return false;

        _shown = instanceId;

        return true;
    }

    internal static void Listen()
    {
        OtherPlayers.Listen(NewsChannel, Hear);
        OtherPlayers.Joined += Welcome;
    }

    /// <summary>The player's character reached the piece. A picker that can't open ends the action on the next frame, since the game is still inside that action's step now.</summary>
    internal static void Pressed(long instanceId)
    {
        if (!Open(instanceId)) _unopened = instanceId;
    }

    internal static void Tick(float now)
    {
        if (_unopened is { } unopened)
        {
            _unopened = null;
            FurnitureButton.EndAction(ButtonId, unopened);
        }

        if (Unsent.Count > 0 && now >= _nextSend)
        {
            _nextSend = now + SendGap;
            SendUnsent();
        }

        if (_shown is not { } shown || now < _nextStands) return;

        _nextStands = now + StandsGap;

        // Packed or taken apart while its picker was open.
        if (Find(shown) == null) ColorPicker.Close();
    }

    private static void Chosen(FurnitureColorSet set, long instanceId, LightLook look)
    {
        set.Changed(instanceId, look);

        if (OtherPlayers.Count > 0) Unsent[instanceId] = look;
    }

    private static void Closed(long instanceId)
    {
        _shown = null;
        SendUnsent();
        FurnitureButton.EndAction(ButtonId, instanceId);
    }

    private static void SendUnsent()
    {
        foreach (var (instanceId, look) in Unsent)
        {
            if (OtherPlayers.IsHost) OtherPlayers.SendToEveryone(NewsChannel, ColorWire.Write(new ColorWire.News(instanceId, look)));
            else if (OtherPlayers.HostIdOf(instanceId) is { } hostId) OtherPlayers.SendToHost(NewsChannel, ColorWire.Write(new ColorWire.News(hostId, look)));
        }

        Unsent.Clear();
    }

    private static void Hear(PlayerMessage message)
    {
        if (ColorWire.Read(message.Body) is not { } news || OtherPlayers.LocalIdOf(news.Furniture) is not { } instanceId || Find(instanceId) is not var (set, kind)) return;

        // The player's own drag on this piece is newer than the answer coming back from the host.
        if (_shown != instanceId) set.Changed(instanceId, news.Look.On(kind.Default));

        if (OtherPlayers.IsHost) OtherPlayers.SendToEveryone(NewsChannel, message.Body);
    }

    /// <summary>A friend's copy of the home starts with every lamp in its default colors, so the host sends the others.</summary>
    private static void Welcome(long character)
    {
        var furnitures = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAllFurnitures();

        if (furnitures == null || Sets.Count == 0) return;

        for (var at = 0; at < furnitures.Count; at++)
        {
            if (furnitures[at] is not { } furniture || Of(furniture._AgentConfigId_k__BackingField) is not var (set, _)) continue;

            if (set.LookOf(furniture.InstanceId) is { } look) OtherPlayers.SendTo(character, NewsChannel, ColorWire.Write(new ColorWire.News(furniture.InstanceId, look)));
        }
    }

    private static (FurnitureColorSet Set, FurnitureColorKind Kind)? Find(long instanceId)
    {
        var furniture = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(instanceId)?.TryCast<Furniture>();

        return furniture == null || furniture.IsDead ? null : Of(furniture._AgentConfigId_k__BackingField);
    }

    private static (FurnitureColorSet Set, FurnitureColorKind Kind)? Of(int row) =>
        Sets.Select(set => set.KindOf(row) is { } kind ? (set, kind) : ((FurnitureColorSet, FurnitureColorKind)?)null).FirstOrDefault(found => found != null);
}
