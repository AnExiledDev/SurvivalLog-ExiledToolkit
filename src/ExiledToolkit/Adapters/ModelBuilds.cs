using System;
using ExiledToolkit.Core;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using UnityEngine;

namespace ExiledToolkit.Game;

/// <summary>
/// Builds the furniture models mods make themselves while the loading screen is up, so placing a piece never waits for
/// one. A mod adds each model when it loads and asks <see cref="ModelBuild.Get"/> for it where it used to build it.
/// Each model is built once per launch, and again at the next load if the game destroyed it. One that fails is logged
/// and leaves the others and the load alone. Main thread only. Toolkit 0.50.0 and newer.
/// </summary>
public static class ModelBuilds
{
    internal static Action<string> Log { get; set; } = _ => { };

    private static readonly ModelBook<GameObject> Book = new(IsAlive, () => Clock.Now, line => Log(line));

    /// <summary>
    /// Adds a model. <paramref name="build"/> builds the template and returns it, or returns the one it built before,
    /// and returns null when it can't build it. It runs while a map loads, after the game has loaded the map's furniture, so
    /// it can load the stock prefab it copies. <paramref name="mod"/> and <paramref name="name"/> are for the log.
    /// </summary>
    public static ModelBuild Add(string mod, string name, Func<GameObject?> build) => new(Book.Add(mod, name, build));

    /// <summary>
    /// BattleShowWorld.Initialize runs on every map load (a save, a new game or the tutorial) while the loading screen is
    /// still up, after the game has loaded the map's furniture and before it puts up any placed piece.
    /// </summary>
    internal static void Apply(PatchKit hooks) =>
        hooks.Patch(typeof(ModelBuilds), typeof(BattleShowWorld), "Initialize", new[] { typeof(GameSaveData), typeof(GameMode) }, prefix: nameof(BuildWhileLoading),
            consequence: "furniture models from mods are built when a piece is first placed, which can freeze the game for a moment");

    internal static GameObject? Get(ModelEntry<GameObject> model) => Book.Get(model);

    private static void BuildWhileLoading()
    {
        try
        {
            Book.BuildAll();
        }
        catch (Exception ex)
        {
            Log($"furniture models could not be built while loading: {ex}");
        }
    }

    private static bool IsAlive(GameObject template) => template != null && !template.WasCollected;
}

/// <summary>A model added with <see cref="ModelBuilds.Add"/>. Toolkit 0.50.0 and newer.</summary>
public sealed class ModelBuild
{
    private readonly ModelEntry<GameObject> _model;

    internal ModelBuild(ModelEntry<GameObject> model) => _model = model;

    /// <summary>
    /// The model's template, for the mod's hook on BattleResource.LoadOfficialPrefab. Normally it was built while the map
    /// loaded. If it wasn't, it is built now and the log says how long that took. Null when it can't be built, or when
    /// it failed earlier this launch; give the game the stock prefab then.
    /// </summary>
    public GameObject? Get() => ModelBuilds.Get(_model);
}
