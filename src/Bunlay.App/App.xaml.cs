using System.Windows;
using Bunlay.App.Characters;
using Bunlay.App.Settings;
using Bunlay.Core.Characters;

namespace Bunlay.App;

public partial class App : Application
{
    // The manifest name of the character to show.
    private const string StartCharacter = "Miffy";

    private TrayIcon? _trayIcon;

    /// <summary>Loads the character, then shows the pet and the tray icon.</summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppSettings settings = SettingsStore.Load();
        PetWindow window = new();
        List<string> failures = [];
        if (!TryLoadCharacter(window, failures))
        {
            Shutdown();
            return;
        }
        window.ApplySettings(settings);
        window.Show();
        _trayIcon = new TrayIcon(window, settings, () => SettingsStore.Save(settings));
        if (failures.Count > 0)
        {
            _trayIcon.ShowNotification(failures.Count == 1
                ? "1 character failed to load."
                : $"{failures.Count} characters failed to load.");
        }
    }

    /// <summary>Loads the installed characters and shows the selected
    /// one.</summary>
    /// <returns>False when the application cannot continue.</returns>
    private static bool TryLoadCharacter(PetWindow window, List<string> failures)
    {
        List<CharacterManifest> available = [];
        foreach (string directory in CharacterLocator.FindAll())
        {
            try
            {
                available.Add(ManifestLoader.Load(directory));
            }
            catch (ManifestException exception)
            {
                failures.Add(FormatFailure(directory, exception.Errors));
            }
        }

        CharacterManifest? character = available.FirstOrDefault(c =>
            string.Equals(c.Name, StartCharacter, StringComparison.OrdinalIgnoreCase));
        if (character is null)
        {
            string message = $"The character \"{StartCharacter}\" is not available. "
                + "The application closes.";
            if (failures.Count > 0)
            {
                message += Environment.NewLine + Environment.NewLine
                    + string.Join(Environment.NewLine + Environment.NewLine, failures);
            }
            MessageBox.Show(message, AppInfo.Name);
            return false;
        }
        window.AttachCharacter(character);
        return true;
    }

    /// <summary>Formats 1 broken character for display.</summary>
    /// <returns>The folder and its errors as a list.</returns>
    private static string FormatFailure(string directory, IReadOnlyList<string> errors) =>
        $"The character at '{directory}' is not valid:" + Environment.NewLine
        + "- " + string.Join(Environment.NewLine + "- ", errors);

    /// <summary>Releases the tray icon.</summary>
    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }
}
