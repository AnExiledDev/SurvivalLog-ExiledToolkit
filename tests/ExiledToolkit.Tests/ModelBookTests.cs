using ExiledToolkit.Core;
using Xunit;

namespace ExiledToolkit.Tests;

/// <summary>
/// What the furniture mods count on: their models get built while a map loads, once per launch, so placing a piece
/// costs nothing. One broken model never stops the others, and every build shows in the log with its time.
/// </summary>
public class ModelBookTests
{
    private readonly List<string> _log = new();
    private double _now;
    private readonly ModelBook<FakeTemplate> _book;

    public ModelBookTests() => _book = new ModelBook<FakeTemplate>(template => template.IsAlive, () => _now, _log.Add);

    /// <summary>A build in the style of the mods: returns the template it already has, or makes one, taking a while.</summary>
    private sealed class FakeBuild
    {
        private readonly ModelBookTests _test;
        private readonly double _seconds;

        public FakeBuild(ModelBookTests test, double seconds)
        {
            _test = test;
            _seconds = seconds;
        }

        public int Builds { get; private set; }

        public FakeTemplate? Template { get; private set; }

        public FakeTemplate? Build()
        {
            if (Template is { IsAlive: true }) return Template;

            Builds++;
            _test._now += _seconds;
            Template = new FakeTemplate();

            return Template;
        }
    }

    private sealed class FakeTemplate
    {
        public bool IsAlive { get; set; } = true;
    }

    [Fact]
    public void Only_the_models_a_map_needs_are_built_when_it_asks_for_some()
    {
        var sofa = new FakeBuild(this, 1);
        var rug = new FakeBuild(this, 1);
        var wanted = _book.Add("Cozy Cabin", "Log Sofa", sofa.Build);
        _book.Add("Cozy Cabin", "Fur Rug", rug.Build);

        _book.BuildAll(model => model == wanted);

        Assert.Equal(1, sofa.Builds);
        Assert.Equal(0, rug.Builds);
    }

    [Fact]
    public void Every_model_is_built_while_loading_in_the_order_the_mods_added_them()
    {
        var order = new List<string>();
        _book.Add("Cozy Cabin", "Log Sofa", () => { order.Add("Log Sofa"); return new FakeTemplate(); });
        _book.Add("Wind Power", "Small Turbine", () => { order.Add("Small Turbine"); return new FakeTemplate(); });

        _book.BuildAll();

        Assert.Equal(new[] { "Log Sofa", "Small Turbine" }, order);
    }

    [Fact]
    public void A_model_built_while_loading_costs_nothing_when_a_piece_is_placed()
    {
        var sofa = new FakeBuild(this, 0.3);
        var model = _book.Add("Cozy Cabin", "Log Sofa", sofa.Build);

        _book.BuildAll();
        var placed = _book.Get(model);

        Assert.Same(sofa.Template, placed);
        Assert.Equal(1, sofa.Builds);
        Assert.DoesNotContain(_log, line => line.Contains("outside loading"));
    }

    [Fact]
    public void Later_loads_build_nothing_and_log_nothing()
    {
        var sofa = new FakeBuild(this, 0.3);
        _book.Add("Cozy Cabin", "Log Sofa", sofa.Build);
        _book.BuildAll();
        _log.Clear();

        _book.BuildAll();
        _book.BuildAll();

        Assert.Equal(1, sofa.Builds);
        Assert.Empty(_log);
    }

    [Fact]
    public void A_template_the_game_destroyed_is_built_again_at_the_next_load()
    {
        var sofa = new FakeBuild(this, 0.3);
        var model = _book.Add("Cozy Cabin", "Log Sofa", sofa.Build);
        _book.BuildAll();
        var first = sofa.Template!;

        first.IsAlive = false;
        _book.BuildAll();

        Assert.Equal(2, sofa.Builds);
        Assert.NotSame(first, _book.Get(model));
    }

    [Fact]
    public void A_model_that_throws_is_logged_and_the_others_still_get_built()
    {
        var sofa = new FakeBuild(this, 0.3);
        _book.Add("Cozy Cabin", "Fireplace", () => throw new InvalidOperationException("Fireplace_D.jpg could not be read"));
        var model = _book.Add("Cozy Cabin", "Log Sofa", sofa.Build);

        _book.BuildAll();

        Assert.Same(sofa.Template, _book.Get(model));
        Assert.Contains(_log, line => line.StartsWith("could not build the Cozy Cabin model Fireplace", StringComparison.Ordinal) && line.Contains("Fireplace_D.jpg could not be read"));
        Assert.Contains("furniture models built while loading: 1 in 300 ms, 1 could not be built", _log);
    }

    [Fact]
    public void A_failed_model_is_not_tried_again_this_launch()
    {
        var tries = 0;
        var model = _book.Add("Wind Power", "Large Turbine", () => { tries++; return null; });

        _book.BuildAll();
        _book.BuildAll();
        var placed = _book.Get(model);

        Assert.Null(placed);
        Assert.Equal(1, tries);
        Assert.Contains("the Wind Power model Large Turbine was not built (0 ms)", _log);
    }

    [Fact]
    public void A_dead_template_handed_back_counts_as_a_failure()
    {
        var model = _book.Add("Wind Power", "Large Turbine", () => new FakeTemplate { IsAlive = false });

        _book.BuildAll();

        Assert.Null(_book.Get(model));
        Assert.Contains("furniture models built while loading: 0 in 0 ms, 1 could not be built", _log);
    }

    [Fact]
    public void The_log_has_each_model_with_its_time_and_a_total()
    {
        _book.Add("Cozy Cabin", "Log Sofa", new FakeBuild(this, 0.312).Build);
        _book.Add("Wind Power", "Small Turbine", new FakeBuild(this, 0.0504).Build);

        _book.BuildAll();

        Assert.Equal(new[]
        {
            "built the Cozy Cabin model Log Sofa in 312 ms while loading",
            "built the Wind Power model Small Turbine in 50 ms while loading",
            "furniture models built while loading: 2 in 362 ms",
        }, _log);
    }

    [Fact]
    public void Without_a_load_the_model_is_built_on_first_use_and_the_freeze_is_logged()
    {
        var sofa = new FakeBuild(this, 0.25);
        var model = _book.Add("Cozy Cabin", "Log Sofa", sofa.Build);

        var first = _book.Get(model);
        var second = _book.Get(model);

        Assert.NotNull(first);
        Assert.Same(first, second);
        Assert.Equal(1, sofa.Builds);
        Assert.Equal(new[] { "built the Cozy Cabin model Log Sofa in 250 ms outside loading, so the game stood still that long" }, _log);
    }

    [Fact]
    public void A_build_that_throws_on_first_use_gives_null_instead_of_throwing_into_the_game()
    {
        var model = _book.Add("Cozy Cabin", "Fireplace", () => throw new InvalidOperationException("no stock prefab"));

        var placed = _book.Get(model);

        Assert.Null(placed);
        Assert.Contains(_log, line => line.StartsWith("could not build the Cozy Cabin model Fireplace", StringComparison.Ordinal));
    }
}
