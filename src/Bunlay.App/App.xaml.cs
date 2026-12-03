using System.Windows;
using Bunlay.App.Characters;
using Bunlay.App.Settings;
using Bunlay.Core.Characters;

namespace Bunlay.App;

public partial class App : Application
{
    private TrayIcon? _trayIcon;

    /// <summary>Loads the character, then shows the pet and the tray icon.</summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppSettings settings = SettingsStore.Load();
        List<string> failures = [];
        List<CharacterManifest> available = LoadCharacters(failures);
        CharacterManifest? character = SelectCharacter(available, settings.Character);
        if (character is null)
        {
            ShowFatalError(failures);
            Shutdown();
            return;
        }
        settings.Character = character.Name;
        PetWindow window = new();
        window.AttachCharacter(character);
        window.ApplySettings(settings);
        window.Show();
        _trayIcon = new TrayIcon(window, settings, available,
            () => SettingsStore.Save(settings));
        if (failures.Count > 0)
        {
            _trayIcon.ShowNotification(failures.Count == 1
                ? "1 character failed to load."
                : $"{failures.Count} characters failed to load.");
        }
    }

    /// <summary>Loads every installed character.</summary>
    /// <returns>The valid manifests. A broken character adds 1 entry to
    /// the failures list.</returns>
    private static List<CharacterManifest> LoadCharacters(List<string> failures)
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
        return available;
    }

    /// <summary>Selects the named character, or the first one.</summary>
    /// <returns>The character to show, or null when none is valid.</returns>
    private static CharacterManifest? SelectCharacter(
        List<CharacterManifest> available, string name) =>
        available.FirstOrDefault(c =>
            string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? available.FirstOrDefault();

    /// <summary>Shows the error that explains the shutdown.</summary>
    private static void ShowFatalError(List<string> failures)
    {
        string message = "No valid character is installed. The application closes.";
        if (failures.Count > 0)
        {
            message += Environment.NewLine + Environment.NewLine
                + string.Join(Environment.NewLine + Environment.NewLine, failures);
        }
        MessageBox.Show(message, AppInfo.Name);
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
