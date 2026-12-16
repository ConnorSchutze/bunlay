using System.Diagnostics;
using System.Windows.Threading;
using Bunlay.App.Characters;
using Bunlay.App.Settings;
using Bunlay.Core.Characters;

namespace Bunlay.App;

/// <summary>Runs the active pet windows and their shared update timer.</summary>
public sealed class PetHost(AppSettings settings)
{
    // The number of timer ticks each second.
    private const double PollsPerSecond = 30;

    // The start distance between 2 pets, pixels.
    private const double StartSpacing = 96;

    private readonly Dictionary<string, PetWindow> _windows =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly List<CharacterManifest> _parked = [];
    private readonly Stopwatch _clock = new();
    private DispatcherTimer? _timer;
    private bool _paused;
    private bool _clickThrough;

    /// <summary>The click-through state of the pet windows.</summary>
    public bool ClickThrough => _clickThrough;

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
        CharacterSettings character = settings.For(manifest.Name);
        PetWindow window = new() { StartOffset = _windows.Count * StartSpacing };
        window.AttachCharacter(CharacterTuner.Tune(manifest, character));
        window.ApplySettings(
            character.Activity * settings.ActivityMultiplier,
            character.Scale * settings.SizeMultiplier,
            settings.Opacity);
        window.Show();
        window.SetPaused(_paused);
        window.SetClickThrough(_clickThrough);
        _windows[manifest.Name] = window;
        if (_windows.Count == 1)
        {
            StartTimer();
        }
    }

    /// <summary>Closes the character's window and returns its memory. The
    /// last close stops the timer.</summary>
    public void Deactivate(string name)
    {
        if (CloseWindow(name))
        {
            ReleaseMemory();
        }
    }

    /// <summary>Focus hides every pet. The end of focus shows the same
    /// pets again. The stored character choices stay unchanged.</summary>
    public void SetFocused(bool focused)
    {
        if (focused)
        {
            _parked.Clear();
            foreach (PetWindow window in _windows.Values)
            {
                if (window.Manifest is { } manifest)
                {
                    _parked.Add(manifest);
                }
            }
            foreach (CharacterManifest manifest in _parked)
            {
                CloseWindow(manifest.Name);
            }
            ReleaseMemory();
        }
        else
        {
            foreach (CharacterManifest manifest in _parked)
            {
                Activate(manifest);
            }
            _parked.Clear();
        }
    }

    /// <summary>Closes the character's window. The last close stops the
    /// timer.</summary>
    /// <returns>True when a window closed.</returns>
    private bool CloseWindow(string name)
    {
        if (!_windows.Remove(name, out PetWindow? window))
        {
            return false;
        }
        window.Close();
        if (_windows.Count == 0)
        {
            _timer?.Stop();
        }
        return true;
    }

    /// <summary>Runs a collection after the dispatcher finishes the close
    /// work. The decoded sprites hold native memory until the finalizers
    /// run.</summary>
    private static void ReleaseMemory()
    {
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle,
            static () =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            });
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

    /// <summary>Sets how lively 1 pet is. The multiplier for every
    /// character applies on top. An inactive name changes nothing.</summary>
    public void SetActivity(string name, double activity)
    {
        if (_windows.TryGetValue(name, out PetWindow? window))
        {
            window.SetActivity(activity * settings.ActivityMultiplier);
        }
    }

    /// <summary>Scales 1 pet window. The multiplier for every character
    /// applies on top. An inactive name changes nothing.</summary>
    public void SetScale(string name, double scale)
    {
        if (_windows.TryGetValue(name, out PetWindow? window))
        {
            window.SetScale(scale * settings.SizeMultiplier);
        }
    }

    /// <summary>Applies the stored activity, scale, and opacity to every
    /// active pet. A multiplier change calls this.</summary>
    public void ApplyAll()
    {
        foreach ((string name, PetWindow window) in _windows)
        {
            CharacterSettings character = settings.For(name);
            window.SetActivity(character.Activity * settings.ActivityMultiplier);
            window.SetScale(character.Scale * settings.SizeMultiplier);
            window.SetOpacity(settings.Opacity);
        }
    }

    /// <summary>Rebuilds 1 active pet from its manifest and the stored
    /// changes. An inactive name changes nothing.</summary>
    public void Reattach(CharacterManifest manifest)
    {
        if (_windows.TryGetValue(manifest.Name, out PetWindow? window))
        {
            window.AttachCharacter(
                CharacterTuner.Tune(manifest, settings.For(manifest.Name)));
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
