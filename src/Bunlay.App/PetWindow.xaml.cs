using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Bunlay.App.Characters;
using Bunlay.App.Interop;
using Bunlay.Core.Characters;
using Bunlay.Core.Engine;

namespace Bunlay.App;

public partial class PetWindow : Window
{
    // The window size at scale 1. The manifest sets it at attach.
    private double _baseSize = 256;

    private IntPtr _handle;
    private double _activity = 1;
    private double _scale = 1;
    private double _opacity = 1;
    private SpriteSheet? _sprites;
    private PetEngine? _engine;
    private string _loadedState = "";
    private (string Animation, string Direction, int Frame) _shown = ("", "", -1);

    public PetWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    /// <summary>The start distance from the right work-area corner.</summary>
    public double StartOffset { get; set; }

    /// <summary>The attached character.</summary>
    public CharacterManifest? Manifest { get; private set; }

    /// <summary>Turns click-through on or off for this window.</summary>
    public void SetClickThrough(bool enabled)
    {
        WindowServices.SetClickThrough(_handle, enabled);
    }

    /// <summary>Stores the start values. The load applies them.</summary>
    public void ApplySettings(double activity, double scale, double opacity)
    {
        _activity = activity;
        _scale = scale;
        _opacity = opacity;
    }

    /// <summary>Pauses or resumes the pet.</summary>
    public void SetPaused(bool paused)
    {
        _engine?.Paused = paused;
    }

    /// <summary>Sets how lively the pet is.</summary>
    public void SetActivity(double activity)
    {
        _activity = activity;
        _engine?.Activity = activity;
    }

    /// <summary>Scales the window. The bottom edge stays in place.</summary>
    public void SetScale(double scale)
    {
        _scale = scale;
        double bottom = Top + Height;
        Width = _baseSize * scale;
        Height = _baseSize * scale;
        Top = bottom - Height;
        Rect area = SystemParameters.WorkArea;
        _engine?.SetBounds(area.Left, area.Right - Width);
    }

    /// <summary>Sets the window opacity.</summary>
    public void SetOpacity(double opacity)
    {
        _opacity = opacity;
        Opacity = opacity;
    }

    /// <summary>Shows the character and starts its behavior. A replaced
    /// character keeps its place, its pause state, and its activity.</summary>
    public void AttachCharacter(CharacterManifest manifest)
    {
        PetEngine? previous = _engine;
        Manifest = manifest;
        _baseSize = manifest.DisplaySize;
        _sprites = new SpriteSheet(manifest);
        _engine = new PetEngine(manifest, new Random());
        if (previous is not null)
        {
            SetScale(_scale);
            _engine.SetPosition(Left);
            _engine.Paused = previous.Paused;
            _engine.Activity = previous.Activity;
        }
        _shown = ("", "", -1);
        _loadedState = "";
        SyncSpriteGroup();
        ShowCurrentFrame();
    }

    /// <summary>Applies the Win32 window styles.</summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        WindowServices.HideFromAltTab(_handle);
    }

    /// <summary>Positions the window and applies the stored settings.</summary>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Rect area = SystemParameters.WorkArea;
        Left = Math.Max(area.Left, area.Right - Width - 32 - StartOffset);
        Top = area.Bottom - Height;
        if (_engine is null)
        {
            return;
        }
        _engine.SetBounds(area.Left, area.Right - Width);
        _engine.SetPosition(Left);
        SetActivity(_activity);
        SetScale(_scale);
        SetOpacity(_opacity);
    }

    /// <summary>Advances the behavior and applies its outputs.</summary>
    public void Tick(double seconds)
    {
        if (_engine is null)
        {
            return;
        }
        _engine.Advance(seconds);
        SyncSpriteGroup();
        if (!_engine.Held)
        {
            Left = _engine.X;
        }
        ShowCurrentFrame();
    }

    /// <summary>Loads the sprite group of the engine state when the
    /// state changes.</summary>
    private void SyncSpriteGroup()
    {
        if (_engine!.State == _loadedState)
        {
            return;
        }
        _loadedState = _engine.State;
        _sprites!.LoadState(_loadedState);
    }

    /// <summary>Updates the image when the frame changes.</summary>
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

    /// <summary>Holds the pet while the mouse drags it. The release puts
    /// the engine at the drop position.</summary>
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
