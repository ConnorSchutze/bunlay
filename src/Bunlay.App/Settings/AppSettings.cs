namespace Bunlay.App.Settings;

/// <summary>The stored changes of 1 action. A null field keeps the
/// manifest value.</summary>
public sealed class BehaviorOverride
{
    /// <summary>The shown name. Null keeps the manifest key.</summary>
    public string? DisplayName { get; set; }

    /// <summary>How often the action starts, against the other actions.</summary>
    public double? Weight { get; set; }

    /// <summary>The shortest run, in seconds.</summary>
    public double? MinSeconds { get; set; }

    /// <summary>The longest run, in seconds.</summary>
    public double? MaxSeconds { get; set; }

    /// <summary>Whether every field keeps the manifest value.</summary>
    public bool IsEmpty => DisplayName is null && Weight is null
        && MinSeconds is null && MaxSeconds is null;
}

/// <summary>The stored changes of 1 fidget. A null field keeps the
/// manifest value.</summary>
public sealed class FidgetOverride
{
    /// <summary>The shown name. Null keeps the manifest key.</summary>
    public string? DisplayName { get; set; }

    /// <summary>The actions the fidget plays during. Null keeps the
    /// manifest list. An empty list means no action.</summary>
    public List<string>? Behaviors { get; set; }

    /// <summary>The shortest wait before the fidget, in seconds.</summary>
    public double? MinSeconds { get; set; }

    /// <summary>The longest wait before the fidget, in seconds.</summary>
    public double? MaxSeconds { get; set; }

    /// <summary>Whether every field keeps the manifest value.</summary>
    public bool IsEmpty => DisplayName is null && Behaviors is null
        && MinSeconds is null && MaxSeconds is null;
}

/// <summary>The settings of 1 character that persist between runs. The
/// manifest file never changes; these values lay over it.</summary>
public sealed class CharacterSettings
{
    /// <summary>How lively the character is.</summary>
    public double Activity { get; set; } = 1;

    /// <summary>The window scale. 1 is the base size.</summary>
    public double Scale { get; set; } = 1;

    /// <summary>The shown name. Null keeps the manifest name.</summary>
    public string? DisplayName { get; set; }

    /// <summary>The base size in pixels. Null keeps the manifest size.</summary>
    public int? DisplaySize { get; set; }

    /// <summary>The shortest rest between actions, in seconds. Null
    /// keeps the manifest value.</summary>
    public double? IdleMinSeconds { get; set; }

    /// <summary>The longest rest between actions, in seconds. Null
    /// keeps the manifest value.</summary>
    public double? IdleMaxSeconds { get; set; }

    /// <summary>The action changes, by action name.</summary>
    public Dictionary<string, BehaviorOverride> Behaviors { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The fidget changes, by fidget name.</summary>
    public Dictionary<string, FidgetOverride> Fidgets { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Removes every change that lays over the manifest.</summary>
    public void RestoreDefaults()
    {
        DisplayName = null;
        DisplaySize = null;
        IdleMinSeconds = null;
        IdleMaxSeconds = null;
        Behaviors.Clear();
        Fidgets.Clear();
    }
}

/// <summary>The user settings that persist between runs.</summary>
public sealed class AppSettings
{
    /// <summary>The window opacity, for every character.</summary>
    public double Opacity { get; set; } = 1;

    /// <summary>Multiplies the size of every character.</summary>
    public double SizeMultiplier { get; set; } = 1;

    /// <summary>Multiplies the activity of every character.</summary>
    public double ActivityMultiplier { get; set; } = 1;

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
