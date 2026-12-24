using ExiledToolkit.Kit;

namespace ExiledToolkit.Upgrades;

/// <summary>
/// The descriptions <see cref="UpgradeCostSettings"/> gives its settings, English and then Chinese. A mod that comes with
/// translations has these translated too, and checks that in a test. Toolkit 0.49.0 and newer.
/// </summary>
public static class UpgradeCostNotes
{
    public static string Materials(Phrase upgrade) =>
        $"What the {upgrade.En} upgrade costs, written as item id:count pairs split by commas. {ItemList.None} makes it free. Up to {ItemList.MostKinds} different items, up to {ItemList.MostOfOne} of each. A list the game cannot use falls back to the default, and LogOutput.log says why.\n" +
        $"升级「{upgrade.Zh}」所需的材料，写成「物品id:数量」，用逗号隔开。写 {ItemList.None} 表示免费。最多 {ItemList.MostKinds} 种物品，每种最多 {ItemList.MostOfOne} 个。游戏用不了的清单会改用默认值，原因写在 LogOutput.log 里。";

    /// <param name="level">Such as "Planting level".</param>
    public static string Level(Phrase upgrade, Phrase level) =>
        $"The {level.En} the {upgrade.En} upgrade needs. 0 needs none.\n升级「{upgrade.Zh}」需要的{level.Zh}。0 表示没有要求。";
}
