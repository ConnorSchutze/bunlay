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

    /// <summary>Forces a typed value into the range.</summary>
    /// <returns>The nearest value inside the range, or the default when
    /// the value is not a number.</returns>
    public double Clamp(double value) =>
        double.IsNaN(value) ? Default : Math.Clamp(value, Min, Max);
}
