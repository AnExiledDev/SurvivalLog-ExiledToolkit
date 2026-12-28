using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using ExiledToolkit.Web;

namespace ExiledToolkit.Core;

/// <summary>What the screen asks the game for: items by id, and the level steps are checked against.</summary>
internal sealed record UpgradeView(Func<int, string> ItemName, Func<int, string> ItemIcon, Func<int, int> Have, int Level)
{
    /// <summary>Whether a crafting mod can make an item. With no such mod, nothing can be made.</summary>
    public Func<int, bool> CanCraft { get; init; } = _ => false;

    /// <summary>Whether the next step of a track was handed to the crafting mod.</summary>
    public Func<string, bool> IsQueued { get; init; } = _ => false;
}

/// <summary>The scripts sent to upgrades.js, and what the screen shows, written as a JavaScript object.</summary>
internal static class UpgradePage
{
    public const string Global = "window.__exiledtoolkitupgrades";

    public const string Close = "close()";

    public static string Open(string data) => "open(" + data + ")";

    /// <param name="hasBought">True after an upgrade was paid for, which flashes the picture.</param>
    public static string Update(string data, bool hasBought) => "update(" + data + "," + Flag(hasBought) + ")";

    /// <summary>Everything the screen shows for a piece with these upgrades.</summary>
    public static string Data(UpgradeSet set, UpgradeLevels levels, UpgradeView view, bool isChinese)
    {
        var stats = set.Stats(levels);
        var words = UpgradeTexts.Page.Select(word => (word.Name, word.Phrase.Pick(isChinese)));
        var sub = set.LevelText is { } levelText ? levelText.Say(isChinese, view.Level) : "";

        return Fields(
            ("title", Text(set.Title.Pick(isChinese))),
            ("sub", Text(sub)),
            ("yours", Text((set.Yours ?? set.Title).Pick(isChinese))),
            ("words", JsText.Object(words)),
            ("picture", Picture(set.Picture)),
            ("show", Texts(set.Shown(levels))),
            ("stats", List(stats, stat => Fields(("id", Text(stat.Id)), ("name", Text(stat.Name.Pick(isChinese))), ("value", Text(stat.Value.Pick(isChinese)))))),
            ("tracks", List(set.Tracks, track => Fields(
                ("id", Text(track.Id)),
                ("name", Text(track.Name.Pick(isChinese))),
                ("icon", Text(track.Icon)),
                ("done", Number(levels[track.Id])),
                ("steps", Number(track.Steps.Count)),
                ("last", Text(track.Steps[^1].Text.Pick(isChinese))),
                ("next", Next(set, levels, track, stats, view, isChinese))))));
    }

    private static string Next(UpgradeSet set, UpgradeLevels levels, UpgradeTrack track, IReadOnlyList<UpgradeStat> now, UpgradeView view, bool isChinese)
    {
        if (levels.Next(track.Id) is not { } step) return "null";

        var after = levels.After(track.Id);
        var changed = set.Stats(after).Where(stat => now.FirstOrDefault(old => old.Id == stat.Id) is { } old && old.Value.En != stat.Value.En).ToList();
        var worse = changed.Where(stat => now.First(old => old.Id == stat.Id).Worth > stat.Worth).Select(stat => stat.Id);

        return Fields(
            ("name", Text(step.Name.Pick(isChinese))),
            ("text", Text(step.Text.Pick(isChinese))),
            ("show", Texts(set.Shown(after))),
            ("stats", "{" + string.Join(",", changed.Select(stat => Text(stat.Id) + ":" + Text(stat.Value.Pick(isChinese)))) + "}"),
            ("worse", Texts(worse)),
            ("cost", List(step.Materials, material => Cost(material, view))),
            ("queued", Flag(view.IsQueued(track.Id))),
            ("rules", List(Rules(set, levels, step, view.Level, isChinese), rule => Fields(("text", Text(rule.Text)), ("met", Flag(rule.IsMet))))));
    }

    private static string Cost(ItemCount material, UpgradeView view)
    {
        var have = view.Have(material.Id);

        return Fields(
            ("icon", Text(view.ItemIcon(material.Id))),
            ("name", Text(view.ItemName(material.Id))),
            ("need", Number(material.Count)),
            ("have", Number(have)),
            ("make", Flag(have < material.Count && view.CanCraft(material.Id))));
    }

    private static IEnumerable<(string Text, bool IsMet)> Rules(UpgradeSet set, UpgradeLevels levels, UpgradeStep step, int level, bool isChinese)
    {
        if (step.Level > 0 && set.LevelText is { } levelText) yield return (levelText.Say(isChinese, step.Level), level >= step.Level);

        foreach (var need in step.Needs)
        {
            yield return (set.Tracks[set.IndexOf(need.Track)].Steps[need.Steps - 1].Name.Pick(isChinese), UpgradeRules.IsMet(levels, need));
        }
    }

    private static string Picture(UpgradePicture? picture) => picture == null
        ? "null"
        : Fields(
            ("w", Number(picture.Width)),
            ("h", Number(picture.Height)),
            ("layers", List(picture.Layers, layer => Fields(
                ("name", Text(layer.Name)), ("src", Text(layer.Image)), ("depth", Text(layer.Depth)),
                ("x", Number(layer.X)), ("y", Number(layer.Y)), ("w", Number(layer.Width)), ("h", Number(layer.Height))))));

    private static string Text(string text) => JsText.Literal(text);

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static string Flag(bool isOn) => isOn ? "true" : "false";

    private static string Texts(IEnumerable<string> texts) => List(texts, Text);

    private static string List<T>(IEnumerable<T> items, Func<T, string> write) => "[" + string.Join(",", items.Select(write)) + "]";

    private static string Fields(params (string Name, string Script)[] fields)
    {
        var script = new StringBuilder("{");

        foreach (var (name, value) in fields) script.Append(script.Length > 1 ? "," : "").Append(name).Append(':').Append(value);

        return script.Append('}').ToString();
    }
}

/// <summary>A message from upgrades.js, sent as <c>slmod|toolkitupgrades|verb|args</c>. Anything else parses to Unknown.</summary>
internal abstract record UpgradeCommand
{
    public const string Prefix = "slmod|toolkitupgrades|";
    public const string NoScriptMessage = Prefix + "noscript";

    private UpgradeCommand()
    {
    }

    /// <summary>The script was just installed in a fresh page, so no screen is open.</summary>
    public sealed record Ready : UpgradeCommand;

    /// <summary>The page answered without the script: the web view reloaded.</summary>
    public sealed record NoScript : UpgradeCommand;

    /// <summary>The player pressed Upgrade, with this many steps of the track done on the screen.</summary>
    public sealed record Buy(string Track, int StepsShown) : UpgradeCommand;

    /// <summary>The player asked for what this step is short of to be crafted.</summary>
    public sealed record Make(string Track, int StepsShown) : UpgradeCommand;

    /// <summary>The player closed the screen.</summary>
    public sealed record Closed : UpgradeCommand;

    /// <summary>Something the page could not do, for the log.</summary>
    public sealed record Diagnostic(string Text) : UpgradeCommand;

    public sealed record Unknown(string Text) : UpgradeCommand;

    public static UpgradeCommand Parse(string message)
    {
        if (!message.StartsWith(Prefix, StringComparison.Ordinal)) return new Unknown(message);

        var body = message.Substring(Prefix.Length);
        var parts = body.Split('|');

        return (parts[0], parts.Length) switch
        {
            ("ready", 1) => new Ready(),
            ("noscript", 1) => new NoScript(),
            ("closed", 1) => new Closed(),
            ("buy", 3) when int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var steps) => new Buy(parts[1], steps),
            ("make", 3) when int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var steps) => new Make(parts[1], steps),
            ("diag", > 1) => new Diagnostic(body.Substring("diag|".Length)),
            _ => new Unknown(message),
        };
    }
}
