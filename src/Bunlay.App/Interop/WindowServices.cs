using System.Runtime.InteropServices;

namespace Bunlay.App.Interop;

/// <summary>Win32 window-style calls for the pet window.</summary>
public static class WindowServices
{
    private const int GwlExStyle = -20;
    private const long WsExTransparent = 0x00000020;
    private const long WsExToolWindow = 0x00000080;

    // DWMWA_USE_IMMERSIVE_DARK_MODE.
    private const int ImmersiveDarkMode = 20;

    // DWMWA_CAPTION_COLOR.
    private const int CaptionColor = 35;

    /// <summary>Removes the window from the Alt-Tab list.</summary>
    public static void HideFromAltTab(IntPtr handle)
    {
        long style = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr(style | WsExToolWindow));
    }

    /// <summary>Turns click-through on or off.</summary>
    public static void SetClickThrough(IntPtr handle, bool enabled)
    {
        // Click-through needs the layered style bit. AllowsTransparency
        // in PetWindow.xaml already sets that bit.
        long style = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        long newStyle = enabled ? style | WsExTransparent : style & ~WsExTransparent;
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr(newStyle));
    }

    /// <summary>Makes the title bar dark or light.</summary>
    public static void SetDarkTitleBar(IntPtr handle, bool dark)
    {
        int value = dark ? 1 : 0;
        _ = DwmSetWindowAttribute(handle, ImmersiveDarkMode,
            ref value, sizeof(int));
    }

    /// <summary>Paints the title bar in 1 color. Windows 10 ignores the
    /// call.</summary>
    public static void SetTitleBarColor(IntPtr handle,
        System.Windows.Media.Color color)
    {
        // The attribute takes the channels in blue-green-red order.
        int value = color.R | (color.G << 8) | (color.B << 16);
        _ = DwmSetWindowAttribute(handle, CaptionColor,
            ref value, sizeof(int));
    }

    /// <summary>Gives a window the foreground.</summary>
    public static void TakeForeground(IntPtr handle)
    {
        _ = SetForegroundWindow(handle);
    }

    /// <summary>Puts a window in the foreground.</summary>
    /// <returns>True on success.</returns>
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr handle);

    /// <summary>Writes 1 composition attribute of a window.</summary>
    /// <returns>An HRESULT; 0 is success.</returns>
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Reads 1 window style value from Windows.</summary>
    /// <returns>The current style bits.</returns>
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    /// <summary>Writes 1 window style value to Windows.</summary>
    /// <returns>The previous style bits.</returns>
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
}
