using System;
using System.Collections.Generic;
using ExiledToolkit.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using GameCore.HotUpdate.Battle.Logic;
using UnityEngine;

namespace ExiledToolkit.Lights;

/// <summary>
/// The color picker every mod shares. It sits at the right of the screen and leaves the rest of the view clear, so the
/// player sees the piece change while choosing. What the colors do and where they are saved stays with the mod. For
/// furniture, <see cref="FurnitureColors"/> adds the button and keeps friends' games the same. Main thread only. Toolkit
/// 0.55.0 and newer.
/// </summary>
public static class ColorPicker
{
    internal static ColorRunner? Runner { get; set; }

    public static bool IsOpen => Runner?.IsOpen == true;

    /// <summary>Opens the picker, closing the one that was open. False when the game's screen can't show it now.</summary>
    public static bool Open(ColorRequest request) => Runner?.Open(request ?? throw new ArgumentNullException(nameof(request))) == true;

    public static void Close() => Runner?.Close();
}

/// <summary>Installs colors.js while some mod uses the picker, and passes the player's choices on.</summary>
internal sealed class ColorRunner
{
    private const string Window = "exiledtoolkit.colors";
    private const int MaxReported = 20;

    private readonly WebPage _page;
    private readonly PageMailbox _mailbox = PageInbox.Listen(ColorCommand.Prefix);
    private readonly WebKeyboard _keyboard = new();
    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();

    private ColorRequest? _open;

    /// <summary>The last picker that was opened. The page's last change can arrive after that picker closed.</summary>
    private ColorRequest? _last;
    private int _id;
    private IntPtr _world;
    private bool _isUsed;

    public ColorRunner(Action<string> log)
    {
        _log = log;
        _page = new WebPage(typeof(Plugin).Assembly, "ExiledToolkit.colors.js", ColorPage.Global, ColorCommand.NoScriptMessage, log) { Name = "color picker", CheckOffset = 0.9, ToolkitScripts = new[] { WebPage.Look } };
    }

    public bool IsOpen => _open != null;

    /// <summary>A mod has something to color, so the script goes into the page ahead of the first press.</summary>
    public void Use() => _isUsed = true;

    public bool Open(ColorRequest request)
    {
        _isUsed = true;
        Close();

        if (!_page.Call(ColorPage.Open(_id + 1, request, GameLanguage.IsChinese()))) return false;

        _id++;
        _open = _last = request;
        _world = GameSingleton.Pointer<BattleLogicWorld>();
        InputGate.Opened(Window);

        return true;
    }

    public void Close()
    {
        if (_open == null) return;

        _page.Call(ColorPage.Close);
        Closed();
    }

    public void Tick(float now)
    {
        if (!_isUsed) return;

        _page.KeepInstalled(now);
        Handle();

        // The box handles its own Esc, which puts the old code back and leaves the picker open.
        if (_open != null && (GameSingleton.Pointer<BattleLogicWorld>() != _world || Input.GetKeyDown(KeyCode.Escape) && !_keyboard.IsClaimed)) Close();
    }

    private void Handle()
    {
        while (_mailbox.TryTake(out var message)) Handle(ColorCommand.Parse(message));
    }

    private void Handle(ColorCommand command)
    {
        switch (command)
        {
            case ColorCommand.Set set:
                if (_last is { } last && set.Id == _id) Try("changing colors", () => last.Changed(set.Look));

                break;
            case ColorCommand.Typing typing:
                if (typing.IsOn && _open != null) _keyboard.Claim();
                else _keyboard.Release();

                break;
            case ColorCommand.NoScript:
                Closed();
                _page.Install();
                break;
            case ColorCommand.Ready:
                Closed();
                break;
            case ColorCommand.Closed closed:
                if (closed.Id == _id) Closed();

                break;
            case ColorCommand.Unknown unknown:
                LogOnce("unknown message from the color picker: " + unknown.Text);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, null);
        }
    }

    /// <summary>Every way the picker closes ends here: its X, Esc, a load, the piece going away, the page reloading.</summary>
    private void Closed()
    {
        if (_open is not { } open) return;

        _open = null;
        _keyboard.Release();
        InputGate.Closed(Window);

        if (open.Closed is { } tell) Try("closing the color picker", tell);
    }

    private void Try(string doing, Action run)
    {
        try
        {
            run();
        }
        catch (Exception ex)
        {
            LogOnce($"{doing} failed: {ex}");
        }
    }

    private void LogOnce(string message)
    {
        if (_reported.Count < MaxReported && _reported.Add(message)) _log(message);
    }
}
