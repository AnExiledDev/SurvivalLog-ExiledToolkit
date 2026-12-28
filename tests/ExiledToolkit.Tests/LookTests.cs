using Jint;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>
/// look.js, the shared look and drawing helpers mods' page scripts use (window.ExiledLook), exactly as the plugin embeds
/// it, run in Jint on the fake root page (PhoneFake.js with ApiFake.js). The game draws its pages slowly, so most of
/// these check that a refresh leaves alone what did not change.
/// </summary>
public class LookTests
{
    private readonly Engine _engine = new();

    public LookTests()
    {
        _engine.Execute(Resource("ExiledToolkit.Tests.PhoneFake.js"));
        _engine.Execute(Resource("ExiledToolkit.Tests.ApiFake.js"));
        _engine.Execute(Resource("ExiledToolkit.look.js"));
        _engine.Execute("""
            var L = window.ExiledLook;
            var box = document.body.appendChild(document.createElement('div'));
            var made = 0;
            var moves = 0;
            var plainInsert = Element.prototype.insertBefore;
            Element.prototype.insertBefore = function (child, ref) { moves++; return plainInsert.call(this, child, ref); };
            function draw(ids) {
              moves = 0;
              L.list(box, ids, function (id) { return id; }, function (id) { made++; var n = L.el(document, 'i'); n.name = id; return n; }, function (n, id, i) { n.at = i; });
            }
            function shown() { return box.children.map(function (n) { return n.name + n.at; }).join(' '); }
            """);
    }

    private void Run(string statements) => _engine.Execute(statements);

    private string Text(string expression) => _engine.Evaluate($"String({expression})").AsString();

    private int Number(string expression) => (int)_engine.Evaluate($"Number({expression})").AsNumber();

    [Fact]
    public void Dressing_a_page_twice_puts_the_styles_in_once()
    {
        Run("L.dress(document); L.dress(document);");

        Assert.Equal(1, Number("document.head.getElementsByTagName('style').length"));
        Assert.Contains(".ex-win{", Text("document.getElementById('exiled-look').textContent"));
    }

    [Fact]
    public void A_second_copy_of_the_script_keeps_the_first_one()
    {
        Run("var first = window.ExiledLook;");
        _engine.Execute(Resource("ExiledToolkit.look.js"));

        Assert.Equal("true", Text("window.ExiledLook === first"));
    }

    [Fact]
    public void A_list_draws_one_node_per_item_in_order()
    {
        Run("draw(['a', 'b', 'c']);");

        Assert.Equal("a0 b1 c2", Text("shown()"));
    }

    [Fact]
    public void Drawing_the_same_list_again_makes_and_moves_nothing()
    {
        Run("draw(['a', 'b', 'c']); made = 0; draw(['a', 'b', 'c']);");

        Assert.Equal(0, Number("made"));
        Assert.Equal(0, Number("moves"));
        Assert.Equal("a0 b1 c2", Text("shown()"));
    }

    [Fact]
    public void Removing_one_item_leaves_the_others_where_they_are()
    {
        Run("draw(['a', 'b', 'c']); made = 0; draw(['a', 'c']);");

        Assert.Equal("a0 c1", Text("shown()"));
        Assert.Equal(0, Number("made"));
        Assert.Equal(0, Number("moves"));
    }

    [Fact]
    public void Adding_one_item_at_the_front_makes_and_places_only_that_one()
    {
        Run("draw(['a', 'b', 'c']); made = 0; draw(['z', 'a', 'b', 'c']);");

        Assert.Equal("z0 a1 b2 c3", Text("shown()"));
        Assert.Equal(1, Number("made"));
        Assert.Equal(1, Number("moves"));
    }

    [Fact]
    public void Items_that_change_places_keep_their_nodes()
    {
        Run("draw(['a', 'b', 'c']); var a = box.children[0]; made = 0; draw(['c', 'b', 'a']);");

        Assert.Equal("c0 b1 a2", Text("shown()"));
        Assert.Equal(0, Number("made"));
        Assert.Equal("true", Text("box.children[2] === a"));
    }

    [Fact]
    public void Two_items_with_the_same_key_both_show()
    {
        Run("draw(['a', 'a']);");

        Assert.Equal("a0 a1", Text("shown()"));
    }

    [Fact]
    public void An_emptied_list_can_fill_again()
    {
        Run("draw(['a']); draw([]); draw(['b', 'a']);");

        Assert.Equal("b0 a1", Text("shown()"));
    }

    [Fact]
    public void New_items_go_before_the_marker_that_asks_for_more()
    {
        Run("L.grow(box, function () {}); draw(['a']); draw(['a', 'b']);");

        Assert.Equal("a,b,ex-more", Text("box.children.map(function (n) { return n.name || n.className; }).join(',')"));
    }

    [Fact]
    public void A_value_that_did_not_change_is_not_written_again()
    {
        Run("""
            var writes = 0;
            var node = { style: {}, set textContent(v) { writes++; }, set className(v) { writes++; }, set disabled(v) { writes++; } };
            L.text(node, 'Rat'); L.cls(node, 'ex-row'); L.off(node, true);
            """);

        Assert.Equal(3, Number("writes"));

        Run("L.text(node, 'Rat'); L.cls(node, 'ex-row'); L.off(node, true);");

        Assert.Equal(3, Number("writes"));

        Run("L.text(node, 'Mouse');");

        Assert.Equal(4, Number("writes"));
    }

    [Theory]
    [InlineData("0.5", "scaleX(0.5)")]
    [InlineData("7", "scaleX(1)")]
    [InlineData("-1", "scaleX(0)")]
    [InlineData("undefined", "scaleX(0)")]
    public void A_bar_stays_between_empty_and_full(string part, string expected)
    {
        Run($"var track = L.el(document, 'div', 'ex-bar'); track.appendChild(L.el(document, 'i')); L.bar(track, {part});");

        Assert.Equal(expected, Text("track.children[0].style.transform"));
    }

    [Fact]
    public void A_picture_without_a_source_is_hidden_until_it_has_one()
    {
        Run("var pic = L.el(document, 'img'); L.img(pic, null);");

        Assert.Equal("none", Text("pic.style.display"));

        Run("L.img(pic, 'rat.png');");

        Assert.Equal("rat.png", Text("pic.src"));
        Assert.Equal("", Text("pic.style.display"));
    }

    private static string Resource(string name)
    {
        using var stream = typeof(LookTests).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
