using System.Collections.Generic;
using System.Linq;
using System.Text;
using ExiledToolkit.Core;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Web;

/// <summary>
/// The scripts that hand the reward editor (editor.js) its words. <see cref="WebPage"/> sends them by itself to a page
/// that has <see cref="WebPage.Editor"/> in its Toolkit scripts. No game types, so the tests compile it in.
/// </summary>
internal static class EditorWords
{
    private static readonly Counted[] Counts = { EditorTexts.ToMaxLevel, EditorTexts.Effects };

    private static readonly PageWords Pack = new("window.__exiledEditorWords", Shown(), Counts);

    private static string? _chinese;

    /// <summary>
    /// Every line's Chinese, keyed by its English, as window.__exiledEditorChinese. The editor writes it into the
    /// game's files and shows it on a Chinese screen. A translation never changes it, so it is made once.
    /// </summary>
    public static string ChineseScript => _chinese ??= MakeChinese();

    /// <summary>
    /// A translation's words for the editor's screen, as window.__exiledEditorWords, and an empty object when no
    /// translation is in use. On screen they come before both English and Chinese.
    /// </summary>
    public static string PackScript() => Pack.Script(false);

    /// <summary>Every line the editor shows on screen.</summary>
    public static IEnumerable<Phrase> Shown() =>
        EditorTexts.Names.Concat(EditorTexts.Options).Concat(EditorTexts.Labels).Concat(EditorTexts.Units)
            .Concat(EditorTexts.What).Concat(EditorTexts.Screen);

    private static string MakeChinese()
    {
        var lines = Shown().Select(phrase => (phrase.En, phrase.Zh))
            .Concat(Counts.SelectMany(counted => new[] { (counted.One.En, counted.One.Zh), (counted.Many.En, counted.Many.Zh) }))
            .Concat(EditorGameText.Lines);
        var script = new StringBuilder("window.__exiledEditorChinese={");
        var first = true;

        foreach (var (en, zh) in lines)
        {
            script.Append(first ? "" : ",").Append(JsText.Literal(en)).Append(':').Append(JsText.Literal(zh));
            first = false;
        }

        return script.Append("};").ToString();
    }
}
