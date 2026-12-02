using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Bunlay.App.Characters;
using Bunlay.App.Interop;
using Bunlay.Core.Animation;
using Bunlay.Core.Characters;

namespace Bunlay.App;

public partial class PetWindow : Window
{
    // How often the animation looks for a due frame.
    private const double PollsPerSecond = 30;

    private IntPtr _handle;
    private SpriteSheet? _sprites;
    private AnimationPlayer? _player;
    private string _animationName = ManifestLoader.RequiredAnimation;
    private string _direction = "front";
    private int _lastFrame = -1;
    private readonly Stopwatch _clock = new();
    private DispatcherTimer? _timer;

    public PetWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    /// <summary>Shows the character and starts its idle animation.</summary>
    public void AttachCharacter(CharacterManifest manifest)
    {
        _sprites = new SpriteSheet(manifest);
        AnimationSpec idle = manifest.Animations[ManifestLoader.RequiredAnimation];
        _player = new AnimationPlayer(idle);
        _animationName = ManifestLoader.RequiredAnimation;
        _direction = idle.Directions[0];
        ShowFrame(0);

        _clock.Restart();
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromSeconds(1.0 / PollsPerSecond),
        };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _player!.Advance(_clock.Elapsed.TotalSeconds);
        _clock.Restart();
        int frame = _player.FrameIndex;
        if (frame != _lastFrame)
        {
            ShowFrame(frame);
        }
    }

    private void ShowFrame(int frame)
    {
        SpriteImage.Source = _sprites!.Frame(_animationName, _direction, frame);
        _lastFrame = frame;
    }

    /// <summary>Turns click-through on or off for this window.</summary>
    public void SetClickThrough(bool enabled)
    {
        WindowServices.SetClickThrough(_handle, enabled);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        WindowServices.HideFromAltTab(_handle);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Start above the taskbar, near the right screen edge.
        Rect area = SystemParameters.WorkArea;
        Left = area.Right - Width - 32;
        Top = area.Bottom - Height;
    }

    private void OnDragStart(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }
}
