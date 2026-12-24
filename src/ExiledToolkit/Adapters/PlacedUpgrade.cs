using System;
using System.Collections.Generic;
using System.Linq;
using GameCore.HotUpdate.Battle.Show;
using UnityEngine;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// One piece of upgradable furniture in the world and its parts. A mod whose furniture runs on power or moves makes its
/// own class from this one. Toolkit 0.49.0 and newer.
/// </summary>
public class PlacedUpgrade
{
    private readonly GameObject _piece;
    private readonly Dictionary<string, Transform> _parts = new(StringComparer.Ordinal);
    private readonly List<(MeshRenderer Renderer, UpgradeGlow Glow)> _glowing = new();
    private BoxCollider[] _colliders = Array.Empty<BoxCollider>();
    private Transform? _headBar;
    private Renderer? _inView;
    private bool? _hadPower;

    public PlacedUpgrade(GameObject piece, Transform body)
    {
        _piece = piece;
        Body = body;

        // The mod's own parts first, in case the game's prefab has something by the same name.
        foreach (var part in body.GetComponentsInChildren<Transform>(true).Concat(piece.GetComponentsInChildren<Transform>(true))) _parts.TryAdd(part.name, part);
    }

    /// <summary>The mod's own model.</summary>
    public Transform Body { get; }

    /// <summary>The upgrades it shows, or null before it was first dressed.</summary>
    public UpgradeLevels? Levels { get; internal set; }

    /// <summary>True once the game has thrown the piece away.</summary>
    public bool IsGone => _piece == null || _piece.WasCollected;

    /// <summary>One of its parts by name, or null.</summary>
    public Transform? Part(string name) => _parts.TryGetValue(name, out var part) ? part : null;

    /// <summary>Whether it is running. Without power its lights are dark and nothing moves. Asked every frame.</summary>
    protected virtual bool HasPower => true;

    /// <summary>Runs every time the game puts the piece up or its plants change, before its parts are switched.</summary>
    /// <param name="levels">The upgrades it has now. <see cref="Levels"/> still has the ones it showed before.</param>
    protected internal virtual void Check(AgentModel model, UpgradeLevels levels)
    {
    }

    /// <summary>Moves its parts on by this many seconds. Runs every frame while it has power and is in view.</summary>
    protected virtual void Move(float seconds)
    {
    }

    /// <summary>Hides what only shows while it runs. Runs every frame without power, so do nothing when it is already done.</summary>
    protected virtual void Stop()
    {
    }

    internal void Start(IEnumerable<UpgradeGlow> glows, BoxCollider[] colliders, Transform? headBar, string inView)
    {
        _colliders = colliders;
        _headBar = headBar;
        _inView = Part(inView)?.GetComponentInChildren<MeshRenderer>(true);

        var all = glows.ToArray();

        foreach (var renderer in Body.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.sharedMaterial is not { } material) continue;

            foreach (var glow in all)
            {
                if (material.Pointer == glow.Lit.Pointer || material.Pointer == glow.Dark.Pointer) _glowing.Add((renderer, glow));
            }
        }
    }

    internal void Resize((Vector3 Center, Vector3 Size)[] boxes, Vector3 headBar)
    {
        for (var at = 0; at < Math.Min(boxes.Length, _colliders.Length); at++)
        {
            _colliders[at].center = boxes[at].Center;
            _colliders[at].size = boxes[at].Size;
        }

        if (_headBar != null) _headBar.localPosition = headBar;
    }

    /// <summary>Returns whether it has power and is in view.</summary>
    internal bool Step(float seconds)
    {
        if (Levels == null || !_piece.activeInHierarchy) return false;

        var hasPower = HasPower;

        if (_hadPower != hasPower)
        {
            _hadPower = hasPower;

            foreach (var (renderer, glow) in _glowing) renderer.sharedMaterial = hasPower ? glow.Lit : glow.Dark;
        }

        if (!hasPower)
        {
            Stop();

            return false;
        }

        if (_inView != null && !_inView.isVisible) return false;

        Move(seconds);

        return true;
    }
}
