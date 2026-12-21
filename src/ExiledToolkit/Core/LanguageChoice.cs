using System;
using System.Collections.Generic;
using System.Linq;

namespace ExiledToolkit.Kit;

/// <summary>
/// The Toolkit's Language setting: which language the mods show. Auto follows the game, Off shows no translation, and
/// a language code shows that translation whatever the game shows, for a language the game has no pack for, such as
/// French. Toolkit 0.43.0 and newer.
/// </summary>
public static class LanguageChoice
{
    public const string Auto = "Auto";
    public const string Off = "Off";

    /// <summary>
    /// The language code the mods use: the game's for Auto (and for a blank setting), English or Chinese for Off (Chinese
    /// while the game shows any Chinese), else the code picked.
    /// </summary>
    public static string Code(string? choice, string gameCode, bool isGameChinese)
    {
        var picked = (choice ?? "").Trim();

        if (picked.Length == 0 || picked.Equals(Auto, StringComparison.OrdinalIgnoreCase)) return gameCode;
        if (picked.Equals(Off, StringComparison.OrdinalIgnoreCase)) return isGameChinese ? "zh" : "en";

        return picked;
    }

    /// <summary>
    /// Auto and Off, then each language a translation file is for, once, in order. English and Simplified Chinese are
    /// left out, since the mods carry both.
    /// </summary>
    public static IReadOnlyList<string> Choices(IEnumerable<string> languages)
    {
        var codes = languages
            .Select(code => (code ?? "").Trim())
            .Where(NeedsTranslation)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code, StringComparer.OrdinalIgnoreCase);

        return new[] { Auto, Off }.Concat(codes).ToArray();
    }

    private static bool NeedsTranslation(string code) =>
        TranslationFile.IsTraditionalChinese(code) || code.Length > 0 && Translation.Primary(code) is not ("en" or "zh");

    /// <summary>The Chinese name of a choice, or null when there is none and the code shows as it is.</summary>
    public static string? ChineseName(string choice)
    {
        var names = LanguageTexts.ChineseNames;

        if (names.TryGetValue(choice, out var name)) return name;
        if (TranslationFile.IsTraditionalChinese(choice)) return names[LanguageTexts.TraditionalChinese];

        return names.TryGetValue(Translation.Primary(choice), out var language) ? language : null;
    }
}
