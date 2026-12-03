using System.IO;
using Bunlay.Core.Settings;

namespace Bunlay.App.Settings;

/// <summary>Loads and saves the application settings.</summary>
internal static class SettingsStore
{
    private static readonly JsonSettingsFile Store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        AppInfo.Name, "settings.json"));

    /// <summary>Loads the settings.</summary>
    /// <returns>The stored settings, with out-of-range values replaced.</returns>
    public static AppSettings Load() => Sanitize(Store.Load<AppSettings>());

    /// <summary>Saves the settings. A failed save changes nothing.</summary>
    public static void Save(AppSettings settings) => Store.Save(settings);

    /// <summary>Replaces out-of-range values with the defaults.</summary>
    /// <returns>The safe settings.</returns>
    private static AppSettings Sanitize(AppSettings settings)
    {
        if (double.IsNaN(settings.Activity) || settings.Activity <= 0)
        {
            settings.Activity = 1;
        }
        if (double.IsNaN(settings.Scale) || settings.Scale < 0.25 || settings.Scale > 3)
        {
            settings.Scale = 1;
        }
        if (double.IsNaN(settings.Opacity) || settings.Opacity < 0.2 || settings.Opacity > 1)
        {
            settings.Opacity = 1;
        }
        if (string.IsNullOrWhiteSpace(settings.Character))
        {
            settings.Character = "";
        }
        return settings;
    }
}
