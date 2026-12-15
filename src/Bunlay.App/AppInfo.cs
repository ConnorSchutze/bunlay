namespace Bunlay.App;

/// <summary>Application-wide constant values.</summary>
internal static class AppInfo
{
    /// <summary>The product name.</summary>
    public const string Name = "Bunlay";

    /// <summary>The GitHub repository, as owner/name.</summary>
    public const string Repository = "ConnorSchutze/bunlay";

    /// <summary>The time between update checks.</summary>
    public static readonly TimeSpan UpdateCheckInterval = TimeSpan.FromHours(24);

    /// <summary>The application version, as major.minor.patch.</summary>
    public static string Version =>
        typeof(AppInfo).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
}
