using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>
/// A tab that draws with the reward editor keeps its words in C#. The page gets every line's Chinese once, and a
/// translation only for the lines the tab shows on screen, since the game reads its files in English and Chinese only.
/// </summary>
[Collection(nameof(TranslationTests))]
public sealed class EditorTabWordsTests : IDisposable
{
    private static readonly EditorTabWords Words = new(
        "window.__tab",
        new[] { new Phrase("Talents", "天赋") },
        new[] { new Phrase("Gives you {0|hour} of rest.", "让你多休息{0}小时。") },
        new[] { new Counted(new Phrase("{0} level", "{0}级"), new Phrase("{0} levels", "{0}级")) });

    public EditorTabWordsTests() => Translation.Use("en", null);

    public void Dispose() => Translation.Use("en", null);

    [Fact]
    public void Every_lines_chinese_goes_on_the_page_with_an_empty_translation()
    {
        Assert.Equal("""window.__tab={zh:{"Talents":"天赋","{0} level":"{0}级","{0} levels":"{0}级","Gives you {0|hour} of rest.":"让你多休息{0}小时。"},pack:{}};""", Words.ChineseScript);
        Assert.Equal("if(window.__tab)window.__tab.pack={};", Words.PackScript());
    }

    [Fact]
    public void A_translation_reaches_the_lines_on_screen_and_never_the_lines_for_the_files()
    {
        Translation.Use("ko-KR", new Dictionary<string, TranslatedText>
        {
            ["Talents"] = new("특성"),
            ["{0} levels"] = new("{0}레벨"),
            ["Gives you {0|hour} of rest."] = new("not for the file")
        });

        var script = Words.PackScript();

        Assert.StartsWith("if(window.__tab)window.__tab.pack={", script);
        Assert.Contains("\"Talents\":\"특성\"", script);
        Assert.Contains("\"{0} levels\":\"{0}레벨\"", script);
        Assert.DoesNotContain("Gives you", script);
    }

    [Fact]
    public void A_tab_needs_a_place_on_the_page_for_its_words() =>
        Assert.Throws<ArgumentException>(() => new EditorTabWords("", Array.Empty<Phrase>(), Array.Empty<Phrase>()));
}
