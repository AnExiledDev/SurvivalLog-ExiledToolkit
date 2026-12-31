using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Core;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ExiledToolkit.Game;

/// <summary>
/// Christmas looks for the furniture models mods make themselves. A look goes on the list the game keeps for its free
/// Christmas DLC, so it works like the game's: the player claims the DLC's furniture bundle once, then picks the look
/// for a piece in the Renovation tab of Planning Mode. The look is the mod's normal model with a .glb file put on it
/// that adds, removes and repaints meshes, so lights, moving parts and colliders keep working. It is built when a map
/// with a piece that wears it loads, or when the player first picks it. Main thread only. Toolkit 0.55.0 and newer.
/// </summary>
public static class ChristmasLooks
{
    private const int ChristmasDlc = 1;
    private const string Folder = "Assets/RuntimeAssets/Prefabs/Furniture/";
    private const string Ending = "_Xmas";
    private const int LastOpaqueQueue = (int)RenderQueue.GeometryLast;

    private static readonly string[] Maps = { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap", "_DetailAlbedoMap", "_DetailNormalMap", "_SpecGlossMap" };
    private static readonly string[] MapKeywords = { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_EMISSION", "_DETAIL_MULX2", "_SPECGLOSSMAP" };

    internal static Action<string> Log { get; set; } = _ => { };

    private static readonly List<Look> Looks = new();
    private static readonly ModelBook<GameObject> Book = new(template => template != null && !template.WasCollected, () => Clock.Now, line => Log(line));
    private static readonly HashSet<ModelEntry<GameObject>> OnThisMap = new();

    private static GameObject? _holder;
    private static IntPtr _dlcRows;
    private static IntPtr _furnitureRows;
    private static int _furnitureCount;
    private static bool _isStale = true;
    private static bool _hasFailed;

    /// <summary>
    /// Adds a Christmas look. <paramref name="resName"/> is the ResName on the furniture's row, and the mod gives the
    /// normal model for it in its own hook on BattleResource.LoadOfficialPrefab. Rows that share a ResName need only one
    /// call. <paramref name="file"/> reads the .glb file; it runs when the look is built.
    /// <paramref name="mod"/> and <paramref name="name"/> are for the log.
    /// </summary>
    public static void Add(string mod, string name, int furnitureId, string resName, Func<byte[]> file)
    {
        if (file == null) throw new ArgumentNullException(nameof(file));

        var entry = new ChristmasEntry(furnitureId, resName ?? throw new ArgumentNullException(nameof(resName)), resName + Ending);

        if (Looks.Any(look => look.Entry.ChristmasResName == entry.ChristmasResName))
        {
            Log($"{mod}: {name} has a Christmas look already, the second one is left out");

            return;
        }

        Looks.Add(new Look(entry, Folder + entry.ChristmasResName, Folder + resName, Book.Add(mod, name + " (Christmas)", () => Build(entry, Folder + resName, file))));
        _isStale = true;
    }

    /// <summary>For a mod that changes the ResName on a furniture row while the game runs: checks which looks fit again.</summary>
    public static void Refresh() => _isStale = true;

    internal static void Apply(PatchKit hooks)
    {
        const string ifMissed = "furniture from mods has no Christmas look";

        if (!hooks.Patch(typeof(ChristmasLooks), typeof(BattleResource), "LoadOfficialPrefab", new[] { typeof(string) }, prefix: nameof(GiveChristmasModel), consequence: ifMissed)) return;

        hooks.Patch(typeof(ChristmasLooks), typeof(PreLoaderDataExtension), "AddChild", prefix: nameof(SkipPreloading), consequence: "maps with Christmas furniture from mods may load slower");
        hooks.Patch(typeof(ChristmasLooks), typeof(BattleShowWorld), "Initialize", new[] { typeof(GameSaveData), typeof(GameMode) }, prefix: nameof(BuildWhileLoading), consequence: "Christmas furniture from mods is built when the game first shows it, which can freeze the game for a moment");
        hooks.Patch(typeof(ChristmasLooks), typeof(ConfigManager), "EnsureFurnitureSkinCache", Type.EmptyTypes, prefix: nameof(KeepListed), consequence: ifMissed);
    }

    // ---- The game's list ----

    /// <summary>
    /// The game calls this before every question about looks, and builds its lookup again when the tables are new ones.
    /// The mods' looks go on the DLC's lists first, and clearing the lookup makes the game build it with them.
    /// </summary>
    private static void KeepListed(ConfigManager __instance)
    {
        if (_hasFailed || Looks.Count == 0) return;

        try
        {
            var dlcs = __instance._Config_Dlc_Dict;
            var furniture = __instance._Config_Furniture_Dict;

            if (dlcs == null || furniture == null) return;
            // The count changes when a mod adds its rows later than this.
            if (!_isStale && dlcs.Pointer == _dlcRows && furniture.Pointer == _furnitureRows && furniture.Count == _furnitureCount) return;
            if (!dlcs.ContainsKey(ChristmasDlc)) return;

            var row = dlcs[ChristmasDlc];

            if (row?.SkinBaseFurnitureIds == null || row.SkinResNames == null) return;

            var ids = new List<int>();
            var names = new List<string>();

            foreach (var id in row.SkinBaseFurnitureIds) ids.Add(id);
            foreach (var name in row.SkinResNames) names.Add(name);

            if (ChristmasList.Fit(ids, names, Looks.Select(look => look.Entry), ModelOf))
            {
                row.SkinBaseFurnitureIds.Clear();
                row.SkinResNames.Clear();

                foreach (var id in ids) row.SkinBaseFurnitureIds.Add(id);
                foreach (var name in names) row.SkinResNames.Add(name);

                __instance._skinIdsByBaseRes = null;
            }

            _dlcRows = dlcs.Pointer;
            _furnitureRows = furniture.Pointer;
            _furnitureCount = furniture.Count;
            _isStale = false;

            string? ModelOf(int id) => furniture.ContainsKey(id) ? furniture[id]?.ResName : null;
        }
        catch (Exception ex)
        {
            _hasFailed = true;
            Log($"furniture from mods has no Christmas look, the game's list could not be changed: {ex}");
        }
    }

    // ---- The model ----

    private static Look? LookAt(string? path)
    {
        if (path == null || !path.EndsWith(Ending, StringComparison.Ordinal)) return null;

        foreach (var look in Looks)
            if (look.Path == path) return look;

        return null;
    }

    private static bool GiveChristmasModel(string __0, ref GameObject __result)
    {
        if (LookAt(__0) is not { } look) return true;

        __result = Book.Get(look.Model) ?? BattleResource.LoadPrefabWithFallback(look.NormalPath);

        return false;
    }

    /// <summary>The game preloads the model of every piece on the map from its own files. Ours aren't in them, so they are built instead.</summary>
    private static bool SkipPreloading(string __1)
    {
        if (LookAt(__1) is not { } look) return true;

        OnThisMap.Add(look.Model);

        return false;
    }

    private static void BuildWhileLoading()
    {
        if (OnThisMap.Count == 0) return;

        try
        {
            Book.BuildAll(OnThisMap.Contains);
        }
        catch (Exception ex)
        {
            Log($"Christmas furniture could not be built while loading: {ex}");
        }

        OnThisMap.Clear();
    }

    private static GameObject Build(ChristmasEntry entry, string normalPath, Func<byte[]> read)
    {
        var file = ChristmasFile.Read(read());
        var normal = BattleResource.LoadPrefabWithFallback(normalPath);

        if (normal == null) throw new InvalidOperationException("the normal model could not be loaded");

        if (_holder == null || _holder.WasCollected)
        {
            _holder = new GameObject("Christmas furniture models");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }

        var copy = Object.Instantiate(normal, _holder.transform);

        try
        {
            copy.name = entry.ChristmasResName;
            Dress(copy, file, entry.ChristmasResName);

            return copy;
        }
        catch
        {
            Object.DestroyImmediate(copy);

            throw;
        }
    }

    private static void Dress(GameObject copy, ChristmasFile file, string name)
    {
        var pieces = new Dictionary<string, MeshRenderer>();

        foreach (var renderer in copy.GetComponentsInChildren<MeshRenderer>(true)) pieces.TryAdd(renderer.name, renderer);

        var animator = copy.GetComponent<ModelAnimator>();
        var listed = new List<MeshRenderer>();

        if (animator != null && animator.Renderers != null)
            foreach (var renderer in animator.Renderers)
                if (renderer != null) listed.Add(renderer);

        // Found before anything comes off, since a part's first mesh is what shows where the part is.
        var siblings = file.Meshes.Select(mesh => mesh.Part).Distinct().ToDictionary(part => part, part =>
            pieces.TryGetValue(part + "_0", out var first) || pieces.TryGetValue(part + "_mesh0", out first) ? first : throw new FormatException($"the model has no part {part}"));
        var parents = siblings.ToDictionary(pair => pair.Key, pair => pair.Value.transform.parent);
        var spots = siblings.ToDictionary(pair => pair.Key, pair => (pair.Value.transform.localPosition, pair.Value.transform.localRotation, pair.Value.transform.localScale, pair.Value.gameObject.layer));
        var plain = pieces.Values.Select(renderer => renderer.sharedMaterial).FirstOrDefault(IsPlain) ?? throw new FormatException("the model has no material to copy");
        var paint = new Paint(file, name, plain);

        foreach (var repaint in file.Repaints)
        {
            var renderer = Piece(repaint.Mesh, repaint.Triangles);

            renderer.sharedMaterial = paint.Over(renderer.sharedMaterial, repaint.Material);
        }

        foreach (var removal in file.Removals)
        {
            var renderer = Piece(removal.Mesh, removal.Triangles);

            listed.RemoveAll(one => one.Pointer == renderer.Pointer);
            Object.DestroyImmediate(renderer.gameObject);
        }

        for (var i = 0; i < file.Meshes.Count; i++)
        {
            var mesh = file.Meshes[i];
            var (position, rotation, scale, layer) = spots[mesh.Part];
            var made = new GameObject($"{mesh.Part}_xmas{i}") { layer = layer };

            made.transform.SetParent(parents[mesh.Part], false);
            made.transform.localPosition = position;
            made.transform.localRotation = rotation;
            made.transform.localScale = scale;
            made.AddComponent<MeshFilter>().sharedMesh = MakeMesh(mesh, made.name);

            var renderer = made.AddComponent<MeshRenderer>();

            renderer.sharedMaterial = paint.New(mesh.Material);
            listed.Add(renderer);
        }

        // The game doesn't dye a look, and a palette would dye meshes that are gone.
        if (copy.GetComponent<FurnitureDyePalette>() is { } palette && palette != null) Object.DestroyImmediate(palette);

        if (animator == null) return;

        var all = new Il2CppSystem.Collections.Generic.List<MeshRenderer>();

        foreach (var renderer in listed) all.Add(renderer);

        animator.Renderers = all;

        MeshRenderer Piece(string mesh, int triangles)
        {
            if (!pieces.TryGetValue(mesh, out var renderer)) throw new FormatException($"the model has no mesh {mesh}");

            var count = renderer.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3;

            return count == triangles ? renderer : throw new FormatException($"mesh {mesh} has {count} triangles and the Christmas file was made for {triangles}");
        }
    }

    private static bool IsPlain(Material? material) => material != null && material.renderQueue <= LastOpaqueQueue && !material.name.Contains("Glass", StringComparison.Ordinal);

    private static Mesh MakeMesh(ChristmasMesh source, string name)
    {
        var mesh = new Mesh { name = name };

        if (source.Positions.Length > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;

        mesh.vertices = source.Positions.Select(Unity).ToArray();
        mesh.normals = source.Normals.Select(Unity).ToArray();
        mesh.uv = source.Uvs.Select(uv => new Vector2(uv.X, uv.Y)).ToArray();
        mesh.triangles = source.Triangles;
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);

        return mesh;
    }

    private static Vector3 Unity(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    private sealed record Look(ChristmasEntry Entry, string Path, string NormalPath, ModelEntry<GameObject> Model);

    /// <summary>The materials and pictures of one Christmas file. Each is made once, however many meshes use it.</summary>
    private sealed class Paint
    {
        private readonly ChristmasFile _file;
        private readonly string _name;
        private readonly Material _plain;
        private readonly Dictionary<int, Texture2D> _pictures = new();
        private readonly Dictionary<int, Material> _made = new();
        private readonly Dictionary<(IntPtr, int), Material> _repainted = new();

        public Paint(ChristmasFile file, string name, Material plain)
        {
            _file = file;
            _name = name;
            _plain = plain;
        }

        /// <summary>The material for a new mesh: one of the model's own, without its pictures.</summary>
        public Material New(int index)
        {
            if (_made.TryGetValue(index, out var known)) return known;

            var look = _file.Materials[index];
            var material = new Material(_plain) { name = $"{_name}_{look.Name}", hideFlags = HideFlags.DontUnloadUnusedAsset };

            foreach (var map in Maps)
                if (material.HasProperty(map)) material.SetTexture(map, null);

            foreach (var keyword in MapKeywords) material.DisableKeyword(keyword);

            SetPicture(material, look.Image is int image ? Picture(image) : Texture2D.whiteTexture);
            SetFinish(material, look);

            return _made[index] = material;
        }

        /// <summary>The material a mesh has, with only what the look names changed. It keeps its name, which some mods look for.</summary>
        public Material Over(Material old, int index)
        {
            if (_repainted.TryGetValue((old.Pointer, index), out var known)) return known;

            var look = _file.Materials[index];
            var material = new Material(old) { name = old.name, hideFlags = HideFlags.DontUnloadUnusedAsset };

            if (look.Image is int image) SetPicture(material, Picture(image));

            SetFinish(material, look);

            return _repainted[(old.Pointer, index)] = material;
        }

        private static void SetPicture(Material material, Texture picture)
        {
            foreach (var map in new[] { "_BaseMap", "_MainTex" })
            {
                if (!material.HasProperty(map)) continue;

                material.SetTexture(map, picture);
                material.SetTextureScale(map, Vector2.one);
                material.SetTextureOffset(map, Vector2.zero);
            }
        }

        private void SetFinish(Material material, ChristmasMaterial look)
        {
            // The file's colors are linear. Unity takes a material's colors as sRGB and converts them itself.
            var color = new Color(look.Color.X, look.Color.Y, look.Color.Z, look.Color.W).gamma;

            foreach (var name in new[] { "_BaseColor", "_Color" })
                if (material.HasProperty(name)) material.SetColor(name, color);

            if (look.Metallic is float metallic && material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);

            if (look.Roughness is float roughness)
                foreach (var name in new[] { "_Smoothness", "_Glossiness" })
                    if (material.HasProperty(name)) material.SetFloat(name, 1f - roughness);

            // A glow is a color times a strength. Only the color is converted, so it is taken at full brightness first.
            var bright = Math.Max(look.Glow.X, Math.Max(look.Glow.Y, look.Glow.Z));

            if (bright <= 0f || !material.HasProperty("_EmissionColor")) return;

            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", new Color(look.Glow.X / bright, look.Glow.Y / bright, look.Glow.Z / bright).gamma * bright);

            if (look.GlowImage is int glow) material.SetTexture("_EmissionMap", Picture(glow));
        }

        private Texture2D Picture(int index)
        {
            if (_pictures.TryGetValue(index, out var known)) return known;

            var texture = new Texture2D(4, 4, TextureFormat.DXT1, true, false)
            {
                name = $"{_name}_{index}",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };

            if (!ImageConversion.LoadImage(texture, new Il2CppStructArray<byte>(_file.Images[index]), true)) throw new FormatException($"picture {index} could not be read");

            return _pictures[index] = texture;
        }
    }
}
