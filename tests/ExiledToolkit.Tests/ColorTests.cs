using System.Text;
using ExiledToolkit.Core;
using ExiledToolkit.Kit;
using ExiledToolkit.Lights;
using Jint;
using Xunit;

namespace ExiledToolkit.Tests;

internal static class Lamp
{
    public static readonly LightLook Plain = Look(new[] { ("cord", "1f3a24"), ("caps", "55585e") }, new[] { "ffcc88" });

    public static LightLook Look((string Id, string Hex)[] parts, string[] lights, LightPattern pattern = LightPattern.Steady, int speed = 100, int brightness = 100, bool lightsRoom = true) =>
        new(parts.Select(part => KeyValuePair.Create(part.Id, Rgb.Parse(part.Hex)!.Value)), lights.Select(hex => Rgb.Parse(hex)!.Value), pattern, speed, brightness, lightsRoom);

    public static LightLook Lights(LightPattern pattern, params string[] lights) => Look(Array.Empty<(string, string)>(), lights, pattern);
}

public class LightLookTests
{
    [Fact]
    public void A_look_reads_back_from_its_text()
    {
        var look = Lamp.Look(new[] { ("cord", "1f3a24") }, new[] { "ff0000", "00ff00" }, LightPattern.Chase, 150, 60, false);

        Assert.Equal("1-cord.1f3a24-ff0000.00ff00-3-150-60-0", look.Text);
        Assert.Equal(look, LightLook.Parse(look.Text));
    }

    [Fact]
    public void A_piece_with_no_parts_reads_back_too() => Assert.Empty(LightLook.Parse(Lamp.Lights(LightPattern.Fade, "ffffff").Text)!.Parts);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2--ffffff-0-100-100-1")]
    [InlineData("1--ffffff-0-100-100")]
    [InlineData("1-cord-ffffff-0-100-100-1")]
    [InlineData("1-cord.zzzzzz-ffffff-0-100-100-1")]
    [InlineData("1--nope-0-100-100-1")]
    [InlineData("1--ffffff-0-fast-100-1")]
    [InlineData("1--ffffff-0-100-100-1-1")]
    public void Damaged_text_is_no_look(string? text) => Assert.Null(LightLook.Parse(text));

    [Fact]
    public void Numbers_out_of_range_are_brought_back_in()
    {
        var look = LightLook.Parse("1--ffffff-9-9999-1-1")!;

        Assert.Equal((LightPattern.Steady, LightLook.FastestSpeed, LightLook.DimmestBrightness), (look.Pattern, look.Speed, look.Brightness));
    }

    [Fact]
    public void A_look_put_on_another_piece_keeps_that_pieces_parts()
    {
        var other = Lamp.Look(new[] { ("cord", "ff0000"), ("frame", "00ff00") }, new[] { "0000ff" }, LightPattern.Twinkle);
        var on = other.On(Lamp.Plain);

        Assert.Equal(new[] { "cord", "caps" }, on.Parts.Select(part => part.Key));
        Assert.Equal("ff0000", on.Part("cord")!.Value.Hex);
        Assert.Equal("55585e", on.Part("caps")!.Value.Hex);
        Assert.Equal(LightPattern.Twinkle, on.Pattern);
    }

    [Fact]
    public void A_part_id_that_would_break_the_saved_text_is_refused() => Assert.Throws<ArgumentException>(() => Lamp.Look(new[] { ("a-b", "ffffff") }, new[] { "ffffff" }));

    [Theory]
    [InlineData("#FC8", "ffcc88")]
    [InlineData(" 1f3a24 ", "1f3a24")]
    public void A_color_code_reads_in_the_ways_people_type_it(string text, string hex) => Assert.Equal(hex, Rgb.Parse(text)!.Value.Hex);
}

public class LightMotionTests
{
    private static readonly LightSpread Bulbs = new(false);
    private static readonly LightSpread Strip = new(true);

    [Fact]
    public void Bulbs_take_the_colors_in_turn()
    {
        var look = Lamp.Lights(LightPattern.Steady, "ff0000", "00ff00");

        Assert.Equal((1f, 0f, 0f), LightMotion.Color(look, Bulbs, new Bulb(2, 0, 0), 5));
        Assert.Equal((0f, 1f, 0f), LightMotion.Color(look, Bulbs, new Bulb(3, 0, 0), 5));
    }

    [Fact]
    public void A_strip_mixes_two_colors_between_them()
    {
        var (r, g, _) = LightMotion.Color(Lamp.Lights(LightPattern.Steady, "ff0000", "00ff00"), Strip, new Bulb(0, 0.25f, 0), 0);

        Assert.Equal(0.5f, r, 3);
        Assert.Equal(0.5f, g, 3);
    }

    [Fact]
    public void Chase_lights_every_third_bulb_and_moves_on()
    {
        var look = Lamp.Lights(LightPattern.Chase, "ffffff");
        bool[] Lit(float time) => Enumerable.Range(0, 6).Select(i => LightMotion.Level(look, Bulbs, new Bulb(i, 0, i), time) > 0.5f).ToArray();

        Assert.Equal(new[] { true, false, false, true, false, false }, Lit(0));
        Assert.Equal(new[] { false, true, false, false, true, false }, Lit(0.26f));
    }

    [Fact]
    public void Flow_moves_the_colors_and_not_the_brightness()
    {
        var look = Lamp.Lights(LightPattern.Flow, "ff0000", "00ff00");

        Assert.NotEqual(LightMotion.Color(look, Bulbs, new Bulb(0, 0, 0), 0), LightMotion.Color(look, Bulbs, new Bulb(0, 0, 0), 0.7f));
        Assert.Equal(1f, LightMotion.Level(look, Bulbs, new Bulb(0, 0, 0), 0.7f));
    }

    [Fact]
    public void Only_a_look_that_changes_counts_as_moving()
    {
        Assert.False(LightMotion.IsMoving(Lamp.Lights(LightPattern.Steady, "ffffff", "000000")));
        Assert.False(LightMotion.IsMoving(Lamp.Lights(LightPattern.Flow, "ffffff")));
        Assert.True(LightMotion.IsMoving(Lamp.Lights(LightPattern.Flow, "ffffff", "000000")));
        Assert.True(LightMotion.IsMoving(Lamp.Lights(LightPattern.Fade, "ffffff")));
    }

    [Theory]
    [InlineData(LightPattern.Twinkle)]
    [InlineData(LightPattern.Fade)]
    [InlineData(LightPattern.Chase)]
    [InlineData(LightPattern.Flow)]
    public void Every_pattern_stays_in_range_late_in_a_long_game(LightPattern pattern)
    {
        var look = Lamp.Lights(pattern, "ff0000", "00ff00", "0000ff");

        foreach (var spread in new[] { Bulbs, new LightSpread(true, 2) })
        {
            for (var i = 0; i < 300; i++)
            {
                var bulb = new Bulb(i, i / 299f, i);
                var (r, g, b) = LightMotion.Color(look, spread, bulb, 90000 + i * 0.37f);

                Assert.InRange(LightMotion.Level(look, spread, bulb, 90000 + i * 0.37f), 0f, 1.2f);
                Assert.All(new[] { r, g, b }, channel => Assert.InRange(channel, 0f, 1f));
            }
        }
    }
}

public class ColorWireTests
{
    [Fact]
    public void A_change_reads_back()
    {
        var news = new ColorWire.News(-42, Lamp.Plain);

        Assert.Equal(news, ColorWire.Read(ColorWire.Write(news)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("12")]
    [InlineData("12|junk")]
    [InlineData("x|1--ffffff-0-100-100-1")]
    public void Anything_else_is_dropped(string body) => Assert.Null(ColorWire.Read(Encoding.UTF8.GetBytes(body)));
}

public class ColorPageTests
{
    private static readonly ColorPart[] Parts = { new("cord", new Phrase("Cord <b>", "电线")), new("caps", new Phrase("Caps", "灯座")) };

    private readonly Engine _engine = new();

    public ColorPageTests()
    {
        _engine.Execute(Resource("ExiledToolkit.Tests.ColorsFake.js"));
        _engine.Execute(Resource("ExiledToolkit.look.js"));
        _engine.Execute(Resource("ExiledToolkit.colors.js"));
    }

    private static ColorRequest Request(LightLook? look = null, bool hasLights = true) => new(new Phrase("Fairy lights", "串灯"), Parts, look ?? Lamp.Plain, Lamp.Plain, _ => { }) { HasLights = hasLights };

    private void Open(LightLook? look = null, int id = 1, bool isChinese = false, bool hasLights = true)
    {
        _engine.Execute(ColorPage.Global + "." + ColorPage.Open(id, Request(look, hasLights), isChinese));
        Heard();
    }

    private void Do(string script) => _engine.Execute(script);

    private string Text(string expression) => _engine.Evaluate($"String({expression})").AsString();

    private List<ColorCommand> Heard()
    {
        var heard = Enumerable.Range(0, (int)_engine.Evaluate("posted.length").AsNumber()).Select(i => ColorCommand.Parse(Text($"posted[{i}]"))).ToList();

        Do("posted.length = 0");

        return heard;
    }

    /// <summary>The look after the change, sent once the wait between two sends is over.</summary>
    private LightLook Sent()
    {
        Do("fireTimers()");

        return Assert.IsType<ColorCommand.Set>(Assert.Single(Heard())).Look;
    }

    [Fact]
    public void It_says_it_is_ready_once_installed() => Assert.IsType<ColorCommand.Ready>(Assert.Single(Heard()));

    [Fact]
    public void Opening_shows_the_piece_and_changes_nothing()
    {
        Open();
        Do("fireTimers()");

        Assert.Empty(Heard());
        Assert.Contains("Fairy lights", Text("panel().innerHTML"));
        Assert.Contains("Cord &lt;b&gt;", Text("find('.parts').innerHTML"));
        Assert.Contains("#1f3a24", Text("find('.parts').innerHTML"));
        Assert.Contains("#ffcc88", Text("find('.bulbs').innerHTML"));
    }

    [Fact]
    public void A_Chinese_game_gets_Chinese()
    {
        Open(isChinese: true);

        Assert.Contains("电线", Text("find('.parts').innerHTML"));
        Assert.Contains(ColorTexts.Pattern.Pick(true), Text("panel().innerHTML"));
    }

    [Fact]
    public void A_ready_color_goes_on_the_part_that_is_picked_and_no_other()
    {
        Open();
        Do("click('part', 'caps'); click('hex', 'ff4b3e')");

        Assert.Equal(Lamp.Look(new[] { ("cord", "1f3a24"), ("caps", "ff4b3e") }, new[] { "ffcc88" }), Sent());
    }

    [Fact]
    public void Dragging_across_the_square_picks_the_color_under_the_pointer()
    {
        Open();
        Do("click('bulb', '0'); click('hex', 'ff0000'); press('sq', 200, 200); move(300, 250); release()");

        // Full color, half as bright.
        Assert.Equal("800000", Assert.IsType<ColorCommand.Set>(Heard().Last()).Look.Lights[0].Hex);
    }

    [Fact]
    public void Black_keeps_its_hue_so_dragging_back_up_gives_the_same_color()
    {
        Open();
        Do("click('hex', '0000ff'); press('sq', 300, 300); move(300, 200); release()");

        Assert.Equal("0000ff", Assert.IsType<ColorCommand.Set>(Heard().Last()).Look.Part("cord")!.Value.Hex);
    }

    [Fact]
    public void A_drag_sends_one_change_at_a_time_and_always_the_last()
    {
        Open();
        Do("press('speed', 110, 200); for (var x = 110; x <= 300; x++) move(x, 200)");

        Assert.Empty(Heard());

        Do("release()");

        Assert.Equal(LightLook.FastestSpeed, Assert.IsType<ColorCommand.Set>(Assert.Single(Heard())).Look.Speed);
    }

    [Fact]
    public void Lights_can_be_added_up_to_six_and_taken_off_down_to_one()
    {
        Open();
        Do("for (var i = 0; i < 9; i++) click('do', 'add')");
        Assert.Equal(LightLook.MostLights, Sent().Lights.Count);

        Do("for (var i = 0; i < 9; i++) click('do', 'remove')");
        Assert.Single(Sent().Lights);
    }

    [Fact]
    public void Pattern_and_room_light_are_sent()
    {
        Open();
        Do("click('pattern', '3'); click('do', 'room')");

        var look = Sent();

        Assert.Equal((LightPattern.Chase, false), (look.Pattern, look.LightsRoom));
    }

    [Fact]
    public void Undo_puts_back_what_it_opened_with_and_Default_what_the_piece_comes_with()
    {
        var mine = Lamp.Look(new[] { ("cord", "111111"), ("caps", "222222") }, new[] { "333333" }, LightPattern.Fade);

        Open(mine);
        Do("click('hex', 'ffffff'); click('do', 'undo')");
        Assert.Equal(mine, Sent());

        Do("click('do', 'default')");
        Assert.Equal(Lamp.Plain, Sent());
    }

    [Fact]
    public void Copied_colors_paste_on_the_next_piece()
    {
        var mine = Lamp.Look(new[] { ("cord", "111111"), ("caps", "222222") }, new[] { "333333", "444444" }, LightPattern.Fade);

        Open(mine);
        Do("click('do', 'copy')");
        Open(id: 2);
        Heard();
        Do("click('do', 'paste')");

        Assert.Equal(mine, Sent());
    }

    [Theory]
    [InlineData("#FC8", "ffcc88")]
    [InlineData("38b6ff", "38b6ff")]
    public void A_typed_code_is_used(string typed, string hex)
    {
        Open();
        Do($"type('{typed}'); fireTimers()");

        var heard = Heard();

        Assert.Equal(new ColorCommand.Typing(true), heard[0]);
        Assert.Equal(hex, Assert.IsType<ColorCommand.Set>(heard[1]).Look.Part("cord")!.Value.Hex);
    }

    [Fact]
    public void Half_a_code_changes_nothing_and_leaving_the_box_gives_the_keys_back()
    {
        Open();
        Do("type('38b'.slice(0, 2)); fireTimers(); key('Escape')");

        Assert.Equal(new ColorCommand[] { new ColorCommand.Typing(true), new ColorCommand.Typing(false) }, Heard());
        Assert.Equal("#1f3a24", Text("find('.hex').value"));
        Assert.Equal("false", Text("panel() === null"));
    }

    [Fact]
    public void Closing_sends_the_last_change_first_with_the_number_of_its_own_picker()
    {
        Open(id: 7);
        Do("click('hex', 'ffffff'); click('do', 'close')");

        var heard = Heard();

        Assert.Equal(7, Assert.IsType<ColorCommand.Set>(heard[0]).Id);
        Assert.Equal(new ColorCommand.Closed(7), heard[1]);
        Assert.Equal("true", Text("panel() === null"));
    }

    [Fact]
    public void Something_with_no_lights_shows_only_its_parts()
    {
        Open(hasLights: false);

        var html = Text("panel().innerHTML");

        Assert.Contains("class=\"parts\"", html);
        Assert.DoesNotContain("class=\"bulbs\"", html);
        Assert.DoesNotContain("data-pattern", html);
    }

    [Theory]
    [InlineData("slmod|toolkitcolors|set|x|1--ffffff-0-100-100-1")]
    [InlineData("slmod|toolkitcolors|set|1|junk")]
    [InlineData("slmod|toolkitcolors|closed")]
    [InlineData("slmod|other|ready")]
    public void A_message_that_makes_no_sense_does_nothing(string message) => Assert.IsType<ColorCommand.Unknown>(ColorCommand.Parse(message));

    private static string Resource(string name)
    {
        using var stream = typeof(ColorPageTests).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
