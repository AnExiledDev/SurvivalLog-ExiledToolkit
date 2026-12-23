using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ExiledToolkit.Kit;

/// <summary>One line of a translation file. Key names the phrase for the translator; En is what the mods look it up by.</summary>
public sealed record TranslationEntry(string Key, string En, string Zh, string Text, IReadOnlyDictionary<string, string>? Counts, string Context);

/// <summary>Where a translation file comes from, best first: a line is taken from the first of these that has it.</summary>
public enum TranslationSource
{
    /// <summary>A file in the player's Translations folder.</summary>
    Player,

    /// <summary>Built into the DLL of the mod it translates.</summary>
    Mod,

    /// <summary>Built into the Toolkit, for the Toolkit's lines.</summary>
    Toolkit,

    /// <summary>Built into the Toolkit, for mods too old to carry their translations.</summary>
    OlderMods,
}

/// <summary>
/// A translation file for the mods, laid out like the game's translation packs:
/// <c>{ "format": 1, "language": "ko-KR", "name": ..., "author": ..., "machine": true, "entries": { key: { "en", "zh", "text", "counts", "context" } } }</c>.
/// "machine" is optional and marks a machine translation. Issues lists every line left out and why.
/// </summary>
public sealed record TranslationFile(string FileName, string Language, string Name, string Author, IReadOnlyList<TranslationEntry> Entries, IReadOnlyList<string> Issues)
{
    public const int Format = 1;

    /// <summary>The folder a DLL keeps the mod's translations in, one resource per file: "FloorPlan.translations.ko-KR.json" in FloorPlan.dll.</summary>
    public const string ShippedFolder = "translations";

    /// <summary>The folder in the Toolkit's DLL with the lines of mods too old to carry their translations.</summary>
    public const string OlderModsFolder = "older-translations";

    /// <summary>Where the file comes from. Toolkit 0.47.0 and newer.</summary>
    public TranslationSource Source { get; init; }

    /// <summary>The assembly name of the mod whose DLL has the file, such as FloorPlan; empty for a player's file. Toolkit 0.47.0 and newer.</summary>
    public string AssemblyName { get; init; } = "";

    /// <summary>Starts the name of a file's copy with the new and changed lines marked.</summary>
    public const string UpdatePrefix = "_update_";

    /// <summary>The name of that copy. A file built into a DLL has the mod's name in it, so it never takes the name of a player's file.</summary>
    public string UpdateName => UpdatePrefix + (Shipped ? "from_" + AssemblyName + "_" : "") + FileName;

    /// <summary>True for a translation built into a mod or the Toolkit. A player's file always wins over one of these.</summary>
    public bool Shipped => Source != TranslationSource.Player;

    /// <summary>
    /// True for a machine translation (the file says "machine": true). A file a person wrote wins over one of these, so
    /// a translator's fix replaces the machine line. Toolkit 0.43.0 and newer.
    /// </summary>
    public bool IsMachine { get; init; }

    /// <summary>The file name of a translation in a DLL, from its resource name; null for any other resource.</summary>
    public static string? ShippedFileName(string resourceName, string assemblyName, string folder = ShippedFolder)
    {
        var prefix = assemblyName + "." + folder + ".";

        return resourceName.StartsWith(prefix, StringComparison.Ordinal) && resourceName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && resourceName.Length > prefix.Length + ".json".Length
            ? resourceName.Substring(prefix.Length)
            : null;
    }

    /// <summary>
    /// The translations built into a DLL, by file name. <paramref name="assemblyName"/> is the mod they belong to,
    /// which a mod's test DLL passes on its own, since it carries the same files under the mod's name.
    /// </summary>
    public static IReadOnlyList<TranslationFile> In(Assembly assembly, string assemblyName, TranslationSource source, string folder = ShippedFolder)
    {
        var files = new List<TranslationFile>();

        foreach (var resource in assembly.GetManifestResourceNames().OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
        {
            if (ShippedFileName(resource, assemblyName, folder) is not { } fileName) continue;

            using var stream = assembly.GetManifestResourceStream(resource);

            if (stream == null) continue;

            using var reader = new StreamReader(stream, Encoding.UTF8);

            files.Add(Parse(fileName, reader.ReadToEnd()) with { Source = source, AssemblyName = assemblyName });
        }

        return files;
    }

    /// <summary>The tags a translation may use besides the ones its English has, the same ones the game allows.</summary>
    private static readonly string[] AllowedTags = { "b", "/b", "br", "color", "/color" };

    private static readonly JsonSerializerOptions Written = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Reads a file. Never throws: a file that can't be read comes back with no entries and the reason.</summary>
    public static TranslationFile Parse(string fileName, string json)
    {
        var issues = new List<string>();

        try
        {
            if (JsonNode.Parse(json) is not JsonObject root) return Failed(fileName, "it is not a JSON object");

            var language = Text(root["language"]);

            if (Number(root["format"]) != Format) return Failed(fileName, $"its format is not {Format}");
            if (!IsWellFormed(language)) return Failed(fileName, $"its language code \"{language}\" is not a code such as ko-KR");

            var entries = new List<TranslationEntry>();

            if (root["entries"] is JsonObject lines)
            {
                foreach (var (key, node) in lines)
                {
                    if (node is JsonObject line && Entry(key, line, issues) is { } entry) entries.Add(entry);
                }
            }

            return new TranslationFile(fileName, language, Text(root["name"]), Text(root["author"]), entries, issues) { IsMachine = Flag(root["machine"]) };
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or ArgumentException)
        {
            // A key written twice throws ArgumentException when the entries are read.
            return Failed(fileName, "it is not valid JSON: " + e.Message);
        }
    }

    /// <summary>
    /// How well a file's language fits the language the game shows, the way the game scores its own packs: 2 for the
    /// same code, 1 for the same language (ko for ko-KR), 0 when it doesn't fit. Traditional Chinese only fits
    /// Traditional Chinese, and English and Simplified Chinese never take a file, since the mods carry both.
    /// </summary>
    public static int MatchScore(string fileLanguage, string code)
    {
        if (string.IsNullOrWhiteSpace(fileLanguage) || string.IsNullOrWhiteSpace(code)) return 0;

        var file = fileLanguage.Trim().Replace('_', '-');
        var shown = code.Trim().Replace('_', '-');

        if (IsTraditionalChinese(file)) return IsTraditionalChinese(shown) ? (string.Equals(file, shown, StringComparison.OrdinalIgnoreCase) ? 2 : 1) : 0;
        if (Translation.Primary(file) is "zh" or "en") return 0;
        if (string.Equals(file, shown, StringComparison.OrdinalIgnoreCase)) return 2;

        return Translation.Primary(file) == Translation.Primary(shown) ? 1 : 0;
    }

    /// <summary>Zh-Hant, zh-TW, zh-HK and zh-MO.</summary>
    public static bool IsTraditionalChinese(string? code)
    {
        var parts = (code ?? "").Replace('_', '-').Split('-');

        return parts.Length >= 2 && parts[0].Equals("zh", StringComparison.OrdinalIgnoreCase) && parts[1].ToLowerInvariant() is "hant" or "tw" or "hk" or "mo";
    }

    /// <summary>
    /// The lines for one language from every file that fits it, by English. A player's file wins over one built
    /// into a DLL, and a file a person wrote wins over a machine translation. Then a mod's file wins over the
    /// Toolkit's, and a closer fit wins (ko-KR over ko). Among equal fits the file first by name wins, and each line of
    /// a player's file it overrules goes into <paramref name="issues"/>.
    /// </summary>
    public static IReadOnlyDictionary<string, TranslatedText> Table(IEnumerable<TranslationFile> files, string code, ICollection<string> issues)
    {
        var table = new Dictionary<string, TranslatedText>(StringComparer.Ordinal);
        var from = new Dictionary<string, (string File, int Score, TranslationSource Source, bool IsMachine)>(StringComparer.Ordinal);
        var fitting = files.Select(file => (File: file, Score: MatchScore(file.Language, code))).Where(fit => fit.Score > 0);

        var ordered = fitting
            .OrderBy(fit => fit.File.Shipped)
            .ThenBy(fit => fit.File.IsMachine)
            .ThenBy(fit => fit.File.Source)
            .ThenByDescending(fit => fit.Score)
            .ThenBy(fit => fit.File.AssemblyName, StringComparer.Ordinal)
            .ThenBy(fit => fit.File.FileName, StringComparer.OrdinalIgnoreCase);

        foreach (var (file, score) in ordered)
        {
            foreach (var entry in file.Entries)
            {
                if (entry.Text.Length == 0 && entry.Counts == null) continue;

                if (from.TryGetValue(entry.En, out var earlier))
                {
                    if (!file.Shipped && earlier.Source == file.Source && earlier.Score == score && earlier.IsMachine == file.IsMachine && table[entry.En].Text != entry.Text) issues.Add($"{file.FileName}: {entry.Key} is left out, {earlier.File} already translates \"{entry.En}\"");

                    continue;
                }

                table[entry.En] = new TranslatedText(entry.Text, entry.Counts);
                from[entry.En] = (file.FileName, score, file.Source, file.IsMachine);
            }
        }

        return table;
    }

    /// <summary>
    /// Each English once, under the key it first came with, since a translation finds its line by the English. The
    /// context names every mod that uses it.
    /// </summary>
    public static IReadOnlyList<(string Mod, string Key, Phrase Phrase)> Unique(IEnumerable<(string Mod, string Key, Phrase Phrase)> phrases)
    {
        var lines = new List<(string Mod, string Key, Phrase Phrase)>();
        var at = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var (mod, key, phrase) in phrases)
        {
            if (string.IsNullOrEmpty(phrase.En)) continue;

            if (!at.TryGetValue(phrase.En, out var index))
            {
                at[phrase.En] = lines.Count;
                lines.Add((mod, key, phrase));
            }
            else if (!lines[index].Mod.Split(", ").Contains(mod))
            {
                lines[index] = (lines[index].Mod + ", " + mod, lines[index].Key, lines[index].Phrase);
            }
        }

        return lines;
    }

    /// <summary>One mod's lines, from the lines of every mod. A line two mods show is in each mod's list under that mod's key.</summary>
    public static IReadOnlyList<(string Mod, string Key, Phrase Phrase)> LinesOf(string assemblyName, IEnumerable<(string Mod, string Key, Phrase Phrase)> phrases) =>
        Unique(phrases.Where(phrase => phrase.Key.StartsWith(assemblyName + ".", StringComparison.Ordinal)));

    /// <summary>
    /// The template a translator starts from: every phrase with its English and Chinese and an empty text, keyed and
    /// in the order given. Context names the mod. A line about a count (its key ends in ".Many") gets an empty
    /// "counts" for the forms the language needs.
    /// </summary>
    public static string Template(IEnumerable<(string Mod, string Key, Phrase Phrase)> phrases) =>
        Write("", "", "", isMachine: false, phrases.Select(p => (p.Key, Line(p.Phrase, "", IsCount(p.Key) ? NoCounts : null, p.Mod))));

    /// <summary>
    /// A file brought up to date with the phrases the mods have now, for its translator. Lines keep their text. Each
    /// line gets a status: "new" for a phrase the file lacks, "changed" when the English changed since it was
    /// translated, "removed" for a line no mod uses any more, and none when it is up to date. A changed line starts
    /// with no text, so the old translation can't show for the new English; its old English and text are kept as
    /// "was" and "was_text".
    /// </summary>
    public static string Update(TranslationFile file, IEnumerable<(string Mod, string Key, Phrase Phrase)> phrases)
    {
        var byKey = file.Entries.GroupBy(entry => entry.Key).ToDictionary(group => group.Key, group => group.First());
        var current = phrases.ToList();
        var lines = new List<(string, JsonObject)>();

        foreach (var (mod, key, phrase) in current)
        {
            if (!byKey.TryGetValue(key, out var entry))
            {
                lines.Add((key, Line(phrase, "", IsCount(key) ? NoCounts : null, mod, "new")));
            }
            else if (entry.En != phrase.En)
            {
                var line = Line(phrase, "", IsCount(key) ? NoCounts : null, mod, "changed");

                line["was"] = entry.En;
                line["was_text"] = entry.Text;
                lines.Add((key, line));
            }
            else
            {
                lines.Add((key, Line(phrase, entry.Text, entry.Counts, mod)));
            }
        }

        var used = new HashSet<string>(current.Select(p => p.Key));

        foreach (var entry in file.Entries.Where(entry => !used.Contains(entry.Key)))
        {
            lines.Add((entry.Key, Line(new Phrase(entry.En, entry.Zh), entry.Text, entry.Counts, entry.Context, "removed")));
        }

        return Write(file.Language, file.Name, file.Author, file.IsMachine, lines);
    }

    private static readonly IReadOnlyDictionary<string, string> NoCounts = new Dictionary<string, string>();

    private static bool IsCount(string key) => key.EndsWith(".Many", StringComparison.Ordinal);

    private static TranslationEntry? Entry(string key, JsonObject line, ICollection<string> issues)
    {
        var en = Text(line["en"]);
        var text = Text(line["text"]);
        var counts = Counts(line["counts"]);

        if (en.Length == 0)
        {
            issues.Add($"{key}: left out, it has no \"en\"");
            return null;
        }

        var problem = Problem(en, text, isCountForm: false) ?? counts?.Values.Select(form => Problem(en, form, isCountForm: true)).FirstOrDefault(p => p != null);

        if (problem != null)
        {
            issues.Add($"{key}: left out, {problem}");
            return null;
        }

        return new TranslationEntry(key, en, Text(line["zh"]), text, counts, Text(line["context"]));
    }

    /// <summary>
    /// Why a translated line can't be used, or null when it can: it must fill in the same slots as its English, or the
    /// mod would crash or show the wrong number. A count form may leave out the count itself ({0}).
    /// </summary>
    private static string? Problem(string en, string text, bool isCountForm)
    {
        if (text.Length == 0) return null;

        var wanted = TextsCheck.Placeholders(en);
        var given = TextsCheck.Placeholders(text);

        if (isCountForm && !given.Any(slot => slot.StartsWith("{0", StringComparison.Ordinal))) wanted = wanted.Where(slot => !slot.StartsWith("{0", StringComparison.Ordinal)).ToArray();
        if (!TextsCheck.SameItems(wanted, given)) return $"its slots {string.Join(" ", given)} don't match the English {string.Join(" ", wanted)}";
        if (Formats(en) && !Formats(text)) return "it has a { or } that isn't part of a slot";

        var allowed = new HashSet<string>(TextsCheck.Tags(en).Concat(AllowedTags));
        var tag = TextsCheck.Tags(text).FirstOrDefault(name => !allowed.Contains(name));

        return tag == null ? null : $"it uses the tag <{tag}>";
    }

    private static readonly object[] SlotFillers = Enumerable.Repeat((object)0, 10).ToArray();

    /// <summary>Whether string.Format takes the text, as the mods do when they show it.</summary>
    private static bool Formats(string text)
    {
        try
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, text, SlotFillers);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static IReadOnlyDictionary<string, string>? Counts(JsonNode? node)
    {
        if (node is not JsonObject forms) return null;

        var counts = forms.Where(form => form.Key is "zero" or "one" or "two" or "few" or "many" or "other").ToDictionary(form => form.Key, form => Text(form.Value));

        return counts.Count > 0 ? counts : null;
    }

    private static JsonObject Line(Phrase phrase, string text, IReadOnlyDictionary<string, string>? counts, string context, string? status = null)
    {
        var line = new JsonObject { ["en"] = phrase.En, ["zh"] = phrase.Zh, ["text"] = text };

        if (counts != null) line["counts"] = new JsonObject(counts.Select(form => KeyValuePair.Create(form.Key, (JsonNode?)form.Value)));
        if (context.Length > 0) line["context"] = context;
        if (status != null) line["status"] = status;

        return line;
    }

    private static string Write(string language, string name, string author, bool isMachine, IEnumerable<(string Key, JsonObject Line)> lines)
    {
        var entries = new JsonObject();

        foreach (var (key, line) in lines) entries[key] = line;

        var root = new JsonObject { ["format"] = Format, ["language"] = language, ["name"] = name, ["author"] = author };

        if (isMachine) root["machine"] = true;

        root["entries"] = entries;

        return root.ToJsonString(Written);
    }

    private static bool IsWellFormed(string code) =>
        code.Length is >= 2 and <= 35 && code.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_') && char.IsLetter(code[0]);

    private static TranslationFile Failed(string fileName, string reason) =>
        new(fileName, "", "", "", Array.Empty<TranslationEntry>(), new[] { "the whole file is left out: " + reason });

    private static string Text(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";

    private static bool Flag(JsonNode? node) => node is JsonValue value && value.TryGetValue<bool>(out var flag) && flag;

    private static int Number(JsonNode? node) => node is JsonValue value && value.TryGetValue<int>(out var number) ? number : -1;
}
