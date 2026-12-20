using System.Linq;

namespace ExiledToolkit.Kit;

/// <summary>
/// Text written as English lines then Chinese lines, the way config descriptions and Mod Manager's mod details are
/// written. Mod Manager splits them the same way, so a translation file can find a description by its English. No game
/// types. Toolkit 0.33.0 and newer.
/// </summary>
public static class Bilingual
{
    /// <summary>
    /// The lines without Chinese as the English and the lines with Chinese as the Chinese, each trimmed and joined by
    /// "\n". Text in one language gives it for both.
    /// </summary>
    public static Phrase Split(string? text)
    {
        var lines = (text ?? "").Replace("\r", "").Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
        var english = string.Join("\n", lines.Where(line => !HasChinese(line)));
        var chinese = string.Join("\n", lines.Where(HasChinese));

        return new Phrase(english.Length > 0 ? english : chinese, chinese.Length > 0 ? chinese : english);
    }

    /// <summary>Whether a line has Chinese in it, counting Chinese punctuation and full-width forms.</summary>
    public static bool HasChinese(string line) => line.Any(c => c is >= '\u4e00' and <= '\u9fff' or >= '\u3400' and <= '\u4dbf' or >= '\u3000' and <= '\u303f' or >= '\uff00' and <= '\uffef');
}
