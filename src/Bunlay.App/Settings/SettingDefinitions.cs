using Bunlay.Core.Settings;

namespace Bunlay.App.Settings;

/// <summary>The definitions of the numeric application settings.</summary>
internal static class SettingDefinitions
{
    /// <summary>How lively a pet is.</summary>
    public static readonly SettingDefinition Activity =
        new(Default: 1, Min: 0.1, Max: 10);

    /// <summary>The pet window scale.</summary>
    public static readonly SettingDefinition Scale =
        new(Default: 1, Min: 0.25, Max: 3);

    /// <summary>The pet window opacity.</summary>
    public static readonly SettingDefinition Opacity =
        new(Default: 1, Min: 0.2, Max: 1);
}
