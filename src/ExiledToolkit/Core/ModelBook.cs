using System;
using System.Collections.Generic;

namespace ExiledToolkit.Core;

/// <summary>
/// The furniture models mods hand over, so they can be built while a map loads instead of when a piece is placed.
/// Each model is built once per launch, in the order the mods added them. A model that fails is logged, stays failed
/// for the launch and never stops the others. A model whose template is gone is built again at the next load, or when
/// it is next asked for. Main thread only.
/// </summary>
internal sealed class ModelBook<T> where T : class
{
    private readonly List<ModelEntry<T>> _models = new();
    private readonly Func<T, bool> _isAlive;
    private readonly Func<double> _seconds;
    private readonly Action<string> _log;

    /// <param name="isAlive">False for a template the game has destroyed or collected.</param>
    /// <param name="seconds">A clock in seconds, for the times in the log.</param>
    public ModelBook(Func<T, bool> isAlive, Func<double> seconds, Action<string> log)
    {
        _isAlive = isAlive ?? throw new ArgumentNullException(nameof(isAlive));
        _seconds = seconds ?? throw new ArgumentNullException(nameof(seconds));
        _log = log ?? throw new ArgumentNullException(nameof(log));
    }

    /// <param name="build">Builds the template and returns it, or returns the one it built before. Null when it can't.</param>
    public ModelEntry<T> Add(string mod, string name, Func<T?> build)
    {
        var model = new ModelEntry<T>(mod ?? throw new ArgumentNullException(nameof(mod)), name ?? throw new ArgumentNullException(nameof(name)), build ?? throw new ArgumentNullException(nameof(build)));

        _models.Add(model);

        return model;
    }

    /// <summary>
    /// For the loading screen: builds every model that isn't built yet and hasn't failed, then logs the total. Given
    /// <paramref name="isWanted"/>, it builds only the ones that asks for.
    /// </summary>
    public void BuildAll(Func<ModelEntry<T>, bool>? isWanted = null)
    {
        var start = _seconds();
        var built = 0;
        var failed = 0;

        foreach (var model in _models)
        {
            if (IsBuilt(model) || model.HasFailed || isWanted?.Invoke(model) == false) continue;

            if (Build(model, "while loading")) built++;
            else failed++;
        }

        if (built + failed == 0) return;

        _log($"furniture models built while loading: {built} in {MillisecondsSince(start)} ms{(failed > 0 ? $", {failed} could not be built" : "")}");
    }

    /// <summary>
    /// The model's template. One that isn't built yet is built now, and the log says how long the game stood still for it.
    /// Null when it can't be built.
    /// </summary>
    public T? Get(ModelEntry<T> model)
    {
        if (IsBuilt(model)) return model.Template;

        if (model.HasFailed) return null;

        return Build(model, "outside loading, so the game stood still that long") ? model.Template : null;
    }

    private bool IsBuilt(ModelEntry<T> model) => model.Template is { } template && _isAlive(template);

    private bool Build(ModelEntry<T> model, string when)
    {
        var start = _seconds();

        try
        {
            var template = model.Build();

            if (template != null && _isAlive(template))
            {
                model.Template = template;
                _log($"built the {model.Mod} model {model.Name} in {MillisecondsSince(start)} ms {when}");

                return true;
            }

            _log($"the {model.Mod} model {model.Name} was not built ({MillisecondsSince(start)} ms)");
        }
        catch (Exception ex)
        {
            _log($"could not build the {model.Mod} model {model.Name} ({MillisecondsSince(start)} ms): {ex}");
        }

        model.HasFailed = true;

        return false;
    }

    private long MillisecondsSince(double start) => (long)Math.Round((_seconds() - start) * 1000);
}

/// <summary>One model in a <see cref="ModelBook{T}"/>.</summary>
internal sealed class ModelEntry<T> where T : class
{
    public ModelEntry(string mod, string name, Func<T?> build)
    {
        Mod = mod;
        Name = name;
        Build = build;
    }

    public string Mod { get; }

    public string Name { get; }

    public Func<T?> Build { get; }

    public T? Template { get; set; }

    /// <summary>Set once a build threw or gave nothing: the model is not tried again this launch.</summary>
    public bool HasFailed { get; set; }
}
