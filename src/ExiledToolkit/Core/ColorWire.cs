using System;
using System.Globalization;
using System.Text;
using ExiledToolkit.Lights;

namespace ExiledToolkit.Core;

/// <summary>A piece's colors on their way between players. Furniture goes by the host's id for it.</summary>
internal static class ColorWire
{
    public sealed record News(long Furniture, LightLook Look);

    public static byte[] Write(News news) => Encoding.UTF8.GetBytes(news.Furniture.ToString(CultureInfo.InvariantCulture) + "|" + news.Look.Text);

    public static News? Read(byte[]? body)
    {
        var parts = Encoding.UTF8.GetString(body ?? Array.Empty<byte>()).Split('|');

        return parts.Length == 2
            && long.TryParse(parts[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var furniture)
            && LightLook.Parse(parts[1]) is { } look
            ? new News(furniture, look)
            : null;
    }
}
