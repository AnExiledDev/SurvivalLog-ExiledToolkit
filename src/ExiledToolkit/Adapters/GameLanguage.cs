using System;
using ExiledToolkit.Adapters;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using Il2CppInterop.Runtime;

namespace ExiledToolkit.Game;

/// <summary>
/// Asks the game which language it is showing, only once the game has made its settings. Anything that goes wrong reads
/// as English. Asked on every read and every page call, so the settings wrapper is kept while the game keeps the same
/// settings object. Each call also notices when the game switches language, by the address of the text table it shows,
/// and then switches <see cref="Translation"/> to match, unless the Toolkit's Language setting picks a language. Main
/// thread only. Toolkit 0.19.0 and newer (Mod Manager used it before); translations from 0.33.0.
/// </summary>
public static class GameLanguage
{
    private static IntPtr _settingsPointer;
    private static SettingManager? _settings;
    private static IntPtr _shownTable = new(-1);
    private static bool _isReloadDue;

    /// <summary>Whether the game shows Chinese, Simplified or (from a translation pack) Traditional.</summary>
    public static bool IsChinese()
    {
        Refresh();

        try
        {
            return Settings()?.IsChinese() == true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>The game's language setting, for keeping names read from its tables only while it stays the same; empty when unknown.</summary>
    public static string Key()
    {
        Refresh();

        try
        {
            return Settings()?.GetLanguageKey() ?? "";
        }
        catch (Exception)
        {
            return "";
        }
    }

    /// <summary>
    /// The language the game shows: "en", "zh", or the code of the translation pack in use, such as "ko-KR". Toolkit
    /// 0.33.0 and newer.
    /// </summary>
    public static string Code()
    {
        Refresh();

        return Translation.Code;
    }

    /// <summary>
    /// Whether the translation pack in use falls back to English for lines it lacks; Simplified Chinese when false.
    /// True when no pack is in use. Toolkit 0.33.0 and newer.
    /// </summary>
    public static bool PackFallsBackToEnglish { get; private set; } = true;

    /// <summary>The Toolkit's Language setting, such as Auto or fr-FR (see <see cref="LanguageChoice"/>). Toolkit 0.43.0 and newer.</summary>
    public static string Choice { get; private set; } = LanguageChoice.Auto;

    /// <summary>
    /// Takes a new Language setting. The mods switch at the next language question, or right away once they have shown
    /// a language before, so an open page shows the change.
    /// </summary>
    internal static void Choose(string choice)
    {
        Choice = choice;
        _shownTable = new IntPtr(-1);

        if (Translation.Version > 0) Refresh();
    }

    /// <summary>Reads the translation again after the mods have loaded, since theirs come with them. Pages already open show it.</summary>
    internal static void Reload()
    {
        if (Translation.Version == 0) return;

        _isReloadDue = true;
        _shownTable = new IntPtr(-1);
        Refresh();
    }

    /// <summary>
    /// Switches <see cref="Translation"/> when the game shows a different text table than last time. The check is a
    /// few memory reads, so it runs on every language question instead of on a timer.
    /// </summary>
    public static void Refresh()
    {
        var shown = ShownTable();

        if (shown == _shownTable) return;

        _shownTable = shown;
        Switch();
    }

    private static void Switch()
    {
        try
        {
            var (gameCode, fallsBackToEnglish) = ReadCode();
            var code = LanguageChoice.Code(Choice, gameCode, Settings()?.IsChinese() == true);

            PackFallsBackToEnglish = fallsBackToEnglish;

            if (code != Translation.Code || Translation.Version == 0 || _isReloadDue) Translation.Use(code, TranslationFiles.TableFor(code));

            _isReloadDue = false;
        }
        catch (Exception e)
        {
            TranslationFiles.Log?.Invoke($"could not read the game's language, so mods show English or Chinese: {e.Message}");
        }
    }

    private static (string Code, bool FallsBackToEnglish) ReadCode()
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var cache = config?.customCache;

        if (cache != null && cache.LanguageType == LanguageType.Community && config!.ActiveCommunityPack is { } pack && !string.IsNullOrEmpty(pack.Code))
        {
            return (pack.Code, pack.BaseLanguage == LanguageType.English);
        }

        return (Settings()?.IsChinese() == true ? "zh" : "en", true);
    }

    /// <summary>The address of the text table the game shows (customCache.LanguageMap), or zero before it has one.</summary>
    private static unsafe IntPtr ShownTable()
    {
        var config = GameSingleton.Pointer<ConfigManager>();

        if (config == IntPtr.Zero || Offsets.Cache < 0 || Offsets.Table < 0) return IntPtr.Zero;

        var cache = *(IntPtr*)(config + Offsets.Cache);

        return cache == IntPtr.Zero ? IntPtr.Zero : *(IntPtr*)(cache + Offsets.Table);
    }

    private static SettingManager? Settings()
    {
        var pointer = GameSingleton.Pointer<SettingManager>();

        if (pointer == IntPtr.Zero) return null;

        if (pointer != _settingsPointer || _settings == null)
        {
            _settings = GameSingleton.Existing<SettingManager>();
            _settingsPointer = pointer;
        }

        return _settings;
    }

    /// <summary>Field offsets, looked up by name once, at the first read. -1 when the game no longer has the field.</summary>
    private static class Offsets
    {
        public static readonly int Cache;
        public static readonly int Table;

        static Offsets()
        {
            try
            {
                Cache = RawDictionary.FieldOffset(Il2CppClassPointerStore<ConfigManager>.NativeClassPtr, "<customCache>k__BackingField");
                Table = RawDictionary.FieldOffset(Il2CppClassPointerStore<CustomCache>.NativeClassPtr, "<LanguageMap>k__BackingField");
            }
            catch (Exception)
            {
                Cache = Table = -1;
            }

            if (Cache < 0 || Table < 0) TranslationFiles.Log?.Invoke("could not find the game's text table, so a translation only applies after a restart");
        }
    }
}
