using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ExiledToolkit.Kit;

/// <summary>
/// Finds every phrase a mod keeps in its Texts classes and checks them. A mod's tests call
/// <c>Assert.Empty(TextsCheck.Problems(typeof(Texts)))</c>; the Toolkit uses the same list to write the template a
/// translator fills in. Toolkit 0.33.0 and newer.
/// </summary>
public static class TextsCheck
{
    private static readonly Regex Placeholder = new(@"(?<!\{)\{(\d+)(?:[,:|][^{}]*)?\}(?!\})", RegexOptions.Compiled);
    private static readonly Regex Tag = new(@"</?([A-Za-z][A-Za-z0-9]*)\b[^<>]*>", RegexOptions.Compiled);
    private static readonly Regex Word = new(@"[A-Za-z]{3,}", RegexOptions.Compiled);

    // Chinese writes these names as they are.
    private static readonly HashSet<string> SiteNames = new(StringComparer.Ordinal) { "Nexus", "GitHub", "Discord", "Steam" };

    /// <summary>
    /// Every phrase in these static classes and the classes inside them, keyed "Class.Field", with ".One" and ".Many"
    /// for a count and ".key" for each phrase in a table. In a list, a phrase is keyed by its English, a count by the
    /// English of its Many, a tuple by its first string, anything else by its place (".0", ".1", ...).
    /// </summary>
    public static IReadOnlyList<(string Key, Phrase Phrase)> Collect(params Type[] types)
    {
        var found = new List<(string, Phrase)>();

        foreach (var type in types) CollectType(type, type.Name, found);

        return found;
    }

    /// <summary>What is wrong with the phrases in these classes; empty when nothing is.</summary>
    public static IReadOnlyList<string> Problems(params Type[] types) => Problems(Collect(types));

    /// <summary>
    /// What is wrong with these phrases: a half left empty, Chinese missing from the Chinese, Chinese in the English,
    /// the halves filling in different {0} slots or using different tags, or one English given two Chinese meanings
    /// (a translation finds its line by the English, so it can only give one).
    /// </summary>
    public static IReadOnlyList<string> Problems(IEnumerable<(string Key, Phrase Phrase)> phrases)
    {
        var problems = new List<string>();
        var firstChinese = new Dictionary<string, (string Key, string Zh)>();

        foreach (var (key, phrase) in phrases)
        {
            var en = phrase.En ?? "";
            var zh = phrase.Zh ?? "";

            if (en.Trim().Length == 0) problems.Add($"{key}: the English is empty");
            if (zh.Trim().Length == 0) problems.Add($"{key}: the Chinese is empty");
            if (HasChinese(en)) problems.Add($"{key}: the English has Chinese in it: {en}");
            if (zh.Length > 0 && !HasChinese(zh) && Word.IsMatch(Plain(en)) && !IsInCapitals(zh) && !SiteNames.Contains(zh)) problems.Add($"{key}: the Chinese has no Chinese in it: {zh}");
            if (!SameItems(Placeholders(en), Placeholders(zh))) problems.Add($"{key}: the English and the Chinese fill in different slots: {en} / {zh}");
            if (!SameItems(Tags(en), Tags(zh))) problems.Add($"{key}: the English and the Chinese use different tags: {en} / {zh}");

            if (en.Length == 0) continue;

            if (!firstChinese.TryGetValue(en, out var first)) firstChinese[en] = (key, zh);
            else if (first.Zh != zh) problems.Add($"{key}: the same English as {first.Key} with different Chinese, so one translation can't fit both: {en}");
        }

        return problems;
    }

    /// <summary>
    /// The {0}, {1:N0}, ... slots in a line, in order, without the escaped {{ and }}. The reward editor's {0|hour},
    /// which writes "1 hour" or "2 hours" in English, counts as {0}, since Chinese has no plural.
    /// </summary>
    public static IReadOnlyList<string> Placeholders(string? text) =>
        string.IsNullOrEmpty(text)
            ? Array.Empty<string>()
            : Placeholder.Matches(text).Select(match => match.Value.Contains('|') ? "{" + match.Groups[1].Value + "}" : match.Value).ToArray();

    /// <summary>The names of the tags in a line, such as "b", "/b" and "br".</summary>
    public static IReadOnlyList<string> Tags(string? text) =>
        string.IsNullOrEmpty(text) ? Array.Empty<string>() : Tag.Matches(text).Select(match => (match.Value[1] == '/' ? "/" : "") + match.Groups[1].Value.ToLowerInvariant()).ToArray();

    /// <summary>Whether the text has a Chinese character in it.</summary>
    public static bool HasChinese(string? text) => text != null && text.Any(IsChinese);

    /// <summary>Whether two lists hold the same items, in any order.</summary>
    public static bool SameItems(IReadOnlyList<string> a, IReadOnlyList<string> b) =>
        a.Count == b.Count && a.OrderBy(item => item, StringComparer.Ordinal).SequenceEqual(b.OrderBy(item => item, StringComparer.Ordinal), StringComparer.Ordinal);

    // Chinese writes some names in Latin capitals, like XO for XO Cognac, so those count as translated.
    private static bool IsInCapitals(string text) => text.Any(character => character is >= 'A' and <= 'Z') && !text.Any(character => character is >= 'a' and <= 'z');

    private static bool IsChinese(char character) => character is >= '\u4e00' and <= '\u9fff' or >= '\u3400' and <= '\u4dbf';

    private static string Plain(string text) => Tag.Replace(Placeholder.Replace(text, ""), "");

    private static void CollectType(Type type, string prefix, List<(string, Phrase)> found)
    {
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            if (field.IsDefined(typeof(CompilerGeneratedAttribute))) continue;

            CollectValue(field.GetValue(null), prefix + "." + field.Name, found);
        }

        foreach (var nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (nested.IsAbstract && nested.IsSealed) CollectType(nested, prefix + "." + nested.Name, found);
        }
    }

    private static void CollectValue(object? value, string key, List<(string, Phrase)> found)
    {
        switch (value)
        {
            case Phrase phrase:
                found.Add((key, phrase));
                break;
            case Counted counted:
                found.Add((key + ".One", counted.One));
                found.Add((key + ".Many", counted.Many));
                break;
            case string:
                break;
            case IDictionary table:
                foreach (DictionaryEntry entry in table) CollectValue(entry.Value, key + "." + entry.Key, found);
                break;
            case IEnumerable items:
                CollectItems(items, key, found);
                break;
            case ITuple tuple:
                CollectTuple(tuple, key, found);
                break;
        }
    }

    private static void CollectItems(IEnumerable items, string key, List<(string, Phrase)> found)
    {
        var index = 0;

        foreach (var item in items)
        {
            var name = item switch
            {
                ITuple tuple when FirstString(tuple) is { } first => first,
                Phrase phrase when !string.IsNullOrEmpty(phrase.En) => phrase.En,
                Counted counted when !string.IsNullOrEmpty(counted.Many.En) => counted.Many.En,
                _ => index.ToString(System.Globalization.CultureInfo.InvariantCulture),
            };

            if (item is ITuple pair) CollectTuple(pair, key + "." + name, found);
            else CollectValue(item, key + "." + name, found);

            index++;
        }
    }

    private static void CollectTuple(ITuple tuple, string key, List<(string, Phrase)> found)
    {
        var phrases = Enumerable.Range(0, tuple.Length).Select(i => tuple[i]).Where(part => part is Phrase or Counted).ToArray();

        for (var i = 0; i < phrases.Length; i++) CollectValue(phrases[i], phrases.Length == 1 ? key : key + "." + i, found);
    }

    private static string? FirstString(ITuple tuple)
    {
        for (var i = 0; i < tuple.Length; i++)
        {
            if (tuple[i] is string text) return text;
        }

        return null;
    }
}
