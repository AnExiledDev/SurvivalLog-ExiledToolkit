using System;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using Il2CppInterop.Runtime.InteropTypes;
using TextTable = Il2CppSystem.Collections.Generic.Dictionary<string, string>;

namespace ExiledToolkit.Game;

/// <summary>
/// The game's text tables, for a mod that adds its own items, furniture or other rows with names and descriptions. The
/// game keeps one table for English, one for Chinese and, while the player uses a translation pack, one it built for
/// that pack. A mod that writes only the first two shows raw keys or the wrong language to pack players. Read them with
/// <see cref="Of"/>, write each line with <see cref="Write(string, Phrase)"/> (or <see cref="Change"/> for a line the
/// game already has), and write again when
/// <see cref="Pointers"/> changes, since the game builds a new pack table when the player picks another pack. Main
/// thread only. Toolkit 0.33.0 and newer.
/// </summary>
public sealed class GameText
{
    private readonly TextTable _english;
    private readonly TextTable _chinese;
    private readonly TextTable? _pack;
    private readonly TextTable? _shown;
    private readonly Il2CppSystem.Collections.Generic.Dictionary<string, string>? _packOwn;
    private readonly bool _packFallsBackToEnglish;

    private GameText(TextTable english, TextTable chinese, TextTable? pack, TextTable? shown, TextTable? packOwn, bool packFallsBackToEnglish)
    {
        _english = english;
        _chinese = chinese;
        _pack = pack;
        _shown = shown;
        _packOwn = packOwn;
        _packFallsBackToEnglish = packFallsBackToEnglish;
    }

    /// <summary>The tables, or null before the game has loaded them. Never throws.</summary>
    public static GameText? Of(ConfigManager? config)
    {
        try
        {
            var cache = config?.customCache;
            var english = cache?.EnglishLanguageMap;
            var chinese = cache?.ChineseLanguageMap;

            if (english == null || chinese == null) return null;

            GameLanguage.Refresh();

            var pack = cache!.CommunityLanguageMap;
            var shown = cache.LanguageMap;

            return new GameText(english, chinese, pack, IsOneOf(shown, english, chinese, pack) ? null : shown, pack != null ? config!.ActiveCommunityPack?.Texts : null, GameLanguage.PackFallsBackToEnglish);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// The addresses of the English, Chinese and pack tables, zero for one the game doesn't have. A mod keeps them and
    /// writes its lines again when they change: the game loaded its text afresh or built a table for another pack.
    /// </summary>
    public (IntPtr English, IntPtr Chinese, IntPtr Pack) Pointers => (_english.Pointer, _chinese.Pointer, _pack?.Pointer ?? IntPtr.Zero);

    /// <summary>
    /// Puts a line in every table: the English and the Chinese as they are, and for the pack in use the player's
    /// translation of the English when there is one, else the language the pack falls back to. A line the pack itself
    /// translates keeps the pack's text.
    /// </summary>
    public void Write(string key, Phrase text)
    {
        _english[key] = text.En;
        _chinese[key] = text.Zh;

        if (_pack != null && _packOwn?.ContainsKey(key) != true) _pack[key] = text.Pick(!_packFallsBackToEnglish);

        if (_shown != null) _shown[key] = text.Pick(GameLanguage.IsChinese());
    }

    /// <summary>The same with the two halves given apart.</summary>
    public void Write(string key, string en, string zh) => Write(key, new Phrase(en, zh));

    /// <summary>
    /// The same for a line made of other lines (<see cref="Phrase.With"/>): the pack's table gets each part translated
    /// on its own, in the order the translation puts them.
    /// </summary>
    public void Write(string key, FilledPhrase text)
    {
        _english[key] = text.En;
        _chinese[key] = text.Zh;

        if (_pack != null && _packOwn?.ContainsKey(key) != true) _pack[key] = text.Pick(!_packFallsBackToEnglish);

        if (_shown != null) _shown[key] = text.Pick(GameLanguage.IsChinese());
    }

    /// <summary>
    /// Changes a line the game already has, such as a quest text a mod adds a sentence to. <paramref name="change"/>
    /// gets the line from one table and <paramref name="part"/> in that table's language, and returns the new line, or
    /// null to leave it. Where the pack translates the line, the part is the player's translation; where it doesn't,
    /// the line shows in the language the pack falls back to, so the part does too. Toolkit 0.33.0 and newer.
    /// </summary>
    public void Change(string key, Phrase part, Func<string, string, string?> change)
    {
        Apply(_english, key, part.En, change);
        Apply(_chinese, key, part.Zh, change);

        if (_pack != null) Apply(_pack, key, _packOwn?.ContainsKey(key) == true ? part.Pick(!_packFallsBackToEnglish) : _packFallsBackToEnglish ? part.En : part.Zh, change);

        if (_shown != null) Apply(_shown, key, part.Pick(GameLanguage.IsChinese()), change);
    }

    private static void Apply(TextTable table, string key, string part, Func<string, string, string?> change)
    {
        if (table.ContainsKey(key) && change(table[key], part) is { } line) table[key] = line;
    }

    private static bool IsOneOf(Il2CppObjectBase? shown, TextTable english, TextTable chinese, TextTable? pack) =>
        shown == null || shown.Pointer == english.Pointer || shown.Pointer == chinese.Pointer || shown.Pointer == pack?.Pointer;
}
