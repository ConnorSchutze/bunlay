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
        settings.Activity = SettingDefinitions.Activity.Sanitize(settings.Activity);
        settings.Scale = SettingDefinitions.Scale.Sanitize(settings.Scale);
        settings.Opacity = SettingDefinitions.Opacity.Sanitize(settings.Opacity);
        settings.ActiveCharacters?.RemoveAll(string.IsNullOrWhiteSpace);
        return settings;
    }
}
