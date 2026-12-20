using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Adapters;

/// <summary>
/// The translation files players put in BepInEx/config/ExiledToolkit/Translations. They are read once, the first
/// time the game shows a language the mods don't carry, and every problem found goes into _report.txt next to them.
/// </summary>
internal static class TranslationFiles
{
    public const string ReportName = "_report.txt";

    private static IReadOnlyList<TranslationFile>? _files;
    private static readonly Dictionary<string, IReadOnlyDictionary<string, TranslatedText>> Tables = new(StringComparer.OrdinalIgnoreCase);

    public static Action<string>? Log { get; set; }

    public static string Folder => Path.Combine(Paths.ConfigPath, "ExiledToolkit", "Translations");

    /// <summary>The lines for a language, or null for English and Chinese, which the mods carry themselves.</summary>
    public static IReadOnlyDictionary<string, TranslatedText>? TableFor(string code)
    {
        if (code is "en" or "zh") return null;

        if (Tables.TryGetValue(code, out var known)) return known;

        var issues = new List<string>();
        var table = TranslationFile.Table(Files(), code, issues);

        Tables[code] = table;
        Report(code, table.Count, issues);

        return table;
    }

    /// <summary>Every file in the folder, skipping the ones that start with "_" (the template, updates and report).</summary>
    public static IReadOnlyList<TranslationFile> Files() => _files ??= Read();

    private static IReadOnlyList<TranslationFile> Read()
    {
        if (!Directory.Exists(Folder)) return Array.Empty<TranslationFile>();

        var files = new List<TranslationFile>();

        foreach (var path in Directory.GetFiles(Folder, "*.json").Where(path => !Path.GetFileName(path).StartsWith("_", StringComparison.Ordinal)).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                files.Add(TranslationFile.Parse(Path.GetFileName(path), File.ReadAllText(path, Encoding.UTF8)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Log?.Invoke($"could not read the translation file {Path.GetFileName(path)}: {e.Message}");
            }
        }

        return files;
    }

    private static void Report(string code, int lines, IReadOnlyList<string> tableIssues)
    {
        var files = Files();

        Log?.Invoke($"mods shown in {code}: {lines} translated lines from {files.Count(file => TranslationFile.MatchScore(file.Language, code) > 0)} of {files.Count} translation files");

        if (files.Count == 0) return;

        var report = new StringBuilder().AppendLine($"Translations for the mods, read {DateTime.Now:yyyy-MM-dd HH:mm} while the game showed {code}.").AppendLine();

        foreach (var file in files)
        {
            report.AppendLine($"{file.FileName}: {(file.Language.Length > 0 ? file.Language : "no language")}, {file.Entries.Count} lines{(TranslationFile.MatchScore(file.Language, code) > 0 ? ", in use" : "")}");

            foreach (var issue in file.Issues) report.AppendLine("  " + issue);
        }

        foreach (var issue in tableIssues) report.AppendLine(issue);

        try
        {
            File.WriteAllText(Path.Combine(Folder, ReportName), report.ToString(), new UTF8Encoding(false));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log?.Invoke($"could not write the translation report: {e.Message}");
        }
    }
}
