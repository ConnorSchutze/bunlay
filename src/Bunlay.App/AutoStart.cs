using Microsoft.Win32;

namespace Bunlay.App;

/// <summary>Controls the start-with-Windows entry in the registry.</summary>
internal static class AutoStart
{
    private const string RunKey =
        @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Reads the entry.</summary>
    /// <returns>True when the application starts with Windows.</returns>
    public static bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(AppInfo.Name) is not null;
    }

    /// <summary>Adds or removes the entry for the running executable.</summary>
    public static void SetEnabled(bool enabled)
    {
        using RegistryKey? key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (key is null)
        {
            return;
        }
        if (enabled && Environment.ProcessPath is string path)
        {
            key.SetValue(AppInfo.Name, $"\"{path}\"");
        }
        else
        {
            key.DeleteValue(AppInfo.Name, throwOnMissingValue: false);
        }
    }
}
