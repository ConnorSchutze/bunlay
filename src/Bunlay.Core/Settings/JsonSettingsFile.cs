using System.Text.Json;

namespace Bunlay.Core.Settings;

/// <summary>Reads and writes 1 JSON settings file.</summary>
public sealed class JsonSettingsFile(string filePath)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>Loads the stored value.</summary>
    /// <returns>The stored value, or a new default when the file is
    /// absent or not readable.</returns>
    public T Load<T>() where T : new()
    {
        try
        {
            if (File.Exists(filePath))
            {
                T? value = JsonSerializer.Deserialize<T>(File.ReadAllText(filePath));
                if (value is not null)
                {
                    return value;
                }
            }
        }
        catch (JsonException)
        {
        }
        catch (IOException)
        {
        }
        return new T();
    }

    /// <summary>Saves the value. A failed save changes nothing.</summary>
    public void Save<T>(T value)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
            File.WriteAllText(filePath, JsonSerializer.Serialize(value, JsonOptions));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
