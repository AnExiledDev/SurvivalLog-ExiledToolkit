using System;
using System.Text;

namespace ExiledToolkit.Core;

// text-rules: the Chinese here is config descriptions and the names Mod Manager shows for each choice.

/// <summary>
/// How the HUD's tool column is drawn (Interface &gt; HudButtonStyle, HudIconColours, HudButtonExtras): the settings'
/// choices, their descriptions and Mod Manager tags, and the call that hands them to dock.js.
/// </summary>
internal static class HudStyle
{
    public const string Lamplight = "Lamplight";
    public const string FieldKit = "FieldKit";
    public const string Signal = "Signal";
    public const string Classic = "Classic";
    public const string Journal = "Journal";
    public const string ScrapMetal = "ScrapMetal";
    public const string NightRadio = "NightRadio";
    public const string ColdSnap = "ColdSnap";
    public static readonly string[] Styles = { Lamplight, FieldKit, Signal, Journal, ScrapMetal, NightRadio, ColdSnap, Classic };
    public const string DefaultStyle = Lamplight;

    public const string PerTool = "PerTool";
    public const string One = "One";
    public static readonly string[] IconColourChoices = { PerTool, One };
    public const string DefaultIconColours = PerTool;

    public const bool DefaultExtras = true;
    public const bool DefaultThemeWindows = false;

    public const string StyleDescription =
        "How the tool buttons on the left of the HUD look, including the buttons mods add there and the game's phone and bag buttons. " +
        "Lamplight: dark brown buttons with each tool's icon in its own colour. " +
        "FieldKit: olive canvas buttons with stitching that press down like keys. " +
        "Signal: dark buttons with each tool's icon lit up in its own colour. " +
        "Journal: cream paper buttons with ink icons and red marks. " +
        "ScrapMetal: steel plates with a rivet and worn orange paint. " +
        "NightRadio: square black buttons with everything in radio green. " +
        "ColdSnap: round slate buttons with ice blue edges. " +
        "Classic: the game's normal grey buttons and icons. Turn on ThemeWindows to give the mods' windows the same look. Changes show right away. Default: Lamplight.\n" +
        "HUD 左侧工具按钮的样式，包括模组加在那里的按钮，以及游戏的手机和背包按钮。" +
        "灯火：深棕色按钮，每个工具的图标各有颜色。" +
        "野外装备：带缝线的橄榄色帆布按钮，按下时像键盘按键一样下沉。" +
        "信号灯：深色按钮，每个工具的图标以各自的颜色发光。" +
        "日记本：米色纸质按钮，墨色图标，红色标记。" +
        "废铁：带铆钉的钢板按钮，配磨损的橙色油漆。" +
        "夜间电台：方形黑色按钮，全部使用电台绿色。" +
        "寒潮：圆角石板色按钮，冰蓝色边框。" +
        "经典：游戏默认的灰色按钮和图标。开启 ThemeWindows 可让模组窗口使用同样的外观。改动会立即生效。默认「灯火」。";

    public const string IconColoursDescription =
        "The colour of the icons on the tool buttons. " +
        "PerTool: each tool's icon has its own colour, so you can find a tool by its colour. " +
        "One: every icon has the same colour, amber in Lamplight, bone white in FieldKit and the main colour of the other styles. " +
        "Signal always gives each tool its own colour, NightRadio is always green, and Classic always shows the game's normal icons. Changes show right away. Default: PerTool.\n" +
        "工具按钮上图标的颜色。" +
        "按工具区分：每个工具的图标各有颜色，可以凭颜色找到工具。" +
        "统一颜色：所有图标颜色相同，「灯火」中为琥珀色，「野外装备」中为骨白色，其他样式中为该样式的主色。" +
        "「信号灯」始终按工具区分颜色，「夜间电台」始终为绿色，「经典」始终显示游戏默认的图标。改动会立即生效。默认「按工具区分」。";

    public const string ExtrasDescription =
        "Gives Lamplight and Signal the extra details of the FieldKit style: buttons that press down like keys, a moving striped bar on a button with something new, stamped number badges and tooltips that look like paper tags. " +
        "FieldKit always has them and the other styles never do. Changes show right away. Default: on.\n" +
        "为「灯火」和「信号灯」加上「野外装备」样式的细节：按下时像键盘按键一样下沉的按钮、有新内容的按钮底部会动的条纹、盖章样式的数字角标，以及纸签样式的提示。" +
        "「野外装备」始终带有这些细节，其他样式从不带有。改动会立即生效。默认开启。";

    public const string ThemeWindowsDescription =
        "Draws the mods' windows, panels and pop-up messages in the colours of the style picked in HudButtonStyle, so everything matches the buttons. " +
        "Off, or with Classic picked, every mod keeps its own colours. The game's windows are not changed. Changes show right away. Default: off.\n" +
        "用「HudButtonStyle」所选样式的颜色绘制模组的窗口、面板和弹出消息，使其与按钮一致。" +
        "关闭时，或选择「经典」时，每个模组保持自己的颜色。游戏的窗口不会改变。改动会立即生效。默认关闭。";

    public static readonly object[] IconColourTags =
    {
        "ModManager.ChoiceZh=PerTool=按工具区分",
        "ModManager.ChoiceZh=One=统一颜色",
    };

    public static object[] StyleTags()
    {
        return new object[]
        {
            "ModManager.ChoiceZh=Lamplight=灯火",
            "ModManager.ChoiceZh=FieldKit=野外装备",
            "ModManager.ChoiceZh=Signal=信号灯",
            "ModManager.ChoiceZh=Journal=日记本",
            "ModManager.ChoiceZh=ScrapMetal=废铁",
            "ModManager.ChoiceZh=NightRadio=夜间电台",
            "ModManager.ChoiceZh=ColdSnap=寒潮",
            "ModManager.ChoiceZh=Classic=经典",
            "ModManager.ChoicePreview=Lamplight=" + Preview(Lamplight),
            "ModManager.ChoicePreview=FieldKit=" + Preview(FieldKit),
            "ModManager.ChoicePreview=Signal=" + Preview(Signal),
            "ModManager.ChoicePreview=Journal=" + Preview(Journal),
            "ModManager.ChoicePreview=ScrapMetal=" + Preview(ScrapMetal),
            "ModManager.ChoicePreview=NightRadio=" + Preview(NightRadio),
            "ModManager.ChoicePreview=ColdSnap=" + Preview(ColdSnap),
            "ModManager.ChoicePreview=Classic=" + Preview(Classic),
        };
    }

    /// <summary>A saved value as one of the styles; anything else is the default.</summary>
    public static string KnownStyle(string value) => Known(value, Styles, DefaultStyle);

    public static string KnownIconColours(string value) => Known(value, IconColourChoices, DefaultIconColours);

    private static string Known(string value, string[] choices, string fallback)
    {
        foreach (var choice in choices)
        {
            if (string.Equals(choice, value?.Trim(), StringComparison.OrdinalIgnoreCase)) return choice;
        }

        return fallback;
    }

    /// <summary>Sets the look in the page; does nothing while dock.js is not there, as just after the web view reloads.</summary>
    public static string SetScript(string style, string iconColours, bool extras) =>
        "window.__exiledtoolkitdock&&window.__exiledtoolkitdock.look&&window.__exiledtoolkitdock.look('" +
        KnownStyle(style) + "'," + (KnownIconColours(iconColours) == One ? "true" : "false") + "," + (extras ? "true" : "false") + ")";

    /// <summary>Sets the colours of the mods' windows; an empty name gives every mod its own back.</summary>
    public static string WindowsScript(string style, bool themeWindows)
    {
        var known = KnownStyle(style);

        return "window.__exiledtoolkittheme&&window.__exiledtoolkittheme.set('" + (themeWindows && known != Classic ? known : "") + "')";
    }

    // The three preview buttons: the icon in each style (dim and lit layers, the game's icon for Classic) and the
    // tool's colour.
    private static readonly (string Hue, string Now, string[] Layers)[] PreviewTools =
    {
        ("#ee7a3e", "M3 3h18v3H3V3zm2 4h2v10H5V7zm5 0h2v10h-2V7zm5 0h2v10h-2V7zm4 0h2v10h-2V7zM3 18h18v3H3v-3z", new[]
        {
            "bM2 1.8h20v1.9H2zM2 20.1h20v2.1H2zM2.6 3.7h1.6v16.4H2.6zM19.8 3.7h1.6v16.4h-1.6z",
            "fM7 16.2a5 4 0 1 0 10 0a5 4 0 1 0-10 0zM9 11.2a3 3 0 1 0 6 0a3 3 0 1 0-6 0zM9.4 6.6a1.1 3 0 1 0 2.2 0a1.1 3 0 1 0-2.2 0zM12.4 6.6a1.1 3 0 1 0 2.2 0a1.1 3 0 1 0-2.2 0z",
            "bM6.6 3.7h1.1v16.4H6.6zM16.3 3.7h1.1v16.4h-1.1z",
        }),
        ("#f5dc4a", "M13 2L4 14h6l-1 8 9-12h-6z", new[]
        {
            "bM2 12a10 10 0 1 0 20 0a10 10 0 1 0-20 0z",
            "fM13.8 3.4L6.6 13.4h4.8l-1.3 7.2 7.3-10.2h-4.9z",
        }),
        ("#52cdb9", "M4 4h16a1 1 0 0 1 1 1v4H3V5a1 1 0 0 1 1-1zm-1 7h7v2h4v-2h7v8a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1z", new[]
        {
            "bM2.6 11.4h18.8v9a1.2 1.2 0 0 1-1.2 1.2H3.8a1.2 1.2 0 0 1-1.2-1.2zM2.6 10.2V8.2A5 5 0 0 1 7.6 3.2h8.8a5 5 0 0 1 5 5v2z",
            "fM5.8 3.6h2v18H5.8zM16.2 3.6h2v18h-2zM10.2 8.4h3.6v5.4h-3.6z",
        }),
    };

    /// <summary>
    /// Three buttons (traps, power, storage) in a style, for Mod Manager's choice list. Inline styles and svg only: it
    /// is drawn in Mod Manager's page, which has none of the dock's stylesheet.
    /// </summary>
    public static string Preview(string style)
    {
        style = KnownStyle(style);
        var html = new StringBuilder("<div style=\"display:inline-flex;gap:5px;padding:5px;border-radius:5px;background:#2a1f14\">");

        foreach (var (hue, now, layers) in PreviewTools)
        {
            html.Append("<div style=\"width:34px;height:34px;display:flex;align-items:center;justify-content:center;box-sizing:border-box;")
                .Append(Plate(style, hue))
                .Append("\"><svg viewBox=\"0 0 24 24\" width=\"20\" height=\"20\">");

            if (style == Classic)
            {
                html.Append("<path fill=\"#ddd\" d=\"").Append(now).Append("\"/>");
            }
            else
            {
                foreach (var layer in layers)
                {
                    html.Append("<path fill=\"").Append(layer[0] == 'b' ? Dim(style, hue) : Lit(style, hue))
                        .Append("\" d=\"").Append(layer, 1, layer.Length - 1).Append("\"/>");
                }
            }

            html.Append("</svg></div>");
        }

        return html.Append("</div>").ToString();
    }

    private static string Plate(string style, string hue) => style switch
    {
        Lamplight => "border-radius:5px;background:linear-gradient(#34291c,#1c1510);border:1px solid #6b5020",
        FieldKit => "border-radius:3px;background:linear-gradient(#5b5a3c,#3e3d28);border:1px solid #1f1e15;outline:1px dashed #a5a088;outline-offset:-4px",
        Signal => "border-radius:6px;background:linear-gradient(#24201b,#15120e);border:1px solid #2c2925;box-shadow:inset 0 2px 0 " + hue,
        Journal => "border-radius:3px;background:linear-gradient(#f4ecd4,#dccfa6);border:1px solid #a8986a",
        ScrapMetal => "border-radius:2px;background:linear-gradient(#4a5253,#2a3031);border:1px solid #15191a",
        NightRadio => "border-radius:0;background:linear-gradient(#082015,#04120b);border:1px solid #2f8f57",
        ColdSnap => "border-radius:11px;background:linear-gradient(#24394a,#16232e);border:1px solid #4b6d80",
        _ => "border-radius:4px;background:#3c3c3c;border:1px solid #5d5d5d",
    };

    private static string Dim(string style, string hue) => style switch
    {
        Lamplight => Mix(hue, 0.52, "#1c1510"),
        FieldKit => Mix(hue, 0.40, "#8c875c"),
        Journal => Mix(hue, 0.35, "#b5a679"),
        ScrapMetal => Mix(hue, 0.35, "#596264"),
        NightRadio => "#25804a",
        ColdSnap => Mix(hue, 0.35, "#3c6178"),
        _ => Mix(hue, 0.58, "#15120e"),
    };

    private static string Lit(string style, string hue) => style switch
    {
        FieldKit => Mix(hue, 0.62, "#f3ebd1"),
        Journal => Mix(hue, 0.42, "#1d1a11"),
        ScrapMetal => Mix(hue, 0.7, "#eef0ea"),
        NightRadio => "#8dffb0",
        ColdSnap => Mix(hue, 0.55, "#e8f3fa"),
        _ => hue,
    };

    /// <summary>share of a with the rest of b, both "#rrggbb", as dock.js mixes the icon colours.</summary>
    public static string Mix(string a, double share, string b)
    {
        var mixed = new StringBuilder("#");

        for (var i = 1; i < 7; i += 2)
        {
            var x = Convert.ToInt32(a.Substring(i, 2), 16);
            var y = Convert.ToInt32(b.Substring(i, 2), 16);
            mixed.Append(((int)Math.Round(x * share + y * (1 - share), MidpointRounding.AwayFromZero)).ToString("x2"));
        }

        return mixed.ToString();
    }
}
