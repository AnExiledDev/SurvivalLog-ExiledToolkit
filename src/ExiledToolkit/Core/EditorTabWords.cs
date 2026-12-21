using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Web;

/// <summary>
/// The words of a Mod Manager tab that draws with the reward editor (<see cref="WebPage.Editor"/>), kept in the mod
/// next to the rest of its text. Shown is every line the tab shows on screen, which a translation can change. File
/// lines are what the tab writes into the game's files, in English and Chinese only, since the game reads only those
/// two. Set it as <see cref="WebPage.EditorTab"/>: the page then holds them at <see cref="Target"/>, and the tab hands
/// that object to the editor as T.words before it calls ExiledEditor.make. The tab's script keeps only the English.
/// No game types, so a mod's tests can compile it in. Toolkit 0.41.0 and newer.
/// </summary>
public sealed class EditorTabWords
{
    private readonly PageWords _pack;
    private string? _chinese;

    /// <param name="target">Where the page keeps the tab's words, such as "window.__slnlpTalentsWords".</param>
    /// <param name="shown">Every line the tab shows on screen.</param>
    /// <param name="fileLines">Every line the tab writes into the game's files. {0|hour} fills in a number and writes "1 hour" or "2 hours" in English.</param>
    /// <param name="counts">Every screen line that changes with a count, shown with Ln(one, many, n).</param>
    public EditorTabWords(string target, IEnumerable<Phrase> shown, IEnumerable<Phrase> fileLines, IEnumerable<Counted>? counts = null)
    {
        if (string.IsNullOrEmpty(target)) throw new ArgumentException("the page needs a place to keep the tab's words", nameof(target));

        Target = target;
        Shown = shown.ToArray();
        FileLines = fileLines.ToArray();
        Counts = counts?.ToArray() ?? Array.Empty<Counted>();
        _pack = new PageWords(target + ".pack", Shown, Counts);
    }

    public string Target { get; }

    public IReadOnlyList<Phrase> Shown { get; }

    public IReadOnlyList<Phrase> FileLines { get; }

    public IReadOnlyList<Counted> Counts { get; }

    /// <summary>
    /// Puts the tab's words on the page: zh, the Chinese of every line keyed by its English, and an empty pack. It goes
    /// ahead of the tab's script. A translation never changes the Chinese, so it is made once.
    /// </summary>
    public string ChineseScript => _chinese ??= Target + "={zh:" + JsText.Object(Lines()) + ",pack:{}};";

    /// <summary>
    /// A translation's words for the lines the tab shows on screen, as the pack, and an empty pack when no translation
    /// is in use. Does nothing on a page that lost the tab's words; they go again with the script.
    /// </summary>
    public string PackScript() => "if(" + Target + ")" + _pack.Script(false);

    private IEnumerable<(string En, string Zh)> Lines() =>
        Shown.Concat(Counts.SelectMany(counted => new[] { counted.One, counted.Many })).Concat(FileLines)
            .Select(phrase => (phrase.En, phrase.Zh));
}
