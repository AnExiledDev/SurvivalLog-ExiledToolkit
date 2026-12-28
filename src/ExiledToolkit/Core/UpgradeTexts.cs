using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Core;

/// <summary>The words of the upgrade screen and its button. A mod brings the names of its own upgrades.</summary>
internal static class UpgradeTexts
{
    public static readonly Phrase Button = new("Upgrade", "升级");
    public static readonly Phrase ButtonTip = new("Improve it with materials", "使用材料改进");
    public static readonly Phrase Doing = new("Opening upgrades", "正在打开升级界面");
    public static readonly Phrase Progress = new("{0} of {1} upgrades", "已完成 {0} / {1} 项升级");
    public static readonly Phrase Close = new("Close", "关闭");
    public static readonly Phrase Max = new("Done", "已完成");
    public static readonly Phrase Locked = new("Locked", "未解锁");
    public static readonly Phrase Lack = new("Need materials", "材料不足");
    public static readonly Phrase Ready = new("Can upgrade", "可升级");
    public static readonly Phrase Next = new("Next: {0}", "下一级：{0}");
    public static readonly Phrase Maxed = new("Fully upgraded", "已满级");
    public static readonly Phrase Step = new("{0} of {1}", "{0} / {1}");
    public static readonly Phrase Changes = new("What changes", "变化");
    public static readonly Phrase Materials = new("Materials (you have / needed)", "所需材料（拥有 / 需要）");
    public static readonly Phrase Needs = new("Needs", "前置条件");
    public static readonly Phrase Paid = new("Uses materials from your backpack and storage.", "使用背包和仓库中的材料。");
    public static readonly Phrase Make = new("Queue what's missing at the workbench", "把缺少的材料加入工作台队列");
    public static readonly Phrase Making = new("Queued. Craft it at the workbench.", "已加入队列，请到工作台制作");
    public static readonly Phrase Queued = new("Queued", "已加入队列");

    /// <summary>{0} is the list of missing materials the player has to get another way.</summary>
    public static readonly Phrase NotMade = new("The workbench can't make: {0}", "工作台做不了：{0}");
    public static readonly Phrase Preview = new("Preview: {0}", "预览：{0}");

    /// <summary>Under an upgrade's materials setting when the list can't be used. {0} is why, from <see cref="ItemListTexts"/>.</summary>
    public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so this upgrade keeps its default materials.", "这份清单无法读取（{0}），这项升级会改用默认材料。");

    /// <summary>{0} is the item id.</summary>
    public static readonly Phrase NoSuchItem = new("The game has no item {0}, so this upgrade keeps its default materials.", "游戏里没有物品 {0}，这项升级会改用默认材料。");

    /// <summary>The words upgrades.js reads, by the name it uses for each.</summary>
    public static IReadOnlyList<(string Name, Phrase Phrase)> Page { get; } = new[]
    {
        ("progress", Progress), ("close", Close), ("max", Max), ("locked", Locked), ("lack", Lack), ("ready", Ready),
        ("next", Next), ("maxed", Maxed), ("step", Step), ("changes", Changes), ("materials", Materials),
        ("needs", Needs), ("buy", Button), ("paid", Paid), ("preview", Preview),
        ("make", Make), ("making", Making), ("queued", Queued), ("notMade", NotMade), ("listComma", JoinTexts.ListComma),
    };
}
