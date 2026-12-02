using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Bunlay.App.Interop;

namespace Bunlay.App;

public partial class PetWindow : Window
{
    private IntPtr _handle;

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
