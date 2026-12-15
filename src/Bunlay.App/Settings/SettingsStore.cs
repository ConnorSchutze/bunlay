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
        settings.Opacity = SettingDefinitions.Opacity.Sanitize(settings.Opacity);
        settings.ActiveCharacters?.RemoveAll(string.IsNullOrWhiteSpace);
        settings.Theme = settings.Theme is "light" or "dark"
            ? settings.Theme : "system";
        Dictionary<string, CharacterSettings> characters =
            new(StringComparer.OrdinalIgnoreCase);
        foreach ((string name, CharacterSettings character) in settings.Characters)
        {
            if (string.IsNullOrWhiteSpace(name) || character is null)
            {
                continue;
            }
            character.Activity = SettingDefinitions.Activity.Sanitize(character.Activity);
            character.Scale = SettingDefinitions.Scale.Sanitize(character.Scale);
            characters[name] = character;
        }
        settings.Characters = characters;
        return settings;
    }
}
