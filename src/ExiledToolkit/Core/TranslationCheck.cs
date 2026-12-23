using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ExiledToolkit.Kit;

/// <summary>
/// Checks the translations a mod carries. A mod's tests embed the same files as its DLL and call
/// <c>Assert.Empty(TranslationCheck.Problems(typeof(Texts).Assembly, "FloorPlan", typeof(Texts)))</c>. Toolkit 0.47.0 and newer.
/// </summary>
public static class TranslationCheck
{
    /// <summary>
    /// What is wrong with the translations in this DLL; empty when nothing is. Finds a line the Toolkit would leave out,
    /// a missing count form, a file with no name or author, a line of these Texts classes with no translation, and a
    /// translation whose English the class no longer has. It doesn't check settings and Mod Manager notes against the code.
    /// </summary>
    public static IReadOnlyList<string> Problems(Assembly assembly, string assemblyName, params Type[] textsClasses)
    {
        var files = TranslationFile.In(assembly, assemblyName, TranslationSource.Mod);

        return files.Count == 0
            ? new[] { $"there are no translations named {assemblyName}.{TranslationFile.ShippedFolder}.<language>.json in {assembly.GetName().Name}" }
            : files.SelectMany(file => Problems(file, assemblyName, textsClasses).Select(problem => file.FileName + ": " + problem)).ToArray();
    }

    /// <summary>What is wrong with one file.</summary>
    public static IEnumerable<string> Problems(TranslationFile file, string assemblyName, params Type[] textsClasses)
    {
        foreach (var issue in file.Issues) yield return issue;

        if (TranslationFile.MatchScore(file.Language, file.Language) == 0) yield return "it is for English or Simplified Chinese, which the mods have in their code";
        if (string.IsNullOrWhiteSpace(file.Name)) yield return "it has no name";
        if (string.IsNullOrWhiteSpace(file.Author)) yield return "it does not say who translated it";

        foreach (var entry in file.Entries)
        {
            if (!entry.Key.StartsWith(assemblyName + ".", StringComparison.Ordinal)) yield return $"{entry.Key} is not a line of {assemblyName}";

            var missing = entry.Counts == null ? Array.Empty<string>() : MissingForms(file.Language, entry.Counts);

            if (missing.Length > 0) yield return $"{entry.Key} has no {string.Join(", ", missing)} form";
        }

        var current = TextsCheck.Collect(textsClasses).Where(line => !string.IsNullOrEmpty(line.Phrase.En)).Select(line => (Key: assemblyName + "." + line.Key, line.Phrase.En)).ToArray();
        var translated = file.Entries.Where(entry => entry.Text.Length > 0 || entry.Counts != null).Select(entry => entry.En).ToHashSet(StringComparer.Ordinal);

        foreach (var (key, en) in current.Where(line => !translated.Contains(line.En))) yield return $"{key} has no translation: {en}";

        var known = current.ToHashSet();
        var prefixes = textsClasses.Select(type => assemblyName + "." + type.Name + ".").ToArray();

        foreach (var entry in file.Entries.Where(entry => prefixes.Any(prefix => entry.Key.StartsWith(prefix, StringComparison.Ordinal)) && !known.Contains((entry.Key, entry.En))))
        {
            yield return $"{entry.Key} is for a line the mod no longer shows: {entry.En}";
        }
    }

    private static string[] MissingForms(string language, IReadOnlyDictionary<string, string> counts) =>
        Enumerable.Range(0, 200).Select(n => Translation.CountForm(language, n)).Distinct().Where(form => !counts.TryGetValue(form, out var text) || text.Length == 0).ToArray();
}
