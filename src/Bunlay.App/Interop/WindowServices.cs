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

    /// <summary>
    /// Turns click-through on or off. WS_EX_LAYERED is not set here,
    /// because AllowsTransparency="True" already sets it.
    /// </summary>
    public static void SetClickThrough(IntPtr handle, bool enabled)
    {
        long style = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        long newStyle = enabled ? style | WsExTransparent : style & ~WsExTransparent;
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr(newStyle));
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
}
