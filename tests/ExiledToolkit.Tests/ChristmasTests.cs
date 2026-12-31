using System.Numerics;
using System.Text;
using ExiledToolkit.Core;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>
/// Christmas looks go on the game's list, after the looks it already has, and only while the furniture shows the model
/// the look was made for. The files come out facing the way Unity draws them.
/// </summary>
public class ChristmasTests
{
    private static readonly ChristmasEntry Bed = new(9001, "Mod_Bed", "Mod_Bed_Xmas");
    private static readonly ChristmasEntry Station = new(9002, "Mod_Station", "Mod_Station_Xmas");

    private readonly List<int> _ids = new() { 30001, 30002 };
    private readonly List<string> _names = new() { "P_Stove_Xmas", "P_Generator_Xmas" };
    private readonly Dictionary<int, string> _rows = new() { [9001] = "Mod_Bed", [9002] = "Mod_Station" };

    private bool Fit() => ChristmasList.Fit(_ids, _names, new[] { Bed, Station }, id => _rows.TryGetValue(id, out var name) ? name : null);

    [Fact]
    public void Looks_go_in_front_of_the_games_own_and_only_once()
    {
        Assert.True(Fit());
        Assert.False(Fit());

        Assert.Equal(new[] { 9002, 9001, 30001, 30002 }, _ids);
        Assert.Equal(new[] { "Mod_Station_Xmas", "Mod_Bed_Xmas", "P_Stove_Xmas", "P_Generator_Xmas" }, _names);
    }

    [Fact]
    public void A_mods_look_wins_over_the_one_the_game_has_for_the_same_row_until_the_mods_model_is_turned_off()
    {
        _ids.Add(9002);
        _names.Add("P_WaterTank_Xmas");
        Fit();

        // The game uses the first pair it finds.
        Assert.Equal("Mod_Station_Xmas", _names[_ids.IndexOf(9002)]);

        _rows[9002] = "P_WaterTank";
        Fit();

        Assert.Equal("P_WaterTank_Xmas", _names[_ids.IndexOf(9002)]);
    }

    [Fact]
    public void A_piece_whose_row_is_not_there_yet_waits_until_it_is()
    {
        _rows.Remove(9001);
        Fit();
        Assert.DoesNotContain(9001, _ids);

        _rows[9001] = "Mod_Bed";

        Assert.True(Fit());
        Assert.Equal("Mod_Bed_Xmas", _names[_ids.IndexOf(9001)]);
    }

    [Fact]
    public void A_piece_switched_back_to_the_games_model_loses_the_look_and_nothing_else()
    {
        Fit();
        _rows[9001] = "P_StockBed";

        Assert.True(Fit());
        Assert.Equal(new[] { 9002, 30001, 30002 }, _ids);
        Assert.Equal(new[] { "Mod_Station_Xmas", "P_Stove_Xmas", "P_Generator_Xmas" }, _names);
    }

    [Fact]
    public void Lists_that_do_not_match_up_are_left_alone()
    {
        _names.Add("P_Extra_Xmas");

        Assert.False(Fit());
        Assert.Equal(new[] { 30001, 30002 }, _ids);
    }

    [Fact]
    public void A_file_gives_its_meshes_in_Unitys_axes()
    {
        var file = ChristmasFile.Read(SampleFile());
        var mesh = Assert.Single(file.Meshes);

        Assert.Equal("Head", mesh.Part);
        Assert.Equal(new[] { new Vector3(-1, 2, 3), new Vector3(-4, 5, 6), new Vector3(-7, 8, 9) }, mesh.Positions);
        Assert.Equal(new[] { new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, -1) }, mesh.Normals);
        Assert.Equal(new[] { new Vector2(0, 1), new Vector2(1, 0), new Vector2(0, 0) }, mesh.Uvs);
        Assert.Equal(new[] { 0, 2, 1 }, mesh.Triangles);
    }

    [Fact]
    public void A_file_says_what_comes_off_and_what_is_repainted()
    {
        var file = ChristmasFile.Read(SampleFile());

        Assert.Equal(new ChristmasRemoval("Head_0", 12), Assert.Single(file.Removals));
        Assert.Equal(new ChristmasRepaint("Body_1", 34, 1), Assert.Single(file.Repaints));
        Assert.Equal(new byte[] { 7, 8, 9 }, Assert.Single(file.Images));
    }

    [Fact]
    public void A_material_leaves_out_what_the_file_does_not_name()
    {
        var file = ChristmasFile.Read(SampleFile());

        Assert.Equal(new ChristmasMaterial("Bulbs", new Vector4(1, 0.5f, 0.25f, 1), 0f, 0.3f, 0, new Vector3(1.5f, 1.5f, 1.5f), 0), file.Materials[0]);
        Assert.Equal(new ChristmasMaterial("Painted", Vector4.One, null, null, 0, Vector3.Zero, null), file.Materials[1]);
    }

    [Fact]
    public void A_file_cut_short_is_refused() => Assert.Throws<FormatException>(() => ChristmasFile.Read(SampleFile()[..^4]));

    /// <summary>One triangle on the part Head, with the number types the exporter writes.</summary>
    private static byte[] SampleFile()
    {
        var bin = new List<byte>();

        foreach (var number in new float[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }) bin.AddRange(BitConverter.GetBytes(number));
        foreach (var number in new sbyte[] { 127, 0, 0, 0, 0, 127, 0, 0, 0, 0, -127, 0 }) bin.Add((byte)number);
        foreach (var number in new ushort[] { 0, 65535, 65535, 0, 0, 0 }) bin.AddRange(BitConverter.GetBytes(number));
        foreach (var number in new ushort[] { 0, 1, 2, 0 }) bin.AddRange(BitConverter.GetBytes(number));

        bin.AddRange(new byte[] { 7, 8, 9, 0 });

        const string json = """
            {"nodes":[{"name":"Head","translation":[0,2,0],"mesh":0}],
             "meshes":[{"primitives":[{"material":0,"attributes":{"POSITION":0,"NORMAL":1,"TEXCOORD_0":2},"indices":3}]}],
             "accessors":[{"bufferView":0,"componentType":5126,"type":"VEC3","count":3},{"bufferView":1,"componentType":5120,"type":"VEC3","count":3,"normalized":true},
                          {"bufferView":2,"componentType":5123,"type":"VEC2","count":3,"normalized":true},{"bufferView":3,"componentType":5123,"type":"SCALAR","count":3}],
             "bufferViews":[{"byteOffset":0,"byteLength":36},{"byteOffset":36,"byteLength":12,"byteStride":4},{"byteOffset":48,"byteLength":12},{"byteOffset":60,"byteLength":6},{"byteOffset":68,"byteLength":3}],
             "images":[{"bufferView":4}],"textures":[{"source":0}],
             "materials":[{"name":"Bulbs","pbrMetallicRoughness":{"baseColorFactor":[1,0.5,0.25,1],"metallicFactor":0,"roughnessFactor":0.3,"baseColorTexture":{"index":0}},"emissiveFactor":[1.5,1.5,1.5],"emissiveTexture":{"index":0}},
                          {"name":"Painted","pbrMetallicRoughness":{"baseColorFactor":[1,1,1,1],"baseColorTexture":{"index":0}}}],
             "extras":{"replaces":[{"mesh":"Head_0","triangles":12}],"repaints":[{"mesh":"Body_1","triangles":34,"material":1}]}}
            """;
        var text = Encoding.UTF8.GetBytes(json);
        var file = new List<byte>();

        file.AddRange(BitConverter.GetBytes(0x46546C67u));
        file.AddRange(BitConverter.GetBytes(2u));
        file.AddRange(BitConverter.GetBytes((uint)(28 + text.Length + bin.Count)));
        file.AddRange(BitConverter.GetBytes((uint)text.Length));
        file.AddRange(BitConverter.GetBytes(0x4E4F534Au));
        file.AddRange(text);
        file.AddRange(BitConverter.GetBytes((uint)bin.Count));
        file.AddRange(BitConverter.GetBytes(0x004E4942u));
        file.AddRange(bin);

        return file.ToArray();
    }
}
