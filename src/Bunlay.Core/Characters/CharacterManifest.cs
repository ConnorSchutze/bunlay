namespace Bunlay.Core.Characters;

/// <summary>1 animation entry from a manifest, after validation.</summary>
public sealed record AnimationSpec(
    string Sheet,
    int Frames,
    double Fps,
    bool Loop,
    IReadOnlyList<string> Directions);

/// <summary>1 behavior entry from a manifest, after validation.</summary>
public sealed record BehaviorSpec(
    double Weight);

/// <summary>1 character folder, after validation. All paths are absolute.</summary>
public sealed record CharacterManifest(
    int FormatVersion,
    string Name,
    int FrameWidth,
    int FrameHeight,
    IReadOnlyDictionary<string, AnimationSpec> Animations,
    IReadOnlyDictionary<string, BehaviorSpec> Behaviors);
