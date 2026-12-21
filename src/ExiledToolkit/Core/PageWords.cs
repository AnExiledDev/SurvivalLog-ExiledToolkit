using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Web;

/// <summary>
/// The words a page script shows. The script keeps only the English and shows each line with
/// <c>ExiledText.tr(words, "English", ...)</c> (and <c>ExiledText.count(words, "One", "Many", n)</c> for a count);
/// the mod keeps the Chinese here, next to the rest of its text, and <see cref="Script"/> sends the page the lines for
/// the game's language. Set it as <see cref="WebPage.Words"/> and add <see cref="WebPage.Text"/> to the page's Toolkit
/// scripts. A page that reads its words by names of its own (<c>words.title</c>) passes them as named lines instead,
/// and reads a named count with <c>ExiledText.countNamed(words, "name", n)</c>.
/// A page with its own English and Chinese switch, such as a Mod Manager tab, takes both with <see cref="ScriptForBoth"/>.
/// No game types, so a mod's tests can compile it in. Toolkit 0.33.0 and newer; named lines 0.34.0 and newer;
/// <see cref="ScriptForBoth"/> 0.35.0 and newer; named counts 0.37.0 and newer.
/// </summary>
public sealed class PageWords
{
    private readonly string _target;
    private Made? _made;
    private Made? _both;

    /// <param name="target">Where the page keeps its words, such as "window.__slfarmhub.words".</param>
    /// <param name="phrases">Every line the page shows.</param>
    /// <param name="counts">Every line that changes with a count; the page fills the count in as {0}. A translation's count forms are keyed by the English of Many.</param>
    public PageWords(string target, IEnumerable<Phrase> phrases, IEnumerable<Counted>? counts = null)
    {
        if (string.IsNullOrEmpty(target)) throw new ArgumentException("the page needs a place to keep its words", nameof(target));

        _target = target;
        Phrases = phrases.ToArray();
        Counts = counts?.ToArray() ?? Array.Empty<Counted>();
    }

    /// <param name="target">Where the page keeps its words, such as "window.__slfarmhubWords".</param>
    /// <param name="named">Every line the page shows, by the name the page reads it by. Each is sent, even one that reads the same as its English, since the page has no English of its own.</param>
    public PageWords(string target, IEnumerable<(string Name, Phrase Phrase)> named) : this(target, Array.Empty<Phrase>())
    {
        Named = named.ToArray();
    }

    /// <param name="target">Where the page keeps its words, such as "window.__slfarmhubWords".</param>
    /// <param name="named">Every line the page shows, by the name the page reads it by.</param>
    /// <param name="counts">Every line that changes with a count, by name. The page shows one with
    /// <c>ExiledText.countNamed(words, "name", n)</c>, which fills the count in as {0}. The one form goes as "name.one"
    /// and the many form as "name"; a translation's count forms are keyed by the English of Many.</param>
    public PageWords(string target, IEnumerable<(string Name, Phrase Phrase)> named, IEnumerable<(string Name, Counted Counted)> counts) : this(target, named)
    {
        NamedCounts = counts.ToArray();
    }

    public IReadOnlyList<Phrase> Phrases { get; }

    public IReadOnlyList<(string Name, Phrase Phrase)> Named { get; } = Array.Empty<(string, Phrase)>();

    public IReadOnlyList<Counted> Counts { get; }

    public IReadOnlyList<(string Name, Counted Counted)> NamedCounts { get; } = Array.Empty<(string, Counted)>();

    /// <summary>
    /// The script that puts the words on the page: an object from each English line to the line in the game's language,
    /// leaving out lines that read the same as their English, plus every count form a translation gives. Made again
    /// only when the language or the translation changes. Safe to call from more than one thread: each call gets the
    /// script for the language it asked for.
    /// </summary>
    public string Script(bool isChinese)
    {
        var version = Translation.Version;
        var made = _made;

        if (made != null && made.IsChinese == isChinese && made.Translation == version) return made.Script;

        made = new Made(isChinese, version, _target + "=" + Words(isChinese) + ";");
        _made = made;

        return made.Script;
    }

    /// <summary>
    /// The script for a page that lets the player switch between English and Chinese on its own: an object with
    /// <c>en</c> and <c>zh</c>, each holding the words <see cref="Script"/> would send for that language. The page shows
    /// a line with <c>ExiledText.tr(words[lang], "English")</c>. With a translation in use, both hold the translation.
    /// </summary>
    public string ScriptForBoth()
    {
        var version = Translation.Version;
        var both = _both;

        if (both != null && both.Translation == version) return both.Script;

        both = new Made(false, version, _target + "={\"en\":" + Words(false) + ",\"zh\":" + Words(true) + "};");
        _both = both;

        return both.Script;
    }

    /// <summary>The words for one language, as a JavaScript object.</summary>
    private string Words(bool isChinese)
    {
        var words = new StringBuilder("{");
        var first = true;

        foreach (var (name, phrase) in Named) Append(words, name, phrase.Pick(isChinese), ref first);

        foreach (var (name, counted) in NamedCounts)
        {
            Append(words, name + ".one", counted.One.Pick(isChinese), ref first);
            Append(words, name, counted.Many.Pick(isChinese), ref first);
        }

        foreach (var phrase in Phrases) Add(words, phrase.En, phrase.Pick(isChinese), ref first);

        foreach (var counted in Counts)
        {
            Add(words, counted.One.En, counted.One.Pick(isChinese), ref first);
            Add(words, counted.Many.En, counted.Many.Pick(isChinese), ref first);
        }

        var forms = Counts.Select(counted => (Key: counted.Many.En, Forms: Translation.CountForms(counted.Many.En)))
            .Concat(NamedCounts.Select(item => (Key: item.Name, Forms: Translation.CountForms(item.Counted.Many.En))))
            .Where(item => item.Forms != null)
            .ToArray();

        if (forms.Length > 0)
        {
            words.Append(first ? "" : ",").Append("\"$code\":").Append(JsText.Literal(Translation.Code)).Append(",\"$counts\":{");

            for (var i = 0; i < forms.Length; i++)
            {
                words.Append(i == 0 ? "" : ",").Append(JsText.Literal(forms[i].Key)).Append(":{");
                words.Append(string.Join(",", forms[i].Forms!.Select(form => JsText.Literal(form.Key) + ":" + JsText.Literal(form.Value))));
                words.Append('}');
            }

            words.Append('}');
        }

        return words.Append('}').ToString();
    }

    /// <summary>Replaced as one object, so another thread never sees the language of one build with the script of another.</summary>
    private sealed record Made(bool IsChinese, int Translation, string Script);

    private static void Add(StringBuilder words, string en, string text, ref bool first)
    {
        if (string.IsNullOrEmpty(en) || text == en) return;

        Append(words, en, text, ref first);
    }

    private static void Append(StringBuilder words, string key, string text, ref bool first)
    {
        words.Append(first ? "" : ",").Append(JsText.Literal(key)).Append(':').Append(JsText.Literal(text));
        first = false;
    }
}

/// <summary>
/// Which words a page already holds, for a mod that sends its own calls to a page that keeps its words, so they go
/// once per language and per page load. <see cref="WebPage"/> does this on its own. Toolkit 0.36.0
/// and newer.
/// </summary>
public sealed class WordsDue
{
    private readonly Func<bool, string> _words;
    private (bool IsChinese, int Translation)? _sentIn;

    /// <param name="words">The script that hands the page its words, such as <see cref="PageWords.Script"/>.</param>
    public WordsDue(Func<bool, string> words)
    {
        _words = words ?? throw new ArgumentNullException(nameof(words));
    }

    /// <summary>
    /// The words, when the page lacks them or holds another language's or an older translation's; otherwise an empty
    /// string. Put it in the call ahead of whatever shows them.
    /// </summary>
    public string Take(bool isChinese)
    {
        var due = (isChinese, Translation.Version);

        if (_sentIn == due) return "";

        _sentIn = due;

        return _words(isChinese);
    }

    /// <summary>The page lost its words, or never got them: the script is being sent again, or the call that carried them did not leave.</summary>
    public void Forget() => _sentIn = null;
}
