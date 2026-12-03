using System.Runtime.InteropServices;

namespace Bunlay.App.Interop;

/// <summary>Win32 window-style calls for the pet window.</summary>
public static class WindowServices
{
    private const int GwlExStyle = -20;
    private const long WsExTransparent = 0x00000020;
    private const long WsExToolWindow = 0x00000080;

    /// <summary>Removes the window from the Alt-Tab list.</summary>
    public static void HideFromAltTab(IntPtr handle)
    {
        long style = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr(style | WsExToolWindow));
    }

    /// <summary>Turns click-through on or off.</summary>
    public static void SetClickThrough(IntPtr handle, bool enabled)
    {
        // WS_EX_LAYERED is required for click-through; AllowsTransparency
        // in PetWindow.xaml already sets it.
        long style = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        long newStyle = enabled ? style | WsExTransparent : style & ~WsExTransparent;
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr(newStyle));
    }

    /// <summary>Reads 1 window style value from Windows.</summary>
    /// <returns>The current style bits.</returns>
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    /// <summary>Writes 1 window style value to Windows.</summary>
    /// <returns>The previous style bits.</returns>
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
}
