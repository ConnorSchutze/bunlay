namespace Bunlay.Core.Characters;

/// <summary>1 animation entry from a manifest, after validation.</summary>
public sealed record AnimationSpec(
    string Sheet,
    int Frames,
    double Fps,
    bool Loop,
    IReadOnlyList<string> Directions);

/// <summary>1 behavior entry from a manifest, after validation. Speed 0
/// means the pet stays in place. Then names the animation that follows
/// the first, non-looping one.</summary>
public sealed record BehaviorSpec(
    double Weight,
    double Speed,
    double MinSeconds,
    double MaxSeconds,
    string? Then = null);

/// <summary>1 character folder, after validation. All paths are absolute.
/// DisplaySize is the rendered size at scale 1, in pixels.</summary>
public sealed record CharacterManifest(
    int FormatVersion,
    string Name,
    int FrameWidth,
    int FrameHeight,
    int DisplaySize,
    IReadOnlyDictionary<string, AnimationSpec> Animations,
    IReadOnlyDictionary<string, BehaviorSpec> Behaviors);
