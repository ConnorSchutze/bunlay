using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Bunlay.App.Characters;
using Bunlay.App.Interop;
using Bunlay.App.Settings;
using Bunlay.Core.Characters;
using Bunlay.Core.Engine;

namespace Bunlay.App;

public partial class PetWindow : Window
{
    // How often the pet looks for a due update.
    private const double PollsPerSecond = 30;

    // The window size at scale 1, equal to the size in PetWindow.xaml.
    private const double BaseSize = 256;

    private IntPtr _handle;
    private AppSettings? _settings;
    private SpriteSheet? _sprites;
    private PetEngine? _engine;
    private (string Animation, string Direction, int Frame) _shown = ("", "", -1);
    private readonly Stopwatch _clock = new();
    private DispatcherTimer? _timer;

    public PetWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    /// <summary>Turns click-through on or off for this window.</summary>
    public void SetClickThrough(bool enabled)
    {
        WindowServices.SetClickThrough(_handle, enabled);
    }

    /// <summary>Applies the stored settings when the window loads.</summary>
    public void ApplySettings(AppSettings settings)
    {
        _settings = settings;
    }

    /// <summary>Pauses or resumes the pet.</summary>
    public void SetPaused(bool paused)
    {
        _engine?.Paused = paused;
    }

    /// <summary>Sets how lively the pet is.</summary>
    public void SetActivity(double activity)
    {
        _engine?.Activity = activity;
    }

    /// <summary>Scales the window. The bottom edge stays in place.</summary>
    public void SetScale(double scale)
    {
        double bottom = Top + Height;
        Width = BaseSize * scale;
        Height = BaseSize * scale;
        Top = bottom - Height;
        Rect area = SystemParameters.WorkArea;
        _engine?.SetBounds(area.Left, area.Right - Width);
    }

    /// <summary>Sets the window opacity.</summary>
    public void SetOpacity(double opacity)
    {
        Opacity = opacity;
    }

    /// <summary>Shows the character and starts its behavior. A replaced
    /// character keeps its place, its pause state, and its activity.</summary>
    public void AttachCharacter(CharacterManifest manifest)
    {
        PetEngine? previous = _engine;
        _sprites = new SpriteSheet(manifest);
        _engine = new PetEngine(manifest, new Random());
        if (previous is not null)
        {
            Rect area = SystemParameters.WorkArea;
            _engine.SetBounds(area.Left, area.Right - Width);
            _engine.SetPosition(Left);
            _engine.Paused = previous.Paused;
            _engine.Activity = previous.Activity;
        }
        _shown = ("", "", -1);
        ShowCurrentFrame();
    }

    /// <summary>Applies the Win32 window styles.</summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        WindowServices.HideFromAltTab(_handle);
    }

    /// <summary>Positions the window, then starts the update timer.</summary>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Rect area = SystemParameters.WorkArea;
        Left = area.Right - Width - 32;
        Top = area.Bottom - Height;
        if (_engine is null)
        {
            return;
        }
        _engine.SetBounds(area.Left, area.Right - Width);
        _engine.SetPosition(Left);
        if (_settings is not null)
        {
            SetActivity(_settings.Activity);
            SetScale(_settings.Scale);
            SetOpacity(_settings.Opacity);
        }
        _clock.Restart();
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromSeconds(1.0 / PollsPerSecond),
        };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    /// <summary>Advances the behavior and applies its outputs.</summary>
    private void OnTick(object? sender, EventArgs e)
    {
        _engine!.Advance(_clock.Elapsed.TotalSeconds);
        _clock.Restart();
        if (!_engine.Held)
        {
            Left = _engine.X;
        }
        ShowCurrentFrame();
    }

    /// <summary>Updates the image when the frame changed.</summary>
    private void ShowCurrentFrame()
    {
        (string Animation, string Direction, int Frame) frame =
            (_engine!.AnimationName, _engine.Direction, _engine.FrameIndex);
        if (frame == _shown)
        {
            return;
        }
        SpriteImage.Source = _sprites!.Frame(frame.Animation, frame.Direction, frame.Frame);
        _shown = frame;
    }

    /// <summary>Holds the pet, moves it with the mouse, then releases it.</summary>
    private void OnDragStart(object sender, MouseButtonEventArgs e)
    {
        _engine?.Hold();
        DragMove();
        if (_engine is null)
        {
            return;
        }
        _engine.SetPosition(Left);
        _engine.Release();
    }
}
