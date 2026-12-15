using System.Windows;
using System.Windows.Threading;
using Bunlay.App.Characters;
using Bunlay.App.Settings;
using Bunlay.App.Updates;
using Bunlay.Core.Characters;

namespace Bunlay.App;

public partial class App : Application
{
    private TrayIcon? _trayIcon;
    private PetHost? _host;
    private DispatcherTimer? _updateTimer;
    private AppSettings? _settings;
    private List<CharacterManifest>? _characters;
    private MenuWindow? _menu;

    /// <summary>Loads the characters, then shows the pets and the tray
    /// icon.</summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppSettings settings = SettingsStore.Load();
#pragma warning disable WPF0001
        ThemeMode = Theme.IsDark(settings.Theme)
            ? ThemeMode.Dark : ThemeMode.Light;
#pragma warning restore WPF0001
        List<string> failures = [];
        List<CharacterManifest> available = LoadCharacters(failures);
        if (available.Count == 0)
        {
            ShowFatalError(failures);
            Shutdown();
            return;
        }
        if (settings.ActiveCharacters is null)
        {
            settings.ActiveCharacters = [.. available.Select(c => c.Name)];
            SettingsStore.Save(settings);
        }
        _settings = settings;
        _characters = available;
        _host = new PetHost(settings);
        foreach (CharacterManifest manifest in available)
        {
            if (settings.ActiveCharacters.Contains(
                manifest.Name, StringComparer.OrdinalIgnoreCase))
            {
                _host.Activate(manifest);
            }
        }
        _trayIcon = new TrayIcon(_host, settings, OpenMenu);
        _ = OfferUpdateWhenFoundAsync();
        _updateTimer = new DispatcherTimer { Interval = AppInfo.UpdateCheckInterval };
        _updateTimer.Tick += (_, _) => _ = OfferUpdateWhenFoundAsync();
        _updateTimer.Start();
    }

    /// <summary>Shows the menu window. A second call brings the open
    /// window to the front. A closed menu holds no window in memory.</summary>
    private void OpenMenu()
    {
        if (_menu is not null)
        {
            _menu.Activate();
            return;
        }
        _menu = new MenuWindow(_host!, _settings!, _characters!,
            () => SettingsStore.Save(_settings!));
        _menu.Closed += (_, _) => _menu = null;
        _menu.Show();
    }

    /// <summary>Offers the update in the tray when a newer release
    /// exists, then stops the repeated check.</summary>
    private async Task OfferUpdateWhenFoundAsync()
    {
        ReleaseInfo? release = await Updater.CheckAsync();
        if (release is not null)
        {
            _updateTimer?.Stop();
            _trayIcon?.OfferUpdate(release);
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
