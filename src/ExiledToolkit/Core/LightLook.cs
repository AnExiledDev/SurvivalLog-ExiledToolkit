using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ExiledToolkit.Lights;

/// <summary>How a light changes over time.</summary>
public enum LightPattern
{
    Steady = 0,

    /// <summary>Every bulb flickers on its own.</summary>
    Twinkle = 1,

    /// <summary>All bulbs get dim and bright together.</summary>
    Fade = 2,

    /// <summary>The bright spot runs along the bulbs.</summary>
    Chase = 3,

    /// <summary>The colors move along the bulbs.</summary>
    Flow = 4,
}

/// <summary>A color as the player picks it, with no transparency.</summary>
public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static readonly Rgb White = new(255, 255, 255);

    /// <summary>Reads "#ffcc88", "ffcc88" or "#fc8". Null for anything else.</summary>
    public static Rgb? Parse(string? text)
    {
        var hex = (text ?? "").Trim().TrimStart('#');

        if (hex.Length == 3) hex = string.Concat(hex.Select(digit => new string(digit, 2)));

        return hex.Length == 6 && int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value)
            ? new Rgb((byte)(value >> 16), (byte)(value >> 8), (byte)value)
            : null;
    }

    /// <summary>Six small hex digits with no #.</summary>
    public string Hex => ((R << 16) | (G << 8) | B).ToString("x6", CultureInfo.InvariantCulture);

    public override string ToString() => "#" + Hex;
}

/// <summary>
/// The colors the player gave one piece: a color for each part that has one (a cord, a frame), and for a lamp its light
/// colors and how they move. <see cref="Text"/> is what a mod saves; it holds only small letters, digits, dots and
/// hyphens. Toolkit 0.54.0 and newer.
/// </summary>
public sealed class LightLook : IEquatable<LightLook>
{
    public const int MostLights = 6;
    public const int SlowestSpeed = 10;
    public const int FastestSpeed = 300;
    public const int DimmestBrightness = 10;
    public const int BrightestBrightness = 200;

    private const string Format = "1";

    private readonly KeyValuePair<string, Rgb>[] _parts;

    /// <param name="parts">The parts' colors by id. An id is small letters and digits.</param>
    /// <param name="lights">One to six colors. None at all reads as white.</param>
    public LightLook(IEnumerable<KeyValuePair<string, Rgb>> parts, IEnumerable<Rgb> lights, LightPattern pattern = LightPattern.Steady, int speed = 100, int brightness = 100, bool lightsRoom = true)
    {
        _parts = parts.ToArray();

        if (_parts.FirstOrDefault(part => !IsId(part.Key)).Key is { } bad) throw new ArgumentException($"\"{bad}\" can't be a part's id", nameof(parts));

        var colors = lights.Take(MostLights).ToArray();

        Lights = colors.Length > 0 ? colors : new[] { Rgb.White };
        Pattern = Enum.IsDefined(pattern) ? pattern : LightPattern.Steady;
        Speed = Math.Clamp(speed, SlowestSpeed, FastestSpeed);
        Brightness = Math.Clamp(brightness, DimmestBrightness, BrightestBrightness);
        LightsRoom = lightsRoom;
        Text = string.Join("-", Format, string.Join(".", _parts.Select(part => part.Key + "." + part.Value.Hex)), string.Join(".", Lights.Select(light => light.Hex)), Number((int)Pattern), Number(Speed), Number(Brightness), LightsRoom ? "1" : "0");
    }

    public IReadOnlyList<KeyValuePair<string, Rgb>> Parts => _parts;

    public IReadOnlyList<Rgb> Lights { get; }

    public LightPattern Pattern { get; }

    /// <summary>Percent of the normal speed.</summary>
    public int Speed { get; }

    /// <summary>Percent of the normal brightness.</summary>
    public int Brightness { get; }

    /// <summary>Whether the lamp lights the room. Without it the bulbs only glow.</summary>
    public bool LightsRoom { get; }

    public string Text { get; }

    public Rgb? Part(string id)
    {
        foreach (var part in _parts)
        {
            if (part.Key == id) return part.Value;
        }

        return null;
    }

    /// <summary>Reads <see cref="Text"/>. Null when it isn't one, such as a damaged save.</summary>
    public static LightLook? Parse(string? text)
    {
        var fields = (text ?? "").Split('-');

        if (fields.Length != 7 || fields[0] != Format) return null;

        var names = fields[1].Length == 0 ? Array.Empty<string>() : fields[1].Split('.');
        var parts = new List<KeyValuePair<string, Rgb>>();

        if (names.Length % 2 != 0) return null;

        for (var i = 0; i < names.Length; i += 2)
        {
            if (!IsId(names[i]) || Rgb.Parse(names[i + 1]) is not { } color) return null;

            parts.Add(new KeyValuePair<string, Rgb>(names[i], color));
        }

        var lights = fields[2].Split('.').Select(Rgb.Parse).ToArray();

        if (lights.Any(light => light == null) || Read(fields[3]) is not { } pattern || Read(fields[4]) is not { } speed || Read(fields[5]) is not { } brightness) return null;

        return new LightLook(parts, lights.Select(light => light!.Value), (LightPattern)pattern, speed, brightness, fields[6] != "0");
    }

    /// <summary>
    /// This look on a piece that starts as <paramref name="piece"/>: the piece's own parts, in the colors this look has
    /// for them. A save from before a part was added, or a look sent for another piece, can't leave a part without a color.
    /// </summary>
    public LightLook On(LightLook piece) => new(piece._parts.Select(part => new KeyValuePair<string, Rgb>(part.Key, Part(part.Key) ?? part.Value)), Lights, Pattern, Speed, Brightness, LightsRoom);

    public bool Equals(LightLook? other) => other != null && other.Text == Text;

    public override bool Equals(object? obj) => Equals(obj as LightLook);

    public override int GetHashCode() => Text.GetHashCode();

    public override string ToString() => Text;

    private static bool IsId(string id) => id.Length > 0 && id.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9');

    private static int? Read(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
}
