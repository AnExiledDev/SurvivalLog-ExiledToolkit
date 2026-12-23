using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Adapters;

/// <summary>
/// The translation files players put in BepInEx/config/ExiledToolkit/Translations, and the ones built into the DLLs of
/// the Toolkit and the mods. They are read once, the first time the game shows a language the mods don't have in their
/// code, and every problem found goes into _report.txt in that folder.
/// </summary>
internal static class TranslationFiles
{
    public const string ReportName = "_report.txt";

    private static IReadOnlyList<TranslationFile>? _playerFiles;
    private static IReadOnlyList<TranslationFile>? _files;
    private static IReadOnlyList<Assembly> _mods = Array.Empty<Assembly>();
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

    /// <summary>
    /// Takes the loaded mods, so their translations are read along with the rest. The Toolkit loads before the mods,
    /// so until then only its files and the player's are known.
    /// </summary>
    public static void Use(IReadOnlyList<Assembly> mods)
    {
        _mods = mods;
        _files = null;
        Tables.Clear();
    }

    /// <summary>The languages a player can pick: those of the Toolkit's translations and of the files in the folder.</summary>
    public static IEnumerable<string> Languages() => PlayerFiles().Concat(In(Toolkit, TranslationSource.Toolkit)).Select(file => file.Language);

    /// <summary>
    /// Every file in the folder, skipping the ones that start with "_" (the template, updates and report), then the
    /// ones built into the mods and the Toolkit.
    /// </summary>
    public static IReadOnlyList<TranslationFile> Files() => _files ??= PlayerFiles()
        .Concat(_mods.Where(mod => mod != Toolkit).SelectMany(mod => In(mod, TranslationSource.Mod)))
        .Concat(In(Toolkit, TranslationSource.Toolkit))
        .Concat(In(Toolkit, TranslationSource.OlderMods, TranslationFile.OlderModsFolder))
        .ToArray();

    private static Assembly Toolkit => typeof(TranslationFiles).Assembly;

    private static IReadOnlyList<TranslationFile> PlayerFiles() => _playerFiles ??= Read();

    private static IReadOnlyList<TranslationFile> In(Assembly assembly, TranslationSource source, string folder = TranslationFile.ShippedFolder)
    {
        var name = assembly.GetName().Name ?? "";

        try
        {
            return TranslationFile.In(assembly, name, source, folder);
        }
        catch (Exception e)
        {
            // One bad DLL must not stop the others from loading.
            Log?.Invoke($"could not read the translations in {name}.dll: {e.Message}");

            return Array.Empty<TranslationFile>();
        }
    }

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
            catch (Exception e)
            {
                // One bad file must not stop the others from loading.
                Log?.Invoke($"could not read the translation file {Path.GetFileName(path)}: {e.Message}");
            }
        }

        return files;
    }

    private static void Report(string code, int lines, IReadOnlyList<string> tableIssues)
    {
        var files = Files();

        Log?.Invoke($"mods shown in {code}: {lines} translated lines from {files.Count(file => TranslationFile.MatchScore(file.Language, code) > 0)} of {files.Count} translation files");

        // A player with no folder of their own gets no report. The files built into the DLLs are checked before release.
        if (files.Count == 0 || !Directory.Exists(Folder)) return;

        var report = new StringBuilder().AppendLine($"Translations for the mods, read {DateTime.Now:yyyy-MM-dd HH:mm} while the game showed {code}.").AppendLine();

        foreach (var file in files)
        {
            var by = file.Author.Length > 0 ? $", by {file.Author}" : "";
            var where = file.Source switch
            {
                TranslationSource.Player => "",
                TranslationSource.OlderMods => " (in the Toolkit, for older versions of the mods)",
                _ => $" (in {file.AssemblyName}.dll)",
            };

            report.AppendLine($"{file.FileName}{where}: {(file.Language.Length > 0 ? file.Language : "no language")}, {file.Entries.Count} lines{by}{(TranslationFile.MatchScore(file.Language, code) > 0 ? ", in use" : "")}");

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
