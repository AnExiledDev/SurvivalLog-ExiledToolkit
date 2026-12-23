using System;
using System.Globalization;
using System.Text;

namespace ExiledToolkit.Core;

/// <summary>What the host's game tells its friends about an upgrade. Furniture goes by the host's id for it.</summary>
internal static class UpgradeWire
{
    /// <summary>The host's game upgraded a piece, and this is the row it has now.</summary>
    public sealed record News(long Furniture, int FurnitureId);

    public static byte[] Write(News news) => Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{news.Furniture}|{news.FurnitureId}"));

    public static News? ReadNews(byte[]? body)
    {
        var parts = Encoding.UTF8.GetString(body ?? Array.Empty<byte>()).Split('|');

        return parts.Length == 2
            && long.TryParse(parts[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var furniture)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var row)
            ? new News(furniture, row)
            : null;
    }
}
