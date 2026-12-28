using ExiledToolkit.Core;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using Jint;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>
/// How editor.js draws: a box is kept in named parts and a long list a few rows at a time, and a redraw writes only what
/// changed. The game draws its pages slowly and there can be hundreds of rewards, so these count the writes.
/// </summary>
[Collection(nameof(TranslationTests))]
public sealed class EditorDrawingTests : IDisposable
{
    private readonly Engine _engine = new();

    public EditorDrawingTests()
    {
        Translation.Use("en", null);
        _engine.Execute("var window = this;");

        foreach (var name in new[] { WebPage.Text, WebPage.Editor })
        {
            using var stream = typeof(WebPage).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name);
            using var reader = new StreamReader(stream);

            _engine.Execute(reader.ReadToEnd());
        }

        _engine.Execute("""
            var ed = window.ExiledEditor.make({});
            var writes = 0;
            function Box() {
              this.children = []; this.scrollTop = 0; this.clientHeight = 500; this.fields = []; this.on = {};
              this.ownerDocument = { createElement: function () { return new Box(); } };
            }
            Box.prototype = {
              get firstChild() { return this.children[0] || null; },
              get nextSibling() { var c = this.parent.children; return c[c.indexOf(this) + 1] || null; },
              get scrollHeight() { return this.children.length * 50; },
              get innerHTML() { return this.html; },
              set innerHTML(v) { writes++; this.html = v; this.children = rowsOf(v, this); },
              set outerHTML(v) { writes++; var c = this.parent.children; c[c.indexOf(this)] = rowsOf(v, this.parent)[0]; },
              insertAdjacentHTML: function (at, v) { writes++; this.children = this.children.concat(rowsOf(v, this)); },
              insertBefore: function (el, ref) {
                var c = this.children, at = c.indexOf(el);
                if (at >= 0) c.splice(at, 1);
                c.splice(ref ? c.indexOf(ref) : c.length, 0, el);
                el.parent = this;
              },
              removeChild: function (el) { this.children.splice(this.children.indexOf(el), 1); },
              querySelectorAll: function () { return this.fields; },
              addEventListener: function (type, fn) { this.on[type] = fn; }
            };
            function rowsOf(html, parent) {
              return (html.match(/<p.*?<\/p>/g) || []).map(function (r) {
                var b = new Box(); b.parent = parent; b.row = r; b.className = /class="([^"]*)"/.exec(r)[1]; return b;
              });
            }
            var host = new Box();
            var names = [], picked = -1;
            for (var i = 0; i < 100; i++) names.push('r' + i);
            function row(i) { return '<p class="' + (i === picked ? 'on' : 'row') + '">' + names[i] + '</p>'; }
            function draw(o) { writes = 0; ed.drawPaged(host, names.length, row, o); }
            function scroll(to) { writes = 0; host.scrollTop = to; host.on.scroll({ currentTarget: host }); }
            """);
    }

    public void Dispose() => Translation.Use("en", null);

    private void Run(string script) => _engine.Execute(script);

    private int Number(string expression) => (int)_engine.Evaluate(expression).AsNumber();

    private string Text(string expression) => _engine.Evaluate($"String({expression})").AsString();

    [Fact]
    public void Only_the_part_that_changed_is_written()
    {
        Run("ed.drawParts(host, [{ key: 'a', html: 'one' }, { key: 'b', html: 'two' }]); writes = 0;");
        Run("ed.drawParts(host, [{ key: 'a', html: 'one' }, { key: 'b', html: 'three' }]);");

        Assert.Equal(1, Number("writes"));
        Assert.Equal("one,three", Text("host.children.map(c => c.html)"));
    }

    [Fact]
    public void Parts_come_and_go_in_the_order_they_are_named()
    {
        Run("ed.drawParts(host, [{ key: 'a', html: 'one' }, { key: 'c', html: 'three' }]);");
        Run("ed.drawParts(host, [{ key: 'a', html: 'one' }, { key: 'b', html: 'two' }, { key: 'c', html: 'three' }]);");
        Assert.Equal("one,two,three", Text("host.children.map(c => c.html)"));

        Run("ed.drawParts(host, [{ key: 'c', html: 'three' }, { key: 'a', html: '' }, { key: 'b', html: 'two' }]);");
        Assert.Equal("three,two", Text("host.children.map(c => c.html)"));
    }

    [Fact]
    public void A_number_that_was_typed_but_not_taken_goes_back()
    {
        Run("ed.drawParts(host, [{ key: 'a', html: 'one' }]);");
        Run("var field = { type: 'text', tagName: 'INPUT', value: '999', defaultValue: '5' }; host.children[0].fields = [field];");
        Run("ed.drawParts(host, [{ key: 'a', html: 'one' }]);");

        Assert.Equal("5", Text("field.value"));
    }

    [Fact]
    public void A_long_list_starts_with_its_first_rows_and_adds_more_near_the_end()
    {
        Run("draw();");
        Assert.Equal(40, Number("host.children.length"));

        Run("scroll(100);");
        Assert.Equal(40, Number("host.children.length"));

        Run("scroll(1400);");
        Assert.Equal(80, Number("host.children.length"));

        Run("scroll(3400);");
        Assert.Equal(100, Number("host.children.length"));
        Assert.Equal("r99", Text("/>(.*?)</.exec(host.children[99].row)[1]"));
    }

    [Fact]
    public void A_redraw_keeps_the_rows_and_the_place_and_a_new_list_starts_at_the_top()
    {
        Run("draw(); scroll(1400); draw();");
        Assert.Equal(0, Number("writes"));
        Assert.Equal(80, Number("host.children.length"));
        Assert.Equal(1400, Number("host.scrollTop"));

        Run("draw({ isNew: true });");
        Assert.Equal(40, Number("host.children.length"));
        Assert.Equal(0, Number("host.scrollTop"));
    }

    [Fact]
    public void Picking_a_row_changes_its_class_and_writes_no_html()
    {
        Run("draw(); picked = 3; draw();");

        Assert.Equal(0, Number("writes"));
        Assert.Equal("on", Text("host.children[3].className"));
    }

    [Fact]
    public void A_row_with_new_text_is_the_only_one_written()
    {
        Run("draw(); names[5] = 'other'; draw();");

        Assert.Equal(1, Number("writes"));
        Assert.Contains("other", Text("host.children[5].row"));
        Assert.Contains("r6", Text("host.children[6].row"));
    }

    [Fact]
    public void A_list_can_be_drawn_down_to_the_picked_row()
    {
        Run("draw({ isNew: true, upTo: 70 });");

        Assert.Equal(71, Number("host.children.length"));
    }
}
