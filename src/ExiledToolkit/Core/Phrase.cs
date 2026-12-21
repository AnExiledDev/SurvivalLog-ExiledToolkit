using System;
using System.Collections.Generic;
using System.Globalization;

namespace ExiledToolkit.Kit;

/// <summary>
/// Words a mod puts on screen, in English and Simplified Chinese. When the player uses a translation for another
/// language (see <see cref="Translation"/>), the phrase shows that instead, found by its English. Toolkit 0.19.0 and
/// newer; translations from 0.33.0.
/// </summary>
public readonly record struct Phrase(string En, string Zh)
{
    /// <summary>
    /// The text to show: the player's translation when there is one, else the Chinese or the English. For the English
    /// or the Chinese whatever the game shows, read <see cref="En"/> or <see cref="Zh"/>.
    /// </summary>
    public string Pick(bool isChinese) => Translation.Find(En) ?? (isChinese ? Zh : En);

    /// <summary>
    /// The picked text with its {0}, {1}, ... filled in, numbers written the same in every culture. An argument that is a
    /// <see cref="Phrase"/> or a <see cref="FilledPhrase"/> is picked too.
    /// </summary>
    public string Say(bool isChinese, params object[] args) => Format(Pick(isChinese), Picked(args, phrase => phrase.Pick(isChinese)));

    /// <summary>
    /// This phrase with its slots filled, for a line made of other lines, such as "Unpack {0}" with a package name.
    /// Each language fills in its own words, so a translation keeps its own word order and translates every part.
    /// Toolkit 0.33.0 and newer.
    /// </summary>
    public FilledPhrase With(params object[] args) => new(this, args);

    /// <summary>A line the game wrote itself, which is already in the player's language.</summary>
    public static Phrase FromGame(string line) => new(line, line);

    internal static string Format(string text, object[] args) => string.Format(CultureInfo.InvariantCulture, text, args);

    internal static object[] Picked(object[] args, Func<Phrase, string> pick) =>
        Array.ConvertAll(args, arg => arg switch
        {
            Phrase phrase => pick(phrase),
            FilledPhrase filled => filled.In(pick),
            _ => arg,
        });
}

/// <summary>
/// A phrase with its slots filled (see <see cref="Phrase.With"/>). A slot can hold a number, a name, another phrase or
/// another filled phrase. With nothing to fill in, the text stays as it is, slots and all, for a line the game or the
/// mod fills in later. Toolkit 0.33.0 and newer.
/// </summary>
public sealed class FilledPhrase
{
    private readonly Phrase _phrase;
    private readonly object[] _args;

    internal FilledPhrase(Phrase phrase, object[] args)
    {
        _phrase = phrase;
        _args = args;
    }

    /// <summary>The whole line in English.</summary>
    public string En => In(phrase => phrase.En);

    /// <summary>The whole line in Simplified Chinese.</summary>
    public string Zh => In(phrase => phrase.Zh);

    /// <summary>The whole line to show, every part picked the way <see cref="Phrase.Pick"/> picks it.</summary>
    public string Pick(bool isChinese) => In(phrase => phrase.Pick(isChinese));

    /// <summary>The whole line with every part read by <paramref name="pick"/>.</summary>
    public string In(Func<Phrase, string> pick) => _args.Length == 0 ? pick(_phrase) : Phrase.Format(pick(_phrase), Phrase.Picked(_args, pick));

    public override string ToString() => En;
}

/// <summary>
/// A phrase about a count: English says "1 trap" and "2 traps", Chinese has one form for both. {0} is the count. A
/// translation can give each count form its language has (Russian has three), keyed by the English of <see cref="Many"/>.
/// </summary>
public readonly record struct Counted(Phrase One, Phrase Many)
{
    /// <summary>
    /// The phrase for this count with the count as {0} and <paramref name="more"/> as {1}, {2}, ... The count has a
    /// comma between thousands (4,433), the same as a page's ExiledText.count; Toolkit 0.36.1 and newer.
    /// </summary>
    public string Say(bool isChinese, int count, params object[] more)
    {
        var args = new object[more.Length + 1];

        args[0] = count.ToString("#,0", CultureInfo.InvariantCulture);
        more.CopyTo(args, 1);

        return Phrase.Format(Translation.FindCount(One.En, Many.En, count) ?? (count == 1 ? One : Many).Pick(isChinese), Phrase.Picked(args, phrase => phrase.Pick(isChinese)));
    }

    /// <summary>
    /// The phrase for an amount that can have a decimal, such as 1.5 days, rounded to <paramref name="decimals"/>
    /// places. The amount is {0}, with a comma between thousands and no zeros at the end (2, 1.5, 1,200.5), and
    /// <paramref name="more"/> is {1}, {2}, ... A whole amount takes the same line as <see cref="Say"/>. One with a
    /// decimal takes the many line, or the form a translation's language uses for a decimal. Pass a finite number.
    /// Toolkit 0.39.0 and newer.
    /// </summary>
    public string SayAmount(bool isChinese, double amount, int decimals, params object[] more)
    {
        var places = Math.Clamp(decimals, 0, 6);
        var rounded = Math.Round(amount, places, MidpointRounding.AwayFromZero);
        var args = new object[more.Length + 1];

        if (rounded == 0) rounded = 0; // -0 would show as "-0"

        args[0] = rounded.ToString(places > 0 ? "#,0." + new string('#', places) : "#,0", CultureInfo.InvariantCulture);
        more.CopyTo(args, 1);

        return Phrase.Format(Translation.FindAmount(One.En, Many.En, rounded) ?? (rounded == 1 ? One : Many).Pick(isChinese), Phrase.Picked(args, phrase => phrase.Pick(isChinese)));
    }
}

/// <summary>One translated line: its text, and its count forms when the line is about a count.</summary>
public sealed record TranslatedText(string Text, IReadOnlyDictionary<string, string>? Counts = null);

/// <summary>
/// The translation in use, by English text. Empty while the game shows English or Simplified Chinese with no
/// translation file for it, so a phrase then costs one null check. Toolkit 0.33.0 and newer.
/// </summary>
public static class Translation
{
    private static IReadOnlyDictionary<string, TranslatedText>? _texts;

    /// <summary>The language code in use: "en", "zh", or a translation's code such as "ko-KR".</summary>
    public static string Code { get; private set; } = "en";

    /// <summary>Goes up every time the language or its translation changes, for anything that keeps text it made.</summary>
    public static int Version { get; private set; }

    /// <summary>Switches every phrase to this language. Null or empty texts mean each phrase shows its English or Chinese.</summary>
    public static void Use(string code, IReadOnlyDictionary<string, TranslatedText>? texts)
    {
        _texts = texts is { Count: > 0 } ? texts : null;
        Code = string.IsNullOrEmpty(code) ? "en" : code;
        Version++;
    }

    /// <summary>The translation of this English, or null when there is none.</summary>
    public static string? Find(string? en)
    {
        var texts = _texts;

        return texts != null && en != null && texts.TryGetValue(en, out var line) && line.Text.Length > 0 ? line.Text : null;
    }

    /// <summary>The translation for this count, or null when there is none.</summary>
    public static string? FindCount(string one, string many, long count) => FindForm(one, many, CountForm(Code, count), count == 1);

    /// <summary>
    /// The translation for an amount that can have a decimal, such as 1.5, or null when there is none. A whole amount
    /// is found the same way as a count. Toolkit 0.39.0 and newer.
    /// </summary>
    public static string? FindAmount(string one, string many, double amount) => FindForm(one, many, AmountForm(Code, amount), amount == 1);

    private static string? FindForm(string one, string many, string form, bool isOne)
    {
        var texts = _texts;

        if (texts == null || !texts.TryGetValue(many, out var line)) return isOne ? Find(one) : null;

        if (line.Counts is { } counts && (counts.TryGetValue(form, out var found) || counts.TryGetValue("other", out found)) && found.Length > 0) return found;

        return isOne ? Find(one) : NonEmpty(line.Text);
    }

    /// <summary>Every count form the translation gives for this line, keyed "one", "few", "many", "other"; null when it gives none.</summary>
    public static IReadOnlyDictionary<string, string>? CountForms(string many)
    {
        var texts = _texts;

        return texts != null && texts.TryGetValue(many, out var line) && line.Counts is { Count: > 0 } counts ? counts : null;
    }

    /// <summary>
    /// Which count form a language uses for a whole number, by the Unicode plural rules: "one", "few", "many" or
    /// "other". A language with no plural, such as Japanese, is "other" for every number, and one not listed here counts
    /// like English.
    /// </summary>
    public static string CountForm(string code, long count)
    {
        var n = Math.Abs(count);
        var ones = n % 10;
        var tens = n % 100;

        switch (Primary(code))
        {
            case "ja": case "ko": case "zh": case "vi": case "th": case "id": case "ms": case "lo": case "my": case "km":
                return "other";
            case "ru": case "uk": case "be":
                if (ones == 1 && tens != 11) return "one";
                return ones is >= 2 and <= 4 && tens is < 12 or > 14 ? "few" : "many";
            case "pl":
                if (n == 1) return "one";
                return ones is >= 2 and <= 4 && tens is < 12 or > 14 ? "few" : "many";
            case "cs": case "sk":
                return n == 1 ? "one" : n is >= 2 and <= 4 ? "few" : "other";
            case "fr": case "pt": case "hi":
                return n <= 1 ? "one" : "other";
            default:
                return n == 1 ? "one" : "other";
        }
    }

    /// <summary>
    /// Which count form a language uses for an amount, by the Unicode plural rules. A whole amount is the same as
    /// <see cref="CountForm"/>. One with a decimal, such as 1.5, is "other" in most languages, "many" in Czech and
    /// Slovak, and "one" below 2 in French and Portuguese and below 1 in Hindi. Toolkit 0.39.0 and newer.
    /// </summary>
    public static string AmountForm(string code, double amount)
    {
        var size = Math.Abs(amount);

        if (size < 1e15 && size == Math.Floor(size)) return CountForm(code, (long)size);

        switch (Primary(code))
        {
            case "cs": case "sk":
                return "many";
            case "fr": case "pt":
                return size < 2 ? "one" : "other";
            case "hi":
                return size < 1 ? "one" : "other";
            default:
                return "other";
        }
    }

    /// <summary>The language part of a code: "pt" for "pt-BR" or "pt_BR", lower case.</summary>
    public static string Primary(string? code)
    {
        if (string.IsNullOrEmpty(code)) return "";

        var cut = code.IndexOfAny(new[] { '-', '_' });

        return (cut < 0 ? code : code.Substring(0, cut)).Trim().ToLowerInvariant();
    }

    private static string? NonEmpty(string text) => text.Length > 0 ? text : null;
}
