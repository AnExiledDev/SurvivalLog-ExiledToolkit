using System;
using System.Globalization;
using System.Linq;
using ExiledToolkit.Kit;
using ExiledToolkit.Lights;
using ExiledToolkit.Web;

namespace ExiledToolkit.Core;

/// <summary>The scripts sent to colors.js, and what the picker shows, written as a JavaScript object.</summary>
internal static class ColorPage
{
    public const string Global = "window.__exiledtoolkitcolors";
    public const string Close = "close()";

    public static string Open(int id, ColorRequest request, bool isChinese) => "open({"
        + "id:" + id.ToString(CultureInfo.InvariantCulture)
        + ",title:" + JsText.Literal(request.Title.Pick(isChinese))
        + ",parts:[" + string.Join(",", request.Parts.Select(part => "{id:" + JsText.Literal(part.Id) + ",name:" + JsText.Literal(part.Name.Pick(isChinese)) + "}")) + "]"
        + ",lights:" + (request.HasLights ? "true" : "false")
        + ",look:" + JsText.Literal(request.Look.On(request.Default).Text)
        + ",def:" + JsText.Literal(request.Default.Text)
        + ",words:" + JsText.Object(ColorTexts.Page.Select(word => (word.Name, word.Phrase.Pick(isChinese))))
        + "})";
}

/// <summary>A message from colors.js, sent as <c>slmod|toolkitcolors|verb|args</c>. Anything else parses to Unknown.</summary>
internal abstract record ColorCommand
{
    public const string Prefix = "slmod|toolkitcolors|";
    public const string NoScriptMessage = Prefix + "noscript";

    private ColorCommand()
    {
    }

    /// <summary>The script was just installed in a fresh page, so no picker is open.</summary>
    public sealed record Ready : ColorCommand;

    /// <summary>The page answered without the script: the web view reloaded.</summary>
    public sealed record NoScript : ColorCommand;

    /// <summary>The player changed something, and this is everything as it is now.</summary>
    /// <param name="Id">The picker it came from, so one that comes late can't color the next piece.</param>
    public sealed record Set(int Id, LightLook Look) : ColorCommand;

    /// <summary>The color code box took or lost the keyboard.</summary>
    public sealed record Typing(bool IsOn) : ColorCommand;

    public sealed record Closed(int Id) : ColorCommand;

    public sealed record Unknown(string Text) : ColorCommand;

    public static ColorCommand Parse(string message)
    {
        if (!message.StartsWith(Prefix, StringComparison.Ordinal)) return new Unknown(message);

        var parts = message.Substring(Prefix.Length).Split('|');

        return (parts[0], parts.Length) switch
        {
            ("ready", 1) => new Ready(),
            ("noscript", 1) => new NoScript(),
            ("closed", 2) when Number(parts[1]) is { } id => new Closed(id),
            ("typing", 2) => new Typing(parts[1] == "1"),
            ("set", 3) when Number(parts[1]) is { } id && LightLook.Parse(parts[2]) is { } look => new Set(id, look),
            _ => new Unknown(message),
        };
    }

    private static int? Number(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}
