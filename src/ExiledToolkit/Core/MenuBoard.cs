using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Core;

/// <summary>One Mods menu entry as the page draws it, in both of the game's languages. Empty Chinese text falls back to the English.</summary>
internal sealed record MenuItem(string Id, string Label, string ChineseLabel, string Title, string ChineseTitle, string Icon, int Order, string Hotkey = "", bool Stations = false);

/// <summary>A row as sent to the page: the text in the game's current language, and whether its mod wants it shown now.</summary>
internal sealed record MenuRow(string Id, string Label, string Title, string Icon, int Order, bool IsWanted, string Hotkey = "", bool Stations = false);

/// <summary>
/// The Mods menu entries mods registered, and what the page was last sent. The page gets the whole list again only
/// when something it shows changes, and again in full after a reload.
/// </summary>
internal sealed class MenuBoard
{
    /// <summary>Ids travel in "|"-separated page messages, so they keep to a plain set of characters.</summary>
    private static readonly Regex IdPattern = new("^[A-Za-z0-9._-]{1,64}$", RegexOptions.CultureInvariant);

    private readonly Dictionary<string, MenuItem> _items = new(StringComparer.Ordinal);
    private readonly BuiltScript<MenuItem> _built = new();
    private MenuItem[]? _sorted;
    private string? _shownOnPage;

    public static bool IsValidId(string? id) => id is not null && IdPattern.IsMatch(id);

    public IReadOnlyCollection<string> Ids => _items.Keys;

    /// <summary>Adds the item, or replaces the one with its id.</summary>
    public void Put(MenuItem item)
    {
        if (!IsValidId(item.Id)) throw new ArgumentException($"menu id \"{item.Id}\" must be 1 to 64 letters, digits, '.', '_' or '-'", nameof(item));

        _items[item.Id] = item;
        _sorted = null;
    }

    public bool Remove(string id)
    {
        _sorted = null;

        return _items.Remove(id);
    }

    /// <summary>A fresh page shows nothing, so the next look sends everything.</summary>
    public void PageReset() => _shownOnPage = null;

    /// <summary>
    /// The script that brings the page up to date, or null when it already shows this. Every item is still asked whether
    /// it is wanted, but the script is only made again when an answer, an item, the language or the translation changed.
    /// </summary>
    public string? Pending(bool isChinese, Func<string, bool> isWanted)
    {
        var items = _sorted ??= Sorted(_items.Values);
        var script = _built.Get(items, item => isWanted(item.Id), isChinese, (sorted, wanted) => MenuScript.Set(sorted.Select((item, at) => Row(item, isChinese, wanted[at]))));

        return script == _shownOnPage ? null : script;
    }

    /// <summary>The page ran <paramref name="script"/>, which came from <see cref="Pending"/>.</summary>
    public void Shown(string script) => _shownOnPage = script;

    public IReadOnlyList<MenuRow> Rows(bool isChinese, Func<string, bool> isWanted) =>
        Sorted(_items.Values).Select(item => Row(item, isChinese, isWanted(item.Id))).ToList();

    private static MenuItem[] Sorted(IEnumerable<MenuItem> items) =>
        items.OrderBy(item => item.Order).ThenBy(item => item.Id, StringComparer.Ordinal).ToArray();

    private static MenuRow Row(MenuItem item, bool isChinese, bool isWanted) =>
        new(item.Id, Pick(isChinese, item.ChineseLabel, item.Label), Pick(isChinese, item.ChineseTitle, item.Title), item.Icon, item.Order, isWanted, item.Hotkey, item.Stations);

    // Through a phrase, so a translation of the English shows too.
    private static string Pick(bool isChinese, string chinese, string english) => new Phrase(english, chinese.Length > 0 ? chinese : english).Pick(isChinese);
}

/// <summary>
/// The last menu script a board made, with what it was made from: the sorted items, whether each was wanted, the
/// language and the translation. A board asks for its script four times a second, and the script only changes when one
/// of those does. A board that adds or removes an item sorts a new array, which makes the script again.
/// </summary>
internal sealed class BuiltScript<T>
    where T : class
{
    private T[]? _items;
    private bool[] _wanted = Array.Empty<bool>();
    private bool _isChinese;
    private int _translation;
    private string? _script;

    /// <summary>Asks <paramref name="isWanted"/> about every item, in order, then makes the script only if something changed.</summary>
    public string Get(T[] items, Func<T, bool> isWanted, bool isChinese, Func<T[], bool[], string> make)
    {
        if (!ReferenceEquals(items, _items) || isChinese != _isChinese || Translation.Version != _translation)
        {
            _script = null;
            _items = items;
            _isChinese = isChinese;
            _translation = Translation.Version;
        }

        if (_wanted.Length != items.Length)
        {
            _script = null;
            _wanted = new bool[items.Length];
        }

        // The script is dropped the moment an answer changes, so a throwing isWanted cannot leave an old script in place.
        for (var at = 0; at < items.Length; at++)
        {
            var wanted = isWanted(items[at]);

            if (wanted == _wanted[at]) continue;

            _wanted[at] = wanted;
            _script = null;
        }

        return _script ??= make(items, _wanted);
    }
}
