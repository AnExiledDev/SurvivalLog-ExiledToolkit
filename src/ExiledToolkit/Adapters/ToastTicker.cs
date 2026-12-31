using System;
using System.Collections.Generic;
using ExiledToolkit.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Lights;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using ExiledToolkit.Web;
using UnityEngine;

namespace ExiledToolkit.Adapters;

/// <summary>
/// The Unity object that hands frames to the toasts: keeps the page script installed, acts on the page's messages, and
/// sends the frame's toast changes in one script call. It also runs the frame's live setting changes. Each distinct failure is logged once and none is rethrown into
/// the game; one that repeats every frame would otherwise flood the log.
/// </summary>
public sealed class ToastTicker : MonoBehaviour
{
    private const int MaxReportedFailures = 20;

    internal static WebPage? Page;

    /// <summary>The HUD dock lives in the same root document as the toasts, so it is put back whenever they are.</summary>
    internal static DockPage? Dock;
    internal static ThemePage? Theme;

    /// <summary>The phone app layout also runs in the root document, so it is put back with the toasts too.</summary>
    internal static WebPage? Phone;

    /// <summary>The UI size script also runs in the root document; it goes in first, so the toasts find it.</summary>
    internal static UiSizePage? Ui;

    /// <summary>The typing watch runs in the root document as well, so it is put back with the toasts.</summary>
    internal static WebPage? Typing;

    /// <summary>The page API mods' page scripts call (api.js); it goes in first, so a mod waiting for it starts soonest.</summary>
    internal static WebPage? Api;
    internal static MenuRunner? Menu;

    /// <summary>The pause menu and title screen buttons, which need neither the toasts nor a run.</summary>
    internal static GameMenuRunner? GameMenu;
    internal static Action<string> Log = _ => { };

    private static readonly HashSet<string> ReportedFailures = new();
    private static readonly double LoadedAt = Clock.Now;

    /// <summary>
    /// Real seconds since the Toolkit loaded, from the Toolkit clock. Counted from load so a float keeps its precision
    /// however long the computer has been on.
    /// </summary>
    internal static float Now => (float)(Clock.Now - LoadedAt);

    /// <summary>Main thread only, like the raycasts that read what it hands to <see cref="ClickRouting"/>.</summary>
    private static readonly ClickArea Area = new();
    private static volatile int _mainThreadId;

    public ToastTicker(IntPtr pointer) : base(pointer)
    {
    }

    /// <summary>Zero until the first frame, so until then every click action waits for a frame.</summary>
    internal static bool IsMainThread() => Environment.CurrentManagedThreadId == _mainThreadId;

    /// <summary>Every mod's log file gets its last lines; ProcessExit alone may never come in an IL2CPP game.</summary>
    private void OnApplicationQuit()
    {
        try
        {
            Kit.LogWriter.WriteAll();
        }
        catch (Exception)
        {
            // The BepInEx log still has every line.
        }
    }

    private void Update()
    {
        var center = Toasts.Center;
        var page = Page;
        _mainThreadId = Environment.CurrentManagedThreadId;

        // Before the toast checks: live settings apply even when the toasts cannot run.
        LiveSettings.Run(Log);

        // Before the toast checks too: mods' page messages and the Mods menu do not need the toasts.
        DeliverPageMessages();
        DeliverPlayerMessages();
        RunMenu();
        RunTypingGate();

        if (center == null || page == null) return;

        try
        {
            var now = Now;

            page.KeepInstalled(now);

            while (PageMessages.TryTake(out var command)) Handle(command, center, page, now);

            var ops = center.Pump(Toasts.Listeners());

            if (ops.Count > 0) page.Apply(ops, JoinTexts.ListComma.Pick(GameLanguage.IsChinese()));

            if (!page.HasWebView) Area.Forget();

            ClickRouting.SetArea(Area.At(now));
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    /// <summary>Before the toasts too: a toast from the host is shown by the frame's pump.</summary>
    private static void DeliverPlayerMessages()
    {
        try
        {
            OtherPlayers.Pump();
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    private static void DeliverPageMessages()
    {
        try
        {
            PageInbox.Deliver();
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    private static void RunMenu()
    {
        // Each on its own, so a failing Mods menu never stops the pause and title screen buttons.
        try
        {
            Menu?.Tick(Now);
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }

        try
        {
            GameMenu?.Tick(Now);
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }

        try
        {
            FurnitureUpgrades.Runner?.Tick(Now);
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }

        try
        {
            ColorPicker.Runner?.Tick(Now);
            FurnitureColors.Tick(Now);
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    private static void RunTypingGate()
    {
        try
        {
            TypingGate.Tick(Typing);
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    private static void Handle(PageCommand command, ToastCenter center, WebPage page, float now)
    {
        switch (command)
        {
            case PageCommand.Ready:
                Area.Forget();
                center.PageReady();
                break;
            case PageCommand.NoScript:
                Area.Forget();
                Api?.Install();
                Ui?.Install();
                page.Install();
                Dock?.Install();
                Theme?.Install();
                Phone?.Install();
                Typing?.Install();
                TypingGate.Set(false);
                break;
            case PageCommand.Click click:
                center.Activate(click.Id);
                break;
            case PageCommand.Gone gone:
                center.Gone(gone.Id, gone.Count, gone.IsClosedByPlayer);
                break;
            case PageCommand.Rects rects:
                Area.Heard(new HitArea(rects.Boxes), now);
                break;
            case PageCommand.Typing typing:
                TypingGate.Set(typing.IsTyping);
                break;
            case PageCommand.Unknown unknown:
                Log("unknown message from the toast page: " + unknown.Text);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, null);
        }
    }

    private static void ReportOnce(Exception ex)
    {
        var key = ex.GetType().Name + ": " + ex.Message;

        if (ReportedFailures.Count >= MaxReportedFailures || !ReportedFailures.Add(key)) return;

        Log("toast update failed (each kind of failure is logged once): " + ex);
    }
}
