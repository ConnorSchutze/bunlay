namespace Bunlay.Core.Settings;

/// <summary>Describes 1 numeric setting: its default and its valid
/// range.</summary>
public sealed record SettingDefinition(double Default, double Min, double Max)
{
    /// <summary>Validates a stored value.</summary>
    /// <returns>The value, or the default when the value is outside the
    /// range.</returns>
    public double Sanitize(double value) =>
        double.IsNaN(value) || value < Min || value > Max ? Default : value;
}
