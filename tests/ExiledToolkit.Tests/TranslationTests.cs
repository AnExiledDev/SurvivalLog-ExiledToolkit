using ExiledToolkit.Core;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using Jint;
using Xunit;

namespace ExiledToolkit.Tests;

// The translation in use is one for the whole game, so these tests run on their own, after the others.
[CollectionDefinition(nameof(TranslationTests), DisableParallelization = true)]
public sealed class TranslationCollection
{
}

/// <summary>
/// A player who uses a translation for another language sees the mods' words in it: every phrase finds its line by
/// its English, a count takes the form the language needs, a line that would crash or mislead is left out, and
/// anything not translated falls back to the mod's English or Chinese.
/// </summary>
[Collection(nameof(TranslationTests))]
public sealed class TranslationTests : IDisposable
{
    private static readonly Phrase Saved = new("Saved {0}", "已保存{0}");
    private static readonly Counted Traps = new(new Phrase("{0} trap", "{0}个陷阱"), new Phrase("{0} traps", "{0}个陷阱"));

    public void Dispose() => Translation.Use("en", null);

    [Fact]
    public void Without_a_translation_a_phrase_shows_the_mods_own_English_or_Chinese()
    {
        Translation.Use("en", null);

        Assert.Equal("Saved A", Saved.Say(false, "A"));
        Assert.Equal("已保存A", Saved.Say(true, "A"));
    }

    [Fact]
    public void A_translation_shows_in_place_of_both_languages_and_an_untranslated_line_falls_back()
    {
        Translation.Use("ko-KR", Texts(("Saved {0}", "{0} 저장됨")));

        Assert.Equal("B 저장됨", Saved.Say(false, "B"));
        Assert.Equal("B 저장됨", Saved.Say(true, "B"));
        Assert.Equal("Storage", new Phrase("Storage", "储物").Pick(false));
        Assert.Equal("ko-KR", Translation.Code);
    }

    [Fact]
    public void A_line_left_empty_by_the_translator_falls_back()
    {
        Translation.Use("ko-KR", Texts(("Saved {0}", "")));

        Assert.Equal("已保存C", Saved.Say(true, "C"));
    }

    [Fact]
    public void Every_change_of_translation_moves_the_version_on()
    {
        var before = Translation.Version;

        Translation.Use("ko-KR", null);
        Translation.Use("ko-KR", null);

        Assert.Equal(before + 2, Translation.Version);
    }

    [Theory]
    [InlineData(1, "1 капкан")]
    [InlineData(3, "3 капкана")]
    [InlineData(5, "5 капканов")]
    [InlineData(11, "11 капканов")]
    [InlineData(21, "21 капкан")]
    [InlineData(22, "22 капкана")]
    public void A_count_takes_the_form_its_language_needs(int count, string shown)
    {
        Translation.Use("ru-RU", new Dictionary<string, TranslatedText>
        {
            ["{0} traps"] = new("", new Dictionary<string, string> { ["one"] = "{0} капкан", ["few"] = "{0} капкана", ["many"] = "{0} капканов" }),
        });

        Assert.Equal(shown, Traps.Say(false, count));
    }

    [Fact]
    public void A_count_without_forms_uses_the_translated_one_and_many()
    {
        Translation.Use("de-DE", Texts(("{0} trap", "{0} Falle"), ("{0} traps", "{0} Fallen")));

        Assert.Equal("1 Falle", Traps.Say(false, 1));
        Assert.Equal("4 Fallen", Traps.Say(true, 4));
    }

    private static readonly Phrase Unpack = new("Unpack {0}", "拆封 {0}");
    private static readonly Phrase Colored = new("{0} {1}", "{0}{1}");
    private static readonly Phrase Red = new("Red", "红色");
    private static readonly Phrase Package = new("Turbine Package", "风机包裹");

    [Fact]
    public void A_line_made_of_other_lines_fills_in_each_language_on_its_own()
    {
        Translation.Use("en", null);

        var line = Unpack.With(Colored.With(Red, Package));

        Assert.Equal("Unpack Red Turbine Package", line.En);
        Assert.Equal("拆封 红色风机包裹", line.Zh);
        Assert.Equal("拆封 红色风机包裹", line.Pick(true));
    }

    [Fact]
    public void A_translation_translates_each_part_and_keeps_its_own_word_order()
    {
        Translation.Use("fr-FR", Texts(("Unpack {0}", "Déballer {0}"), ("{0} {1}", "{1} {0}"), ("Red", "rouge"), ("Turbine Package", "colis d'éolienne")));

        var line = Unpack.With(Colored.With(Red, Package));

        Assert.Equal("Déballer colis d'éolienne rouge", line.Pick(false));
        Assert.Equal("Unpack Red Turbine Package", line.En);
    }

    [Fact]
    public void A_part_the_translation_lacks_falls_back_on_its_own()
    {
        Translation.Use("fr-FR", Texts(("Unpack {0}", "Déballer {0}"), ("{0} {1}", "{1} {0}"), ("Turbine Package", "colis d'éolienne")));

        Assert.Equal("Déballer colis d'éolienne Red", Unpack.With(Colored.With(Red, Package)).Pick(false));
    }

    [Fact]
    public void A_line_with_nothing_filled_in_keeps_its_slots_for_later()
    {
        Translation.Use("fr-FR", Texts(("{0}, wind {1}", "{0}, vent {1}")));

        var line = new Phrase("{0}, wind {1}", "{0}风力 {1}").With();

        Assert.Equal("{0}, wind {1}", line.En);
        Assert.Equal("{0}风力 {1}", line.Zh);
        Assert.Equal("{0}, vent {1}", line.Pick(false));
    }

    [Fact]
    public void A_phrase_given_to_Say_is_picked_too()
    {
        Translation.Use("fr-FR", Texts(("Red", "rouge")));

        Assert.Equal("Saved rouge", Saved.Say(false, Red));
        Assert.Equal("Saved 3", Saved.Say(false, 3));
        Assert.Equal("4 traps rouge", new Counted(new Phrase("{0} trap {1}", "{0}个陷阱{1}"), new Phrase("{0} traps {1}", "{0}个陷阱{1}")).Say(false, 4, Red));
    }

    [Fact]
    public void A_count_with_no_translation_keeps_the_mods_own_forms()
    {
        Translation.Use("en", null);

        Assert.Equal("1 trap", Traps.Say(false, 1));
        Assert.Equal("2 traps", Traps.Say(false, 2));
        Assert.Equal("2个陷阱", Traps.Say(true, 2));
    }

    [Theory]
    [InlineData("en", 1, "one")]
    [InlineData("en", 0, "other")]
    [InlineData("ru", 21, "one")]
    [InlineData("ru", 12, "many")]
    [InlineData("uk-UA", 104, "few")]
    [InlineData("pl", 1, "one")]
    [InlineData("pl", 22, "few")]
    [InlineData("pl", 25, "many")]
    [InlineData("cs", 3, "few")]
    [InlineData("fr", 0, "one")]
    [InlineData("pt-BR", 2, "other")]
    [InlineData("ja", 1, "other")]
    [InlineData("ko_KR", 1, "other")]
    public void Count_forms_follow_the_language(string code, long count, string form) =>
        Assert.Equal(form, Translation.CountForm(code, count));

    private static readonly Counted DaysLeft = new(new Phrase("{0} day left in {1}", "{1}还剩{0}天"), new Phrase("{0} days left in {1}", "{1}还剩{0}天"));

    /// <summary>Food for 1.5 days reads "1.5 days" in English; rounded to a whole 1 it reads "1 day".</summary>
    [Theory]
    [InlineData(1.0, "1 day left in Cage")]
    [InlineData(1.04, "1 day left in Cage")]
    [InlineData(0.96, "1 day left in Cage")]
    [InlineData(1.5, "1.5 days left in Cage")]
    [InlineData(2.0, "2 days left in Cage")]
    [InlineData(0.0, "0 days left in Cage")]
    [InlineData(-0.01, "0 days left in Cage")]
    [InlineData(1234.56, "1,234.6 days left in Cage")]
    public void An_amount_shows_rounded_and_takes_the_line_for_what_is_shown(double amount, string shown)
    {
        Translation.Use("en", null);

        Assert.Equal(shown, DaysLeft.SayAmount(false, amount, 1, "Cage"));
    }

    [Fact]
    public void An_amount_with_no_decimals_wanted_rounds_to_a_whole_number()
    {
        Translation.Use("en", null);

        Assert.Equal("2 days left in Cage", DaysLeft.SayAmount(false, 1.5, 0, "Cage"));
        Assert.Equal("笼子还剩0.5天", DaysLeft.SayAmount(true, 0.5, 1, new Phrase("Cage", "笼子")));
    }

    [Theory]
    [InlineData("ru-RU", 1.5, "1.5 (other)")]
    [InlineData("ru-RU", 21.0, "21 (one)")]
    [InlineData("ru-RU", 2.0, "2 (few)")]
    [InlineData("fr-FR", 1.5, "1.5 jour restant")]
    [InlineData("fr-FR", 2.5, "2.5 jours restants")]
    public void An_amount_with_a_decimal_takes_the_form_its_language_uses_for_it(string code, double amount, string shown)
    {
        Translation.Use(code, new Dictionary<string, TranslatedText>
        {
            ["{0} days left in {1}"] = new("", code.StartsWith("ru", StringComparison.Ordinal)
                ? new Dictionary<string, string> { ["one"] = "{0} (one)", ["few"] = "{0} (few)", ["many"] = "{0} (many)", ["other"] = "{0} (other)" }
                : new Dictionary<string, string> { ["one"] = "{0} jour restant", ["other"] = "{0} jours restants" }),
        });

        Assert.Equal(shown, DaysLeft.SayAmount(false, amount, 1, "Cage"));
    }

    [Theory]
    [InlineData("en", 1.5, "other")]
    [InlineData("en", 1.0, "one")]
    [InlineData("ru", 1.5, "other")]
    [InlineData("ru", 21.0, "one")]
    [InlineData("pl", 0.5, "other")]
    [InlineData("cs", 1.5, "many")]
    [InlineData("fr", 1.5, "one")]
    [InlineData("fr", 2.5, "other")]
    [InlineData("pt-BR", 0.5, "one")]
    [InlineData("hi", 0.5, "one")]
    [InlineData("hi", 1.5, "other")]
    [InlineData("ja", 1.5, "other")]
    public void Amount_forms_follow_the_language(string code, double amount, string form) =>
        Assert.Equal(form, Translation.AmountForm(code, amount));

    [Theory]
    [InlineData("ko-KR", "ko-KR", 2)]
    [InlineData("ko", "ko-KR", 1)]
    [InlineData("ko_KR", "ko-kr", 2)]
    [InlineData("ja-JP", "ko-KR", 0)]
    [InlineData("zh-TW", "zh-Hant", 1)]
    [InlineData("zh-TW", "zh-CN", 0)]
    [InlineData("zh-CN", "zh-CN", 0)]
    [InlineData("en-US", "en-US", 0)]
    public void A_file_fits_the_language_the_game_shows(string file, string shown, int score) =>
        Assert.Equal(score, TranslationFile.MatchScore(file, shown));

    [Fact]
    public void A_file_that_is_not_a_translation_is_left_out_whole_with_the_reason()
    {
        Assert.Contains("format", Assert.Single(TranslationFile.Parse("a.json", """{ "format": 2, "language": "ko-KR" }""").Issues));
        Assert.Contains("language code", Assert.Single(TranslationFile.Parse("b.json", """{ "format": 1, "language": "../x" }""").Issues));
        Assert.Contains("not valid JSON", Assert.Single(TranslationFile.Parse("c.json", "{ nope").Issues));
    }

    [Fact]
    public void A_line_that_would_crash_or_mislead_is_left_out_and_the_rest_are_kept()
    {
        var file = TranslationFile.Parse("ko.json", """
            { "format": 1, "language": "ko-KR", "entries": {
              "a": { "en": "Saved {0}", "text": "저장됨" },
              "b": { "en": "Saved {0}", "text": "<size=40>{0}</size>" },
              "c": { "en": "Saved {0}", "text": "<b>{0}</b> 저장됨" },
              "d": { "text": "no English" },
              "e": { "en": "{0} traps", "counts": { "one": "{1}" } },
              "f": { "en": "{0} traps", "counts": { "one": "한 개", "other": "{0}개" } } } }
            """);

        Assert.Equal(new[] { "c", "f" }, file.Entries.Select(entry => entry.Key));
        Assert.Equal(4, file.Issues.Count);
        Assert.Contains(file.Issues, issue => issue.StartsWith("a:") && issue.Contains("slots"));
        Assert.Contains(file.Issues, issue => issue.StartsWith("b:") && issue.Contains("<size>"));
    }

    [Fact]
    public void A_file_with_a_line_written_twice_is_reported_and_does_not_throw()
    {
        var file = TranslationFile.Parse("ko.json", """
            { "format": 1, "language": "ko-KR", "entries": {
              "a": { "en": "Saved", "text": "저장됨" },
              "a": { "en": "Saved", "text": "저장" } } }
            """);

        Assert.Empty(file.Entries);
        Assert.Contains("not valid JSON", Assert.Single(file.Issues));
    }

    [Fact]
    public void A_line_with_a_stray_brace_is_left_out_so_showing_it_cannot_crash()
    {
        var file = TranslationFile.Parse("ko.json", """
            { "format": 1, "language": "ko-KR", "entries": {
              "a": { "en": "Unpack {0}", "text": "{0} 풀기 }" },
              "b": { "en": "{0} traps", "counts": { "one": "{0}개 {", "other": "{0}개" } },
              "c": { "en": "Unpack {0}", "text": "{0} 풀기" } } }
            """);

        Assert.Equal(new[] { "c" }, file.Entries.Select(entry => entry.Key));
        Assert.All(file.Issues, issue => Assert.Contains("isn't part of a slot", issue));
        Assert.Equal(2, file.Issues.Count);
    }

    [Fact]
    public void A_closer_fit_wins_and_two_equal_files_that_disagree_are_reported()
    {
        var language = File("a-ko.json", "ko", ("Saved {0}", "ko {0}"));
        var exact = File("z-ko-kr.json", "ko-KR", ("Saved {0}", "ko-KR {0}"));
        var first = File("b.json", "ko-KR", ("Storage", "first"));
        var second = File("c.json", "ko-KR", ("Storage", "second"));
        var issues = new List<string>();

        var table = TranslationFile.Table(new[] { language, exact, second, first }, "ko-KR", issues);

        Assert.Equal("ko-KR {0}", table["Saved {0}"].Text);
        Assert.Equal("first", table["Storage"].Text);
        Assert.Equal("c.json: k0 is left out, b.json already translates \"Storage\"", Assert.Single(issues));
    }

    [Fact]
    public void The_template_has_every_line_once_and_room_for_count_forms()
    {
        var lines = TranslationFile.Unique(new[]
        {
            ("Storage Hub", "StorageHub.Texts.Saved", Saved),
            ("Farm Hub", "FarmHub.Texts.Saved", Saved),
            ("Farm Hub", "FarmHub.Texts.Traps.Many", Traps.Many),
            ("Farm Hub", "FarmHub.Texts.Empty", new Phrase("", "")),
        });

        var template = TranslationFile.Parse("_template.json", TranslationFile.Template(lines).Replace("\"language\": \"\"", "\"language\": \"xx\""));

        Assert.Equal(new[] { "StorageHub.Texts.Saved", "FarmHub.Texts.Traps.Many" }, template.Entries.Select(entry => entry.Key));
        Assert.Equal("Storage Hub, Farm Hub", template.Entries[0].Context);
        Assert.Equal("已保存{0}", template.Entries[0].Zh);
        Assert.Contains("\"counts\": {}", TranslationFile.Template(lines));
    }

    [Fact]
    public void An_update_marks_new_changed_and_removed_lines_and_keeps_the_rest()
    {
        var file = TranslationFile.Parse("ko.json", """
            { "format": 1, "language": "ko-KR", "name": "Korean", "author": "Kim", "entries": {
              "Mod.Texts.Saved": { "en": "Saved {0}", "text": "{0} 저장됨" },
              "Mod.Texts.Storage": { "en": "Storage", "text": "창고" },
              "Mod.Texts.Gone": { "en": "Gone", "text": "없음" } } }
            """);

        var updated = TranslationFile.Parse("ko.json", TranslationFile.Update(file, new[]
        {
            ("Mod", "Mod.Texts.Saved", Saved),
            ("Mod", "Mod.Texts.Storage", new Phrase("Storage box", "储物箱")),
            ("Mod", "Mod.Texts.New", new Phrase("New", "新")),
        }));
        var json = TranslationFile.Update(file, new[] { ("Mod", "Mod.Texts.Storage", new Phrase("Storage box", "储物箱")) });

        Assert.Equal("Korean", updated.Name);
        Assert.Equal("{0} 저장됨", updated.Entries.Single(entry => entry.Key == "Mod.Texts.Saved").Text);
        Assert.Equal("", updated.Entries.Single(entry => entry.Key == "Mod.Texts.Storage").Text);
        Assert.Contains("\"was_text\": \"창고\"", json);
        Assert.Contains("\"status\": \"changed\"", json);
        Assert.Contains("\"status\": \"removed\"", json);
        Assert.Contains(updated.Entries, entry => entry.Key == "Mod.Texts.New");
    }

    [Fact]
    public void Page_words_carry_the_lines_in_the_language_shown_and_are_made_again_when_it_changes()
    {
        var words = new PageWords("window.W", new[] { Saved, new Phrase("OK", "OK") }, new[] { Traps });

        Translation.Use("en", null);
        Assert.Equal("""window.W={"Saved {0}":"已保存{0}","{0} trap":"{0}个陷阱","{0} traps":"{0}个陷阱"};""", words.Script(true));
        Assert.Equal("window.W={};", words.Script(false));

        Translation.Use("ru-RU", new Dictionary<string, TranslatedText>
        {
            ["Saved {0}"] = new("Сохранено {0}"),
            ["{0} traps"] = new("", new Dictionary<string, string> { ["one"] = "{0} капкан", ["few"] = "{0} капкана" }),
        });

        Assert.Equal("""window.W={"Saved {0}":"Сохранено {0}","$code":"ru-RU","$counts":{"{0} traps":{"one":"{0} капкан","few":"{0} капкана"}}};""", words.Script(false));
    }

    /// <summary>Two pages in different languages can ask at once; neither may get the other's words.</summary>
    [Fact]
    public void Page_words_asked_from_many_threads_each_get_their_own_language()
    {
        var words = new PageWords("window.W", new[] { ("title", new Phrase("Traps", "陷阱")) });
        var english = """window.W={"title":"Traps"};""";
        var chinese = """window.W={"title":"陷阱"};""";
        var wrong = 0;

        Translation.Use("en", null);
        Parallel.For(0, 20000, i =>
        {
            var isChinese = i % 2 == 0;

            if (words.Script(isChinese) != (isChinese ? chinese : english)) Interlocked.Increment(ref wrong);
        });

        Assert.Equal(0, wrong);
    }

    [Fact]
    public void Named_page_words_are_all_sent_and_follow_the_translation()
    {
        var words = new PageWords("window.W", new[] { ("title", new Phrase("Traps", "陷阱")), ("ok", new Phrase("OK", "OK")) });

        Translation.Use("en", null);
        Assert.Equal("""window.W={"title":"Traps","ok":"OK"};""", words.Script(false));
        Assert.Equal("""window.W={"title":"陷阱","ok":"OK"};""", words.Script(true));

        Translation.Use("ko-KR", Texts(("Traps", "덫")));

        Assert.Equal("""window.W={"title":"덫","ok":"OK"};""", words.Script(false));
    }

    /// <summary>A page that reads its words by name shows "1 save" and "2 saves", and a translation's forms for each count.</summary>
    [Fact]
    public void Named_counts_send_both_forms_and_a_translation_keys_its_forms_by_name()
    {
        var words = new PageWords("window.W", new[] { ("title", new Phrase("Traps", "陷阱")) }, new[] { ("traps", Traps) });
        var page = new Engine();

        Translation.Use("en", null);
        Assert.Equal("""window.W={"title":"Traps","traps.one":"{0} trap","traps":"{0} traps"};""", words.Script(false));
        Assert.Equal("""window.W={"title":"陷阱","traps.one":"{0}个陷阱","traps":"{0}个陷阱"};""", words.Script(true));

        page.Execute("var window = this;");
        page.Execute(Embedded("ExiledToolkit.text.js"));
        page.Execute(words.Script(false));
        Assert.Equal("1 trap|2 traps|1,200 traps", page.Evaluate("[1, 2, 1200].map(function (n) { return ExiledText.countNamed(window.W, 'traps', n); }).join('|')").AsString());
        Assert.Equal("3 traps, Red", page.Evaluate("ExiledText.countNamed({ 'traps': '{0} traps, {1}' }, 'traps', 3, 'Red')").AsString());
        Assert.Equal("{0} trap|{0} traps", page.Evaluate("[1, 2].map(function (n) { return ExiledText.countNamedLine(window.W, 'traps', n); }).join('|')").AsString());

        Translation.Use("ru-RU", new Dictionary<string, TranslatedText>
        {
            ["{0} traps"] = new("", new Dictionary<string, string> { ["one"] = "{0} капкан", ["few"] = "{0} капкана", ["many"] = "{0} капканов" }),
        });
        page.Execute(words.Script(false));

        Assert.Equal("21 капкан|22 капкана|25 капканов", page.Evaluate("[21, 22, 25].map(function (n) { return ExiledText.countNamed(window.W, 'traps', n); }).join('|')").AsString());
        Assert.Equal("{0} капкан|{0} капкана|{0} капканов", page.Evaluate("[21, 22, 25].map(function (n) { return ExiledText.countNamedLine(window.W, 'traps', n); }).join('|')").AsString());
        Assert.Equal("1,200", page.Evaluate("ExiledText.number(1200)").AsString());
    }

    /// <summary>A page shows 1.5 days with the many line, and a translation's form for a decimal, the same as C#.</summary>
    [Fact]
    public void A_page_count_with_a_decimal_takes_the_same_line_as_in_the_mod()
    {
        var words = new PageWords("window.W", Array.Empty<(string, Phrase)>(), new[] { ("days", DaysLeft) });
        var page = new Engine();

        Translation.Use("en", null);
        page.Execute("var window = this;");
        page.Execute(Embedded("ExiledToolkit.text.js"));
        page.Execute(words.Script(false));

        Assert.Equal("1 day left in Cage|1.5 days left in Cage|1,234.5 days left in Cage", page.Evaluate("[1, 1.5, 1234.5].map(function (n) { return ExiledText.countNamed(window.W, 'days', n, 'Cage'); }).join('|')").AsString());

        Translation.Use("ru-RU", new Dictionary<string, TranslatedText>
        {
            ["{0} days left in {1}"] = new("", new Dictionary<string, string> { ["one"] = "{0} (one)", ["few"] = "{0} (few)", ["many"] = "{0} (many)", ["other"] = "{0} (other)" }),
        });
        page.Execute(words.Script(false));

        Assert.Equal("1.5 (other)|21 (one)|25 (many)|1.5", page.Evaluate("[ExiledText.countNamed(window.W, 'days', 1.5), ExiledText.countNamed(window.W, 'days', 21), ExiledText.countNamed(window.W, 'days', 25), ExiledText.number(1.5)].join('|')").AsString());
        Assert.Equal("1.5 (other)", DaysLeft.SayAmount(false, 1.5, 1, "Cage"));
    }

    /// <summary>A Mod Manager tab has its own English and Chinese switch, so it gets both languages and picks one itself.</summary>
    [Fact]
    public void Page_words_for_both_languages_carry_each_and_follow_the_translation()
    {
        var words = new PageWords("window.W", new[] { Saved, new Phrase("OK", "OK") }, new[] { Traps });

        Translation.Use("en", null);
        Assert.Equal("""window.W={"en":{},"zh":{"Saved {0}":"已保存{0}","{0} trap":"{0}个陷阱","{0} traps":"{0}个陷阱"}};""", words.ScriptForBoth());

        Translation.Use("ko-KR", Texts(("Saved {0}", "{0} 저장됨")));

        Assert.Equal("""window.W={"en":{"Saved {0}":"{0} 저장됨"},"zh":{"Saved {0}":"{0} 저장됨","{0} trap":"{0}个陷阱","{0} traps":"{0}个陷阱"}};""", words.ScriptForBoth());
    }

    [Fact]
    public void A_page_with_its_own_language_switch_shows_the_side_it_picked()
    {
        var words = new PageWords("window.W", new[] { Saved }, new[] { Traps });
        var page = new Engine();

        Translation.Use("en", null);
        page.Execute("var window = this;");
        page.Execute(Embedded("ExiledToolkit.text.js"));
        page.Execute(words.ScriptForBoth());

        Assert.Equal("Saved A", page.Evaluate("ExiledText.tr(window.W.en, 'Saved {0}', 'A')").AsString());
        Assert.Equal("已保存A", page.Evaluate("ExiledText.tr(window.W.zh, 'Saved {0}', 'A')").AsString());
        Assert.Equal("2 traps", page.Evaluate("ExiledText.count(window.W.en, '{0} trap', '{0} traps', 2)").AsString());
        Assert.Equal("2个陷阱", page.Evaluate("ExiledText.count(window.W.zh, '{0} trap', '{0} traps', 2)").AsString());
    }

    [Fact]
    public void Lists_and_sentences_join_the_way_each_language_writes_them()
    {
        Translation.Use("en", null);

        Assert.Equal("Rope, Nails", JoinTexts.List(false, new[] { "Rope", "Nails" }));
        Assert.Equal("绳子、钉子", JoinTexts.List(true, new[] { "绳子", "钉子" }));
        Assert.Equal("Rope, Nails and Glue", JoinTexts.ListWithAnd(false, new[] { "Rope", "Nails", "Glue" }));
        Assert.Equal("绳子和钉子", JoinTexts.ListWithAnd(true, new[] { "绳子", "钉子" }));
        Assert.Equal("Rope", JoinTexts.ListWithAnd(false, new[] { "Rope" }));
        Assert.Equal("Saved. Closed. Done.", JoinTexts.Sentences(false, new[] { "Saved.", "", "Closed.", "Done." }));
        Assert.Equal("已保存。已关闭。", JoinTexts.Sentences(true, new[] { "已保存。", "已关闭。" }));
        Assert.Equal("Stove: {0}", JoinTexts.Label(false, "Stove", "{0}"));
        Assert.Equal("Rope x2; Nails", JoinTexts.Semicolons(false, new[] { "Rope x2", "Nails" }));

        Translation.Use("ja-JP", Texts((", ", "、"), ("{0} {1}", "{0}{1}")));

        Assert.Equal("ロープ、釘", JoinTexts.List(false, new[] { "ロープ", "釘" }));
        Assert.Equal("保存。閉じた。", JoinTexts.Sentences(false, new[] { "保存。", "閉じた。" }));
    }

    [Fact]
    public void A_page_keeps_only_the_English_and_shows_the_words_it_was_sent()
    {
        var page = new Engine();

        page.Execute("var window = this;");
        page.Execute(Embedded("ExiledToolkit.text.js"));
        page.Execute("""var W = {"Saved {0}":"已保存{0}","{0} traps":"{0}个陷阱"};""");
        page.Execute("""var R = {"$code":"ru-RU","$counts":{"{0} traps":{"one":"{0} капкан","few":"{0} капкана","many":"{0} капканов"}}};""");

        Assert.Equal("已保存A", page.Evaluate("ExiledText.tr(W, 'Saved {0}', 'A')").AsString());
        Assert.Equal("Not sent {0}", page.Evaluate("ExiledText.tr(W, 'Not sent {0}')").AsString());
        Assert.Equal("Not sent 1", page.Evaluate("ExiledText.tr(undefined, 'Not sent {0}', 1)").AsString());
        Assert.Equal("3个陷阱", page.Evaluate("ExiledText.count(W, '{0} trap', '{0} traps', 3)").AsString());
        Assert.Equal("1 trap", page.Evaluate("ExiledText.count(W, '{0} trap', '{0} traps', 1)").AsString());
        Assert.Equal("5 капканов", page.Evaluate("ExiledText.count(R, '{0} trap', '{0} traps', 5)").AsString());
        Assert.Equal("22 капкана", page.Evaluate("ExiledText.count(R, '{0} trap', '{0} traps', 22)").AsString());
        Assert.Equal("21 капкан", page.Evaluate("ExiledText.count(R, '{0} trap', '{0} traps', 21)").AsString());
        Assert.Equal("11 капканов", page.Evaluate("ExiledText.count(R, '{0} trap', '{0} traps', 11)").AsString());
        Assert.Equal("1,001 капкан", page.Evaluate("ExiledText.count(R, '{0} trap', '{0} traps', 1001)").AsString());
        Assert.Equal("4,433 traps|1,234,567 traps|-1,200 traps|999 traps|1.5 traps", page.Evaluate("[4433, 1234567, -1200, 999, 1.5].map(function (n) { return ExiledText.count(undefined, '{0} trap', '{0} traps', n); }).join('|')").AsString());
    }

    [Fact]
    public void A_page_gets_its_words_again_when_the_translation_changes()
    {
        var runs = new List<string>();
        var page = new WebPage(typeof(TranslationTests).Assembly, "ExiledToolkit.dock.js", "window.__sltest", "slmod|test|noscript", _ => { }, Record, () => false)
        {
            Words = isChinese => "W" + Translation.Version + ";",
        };

        page.Call("a()");
        page.Call("b()");
        Translation.Use("ko-KR", Texts(("Saved {0}", "{0} 저장됨")));
        page.Call("c()");

        Assert.StartsWith("W", runs[0]);
        Assert.DoesNotContain("W", runs[1].Substring(0, 1));
        Assert.StartsWith("W" + Translation.Version + ";", runs[2]);

        bool Record(string script, out Exception? failure)
        {
            failure = null;
            runs.Add(script);
            return true;
        }
    }

    [Fact]
    public void Menu_rows_show_a_translation_of_their_English()
    {
        var board = new MenuBoard();

        board.Put(new MenuItem("a.save", "Save all", "全部保存", "", "", "", 1));
        board.Put(new MenuItem("a.other", "Other", "", "", "", "", 2));
        Translation.Use("ko-KR", Texts(("Save all", "모두 저장")));

        var rows = board.Rows(true, _ => true);

        Assert.Equal("모두 저장", rows.Single(row => row.Id == "a.save").Label);
        Assert.Equal("Other", rows.Single(row => row.Id == "a.other").Label);
    }

    /// <summary>A mod with calls of its own sends the words once per language and page load.</summary>
    [Fact]
    public void Words_go_again_only_when_the_page_needs_them()
    {
        Translation.Use("en", null);

        var due = new WordsDue(isChinese => isChinese ? "W.zh;" : "W.en;");

        Assert.Equal("W.en;", due.Take(false));
        Assert.Equal("", due.Take(false));
        Assert.Equal("W.zh;", due.Take(true));
        Assert.Equal("", due.Take(true));

        due.Forget();
        Assert.Equal("W.zh;", due.Take(true));

        Translation.Use("ko-KR", Texts(("Saved {0}", "{0} 저장됨")));
        Assert.Equal("W.zh;", due.Take(true));
        Assert.Equal("", due.Take(true));
    }

    private static Dictionary<string, TranslatedText> Texts(params (string En, string Text)[] lines) =>
        lines.ToDictionary(line => line.En, line => new TranslatedText(line.Text));

    [Fact]
    public void A_players_file_wins_over_one_built_into_a_DLL()
    {
        // The shipped file fits better (ko-KR for a ko-KR game) and comes first by name, and still loses each line the player translated.
        var shipped = File("a.json", "ko-KR", ("Storage", "shipped"), ("Saved {0}", "shipped {0}")) with { Source = TranslationSource.Mod };
        var mine = File("z.json", "ko", ("Storage", "mine"));
        var issues = new List<string>();

        var table = TranslationFile.Table(new[] { shipped, mine }, "ko-KR", issues);

        Assert.Equal("mine", table["Storage"].Text);
        Assert.Equal("shipped {0}", table["Saved {0}"].Text);

        // Same language: the player's file still wins, and the shipped line it replaces is not reported as a problem.
        var sameFit = TranslationFile.Table(new[] { shipped, mine with { Language = "ko-KR" } }, "ko-KR", issues);

        Assert.Equal("mine", sameFit["Storage"].Text);
        Assert.Equal("shipped {0}", sameFit["Saved {0}"].Text);
        Assert.Empty(issues);
    }

    [Fact]
    public void A_translation_a_person_wrote_wins_over_a_machine_translation()
    {
        // The machine file fits better (ko-KR for a ko-KR game) and comes first by name, and still loses each line a person translated.
        var machine = File("a.json", "ko-KR", ("Storage", "machine"), ("Saved {0}", "machine {0}")) with { Source = TranslationSource.Mod, IsMachine = true };
        var person = File("z.json", "ko", ("Storage", "person")) with { Source = TranslationSource.OlderMods };
        var issues = new List<string>();

        var table = TranslationFile.Table(new[] { machine, person }, "ko-KR", issues);

        Assert.Equal("person", table["Storage"].Text);
        Assert.Equal("machine {0}", table["Saved {0}"].Text);
        Assert.Empty(issues);
    }

    [Fact]
    public void A_players_file_wins_over_a_shipped_one_even_when_the_players_is_a_machine_translation()
    {
        // The player put the file there on purpose, so it still comes first.
        var shipped = File("a.json", "ko-KR", ("Storage", "person"), ("Saved {0}", "person {0}")) with { Source = TranslationSource.Mod };
        var mine = File("z.json", "ko-KR", ("Storage", "mine")) with { IsMachine = true };
        var issues = new List<string>();

        var table = TranslationFile.Table(new[] { shipped, mine }, "ko-KR", issues);

        Assert.Equal("mine", table["Storage"].Text);
        Assert.Equal("person {0}", table["Saved {0}"].Text);
        Assert.Empty(issues);
    }

    [Fact]
    public void A_file_says_it_is_a_machine_translation_and_its_update_copy_still_does()
    {
        var machine = TranslationFile.Parse("ko-KR.json", """
            { "format": 1, "language": "ko-KR", "name": "Korean", "author": "Exiled", "machine": true, "entries": {
              "Mod.Texts.Storage": { "en": "Storage", "text": "창고" } } }
            """);
        var person = TranslationFile.Parse("ko.json", """{ "format": 1, "language": "ko", "machine": "yes", "entries": {} }""");

        var updated = TranslationFile.Parse("ko-KR.json", TranslationFile.Update(machine, new[] { ("Mod", "Mod.Texts.Storage", new Phrase("Storage", "储物")) }));

        Assert.True(machine.IsMachine);
        Assert.False(person.IsMachine);
        Assert.True(updated.IsMachine);
        Assert.DoesNotContain("machine", TranslationFile.Update(person, Array.Empty<(string, string, Phrase)>()));
    }

    [Theory]
    [InlineData("Auto", "ko-KR", false, "ko-KR")]
    [InlineData("", "en", false, "en")]
    [InlineData(null, "zh", true, "zh")]
    [InlineData("auto", "en", false, "en")]
    [InlineData("fr-FR", "en", false, "fr-FR")]
    [InlineData("fr-FR", "zh", true, "fr-FR")]
    [InlineData("Off", "ko-KR", false, "en")]
    [InlineData("Off", "zh-TW", true, "zh")]
    public void The_language_setting_follows_the_game_or_picks_a_language(string? choice, string gameCode, bool isGameChinese, string code)
    {
        Assert.Equal(code, LanguageChoice.Code(choice, gameCode, isGameChinese));
    }

    [Fact]
    public void The_language_list_has_each_translated_language_once_after_Auto_and_Off()
    {
        var choices = LanguageChoice.Choices(new[] { "ru-RU", "ko-KR", "", "en", "zh", "zh-CN", "fr-FR", "ko-KR", "zh-TW" });

        Assert.Equal(new[] { "Auto", "Off", "fr-FR", "ko-KR", "ru-RU", "zh-TW" }, choices);
        Assert.Equal("法语", LanguageChoice.ChineseName("fr-FR"));
        Assert.Equal("繁体中文", LanguageChoice.ChineseName("zh-TW"));
        Assert.Equal("自动", LanguageChoice.ChineseName("Auto"));
        Assert.Null(LanguageChoice.ChineseName("xx-YY"));
    }

    [Fact]
    public void A_mods_own_translation_wins_over_the_Toolkits_and_that_over_the_lines_kept_for_older_mods()
    {
        // All machine translations. The worse ones fit better and come first by name, and still lose.
        var older = File("a.json", "ko-KR", ("Storage", "older"), ("Door", "older"), ("Saved {0}", "older {0}")) with { Source = TranslationSource.OlderMods, IsMachine = true, AssemblyName = "ExiledToolkit" };
        var toolkit = File("b.json", "ko-KR", ("Storage", "toolkit"), ("Door", "toolkit")) with { Source = TranslationSource.Toolkit, IsMachine = true, AssemblyName = "ExiledToolkit" };
        var mod = File("c.json", "ko", ("Storage", "mod")) with { Source = TranslationSource.Mod, IsMachine = true, AssemblyName = "FloorPlan" };
        var issues = new List<string>();

        var table = TranslationFile.Table(new[] { older, toolkit, mod }, "ko-KR", issues);

        Assert.Equal("mod", table["Storage"].Text);
        Assert.Equal("toolkit", table["Door"].Text);
        Assert.Equal("older {0}", table["Saved {0}"].Text);
        Assert.Empty(issues);
    }

    [Fact]
    public void Two_mods_that_translate_a_line_differently_are_not_the_players_problem()
    {
        var crafting = File("ko-KR.json", "ko-KR", ("Storage", "crafting")) with { Source = TranslationSource.Mod, AssemblyName = "CraftingHub" };
        var floor = File("ko-KR.json", "ko-KR", ("Storage", "floor")) with { Source = TranslationSource.Mod, AssemblyName = "FloorPlan" };
        var issues = new List<string>();

        // The same one wins whatever order the mods load in.
        Assert.Equal("crafting", TranslationFile.Table(new[] { floor, crafting }, "ko-KR", issues)["Storage"].Text);
        Assert.Equal("crafting", TranslationFile.Table(new[] { crafting, floor }, "ko-KR", issues)["Storage"].Text);
        Assert.Empty(issues);
    }

    [Theory]
    [InlineData("FloorPlan.translations.ko-KR.json", "FloorPlan", "ko-KR.json")]
    [InlineData("ExiledToolkit.translations.pt-BR.json", "ExiledToolkit", "pt-BR.json")]
    [InlineData("FloorPlan.translations.ko-KR.json", "ExiledToolkit", null)]
    [InlineData("ExiledToolkit.older-translations.ko-KR.json", "ExiledToolkit", null)]
    [InlineData("ExiledToolkit.toasts.js", "ExiledToolkit", null)]
    [InlineData("ExiledToolkit.translations.README.md", "ExiledToolkit", null)]
    [InlineData("ExiledToolkit.translations..json", "ExiledToolkit", null)]
    public void Only_json_files_in_a_mods_translations_folder_are_read_from_its_DLL(string resource, string assemblyName, string? fileName)
    {
        Assert.Equal(fileName, TranslationFile.ShippedFileName(resource, assemblyName));
    }

    [Fact]
    public void The_update_of_a_mods_file_has_only_that_mods_lines_and_never_takes_the_name_of_a_players_file()
    {
        var shared = new Phrase("Locked", "\u5df2\u9501\u5b9a");
        var all = new[]
        {
            ("Cooking Hub", "CookingHub.Texts.Locked", shared),
            ("Floor Plan", "FloorPlan.Texts.Door", new Phrase("Door", "\u95e8")),
            ("Floor Plan", "FloorPlan.Texts.Locked", shared),
        };
        var file = File("ko-KR.json", "ko-KR", ("Door", "mun")) with { Source = TranslationSource.Mod, AssemblyName = "FloorPlan" };

        Assert.Equal(new[] { "FloorPlan.Texts.Door", "FloorPlan.Texts.Locked" }, TranslationFile.LinesOf("FloorPlan", all).Select(line => line.Key));
        Assert.Equal("_update_from_FloorPlan_ko-KR.json", file.UpdateName);
        Assert.Equal("_update_ko-KR.json", (file with { Source = TranslationSource.Player }).UpdateName);
    }

    [Fact]
    public void Every_Toolkit_line_has_a_translation_in_every_language_the_Toolkit_comes_in()
    {
        var textsClasses = typeof(ToolkitTexts).Assembly.GetTypes()
            .Where(type => type.IsAbstract && type.IsSealed && !type.IsNested && type.Name.EndsWith("Texts", StringComparison.Ordinal) && type.Namespace != typeof(TranslationTests).Namespace)
            .ToArray();

        Assert.Contains(typeof(EditorTexts), textsClasses);
        AssertNone(TranslationCheck.Problems(typeof(TranslationTests).Assembly, "ExiledToolkit", textsClasses));
    }

    [Fact]
    public void The_lines_kept_for_older_mods_read_clean()
    {
        var files = TranslationFile.In(typeof(TranslationTests).Assembly, "ExiledToolkit", TranslationSource.OlderMods, TranslationFile.OlderModsFolder);

        Assert.NotEmpty(files);
        AssertNone(files.SelectMany(file => file.Issues));
        AssertNone(files.SelectMany(file => file.Entries).Where(entry => entry.Key.StartsWith("ExiledToolkit.", StringComparison.Ordinal)).Select(entry => entry.Key));
    }

    private static class CheckedTexts
    {
        public static readonly Phrase Door = new("Door", "\u95e8");
        public static readonly Counted Traps = new(new Phrase("{0} trap", "{0}\u4e2a\u9677\u9631"), new Phrase("{0} traps", "{0}\u4e2a\u9677\u9631"));
    }

    [Fact]
    public void The_check_a_mod_runs_finds_a_line_without_a_translation_and_a_translation_without_a_line()
    {
        const string json = """
            { "format": 1, "language": "ru-RU", "name": "R", "author": "", "entries": {
              "Mod.CheckedTexts.Door": { "en": "Old door", "text": "dver" },
              "Mod.CheckedTexts.Traps.One": { "en": "{0} trap", "text": "{0} l" },
              "Mod.CheckedTexts.Traps.Many": { "en": "{0} traps", "text": "{0} l", "counts": { "one": "{0} l", "other": "{0} l" } },
              "Other.Texts.Line": { "en": "Line", "text": "l" }
            } }
            """;

        var problems = TranslationCheck.Problems(TranslationFile.Parse("ru-RU.json", json), "Mod", typeof(CheckedTexts)).ToArray();

        Assert.Equal(new[]
        {
            "it does not say who translated it",
            "Mod.CheckedTexts.Traps.Many has no many, few form",
            "Other.Texts.Line is not a line of Mod",
            "Mod.CheckedTexts.Door has no translation: Door",
            "Mod.CheckedTexts.Door is for a line the mod no longer shows: Old door",
        }, problems);
    }

    [Fact]
    public void The_check_a_mod_runs_fails_when_its_DLL_has_no_translations()
    {
        Assert.Single(TranslationCheck.Problems(typeof(TranslationTests).Assembly, "NoSuchMod", typeof(CheckedTexts)));
    }

    private static void AssertNone(IEnumerable<string> problems) => Assert.True(!problems.Any(), string.Join("\n", problems));

    private static TranslationFile File(string name, string language, params (string En, string Text)[] lines) =>
        new(name, language, "", "", lines.Select((line, i) => new TranslationEntry("k" + i, line.En, "", line.Text, null, "")).ToArray(), Array.Empty<string>());

    private static string Embedded(string name)
    {
        using var stream = typeof(TranslationTests).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded in the tests");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}

/// <summary>
/// Mods write a config description as English lines then Chinese lines. Mod Manager and a translation file must split
/// it the same way, or the translation can't find the line.
/// </summary>
public sealed class BilingualTests
{
    [Fact]
    public void English_lines_and_Chinese_lines_split_apart()
    {
        var text = Bilingual.Split("  Shows the clock.\nDefault: on.\r\n显示时钟。\n默认：开启。 ");

        Assert.Equal("Shows the clock.\nDefault: on.", text.En);
        Assert.Equal("显示时钟。\n默认：开启。", text.Zh);
    }

    [Fact]
    public void Text_in_one_language_gives_it_for_both()
    {
        Assert.Equal(new Phrase("Only English", "Only English"), Bilingual.Split("Only English"));
        Assert.Equal(new Phrase("只有中文", "只有中文"), Bilingual.Split("只有中文"));
        Assert.Equal(new Phrase("", ""), Bilingual.Split(null));
    }
}

/// <summary>
/// One shared check every mod runs over its Texts classes, so a half left out, a missing slot or two meanings for one
/// English is caught by the tests, before a player sees it.
/// </summary>
public sealed class TextsCheckTests
{
    private static class GoodTexts
    {
        public static readonly Phrase Saved = new("Saved {0}", "已保存{0}");
        public static readonly Counted Traps = new(new Phrase("{0} trap", "{0}个陷阱"), new Phrase("{0} traps", "{0}个陷阱"));
        public static readonly IReadOnlyList<(string Id, Phrase Name)> Tabs = new[] { ("farm", new Phrase("Farm", "农场")) };
        public static readonly IReadOnlyList<Counted> Counts = new[] { new Counted(new Phrase("{0} day", "{0}天"), new Phrase("{0} days", "{0}天")) };

        public static class Menu
        {
            public static readonly Phrase Open = new("Open", "打开");
        }
    }

    private static class BadTexts
    {
        public static readonly Phrase NoChinese = new("Saved", "");
        public static readonly Phrase EnglishInChinese = new("Close the door", "Close the door");
        public static readonly Phrase SlotLost = new("Saved {0}", "已保存");
        public static readonly Phrase TagLost = new("<b>Saved</b>", "已保存");
        public static readonly Phrase ChineseInEnglish = new("Saved 保存", "已保存");
        public static readonly Phrase Twice = new("Open", "打开");
        public static readonly Phrase TwiceOther = new("Open", "开启");
    }

    [Fact]
    public void Every_phrase_in_a_texts_class_is_found_under_a_key_a_translator_can_read()
    {
        var keys = TextsCheck.Collect(typeof(GoodTexts)).Select(found => found.Key).ToArray();

        Assert.Equal(new[] { "GoodTexts.Saved", "GoodTexts.Traps.One", "GoodTexts.Traps.Many", "GoodTexts.Tabs.farm", "GoodTexts.Counts.{0} days.One", "GoodTexts.Counts.{0} days.Many", "GoodTexts.Menu.Open" }, keys);
        Assert.Empty(TextsCheck.Problems(typeof(GoodTexts)));
    }

    [Fact]
    public void Each_kind_of_mistake_is_named()
    {
        var problems = TextsCheck.Problems(typeof(BadTexts));

        Assert.Contains(problems, p => p.StartsWith("BadTexts.NoChinese:") && p.Contains("Chinese is empty"));
        Assert.Contains(problems, p => p.StartsWith("BadTexts.EnglishInChinese:") && p.Contains("no Chinese"));
        Assert.Contains(problems, p => p.StartsWith("BadTexts.SlotLost:") && p.Contains("slots"));
        Assert.Contains(problems, p => p.StartsWith("BadTexts.TagLost:") && p.Contains("tags"));
        Assert.Contains(problems, p => p.StartsWith("BadTexts.ChineseInEnglish:") && p.Contains("English has Chinese"));
        Assert.Contains(problems, p => p.StartsWith("BadTexts.TwiceOther:") && p.Contains("BadTexts.Twice"));
        Assert.Equal(6, problems.Count);
    }

    // The game's Chinese name for XO Cognac is XO. Only English words left in the Chinese are a mistake.
    [Fact]
    public void A_chinese_name_in_capitals_passes()
    {
        Assert.Empty(TextsCheck.Problems(new[] { ("Drinks.Xo", new Phrase("XO Cognac", "XO")) }));
        Assert.Contains(TextsCheck.Problems(new[] { ("Drinks.Xo", new Phrase("XO Cognac", "XO Cognac")) }), p => p.Contains("no Chinese"));
    }

    [Fact]
    public void A_site_name_passes_on_its_own_but_not_with_english_around_it()
    {
        Assert.Empty(TextsCheck.Problems(new[] { ("Links.Site", new Phrase("GitHub", "GitHub")) }));
        Assert.Contains(TextsCheck.Problems(new[] { ("Links.Site", new Phrase("Open GitHub", "Open GitHub")) }), p => p.Contains("no Chinese"));
    }

    // The reward editor writes "1 hour" or "2 hours" from {0|hour}. Chinese has no plural, so it has a plain {0} there.
    [Fact]
    public void The_reward_editors_count_slot_matches_a_plain_slot_in_chinese()
    {
        Assert.Empty(TextsCheck.Problems(new[] { ("Tab.Rest", new Phrase("Gives you {0|hour} of rest.", "让你多休息{0}小时。")) }));
        Assert.Contains(TextsCheck.Problems(new[] { ("Tab.Rest", new Phrase("Gives you {0|hour} of rest.", "让你多休息{1}小时。")) }), p => p.Contains("slots"));
    }

    [Fact]
    public void The_toolkits_own_words_pass_the_check() =>
        Assert.Empty(TextsCheck.Problems(typeof(ToolkitTexts), typeof(JoinTexts)));
}
