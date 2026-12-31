extern alias dotnet;

using System;
using System.Collections.Concurrent;
using FMODUnity;
using GameCore.HotUpdate;

namespace ExiledToolkit.Game;

/// <summary>Which of the game's volume sliders a sound follows.</summary>
public enum GameSoundBus
{
    Effects,
    Music,
}

/// <summary>
/// Fills the next piece of sound: left and right by turns, <see cref="GameSound.Rate"/> of each a second, from -1 to 1.
/// It runs on the game's sound thread, so it must not touch the game, wait for anything or make garbage. All of the
/// buffer has to be written.
/// </summary>
public delegate void GameSoundFill(Span<float> samples);

/// <summary>
/// Plays sound that a mod makes itself, through the game's sound system, so it follows the player's volume slider.
/// Keep one for as long as the game runs and call <see cref="Update"/> once a frame. Everything but the fill runs on the
/// main thread. Toolkit 0.56.0 and newer.
/// </summary>
public sealed unsafe class GameSound
{
    public const int Rate = 48000;
    public const int Channels = 2;

    /// <summary>Samples of each side asked for at a time: about 40 ms.</summary>
    private const int FramesPerRead = 2048;

    /// <summary>The stream has to have a length, so it is this long and loops forever.</summary>
    private const int LoopSeconds = 10;

    /// <summary>Frames to wait for the bus after locking it before giving up: about five seconds.</summary>
    private const int MaxWaitFrames = 300;

    private const uint Mode = Fmod.OpenUser | Fmod.Stream | Fmod.Loop | Fmod.TwoD;

    // FMOD calls a plain function and names the sound it wants filled.
    private static readonly ConcurrentDictionary<IntPtr, GameSoundFill> Fills = new();

    private static string? _missing;
    private static bool _hasLookedUp;

    private readonly GameSoundBus _which;
    private readonly GameSoundFill _fill;
    private readonly Action<string> _log;

    private IntPtr _bus;
    private IntPtr _group;
    private IntPtr _sound;
    private IntPtr _channel;
    private int _waitedFrames;
    private float _volume = 1f;

    /// <param name="log">Gets one line when the sound can't play.</param>
    public GameSound(GameSoundBus bus, GameSoundFill fill, Action<string> log)
    {
        _which = bus;
        _fill = fill;
        _log = log;
    }

    /// <summary>Whether <see cref="Play"/> was called last. The first sound comes a few frames after it.</summary>
    public bool IsPlaying { get; private set; }

    /// <summary>True once the sound could not start. It stays silent for the rest of the session.</summary>
    public bool HasFailed { get; private set; }

    public void Play()
    {
        if (IsPlaying || HasFailed) return;

        IsPlaying = true;
        _waitedFrames = 0;
        TryStart();
    }

    public void Stop()
    {
        IsPlaying = false;

        if (_channel != IntPtr.Zero) Fmod.Stop(_channel);

        _channel = IntPtr.Zero;
    }

    /// <summary>From 0 to 1, on top of the player's slider.</summary>
    public void SetVolume(float volume)
    {
        _volume = volume;

        if (_channel != IntPtr.Zero) Fmod.SetVolume(_channel, volume);
    }

    /// <summary>Call once a frame. It only does anything while a start is waiting for the game.</summary>
    public void Update()
    {
        if (IsPlaying && _channel == IntPtr.Zero) TryStart();
    }

    private void TryStart()
    {
        if (!_hasLookedUp)
        {
            _missing = Fmod.Find();
            _hasLookedUp = true;
        }

        if (_missing != null)
        {
            Fail(_missing);
            return;
        }

        if (_group == IntPtr.Zero && !TryGetGroup()) return;

        var system = RuntimeManager.IsInitialized ? RuntimeManager.CoreSystem.handle : IntPtr.Zero;

        if (system == IntPtr.Zero) return;
        if (_sound == IntPtr.Zero && !TryMakeSound(system)) return;

        var result = Fmod.PlaySound(system, _sound, _group, isPaused: true, out var channel);

        if (result != Fmod.Ok)
        {
            Fail($"FMOD wouldn't play it (error {result})");
            return;
        }

        _channel = channel;
        Fmod.SetPriority(channel, 0);
        Fmod.SetVolume(channel, _volume);
        Fmod.SetPaused(channel, false);
    }

    /// <summary>
    /// A bus has a channel group only while something uses it. Locking the bus keeps the group, but FMOD does that in
    /// its next update, so the group is asked for again each frame until it is there.
    /// </summary>
    private bool TryGetGroup()
    {
        if (_bus == IntPtr.Zero)
        {
            _bus = Bus();

            // It fails when another mod has locked the bus already, and then the group is there anyway.
            if (_bus != IntPtr.Zero) Fmod.LockGroup(_bus);

            return false;
        }

        var result = Fmod.GetGroup(_bus, out var group);

        if (result == Fmod.Ok && group != IntPtr.Zero)
        {
            _group = group;
            return true;
        }

        if (++_waitedFrames > MaxWaitFrames) Fail($"the game's sound bus never got ready (FMOD error {result})");

        return false;
    }

    private IntPtr Bus()
    {
        if (GameSingleton.Existing<FmodManager>() is not { } manager) return IntPtr.Zero;

        return _which == GameSoundBus.Music ? manager._bgBus_k__BackingField.handle : manager._defaultBus_k__BackingField.handle;
    }

    private bool TryMakeSound(IntPtr system)
    {
        var info = stackalloc byte[Fmod.ExInfoSize];

        new Span<byte>(info, Fmod.ExInfoSize).Clear();
        *(int*)info = Fmod.ExInfoSize;
        *(uint*)(info + Fmod.ExLength) = Rate * Channels * sizeof(float) * LoopSeconds;
        *(int*)(info + Fmod.ExChannels) = Channels;
        *(int*)(info + Fmod.ExRate) = Rate;
        *(int*)(info + Fmod.ExFormat) = Fmod.PcmFloat;
        *(uint*)(info + Fmod.ExDecodeFrames) = FramesPerRead;
        *(IntPtr*)(info + Fmod.ExPcmRead) = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, uint, int>)&ReadPcm;

        var result = Fmod.CreateSound(system, Mode, info, out var sound);

        if (result != Fmod.Ok)
        {
            Fail($"FMOD wouldn't make it (error {result})");
            return false;
        }

        _sound = sound;
        Fills[sound] = _fill;

        return true;
    }

    private void Fail(string why)
    {
        HasFailed = true;
        IsPlaying = false;
        _log("a sound can't play through the game: " + why);
    }

    /// <summary>
    /// FMOD's stream thread asking for the next piece of sound. It must never throw. The first piece is asked for while
    /// the sound is being made, before it has a fill, and is silent.
    /// </summary>
    [dotnet::System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static int ReadPcm(IntPtr sound, IntPtr data, uint bytes)
    {
        var samples = new Span<float>((void*)data, (int)(bytes / sizeof(float)));

        try
        {
            if (Fills.TryGetValue(sound, out var fill)) fill(samples);
            else samples.Clear();
        }
        catch
        {
            samples.Clear();
        }

        return Fmod.Ok;
    }
}
