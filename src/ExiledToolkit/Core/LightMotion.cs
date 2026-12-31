using System;

namespace ExiledToolkit.Lights;

/// <summary>One bulb: its place in the row, how far along the piece it is (0 to 1), and a number of its own for the flicker.</summary>
public readonly record struct Bulb(int Index, float Along, int Seed);

/// <summary>How a piece spreads its light colors over its bulbs.</summary>
/// <param name="Blends">The colors run into each other along the piece, like an LED strip. Off, each bulb has one color.</param>
/// <param name="Repeats">How many times the colors come round along a piece that blends.</param>
public readonly record struct LightSpread(bool Blends, float Repeats = 1);

/// <summary>
/// The color and brightness of a bulb at a moment. Plain math with no game types, so a mod's tests can run it. Time is in
/// seconds. Toolkit 0.55.0 and newer.
/// </summary>
public static class LightMotion
{
    /// <summary>Whether the look changes over time. A piece that doesn't move needs drawing only once.</summary>
    public static bool IsMoving(LightLook look) => look.Pattern switch
    {
        LightPattern.Steady => false,
        LightPattern.Flow => look.Lights.Count > 1,
        _ => true,
    };

    /// <summary>The bulb's color, each channel 0 to 1.</summary>
    public static (float R, float G, float B) Color(LightLook look, LightSpread spread, Bulb bulb, float time)
    {
        var count = look.Lights.Count;
        var flowed = look.Pattern == LightPattern.Flow ? Pace(look, time) : 0;

        if (!spread.Blends) return Channels(look.Lights[Wrap(bulb.Index - (int)Math.Floor(flowed * 1.6), count)]);

        var place = Wrap(bulb.Along * count * spread.Repeats - flowed * 0.5 * Math.Max(1, count / 3.0), count);
        var from = (int)Math.Floor(place);
        var part = Smooth(place - from);
        var (r, g, b) = Channels(look.Lights[from % count]);
        var (r2, g2, b2) = Channels(look.Lights[(from + 1) % count]);

        return (Mix(r, r2, part), Mix(g, g2, part), Mix(b, b2, part));
    }

    /// <summary>The bulb's brightness: 1 is fully lit at normal brightness.</summary>
    public static float Level(LightLook look, LightSpread spread, Bulb bulb, float time)
    {
        var moved = Pace(look, time);
        var level = look.Pattern switch
        {
            LightPattern.Twinkle => 0.18 + 0.95 * Noise(moved * 1.7 + Hash(bulb.Seed) * 9, bulb.Seed),
            LightPattern.Fade => 0.52 + 0.48 * Math.Sin(moved * 1.5),
            LightPattern.Chase when spread.Blends => Runner(bulb.Along - moved * 0.35),
            LightPattern.Chase => Wrap(bulb.Index - (int)Math.Floor(moved * 4), 3) == 0 ? 1.1 : 0.14,
            _ => 1,
        };

        return (float)(level * look.Brightness / 100);
    }

    // The game's clock grows all day, and a sine of a big number in floats jumps, so the math is in doubles.
    private static double Pace(LightLook look, float time) => (double)time * look.Speed / 100;

    private static double Runner(double place)
    {
        var part = Wrap(place, 1);

        return 0.1 + part * part;
    }

    private static double Hash(double number)
    {
        var value = Math.Sin(number * 127.1) * 43758.5453;

        return value - Math.Floor(value);
    }

    private static double Noise(double time, int seed)
    {
        var step = Math.Floor(time);
        var from = Hash(step + seed * 57.3);

        return from + (Hash(step + 1 + seed * 57.3) - from) * Smooth(time - step);
    }

    private static double Smooth(double part) => part * part * (3 - 2 * part);

    private static double Wrap(double value, double size)
    {
        var left = value % size;

        if (left < 0) left += size;

        // A tiny negative number plus the size can round up to the size itself.
        return left >= size ? 0 : left;
    }

    private static int Wrap(int value, int size) => ((value % size) + size) % size;

    private static float Mix(float from, float to, double part) => (float)(from + (to - from) * part);

    private static (float R, float G, float B) Channels(Rgb color) => (color.R / 255f, color.G / 255f, color.B / 255f);
}
