using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace ExiledToolkit.Lights;

/// <summary>A part of a piece the player can color, such as a cord. The id is the one its <see cref="LightLook"/> uses.</summary>
public sealed record ColorPart(string Id, Phrase Name);

/// <summary>What the color picker shows, for <see cref="ColorPicker.Open"/>. Toolkit 0.55.0 and newer.</summary>
/// <param name="Title">The name of the thing being colored.</param>
/// <param name="Parts">The parts with a color, in the order shown. May be empty for a lamp.</param>
/// <param name="Look">The colors it has now.</param>
/// <param name="Default">The colors the Default button puts back. Its parts decide which parts the look keeps.</param>
/// <param name="Changed">Runs on the main thread with the whole look, many times while the player drags.</param>
public sealed record ColorRequest(Phrase Title, IReadOnlyList<ColorPart> Parts, LightLook Look, LightLook Default, Action<LightLook> Changed)
{
    /// <summary>Shows the light colors, pattern, speed and brightness. Off for something that only has part colors.</summary>
    public bool HasLights { get; init; } = true;

    /// <summary>Runs once when the picker goes away for any reason. The time to save.</summary>
    public Action? Closed { get; init; }
}
