using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExiledToolkit.Web;

namespace ExiledToolkit.Core;

/// <summary>
/// The JavaScript the game's web view runs for the toast stack. Every piece of a mod's text goes in as a string literal
/// built here, and the page puts it on screen with textContent only, so no toast text can run as script or markup.
/// </summary>
internal static class ToastScript
{
    public const string Global = "window.__exiledtoolkit";

    /// <summary>The page's answer when the script is missing, which is how a reloaded web view is noticed.</summary>
    public const string NoScriptReply = "window.vuplex&&window.vuplex.postMessage('" + PageCommand.Prefix + "noscript')";

    /// <summary>Run every couple of seconds; silent while the script is installed.</summary>
    public const string Probe = Global + "||" + NoScriptReply;

    /// <summary>One frame's changes to the stack, in order, and the list comma for a card's line of items.</summary>
    public static string Apply(IEnumerable<PageOp> ops, string listComma) => $"{Global}?{Global}.apply({Json(ops)},{Str(listComma)}):{NoScriptReply}";

    public static string Json(IEnumerable<PageOp> ops) => "[" + string.Join(",", ops.Select(OpJson)) + "]";

    /// <summary>A JavaScript string literal, safe to paste into a script.</summary>
    public static string Str(string? text) => JsText.Literal(text);

    /// <summary>A kind this version does not know, say from a newer mod, is drawn as info rather than lost.</summary>
    public static string KindName(ToastKind kind) => kind switch
    {
        ToastKind.Success => "success",
        ToastKind.Warning => "warning",
        ToastKind.Error => "error",
        _ => "info",
    };

    /// <summary>A position this version does not know is the default one, beside the HUD, so the stack is always placed.</summary>
    public static string PositionName(ToastPosition position) => position switch
    {
        ToastPosition.TopRight => "top-right",
        ToastPosition.TopLeft => "top-left",
        ToastPosition.BottomRight => "bottom-right",
        ToastPosition.BottomLeft => "bottom-left",
        _ => "hud",
    };

    private static string OpJson(PageOp op) => op switch
    {
        PageOp.Place place => $"{{\"op\":\"place\",\"pos\":{Str(PositionName(place.Position))}}}",
        PageOp.Show show => $"{{\"op\":\"show\",{ToastFields(show.Toast)}}}",
        PageOp.Merge merge => $"{{\"op\":\"merge\",{ToastFields(merge.Toast)}}}",
        PageOp.Replace replace => $"{{\"op\":\"replace\",\"old\":{Number(replace.OldId.Value)},{ToastFields(replace.Toast)}}}",
        PageOp.Remove remove => $"{{\"op\":\"remove\",\"id\":{Number(remove.Id.Value)}}}",
        _ => throw new ArgumentOutOfRangeException(nameof(op), op, null),
    };

    private static string ToastFields(ToastView toast)
    {
        var content = toast.Content;

        return $"\"id\":{Number(toast.Id.Value)},\"source\":{Str(content.Source)},\"title\":{Str(content.Title)},\"body\":{Str(content.Body)}," +
            $"\"kind\":{Str(KindName(content.Kind))},\"icon\":{Str(content.Icon)},\"count\":{Number(toast.Count)},\"ms\":{Number(toast.Milliseconds)},\"click\":{Bool(toast.HasClick)}" +
            ItemsField(content.Items);
    }

    // Left out when there are none, so a toast without items reads exactly as it did before items existed.
    private static string ItemsField(ToastItems items) =>
        items.List.Count == 0
            ? ""
            : ",\"items\":[" + string.Join(",", items.List.Select(item =>
                $"{{\"label\":{Str(item.Label)},\"icon\":{Str(item.Icon)},\"count\":{Number(item.Count)}}}")) + "]";

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Bool(bool value) => value ? "true" : "false";
}
