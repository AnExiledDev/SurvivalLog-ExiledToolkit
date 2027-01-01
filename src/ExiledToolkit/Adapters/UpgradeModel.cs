using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using UnityEngine;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// The look of an upgradable furniture whose model has every part an upgrade can add. Each placed piece shows the parts
/// it has, its collider and head bar fit its height, and its lights go dark without power. The mod builds the prefab;
/// this keeps the placed ones right. Call it on the main thread. Toolkit 0.49.0 and newer.
/// </summary>
public sealed class UpgradeModel
{
    private const float HeadBarAboveTop = 0.2f;

    private static readonly List<UpgradeModel> Models = new();
    private static bool _isHooked;

    private readonly Dictionary<IntPtr, PlacedUpgrade> _pieces = new();
    private readonly Dictionary<string, UpgradeGlow> _glows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Size> _sizes = new(StringComparer.Ordinal);
    private readonly string _setId;
    private bool _isBuilt;
    private bool _hasFailed;

    /// <param name="setId">The <see cref="UpgradeSet.Id"/> of the furniture.</param>
    /// <param name="bodyName">The object under the prefab's root that holds the mod's own model. No other furniture may use the name.</param>
    public UpgradeModel(string setId, string bodyName)
    {
        _setId = setId;
        BodyName = bodyName;
    }

    public string BodyName { get; }

    /// <summary>The parts the upgrades add or take away, by the names of their objects.</summary>
    public IReadOnlyList<string> Switched { get; init; } = Array.Empty<string>();

    /// <summary>Whether a part shows on a piece with these upgrades.</summary>
    public Func<string, UpgradeLevels, bool> IsShown { get; init; } = (_, _) => true;

    /// <summary>Tells the sizes the furniture comes in apart, such as by its number of layers. Pieces with the same answer are the same size.</summary>
    public Func<UpgradeLevels, string> SizeOf { get; init; } = _ => "";

    /// <summary>Names of objects whose colliders keep their size, such as the plant spots. Whatever hangs under them is left alone too.</summary>
    public Func<string, bool> KeepsColliders { get; init; } = _ => false;

    /// <summary>A part every piece shows. Nothing moves while it is out of view.</summary>
    public string InView { get; init; } = "";

    /// <summary>Wraps a piece the game has put up, so the mod can move its parts.</summary>
    public Func<GameObject, Transform, PlacedUpgrade> Create { get; init; } = (piece, body) => new PlacedUpgrade(piece, body);

    /// <summary>Runs once a frame while any piece has power and is in view, with the seconds since the last frame. For materials every piece shares.</summary>
    public Action<float>? WhileLit { get; init; }

    /// <summary>Gets the first failure, for the log. A piece that can't be dressed still works.</summary>
    public Action<Exception>? Failed { get; init; }

    /// <summary>True once <see cref="Measure"/> has run on the prefab.</summary>
    public bool IsBuilt => _isBuilt;

    /// <summary>Starts following the pieces the game puts up. Call it once, when the mod loads.</summary>
    /// <param name="consequence">What the player notices if the game can't be hooked, for the log.</param>
    public void Apply(PatchKit hooks, string consequence)
    {
        if (!Models.Contains(this)) Models.Add(this);

        // One hook serves every mod's furniture.
        if (!_isHooked) _isHooked = hooks.Patch(typeof(UpgradeModel), typeof(AgentModel), "CollectRenderersForFloorVisibility", prefix: nameof(ShowParts), consequence: consequence);
    }

    /// <summary>
    /// Works out the collider and the head bar for each size the furniture comes in. Call it last when building the
    /// prefab, since placed pieces are followed from then on. The prefab keeps the last size.
    /// </summary>
    /// <param name="sizes">Upgrades with that size, and the lowest and highest corner of the box around the piece, measured in the body's space.</param>
    public void Measure(GameObject prefab, Transform body, IEnumerable<(UpgradeLevels Levels, Vector3 Low, Vector3 High)> sizes)
    {
        var colliders = CollidersOf(prefab);
        var bar = HeadBarOf(prefab);

        _sizes.Clear();

        foreach (var (levels, low, high) in sizes)
        {
            var (from, to) = (body.TransformPoint(low), body.TransformPoint(high));

            foreach (var collider in colliders) Fit(collider, from, to);

            if (bar != null) bar.position = new Vector3(bar.position.x, to.y + HeadBarAboveTop, bar.position.z);

            _sizes[SizeOf(levels)] = new Size(colliders.Select(collider => (collider.center, collider.size)).ToArray(), bar == null ? default : bar.localPosition);
        }

        _isBuilt = true;
    }

    /// <summary>
    /// Makes a glowing material of the prefab go dark on a piece without power. Its glow is its _EmissionColor as handed
    /// over. Call it before the prefab is used.
    /// </summary>
    /// <param name="lit">How much of the glow it has with power, 1 for all of it.</param>
    /// <param name="dark">How much is left without.</param>
    public void AddGlow(string name, Material material, float lit, float dark)
    {
        var colour = material.GetColor("_EmissionColor");
        var off = new Material(material) { name = material.name + "_Dark", hideFlags = HideFlags.DontUnloadUnusedAsset };

        off.SetColor("_EmissionColor", colour * dark);
        material.SetColor("_EmissionColor", colour * lit);
        _glows[name] = new UpgradeGlow(material, off, colour);
    }

    /// <summary>The material a piece with power shows, or null when there is none by this name. Every piece shares it.</summary>
    public Material? LitMaterial(string name) => _glows.TryGetValue(name, out var glow) ? glow.Lit : null;

    /// <summary>Sets how much of its glow a material has on pieces with power, such as for a pulse.</summary>
    public void SetGlow(string name, float lit)
    {
        if (_glows.TryGetValue(name, out var glow)) glow.Lit.SetColor("_EmissionColor", glow.Colour * lit);
    }

    /// <summary>The piece a model in the world shows, or null when it isn't this furniture.</summary>
    public PlacedUpgrade? PieceOf(AgentModel model)
    {
        var obj = model.Obj;

        if (!_isBuilt || obj == null) return null;

        if (_pieces.TryGetValue(obj.Pointer, out var known) && !known.IsGone) return known;

        var body = obj.transform.Find(BodyName);

        if (body == null) return null;

        var piece = Create(obj, body);

        piece.Start(_glows.Values, CollidersOf(obj), HeadBarOf(obj), InView);

        return _pieces[obj.Pointer] = piece;
    }

    /// <summary>Shows a piece that just got an upgrade with its new parts. Call it from <see cref="UpgradeSet.Changed"/>.</summary>
    public void Refresh(long instanceId, UpgradeLevels levels)
    {
        if (!_isBuilt) return;

        Try(() =>
        {
            if (GameSingleton.Existing<BattleShowWorld>()?._AgentModelManager?.GetAgentModelByLogicInstanceId(instanceId) is not { } model || PieceOf(model) is not { } piece) return;

            model.configId = levels.FurnitureId;
            Dress(piece, model);
        });
    }

    /// <summary>Moves the pieces on. Call it every frame. Does nothing while none stands or the game is paused, and a piece out of view stays still.</summary>
    public void Animate()
    {
        if (_pieces.Count == 0 || _hasFailed) return;

        var seconds = Time.deltaTime;

        if (seconds <= 0f) return;

        // A try here, not Try: a lambda would allocate every frame, and C# allocates its closure even before the returns above.
        try
        {
            Step(seconds);
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>Runs work on the model. The first failure goes to <see cref="Failed"/> and stops the moving parts, and the game goes on.</summary>
    public void Try(Action work)
    {
        try
        {
            work();
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private void Step(float seconds)
    {
        List<IntPtr>? gone = null;
        var isAnyLit = false;

        foreach (var pair in _pieces)
        {
            if (pair.Value.IsGone) (gone ??= new List<IntPtr>()).Add(pair.Key);
            else isAnyLit |= pair.Value.Step(seconds);
        }

        if (gone != null)
        {
            foreach (var key in gone) _pieces.Remove(key);
        }

        if (isAnyLit) WhileLit?.Invoke(seconds);
    }

    private void Fail(Exception ex)
    {
        if (!_hasFailed) Failed?.Invoke(ex);

        _hasFailed = true;
    }

    /// <summary>
    /// The game calls this near the end of putting up any model, and again whenever its plants change. It uses models
    /// again for other pieces, so the parts are checked every time. A try here, not Try, so a model build allocates nothing.
    /// </summary>
    private static void ShowParts(AgentModel __instance)
    {
        foreach (var model in Models)
        {
            if (!model._isBuilt) continue;

            try
            {
                if (model.PieceOf(__instance) is { } piece) model.Dress(piece, __instance);
            }
            catch (Exception ex)
            {
                model.Fail(ex);
            }
        }
    }

    private void Dress(PlacedUpgrade piece, AgentModel model)
    {
        if (FurnitureUpgrades.Find(_setId) is not { } set) return;

        var levels = set.LevelsOf(model.configId) ?? set.Base;

        piece.Check(model, levels);

        if (levels.Equals(piece.Levels)) return;

        piece.Levels = levels;

        foreach (var part in Switched)
        {
            if (piece.Part(part) is { } at) at.gameObject.SetActive(IsShown(part, levels));
        }

        if (_sizes.TryGetValue(SizeOf(levels), out var size)) piece.Resize(size.Boxes, size.HeadBar);
    }

    private BoxCollider[] CollidersOf(GameObject piece) => piece.GetComponentsInChildren<BoxCollider>(true).Where(box => !IsKept(box.transform, piece.transform)).ToArray();

    private bool IsKept(Transform part, Transform root)
    {
        for (var at = part; at != null && at != root; at = at.parent)
        {
            if (KeepsColliders(at.name)) return true;
        }

        return false;
    }

    private static Transform? HeadBarOf(GameObject piece)
    {
        var bar = piece.GetComponent<ModelAnimator>()?.HeadBar;

        return bar == null ? null : bar.transform;
    }

    private static void Fit(BoxCollider collider, Vector3 low, Vector3 high)
    {
        var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

        for (var corner = 0; corner < 8; corner++)
        {
            var point = collider.transform.InverseTransformPoint(new Vector3((corner & 1) == 0 ? low.x : high.x, (corner & 2) == 0 ? low.y : high.y, (corner & 4) == 0 ? low.z : high.z));

            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }

        collider.center = (min + max) / 2f;
        collider.size = max - min;
    }

    /// <summary>The colliders and the head bar of a piece this size.</summary>
    private sealed record Size((Vector3 Center, Vector3 Size)[] Boxes, Vector3 HeadBar);
}

/// <summary>A glowing material as pieces with power show it, its dark copy, and its full glow.</summary>
internal sealed record UpgradeGlow(Material Lit, Material Dark, Color Colour);
