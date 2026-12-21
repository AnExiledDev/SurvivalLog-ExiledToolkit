using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Adapters;

/// <summary>
/// Writes the files a translator works from into the Translations folder: _template.json with every line the mods
/// show, and an _update_ copy of each translation file there, and of each one that comes with the Toolkit, with its
/// new, changed and removed lines marked. The lines come from every loaded plugin: the Texts classes of mods built on the Toolkit, every config description written in
/// English and Chinese, and Mod Manager's name, description and hotkey labels.
/// </summary>
internal static class TranslationExport
{
    public const string TemplateName = "_template.json";
    public const string UpdatePrefix = "_update_";

    /// <summary>Starts the update of a translation that comes with the Toolkit, so it never takes the name of a player's file.</summary>
    public const string ShippedUpdatePrefix = UpdatePrefix + "from_toolkit_";

    private const string MetadataPrefix = "ModManager.";

    public static void Write(Action<string> log)
    {
        try
        {
            var phrases = TranslationFile.Unique(Collect());
            var folder = TranslationFiles.Folder;

            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, TemplateName), TranslationFile.Template(phrases), new UTF8Encoding(false));

            foreach (var file in TranslationFiles.Files().Where(file => file.Language.Length > 0))
            {
                var name = (file.Shipped ? ShippedUpdatePrefix : UpdatePrefix) + file.FileName;

                File.WriteAllText(Path.Combine(folder, name), TranslationFile.Update(file, phrases), new UTF8Encoding(false));
            }

            log($"translation template written: {phrases.Count} lines, in {folder}");
        }
        catch (Exception e)
        {
            log($"could not write the translation template: {e.Message}");
        }
    }

    private static IEnumerable<(string Mod, string Key, Phrase Phrase)> Collect()
    {
        var toolkit = typeof(Plugin).Assembly;
        var plugins = IL2CPPChainloader.Instance.Plugins.Values
            .Where(plugin => plugin.Instance is BasePlugin)
            .OrderBy(plugin => plugin.Instance.GetType().Assembly == toolkit ? 0 : 1)
            .ThenBy(plugin => plugin.Metadata.GUID, StringComparer.Ordinal)
            .ToArray();

        foreach (var plugin in plugins)
        {
            var instance = (BasePlugin)plugin.Instance;
            var assembly = instance.GetType().Assembly;
            var mod = assembly.GetName().Name ?? plugin.Metadata.GUID;
            var context = plugin.Metadata.Name;

            if (assembly == toolkit || UsesToolkit(assembly))
            {
                foreach (var (key, phrase) in TextsCheck.Collect(TextsClasses(assembly))) yield return (context, mod + "." + key, phrase);
            }

            foreach (var (key, phrase) in Details(assembly)) yield return (context, mod + "." + key, phrase);

            foreach (var (key, phrase) in Settings(instance.Config)) yield return (context, mod + "." + key, phrase);
        }
    }

    private static bool UsesToolkit(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Any(name => name.Name == typeof(Plugin).Assembly.GetName().Name);

    /// <summary>Static classes whose name ends in "Texts", not counting the ones inside them, which Collect walks.</summary>
    private static Type[] TextsClasses(Assembly assembly)
    {
        Type[] types;

        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            types = e.Types.Where(type => type != null).ToArray()!;
        }

        return types.Where(type => type.IsAbstract && type.IsSealed && !type.IsNested && type.Name.EndsWith("Texts", StringComparison.Ordinal)).OrderBy(type => type.FullName, StringComparer.Ordinal).ToArray();
    }

    /// <summary>The name, description and hotkey labels a mod gives Mod Manager, when they are written in both languages.</summary>
    private static IEnumerable<(string Key, Phrase Phrase)> Details(Assembly assembly)
    {
        foreach (var detail in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (!detail.Key.StartsWith(MetadataPrefix, StringComparison.Ordinal) || string.IsNullOrEmpty(detail.Value)) continue;

            var name = detail.Key.Substring(MetadataPrefix.Length);

            if (name is "Name" or "Description" && Bilingual.Split(detail.Value) is var text && text.En != text.Zh)
            {
                yield return ("about." + name, text);
            }
            else if (name == "Hotkeys")
            {
                foreach (var entry in detail.Value.Split(';'))
                {
                    var equals = entry.IndexOf('=');
                    var label = equals < 0 ? "" : entry.Substring(equals + 1).Trim();

                    if (label.Contains('|') && Bilingual.Split(label.Replace('|', '\n')) is var hotkey && hotkey.En != hotkey.Zh) yield return ("about.Hotkeys." + entry.Substring(0, equals).Trim(), hotkey);
                }
            }
        }
    }

    /// <summary>Each setting's description and the names of its choices, when they are written in both languages.</summary>
    private static IEnumerable<(string Key, Phrase Phrase)> Settings(ConfigFile config)
    {
        foreach (var entry in config.Values.ToArray())
        {
            var key = "config." + entry.Definition.Section + "." + entry.Definition.Key;
            var description = Bilingual.Split(entry.Description?.Description);

            if (description.En != description.Zh) yield return (key, description);

            foreach (var tag in entry.Description?.Tags ?? Array.Empty<object>())
            {
                if (tag is not string text || !text.StartsWith(MetadataPrefix + "ChoiceZh=", StringComparison.Ordinal)) continue;

                var choice = text.Substring(MetadataPrefix.Length + "ChoiceZh=".Length);
                var equals = choice.IndexOf('=');

                if (equals > 0) yield return (key + "." + choice.Substring(0, equals), new Phrase(choice.Substring(0, equals), choice.Substring(equals + 1)));
            }
        }
    }
}
