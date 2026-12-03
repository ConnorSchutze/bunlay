using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Bunlay.App.Characters;
using Bunlay.App.Interop;
using Bunlay.Core.Characters;
using Bunlay.Core.Engine;

namespace Bunlay.App;

public partial class PetWindow : Window
{
    // How often the pet looks for a due update.
    private const double PollsPerSecond = 30;

    private IntPtr _handle;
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

    /// <summary>Pauses or resumes the pet.</summary>
    public void SetPaused(bool paused)
    {
        if (_engine is not null)
        {
            _engine.Paused = paused;
        }
    }

    /// <summary>Sets how lively the pet is.</summary>
    public void SetActivity(double activity)
    {
        if (_engine is not null)
        {
            _engine.Activity = activity;
        }
    }

    /// <summary>Shows the character and starts its behavior.</summary>
    public void AttachCharacter(CharacterManifest manifest)
    {
        _sprites = new SpriteSheet(manifest);
        _engine = new PetEngine(manifest, new Random());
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
