using System.IO;

namespace Bunlay.App.Characters;

/// <summary>Finds installed character folders.</summary>
internal static class CharacterLocator
{
    /// <summary>The folders that can hold characters, in priority order.</summary>
    public static IReadOnlyList<string> Roots { get; } =
    [
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            AppInfo.Name, "characters"),
        Path.Combine(AppContext.BaseDirectory, "characters"),
    ];

    /// <summary>Finds the installed character folders.</summary>
    /// <returns>Every folder that contains a manifest.json.</returns>
    public static IReadOnlyList<string> FindAll()
    {
        List<string> directories = [];
        foreach (string root in Roots)
        {
            if (!Directory.Exists(root))
            {
                continue;
            }
            foreach (string directory in Directory.EnumerateDirectories(root))
            {
                if (File.Exists(Path.Combine(directory, "manifest.json")))
                {
                    directories.Add(directory);
                }
            }
        }
        return directories;
    }
}
