using System;
using System.Collections.Generic;

namespace ExiledToolkit.Kit;

/// <summary>The Chinese names of the Language setting's choices, which the Mod Manager shows next to the code.</summary>
internal static class LanguageTexts
{
    public const string TraditionalChinese = "zh-Hant";

    /// <summary>By choice or primary language code. A code not listed here shows as the code.</summary>
    public static readonly IReadOnlyDictionary<string, string> ChineseNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [LanguageChoice.Auto] = "自动",
        [LanguageChoice.Off] = "关闭",
        ["de"] = "德语",
        ["es"] = "西班牙语",
        ["fr"] = "法语",
        ["it"] = "意大利语",
        ["ja"] = "日语",
        ["ko"] = "韩语",
        ["pl"] = "波兰语",
        ["pt"] = "葡萄牙语",
        ["ru"] = "俄语",
        ["tr"] = "土耳其语",
        ["uk"] = "乌克兰语",
        [TraditionalChinese] = "繁体中文",
    };
}
