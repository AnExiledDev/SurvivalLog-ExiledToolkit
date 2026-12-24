using ExiledToolkit.Kit;

namespace ExiledToolkit.Core;

/// <summary>What is wrong with a list of items from the settings. A mod puts one of these in brackets in its own sentence.</summary>
internal static class ItemListTexts
{
    public static readonly Phrase Empty = new("it lists no materials", "清单里没有材料");

    /// <summary>{0} is the pair as written.</summary>
    public static readonly Phrase NotAPair = new("'{0}' is not written as item id:count", "「{0}」没有写成「物品编号:数量」");

    /// <summary>{0} is the pair as written, {1} the most of one item.</summary>
    public static readonly Phrase OutOfRange = new("'{0}' needs an item id above 0 and a count from 1 to {1}", "「{0}」的物品编号要大于 0，数量要在 1 到 {1} 之间");

    /// <summary>{0} is the item id, {1} how many the list has in all, {2} the most of one item.</summary>
    public static readonly Phrase TooManyOfOne = new("item {0} is listed {1} times, more than {2}", "物品 {0} 一共列了 {1} 个，超过了 {2} 个");

    /// <summary>{0} is how many different items the list has, {1} the most a recipe can show.</summary>
    public static readonly Phrase TooManyKinds = new("it lists {0} different materials, more than the {1} a recipe can show", "清单里有 {0} 种材料，超过了配方能显示的 {1} 种");
}
