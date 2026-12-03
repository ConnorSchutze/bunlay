using System.Diagnostics;
using System.Windows.Threading;
using Bunlay.App.Settings;
using Bunlay.Core.Characters;

namespace Bunlay.App;

/// <summary>Runs the active pet windows and their shared update timer.</summary>
public sealed class PetHost(AppSettings settings)
{
    // How often the pets look for a due update.
    private const double PollsPerSecond = 30;

    // The start distance between 2 pets, pixels.
    private const double StartSpacing = 96;

    private readonly Dictionary<string, PetWindow> _windows =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Stopwatch _clock = new();
    private DispatcherTimer? _timer;
    private bool _paused;
    private bool _clickThrough;

    /// <summary>Reports whether the named character has a window.</summary>
    /// <returns>True when the character is active.</returns>
    public bool IsActive(string name) => _windows.ContainsKey(name);

    /// <summary>Shows the character. The first window starts the timer.</summary>
    public void Activate(CharacterManifest manifest)
    {
        if (_windows.ContainsKey(manifest.Name))
        {
            return;
        }
        PetWindow window = new() { StartOffset = _windows.Count * StartSpacing };
        window.AttachCharacter(manifest);
        window.ApplySettings(settings);
        window.Show();
        window.SetPaused(_paused);
        window.SetClickThrough(_clickThrough);
        _windows[manifest.Name] = window;
        if (_windows.Count == 1)
        {
            StartTimer();
        }
    }

    /// <summary>Closes the character's window. The last close stops the
    /// timer.</summary>
    public void Deactivate(string name)
    {
        if (!_windows.Remove(name, out PetWindow? window))
        {
            return;
        }
        window.Close();
        if (_windows.Count == 0)
        {
            _timer?.Stop();
        }
    }

    /// <summary>Pauses or resumes every pet.</summary>
    public void SetPaused(bool paused)
    {
        _paused = paused;
        foreach (PetWindow window in _windows.Values)
        {
            window.SetPaused(paused);
        }
    }

    /// <summary>Sets how lively every pet is.</summary>
    public void SetActivity(double activity)
    {
        foreach (PetWindow window in _windows.Values)
        {
            window.SetActivity(activity);
        }
    }

    /// <summary>Scales every pet window.</summary>
    public void SetScale(double scale)
    {
        foreach (PetWindow window in _windows.Values)
        {
            window.SetScale(scale);
        }
    }

    /// <summary>Sets the opacity of every pet window.</summary>
    public void SetOpacity(double opacity)
    {
        foreach (PetWindow window in _windows.Values)
        {
            window.SetOpacity(opacity);
        }
    }

    /// <summary>Turns click-through on or off for every pet window.</summary>
    public void SetClickThrough(bool enabled)
    {
        _clickThrough = enabled;
        foreach (PetWindow window in _windows.Values)
        {
            window.SetClickThrough(enabled);
        }
    }

    /// <summary>Starts the timer with a fresh clock.</summary>
    private void StartTimer()
    {
        if (_timer is null)
        {
            _timer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromSeconds(1.0 / PollsPerSecond),
            };
            _timer.Tick += OnTick;
        }
        _clock.Restart();
        _timer.Start();
    }

    /// <summary>Advances every pet by the elapsed time.</summary>
    private void OnTick(object? sender, EventArgs e)
    {
        double seconds = _clock.Elapsed.TotalSeconds;
        _clock.Restart();
        foreach (PetWindow window in _windows.Values)
        {
            window.Tick(seconds);
        }
    }
}
