using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace ExiledToolkit.Core;

/// <summary>
/// A material in a Christmas file. The numbers that are null were not in the file, so a repainted material keeps its own.
/// Colors are linear. The pictures are indexes into <see cref="ChristmasFile.Images"/>.
/// </summary>
internal sealed record ChristmasMaterial(string Name, Vector4 Color, float? Metallic, float? Roughness, int? Image, Vector3 Glow, int? GlowImage);

/// <summary>New triangles for one part, in Unity's axes and measured from the part's own origin.</summary>
internal sealed record ChristmasMesh(string Part, int Material, Vector3[] Positions, Vector3[] Normals, Vector2[] Uvs, int[] Triangles);

/// <summary>A mesh of the normal model that gets new paint. <paramref name="Triangles"/> is its size, to check it is the right one.</summary>
internal sealed record ChristmasRepaint(string Mesh, int Triangles, int Material);

/// <summary>A mesh of the normal model that comes off, because the file has a new one in its place.</summary>
internal sealed record ChristmasRemoval(string Mesh, int Triangles);

/// <summary>
/// What a Christmas look changes on a mod's furniture model: the meshes that come off, the ones that get new paint and
/// the ones that go on. It is a .glb file with one node for each part of the model, and its "extras" name the meshes
/// of the normal model.
/// </summary>
internal sealed record ChristmasFile(
    IReadOnlyList<ChristmasMesh> Meshes,
    IReadOnlyList<ChristmasMaterial> Materials,
    IReadOnlyList<byte[]> Images,
    IReadOnlyList<ChristmasRemoval> Removals,
    IReadOnlyList<ChristmasRepaint> Repaints)
{
    private const uint Magic = 0x46546C67;
    private const uint JsonChunk = 0x4E4F534A;
    private const uint BinChunk = 0x004E4942;
    private const int SignedByte = 5120;
    private const int UnsignedShort = 5123;
    private const int UnsignedInt = 5125;
    private const int Float = 5126;

    public int TriangleCount => Meshes.Sum(mesh => mesh.Triangles.Length / 3);

    public static ChristmasFile Read(byte[] bytes)
    {
        var (json, bin) = Chunks(bytes);

        using var document = JsonDocument.Parse(json);

        var root = document.RootElement;
        var materials = List(root, "materials").Select(material => ReadMaterial(root, material)).ToList();
        var images = List(root, "images").Select(image => View(root, bin, image.GetProperty("bufferView").GetInt32()).ToArray()).ToList();
        var extras = root.GetProperty("extras");
        var removals = List(extras, "replaces").Select(one => new ChristmasRemoval(one.GetProperty("mesh").GetString()!, one.GetProperty("triangles").GetInt32())).ToList();
        var repaints = List(extras, "repaints").Select(one => new ChristmasRepaint(one.GetProperty("mesh").GetString()!, one.GetProperty("triangles").GetInt32(), one.GetProperty("material").GetInt32())).ToList();
        var meshes = new List<ChristmasMesh>();

        foreach (var node in List(root, "nodes"))
        {
            if (!node.TryGetProperty("mesh", out var index)) continue;

            foreach (var primitive in root.GetProperty("meshes")[index.GetInt32()].GetProperty("primitives").EnumerateArray())
                meshes.Add(ReadMesh(root, bin, node.GetProperty("name").GetString()!, primitive));
        }

        return new ChristmasFile(meshes, materials, images, removals, repaints);
    }

    private static (string Json, byte[] Bin) Chunks(byte[] bytes)
    {
        if (bytes.Length < 20 || BitConverter.ToUInt32(bytes, 0) != Magic) throw new FormatException("not a glb file");

        string? json = null;
        byte[]? bin = null;

        for (var at = 12; at + 8 <= bytes.Length;)
        {
            var length = (int)BitConverter.ToUInt32(bytes, at);
            var type = BitConverter.ToUInt32(bytes, at + 4);

            if (length < 0 || at + 8 + length > bytes.Length) throw new FormatException("the glb file is cut short");

            if (type == JsonChunk) json = Encoding.UTF8.GetString(bytes, at + 8, length);
            else if (type == BinChunk) bin = bytes.AsSpan(at + 8, length).ToArray();

            at += 8 + length;
        }

        return (json ?? throw new FormatException("the glb file has no JSON"), bin ?? Array.Empty<byte>());
    }

    private static ChristmasMaterial ReadMaterial(JsonElement root, JsonElement material)
    {
        var pbr = material.GetProperty("pbrMetallicRoughness");
        var color = pbr.TryGetProperty("baseColorFactor", out var c) ? new Vector4(c[0].GetSingle(), c[1].GetSingle(), c[2].GetSingle(), c[3].GetSingle()) : Vector4.One;
        var glow = material.TryGetProperty("emissiveFactor", out var e) ? new Vector3(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle()) : Vector3.Zero;

        return new ChristmasMaterial(material.GetProperty("name").GetString()!, color, Number(pbr, "metallicFactor"), Number(pbr, "roughnessFactor"), Picture(root, pbr, "baseColorTexture"), glow, Picture(root, material, "emissiveTexture"));
    }

    private static float? Number(JsonElement holder, string key) => holder.TryGetProperty(key, out var value) ? value.GetSingle() : null;

    private static int? Picture(JsonElement root, JsonElement holder, string key) =>
        holder.TryGetProperty(key, out var texture) ? root.GetProperty("textures")[texture.GetProperty("index").GetInt32()].GetProperty("source").GetInt32() : null;

    /// <summary>The file is right-handed and Unity left-handed, so X is mirrored and each triangle turned round.</summary>
    private static ChristmasMesh ReadMesh(JsonElement root, byte[] bin, string part, JsonElement primitive)
    {
        var attributes = primitive.GetProperty("attributes");
        var positions = Numbers(root, bin, attributes.GetProperty("POSITION").GetInt32(), 3);
        var normals = Numbers(root, bin, attributes.GetProperty("NORMAL").GetInt32(), 3);
        var uvs = Numbers(root, bin, attributes.GetProperty("TEXCOORD_0").GetInt32(), 2);
        var triangles = Indices(root, bin, primitive.GetProperty("indices").GetInt32());

        for (var i = 0; i + 2 < triangles.Length; i += 3) (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);

        return new ChristmasMesh(part, primitive.GetProperty("material").GetInt32(), Mirrored(positions), Mirrored(normals), Pairs(uvs), triangles);
    }

    private static Vector3[] Mirrored(float[] numbers)
    {
        var made = new Vector3[numbers.Length / 3];

        for (var i = 0; i < made.Length; i++) made[i] = new Vector3(-numbers[i * 3], numbers[i * 3 + 1], numbers[i * 3 + 2]);

        return made;
    }

    private static Vector2[] Pairs(float[] numbers)
    {
        var made = new Vector2[numbers.Length / 2];

        for (var i = 0; i < made.Length; i++) made[i] = new Vector2(numbers[i * 2], numbers[i * 2 + 1]);

        return made;
    }

    private static float[] Numbers(JsonElement root, byte[] bin, int accessor, int size)
    {
        var (data, type, count, stride) = Data(root, bin, accessor);
        var width = type switch { SignedByte => 1, UnsignedShort => 2, Float => 4, _ => throw new FormatException($"the glb file has numbers of type {type}") };
        var numbers = new float[count * size];

        if (stride == 0) stride = width * size;

        for (var i = 0; i < count; i++)
            for (var k = 0; k < size; k++)
            {
                var at = i * stride + k * width;

                numbers[i * size + k] = type switch
                {
                    SignedByte => Math.Max((sbyte)data[at] / 127f, -1f),
                    UnsignedShort => BitConverter.ToUInt16(data, at) / 65535f,
                    _ => BitConverter.ToSingle(data, at),
                };
            }

        return numbers;
    }

    private static int[] Indices(JsonElement root, byte[] bin, int accessor)
    {
        var (data, type, count, _) = Data(root, bin, accessor);
        var indices = new int[count];

        if (type != UnsignedShort && type != UnsignedInt) throw new FormatException($"the glb file has triangles of type {type}");

        for (var i = 0; i < count; i++) indices[i] = type == UnsignedInt ? (int)BitConverter.ToUInt32(data, i * 4) : BitConverter.ToUInt16(data, i * 2);

        return indices;
    }

    private static (byte[] Data, int Type, int Count, int Stride) Data(JsonElement root, byte[] bin, int index)
    {
        var accessor = root.GetProperty("accessors")[index];
        var view = accessor.GetProperty("bufferView").GetInt32();
        var stride = root.GetProperty("bufferViews")[view].TryGetProperty("byteStride", out var s) ? s.GetInt32() : 0;

        return (View(root, bin, view).ToArray(), accessor.GetProperty("componentType").GetInt32(), accessor.GetProperty("count").GetInt32(), stride);
    }

    private static ReadOnlySpan<byte> View(JsonElement root, byte[] bin, int index)
    {
        var view = root.GetProperty("bufferViews")[index];

        return bin.AsSpan(view.TryGetProperty("byteOffset", out var offset) ? offset.GetInt32() : 0, view.GetProperty("byteLength").GetInt32());
    }

    private static IEnumerable<JsonElement> List(JsonElement holder, string key) => holder.TryGetProperty(key, out var list) ? list.EnumerateArray() : Enumerable.Empty<JsonElement>();
}
