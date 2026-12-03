namespace Bunlay.App.Settings;

/// <summary>The user settings that persist between runs.</summary>
public sealed class AppSettings
{
    /// <summary>How lively the pet is.</summary>
    public double Activity { get; set; } = 1;

    /// <summary>The window scale. 1 is the base size.</summary>
    public double Scale { get; set; } = 1;

    /// <summary>The window opacity.</summary>
    public double Opacity { get; set; } = 1;
}
