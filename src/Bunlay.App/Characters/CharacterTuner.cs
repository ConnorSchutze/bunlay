using Bunlay.App.Settings;
using Bunlay.Core.Characters;

namespace Bunlay.App.Characters;

/// <summary>Lays the stored character changes over a manifest. The
/// manifest file never changes; the result is a tuned copy.</summary>
internal static class CharacterTuner
{
    // The rest bounds when the manifest sets none, in seconds.
    private const double DefaultIdleMin = 20;
    private const double DefaultIdleMax = 90;

    /// <summary>Tunes 1 manifest with the stored changes.</summary>
    /// <returns>The tuned copy, or the manifest itself when no change
    /// is stored.</returns>
    public static CharacterManifest Tune(
        CharacterManifest manifest, CharacterSettings character)
    {
        Dictionary<string, BehaviorSpec> behaviors =
            new(StringComparer.OrdinalIgnoreCase);
        foreach ((string name, BehaviorSpec spec) in manifest.Behaviors)
        {
            behaviors[name] = character.Behaviors.TryGetValue(
                name, out BehaviorOverride? entry)
                ? Merge(spec, entry)
                : spec;
        }
        Dictionary<string, FidgetSpec>? fidgets = null;
        if (manifest.Fidgets is not null)
        {
            fidgets = new(StringComparer.OrdinalIgnoreCase);
            foreach ((string name, FidgetSpec spec) in manifest.Fidgets)
            {
                fidgets[name] = character.Fidgets.TryGetValue(
                    name, out FidgetOverride? entry)
                    ? Merge(spec, entry)
                    : spec;
            }
        }
        IdleSpec idle = MergeIdle(manifest.Idle, character);
        return manifest with
        {
            DisplaySize = character.DisplaySize ?? manifest.DisplaySize,
            Behaviors = behaviors,
            Fidgets = fidgets,
            Idle = idle,
        };
    }

    /// <summary>Lays 1 action change over its manifest entry.</summary>
    /// <returns>The merged entry, with the bounds kept in order.</returns>
    private static BehaviorSpec Merge(BehaviorSpec spec, BehaviorOverride entry)
    {
        double min = entry.MinSeconds ?? spec.MinSeconds;
        double max = entry.MaxSeconds ?? spec.MaxSeconds;
        return spec with
        {
            Weight = entry.Weight ?? spec.Weight,
            MinSeconds = min,
            MaxSeconds = Math.Max(min, max),
        };
    }

    /// <summary>Lays 1 fidget change over its manifest entry.</summary>
    /// <returns>The merged entry, with the bounds kept in order.</returns>
    private static FidgetSpec Merge(FidgetSpec spec, FidgetOverride entry)
    {
        double min = entry.MinSeconds ?? spec.MinSeconds;
        double max = entry.MaxSeconds ?? spec.MaxSeconds;
        return spec with
        {
            MinSeconds = min,
            MaxSeconds = Math.Max(min, max),
            Behaviors = entry.Behaviors ?? spec.Behaviors,
        };
    }

    /// <summary>Lays the rest changes over the manifest rest entry.</summary>
    /// <returns>The merged entry, with the bounds kept in order.</returns>
    private static IdleSpec MergeIdle(IdleSpec? idle, CharacterSettings character)
    {
        double min = character.IdleMinSeconds ?? idle?.MinSeconds ?? DefaultIdleMin;
        double max = character.IdleMaxSeconds ?? idle?.MaxSeconds ?? DefaultIdleMax;
        return new IdleSpec(min, Math.Max(min, max));
    }
}
