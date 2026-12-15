namespace Bunlay.App.Settings;

/// <summary>The settings of 1 character that persist between runs.</summary>
public sealed class CharacterSettings
{
    /// <summary>How lively the character is.</summary>
    public double Activity { get; set; } = 1;

    /// <summary>The window scale. 1 is the base size.</summary>
    public double Scale { get; set; } = 1;
}

/// <summary>The user settings that persist between runs.</summary>
public sealed class AppSettings
{
    /// <summary>The window opacity, for every character.</summary>
    public double Opacity { get; set; } = 1;

    /// <summary>The manifest names of the active characters. A missing
    /// list means the first run: every installed character activates.</summary>
    public List<string>? ActiveCharacters { get; set; }

    /// <summary>The menu window theme: "system", "light", or "dark".</summary>
    public string Theme { get; set; } = "system";

    /// <summary>The per-character settings, by manifest name.</summary>
    public Dictionary<string, CharacterSettings> Characters { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Finds the settings of 1 character.</summary>
    /// <returns>The stored entry, or a new default entry.</returns>
    public CharacterSettings For(string name)
    {
        if (!Characters.TryGetValue(name, out CharacterSettings? character))
        {
            character = new CharacterSettings();
            Characters[name] = character;
        }
        return character;
    }
}
