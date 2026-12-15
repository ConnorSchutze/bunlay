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

    /// <summary>The size multiplier for every pet. 0 hides the pets.</summary>
    public static readonly SettingDefinition SizeMultiplier =
        new(Default: 1, Min: 0, Max: 4);

    /// <summary>The activity multiplier for every pet. 0 keeps the pets
    /// idle.</summary>
    public static readonly SettingDefinition ActivityMultiplier =
        new(Default: 1, Min: 0, Max: 4);

    /// <summary>How often 1 action starts. 0 switches the action off.</summary>
    public static readonly SettingDefinition Weight =
        new(Default: 1, Min: 0, Max: 100);

    /// <summary>A duration bound of 1 action or fidget, in seconds.</summary>
    public static readonly SettingDefinition Seconds =
        new(Default: 1, Min: 0.1, Max: 3600);

    /// <summary>The base size of 1 character, in pixels.</summary>
    public static readonly SettingDefinition DisplaySize =
        new(Default: 128, Min: 16, Max: 1024);
}
