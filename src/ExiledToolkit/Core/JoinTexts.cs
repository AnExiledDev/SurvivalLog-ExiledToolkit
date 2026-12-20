using System.Collections.Generic;
using System.Linq;

namespace ExiledToolkit.Kit;

/// <summary>
/// How lines are put together, which differs by language. English writes "Rope, Nails" and puts a space between two
/// sentences; Chinese writes "绳子、钉子" and puts nothing between them. A translation can change each of these. Join a
/// list or sentences with these, never with a comma or space of your own. No game types, so a mod's tests can
/// compile it in. Toolkit 0.34.0 and newer.
/// </summary>
public static class JoinTexts
{
    /// <summary>Between the items of a list.</summary>
    public static readonly Phrase ListComma = new(", ", "、");

    /// <summary>Between the parts of a list when the parts have commas of their own.</summary>
    public static readonly Phrase ListSemicolon = new("; ", "；");

    /// <summary>The end of a list said out loud: {0} is the list so far, {1} the last item.</summary>
    public static readonly Phrase LastAnd = new("{0} and {1}", "{0}和{1}");

    /// <summary>Two sentences, one after the other.</summary>
    public static readonly Phrase TwoSentences = new("{0} {1}", "{0}{1}");

    /// <summary>A label and what it labels, such as "Stove: Fried Egg".</summary>
    public static readonly Phrase Labeled = new("{0}: {1}", "{0}：{1}");

    /// <summary>"Rope, Nails, Glue".</summary>
    public static string List(bool isChinese, IEnumerable<string> items) => string.Join(ListComma.Pick(isChinese), items);

    /// <summary>"Rope x2, Nails; Glue".</summary>
    public static string Semicolons(bool isChinese, IEnumerable<string> parts) => string.Join(ListSemicolon.Pick(isChinese), parts);

    /// <summary>"Rope, Nails and Glue".</summary>
    public static string ListWithAnd(bool isChinese, IReadOnlyList<string> items) =>
        items.Count <= 1 ? string.Concat(items) : LastAnd.Say(isChinese, List(isChinese, items.Take(items.Count - 1)), items[items.Count - 1]);

    /// <summary>The sentences one after the other, leaving out empty ones.</summary>
    public static string Sentences(bool isChinese, IEnumerable<string> sentences) =>
        sentences.Where(sentence => !string.IsNullOrEmpty(sentence)).Aggregate("", (all, next) => all.Length == 0 ? next : TwoSentences.Say(isChinese, all, next));

    public static string Label(bool isChinese, string label, string text) => Labeled.Say(isChinese, label, text);
}
