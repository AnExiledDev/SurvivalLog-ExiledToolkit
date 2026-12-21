using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>
/// A tab that uses the reward editor gets the editor's words with it: their Chinese and text.js go ahead of the editor,
/// and a translation's words go with the script and again at the next call after the player picks another one.
/// </summary>
[Collection(nameof(TranslationTests))]
public sealed class EditorPageTests : IDisposable
{
    private const string Resource = "ExiledToolkit.dock.js";

    private readonly List<string> _runs = new();

    public EditorPageTests() => Translation.Use("en", null);

    public void Dispose() => Translation.Use("en", null);

    [Fact]
    public void The_editors_words_and_text_js_go_ahead_of_the_editor()
    {
        var page = Page(WebPage.Editor);

        Assert.True(page.Install());

        Assert.Equal("window.__exiledEditorWords={};" + Embedded(WebPage.Text) + "\n;" + EditorWords.ChineseScript + "\n;" + Embedded(WebPage.Editor) + "\n;" + Embedded(Resource), _runs.Single());
    }

    [Fact]
    public void A_tab_that_already_sends_text_js_gets_it_once()
    {
        var page = Page(WebPage.Text, WebPage.Editor);

        Assert.True(page.Install());

        Assert.Equal("window.__exiledEditorWords={};" + Embedded(WebPage.Text) + "\n;" + EditorWords.ChineseScript + "\n;" + Embedded(WebPage.Editor) + "\n;" + Embedded(Resource), _runs.Single());
    }

    [Fact]
    public void A_new_translation_reaches_the_editor_at_the_next_call_and_only_once()
    {
        var page = Page(WebPage.Editor);

        page.Install();
        page.Call("go()");
        Translation.Use("ko-KR", new Dictionary<string, TranslatedText> { ["Added {0}"] = new("{0} 추가됨") });
        page.Call("go()");
        page.Call("go()");

        Assert.DoesNotContain("__exiledEditorWords", _runs[1]);
        Assert.StartsWith("window.__exiledEditorWords={\"Added {0}\":\"{0} 추가됨\"};window.__sltest?", _runs[2]);
        Assert.StartsWith("window.__sltest?", _runs[3]);
    }

    [Fact]
    public void A_page_without_the_editor_gets_none_of_its_words()
    {
        var page = Page(WebPage.Text);

        page.Install();
        Translation.Use("ko-KR", new Dictionary<string, TranslatedText> { ["Added {0}"] = new("{0} 추가됨") });
        page.Call("go()");

        Assert.DoesNotContain(_runs, run => run.Contains("__exiledEditor"));
    }

    private static readonly EditorTabWords Tab = new("window.__tabWords", new[] { new Phrase("Long rest", "长休息") }, new[] { new Phrase("Rest {0}h", "休息{0}小时") });

    [Fact]
    public void A_tabs_chinese_goes_ahead_of_its_script_and_its_translation_right_after()
    {
        var page = TabPage();

        Assert.True(page.Install());

        Assert.Equal("window.__exiledEditorWords={};" + Embedded(WebPage.Text) + "\n;" + EditorWords.ChineseScript + "\n;" + Embedded(WebPage.Editor) + "\n;" + Tab.ChineseScript + "\n;" + Embedded(Resource) + "\n;if(window.__tabWords)window.__tabWords.pack={};", _runs.Single());
    }

    [Fact]
    public void A_new_translation_reaches_the_tab_at_the_next_call_and_only_once()
    {
        var page = TabPage();

        page.Install();
        page.Call("go()");
        Translation.Use("ko-KR", new Dictionary<string, TranslatedText> { ["Long rest"] = new("긴 휴식") });
        page.Call("go()");
        page.Call("go()");

        Assert.DoesNotContain("__tabWords", _runs[1]);
        Assert.Contains("if(window.__tabWords)window.__tabWords.pack={\"Long rest\":\"긴 휴식\"};window.__sltest?", _runs[2]);
        Assert.StartsWith("window.__sltest?", _runs[3]);
    }

    [Fact]
    public void A_page_sent_again_gets_the_tabs_translation_with_it()
    {
        var page = TabPage();

        Translation.Use("ko-KR", new Dictionary<string, TranslatedText> { ["Long rest"] = new("긴 휴식") });
        page.Install();
        page.Call("go()");
        page.Install();

        Assert.EndsWith("\n;if(window.__tabWords)window.__tabWords.pack={\"Long rest\":\"긴 휴식\"};", _runs[2]);
    }

    private WebPage TabPage() =>
        new(typeof(EditorPageTests).Assembly, Resource, "window.__sltest", "slmod|test|noscript", _ => { }, Run, () => false) { ToolkitScripts = new[] { WebPage.Editor }, EditorTab = Tab };

    private WebPage Page(params string[] toolkitScripts) =>
        new(typeof(EditorPageTests).Assembly, Resource, "window.__sltest", "slmod|test|noscript", _ => { }, Run, () => false) { ToolkitScripts = toolkitScripts };

    private bool Run(string javaScript, out Exception? failure)
    {
        failure = null;
        _runs.Add(javaScript);

        return true;
    }

    private static string Embedded(string name)
    {
        using var stream = typeof(EditorPageTests).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded in the tests");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
