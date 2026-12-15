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

    /// <summary>Replaces out-of-range values with the defaults, and
    /// clamps the manifest changes.</summary>
    /// <returns>The safe settings.</returns>
    private static AppSettings Sanitize(AppSettings settings)
    {
        settings.Opacity = SettingDefinitions.Opacity.Sanitize(settings.Opacity);
        settings.SizeMultiplier =
            SettingDefinitions.SizeMultiplier.Sanitize(settings.SizeMultiplier);
        settings.ActivityMultiplier =
            SettingDefinitions.ActivityMultiplier.Sanitize(settings.ActivityMultiplier);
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
            SanitizeCharacter(character);
            characters[name] = character;
        }
        settings.Characters = characters;
        return settings;
    }

    /// <summary>Clamps the values of 1 character.</summary>
    private static void SanitizeCharacter(CharacterSettings character)
    {
        character.Activity = SettingDefinitions.Activity.Sanitize(character.Activity);
        character.Scale = SettingDefinitions.Scale.Sanitize(character.Scale);
        character.DisplayName = string.IsNullOrWhiteSpace(character.DisplayName)
            ? null : character.DisplayName.Trim();
        if (character.DisplaySize is int size)
        {
            character.DisplaySize = (int)SettingDefinitions.DisplaySize.Clamp(size);
        }
        character.IdleMinSeconds = ClampOrNull(
            character.IdleMinSeconds, SettingDefinitions.Seconds);
        character.IdleMaxSeconds = ClampOrNull(
            character.IdleMaxSeconds, SettingDefinitions.Seconds);
        Dictionary<string, BehaviorOverride> behaviors =
            new(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, BehaviorOverride entry) in character.Behaviors)
        {
            if (string.IsNullOrWhiteSpace(key) || entry is null)
            {
                continue;
            }
            entry.DisplayName = string.IsNullOrWhiteSpace(entry.DisplayName)
                ? null : entry.DisplayName.Trim();
            entry.Weight = ClampOrNull(entry.Weight, SettingDefinitions.Weight);
            entry.MinSeconds = ClampOrNull(entry.MinSeconds, SettingDefinitions.Seconds);
            entry.MaxSeconds = ClampOrNull(entry.MaxSeconds, SettingDefinitions.Seconds);
            if (!entry.IsEmpty)
            {
                behaviors[key] = entry;
            }
        }
        character.Behaviors = behaviors;
        Dictionary<string, FidgetOverride> fidgets =
            new(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, FidgetOverride entry) in character.Fidgets)
        {
            if (string.IsNullOrWhiteSpace(key) || entry is null)
            {
                continue;
            }
            entry.DisplayName = string.IsNullOrWhiteSpace(entry.DisplayName)
                ? null : entry.DisplayName.Trim();
            entry.Behaviors?.RemoveAll(string.IsNullOrWhiteSpace);
            entry.MinSeconds = ClampOrNull(entry.MinSeconds, SettingDefinitions.Seconds);
            entry.MaxSeconds = ClampOrNull(entry.MaxSeconds, SettingDefinitions.Seconds);
            if (!entry.IsEmpty)
            {
                fidgets[key] = entry;
            }
        }
        character.Fidgets = fidgets;
    }

    /// <summary>Clamps 1 stored change into a definition's range.</summary>
    /// <returns>The clamped value, or null for a null or broken value.</returns>
    private static double? ClampOrNull(double? value, SettingDefinition definition) =>
        value is double number && !double.IsNaN(number)
            ? definition.Clamp(number)
            : null;
}
