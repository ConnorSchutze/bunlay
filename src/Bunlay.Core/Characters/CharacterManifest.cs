namespace Bunlay.Core.Characters;

/// <summary>1 animation entry from a manifest, after validation.
/// MirroredDirection names the side the application generates with a
/// horizontal flip of the opposite, drawn side.</summary>
public sealed record AnimationSpec(
    string Sheet,
    int Frames,
    double Fps,
    bool Loop,
    IReadOnlyList<string> Directions,
    string? MirroredDirection = null)
{
    /// <summary>The drawn directions plus the mirrored one.</summary>
    public IReadOnlyList<string> AllDirections { get; } =
        MirroredDirection is null ? Directions : [.. Directions, MirroredDirection];

    /// <summary>Checks 1 direction.</summary>
    /// <returns>True for a drawn or mirrored direction.</returns>
    public bool Supports(string direction) =>
        direction == MirroredDirection || Directions.Contains(direction);
}

/// <summary>1 behavior entry from a manifest, after validation. Speed 0
/// means the pet stays in place. Then names the animation that follows
/// the first, non-looping one.</summary>
public sealed record BehaviorSpec(
    double Weight,
    double Speed,
    double MinSeconds,
    double MaxSeconds,
    string? Then = null);

/// <summary>1 fidget entry from a manifest, after validation. A fidget is
/// a short clip that plays 1 time, on its own timer, during the named
/// behaviors.</summary>
public sealed record FidgetSpec(
    double MinSeconds,
    double MaxSeconds,
    IReadOnlyList<string> Behaviors);

/// <summary>The rest time between behaviors.</summary>
public sealed record IdleSpec(double MinSeconds, double MaxSeconds);

/// <summary>1 character folder, after validation. All paths are absolute.
/// DisplaySize is the rendered size at scale 1, in pixels. A null Idle
/// means the default rest time.</summary>
public sealed record CharacterManifest(
    int FormatVersion,
    string Name,
    int FrameWidth,
    int FrameHeight,
    int DisplaySize,
    IReadOnlyDictionary<string, AnimationSpec> Animations,
    IReadOnlyDictionary<string, BehaviorSpec> Behaviors,
    IReadOnlyDictionary<string, FidgetSpec>? Fidgets = null,
    IdleSpec? Idle = null)
{
    // Absorbs the floating-point error of DisplaySize * scale.
    private const double WholeTolerance = 0.000001;

    /// <summary>Checks 1 window scale against the art resolution.</summary>
    /// <returns>True when every art pixel renders at 1 whole screen
    /// size, so the pixels look even.</returns>
    public bool RendersClean(double scale)
    {
        double width = DisplaySize * scale / FrameWidth;
        double height = DisplaySize * scale / FrameHeight;
        return width >= 1 && IsWhole(width) && IsWhole(height);
    }

    private static bool IsWhole(double value) =>
        Math.Abs(value - Math.Round(value)) < WholeTolerance;
}
