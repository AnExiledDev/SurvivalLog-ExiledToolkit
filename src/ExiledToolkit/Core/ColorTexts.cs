using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Core;

/// <summary>The words of the color picker and the Colors button. A mod brings the names of its own parts.</summary>
internal static class ColorTexts
{
    public static readonly Phrase Button = new("Colors", "颜色");
    public static readonly Phrase ButtonTip = new("Change its colors", "更改颜色");
    public static readonly Phrase Doing = new("Changing colors", "正在更改颜色");
    public static readonly Phrase Close = new("Close", "关闭");
    public static readonly Phrase Parts = new("Parts", "部件");
    public static readonly Phrase Lights = new("Lights", "灯光");
    public static readonly Phrase Light = new("Light {0}", "灯光 {0}");
    public static readonly Phrase Add = new("Add a color", "添加颜色");
    public static readonly Phrase Remove = new("Remove this color", "移除此颜色");
    public static readonly Phrase Hex = new("Color code", "颜色代码");
    public static readonly Phrase Sets = new("Color sets", "配色");
    public static readonly Phrase Pattern = new("Pattern", "灯光模式");
    public static readonly Phrase Steady = new("Steady", "常亮");
    public static readonly Phrase Twinkle = new("Twinkle", "闪烁");
    public static readonly Phrase Fade = new("Fade", "呼吸");
    public static readonly Phrase Chase = new("Chase", "追逐");
    public static readonly Phrase Flow = new("Flow", "流动");
    public static readonly Phrase Speed = new("Speed", "速度");
    public static readonly Phrase Brightness = new("Brightness", "亮度");
    public static readonly Phrase Room = new("Light up the room", "照亮房间");
    public static readonly Phrase Copy = new("Copy", "复制");
    public static readonly Phrase Copied = new("Copied", "已复制");
    public static readonly Phrase Paste = new("Paste", "粘贴");
    public static readonly Phrase Undo = new("Undo", "撤销");
    public static readonly Phrase Default = new("Default", "默认");

    public static IReadOnlyList<(string Name, Phrase Phrase)> Page { get; } = new[]
    {
        ("close", Close), ("parts", Parts), ("lights", Lights), ("light", Light), ("add", Add), ("remove", Remove), ("hex", Hex),
        ("sets", Sets), ("pattern", Pattern), ("p0", Steady), ("p1", Twinkle), ("p2", Fade), ("p3", Chase), ("p4", Flow),
        ("speed", Speed), ("brightness", Brightness), ("room", Room), ("copy", Copy), ("copied", Copied), ("paste", Paste),
        ("undo", Undo), ("default", Default),
    };
}
