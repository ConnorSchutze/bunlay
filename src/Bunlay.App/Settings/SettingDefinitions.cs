using Bunlay.Core.Settings;

namespace Bunlay.App.Settings;

/// <summary>The definitions of the numeric application settings.</summary>
internal static class SettingDefinitions
{
    /// <summary>How lively a pet is. 0 keeps the pet idle.</summary>
    public static readonly SettingDefinition Activity =
        new(Default: 1, Min: 0, Max: 10);

    /// <summary>The pet window scale. 0 hides the pet.</summary>
    public static readonly SettingDefinition Scale =
        new(Default: 1, Min: 0, Max: 4);

    /// <summary>The pet window opacity. 0 hides the pet.</summary>
    public static readonly SettingDefinition Opacity =
        new(Default: 1, Min: 0, Max: 1);
}
