using System.Drawing;
using Microsoft.Win32;
using Media = System.Windows.Media;
using Win = System.Windows;

namespace Bunlay.App;

/// <summary>The design tokens and the theme resolution: 1 named value
/// for each visual decision.</summary>
public static class Theme
{
    /// <summary>The icon font.</summary>
    public const string IconFont = "Segoe Fluent Icons";

    /// <summary>The icon font as a font family.</summary>
    public static readonly Media.FontFamily IconFontFamily = new(IconFont);

    /// <summary>The text font, with a fallback for older Windows.</summary>
    public static readonly Media.FontFamily TextFontFamily =
        new("Segoe UI Variable Text, Segoe UI");

    // The symbols. The moon is drawn geometry, not a font symbol.
    public const string GearGlyph = "";
    public const string RestartGlyph = "";
    public const string PowerGlyph = "";
    public const string CharactersGlyph = "";
    public const string SyncGlyph = "";
    public const string CompletedGlyph = "";

    // The spacing scale unit, in device-independent units, 1/96 inch.
    private const double SpaceUnit = 4;

    // The icon size as a multiple of the menu text size.
    private const double IconEm = 0.95;

    // The menu text size as a multiple of the system menu text size.
    private const double TextEm = 1.15;

    /// <summary>Space on the spacing scale.</summary>
    /// <returns>The length in device-independent units.</returns>
    public static double Space(double units) => units * SpaceUnit;

    /// <summary>The menu text size, derived from the system menu text
    /// size.</summary>
    public static double MenuTextSize =>
        Win.SystemFonts.MenuFontSize * TextEm;

    /// <summary>The menu icon size, derived from the menu text size.</summary>
    public static double MenuIconSize => MenuTextSize * IconEm;

    /// <summary>The corner radius of the menu card.</summary>
    public static Win.CornerRadius MenuCorner => new(Space(2));

    /// <summary>The corner radius of 1 menu row.</summary>
    public static Win.CornerRadius MenuRowCorner => new(Space(1));

    /// <summary>The space around the menu card.</summary>
    public static Win.Thickness MenuMargin => new(0);

    /// <summary>The space between the card edge and the rows.</summary>
    public static Win.Thickness MenuPadding =>
        new(Space(1.25), Space(1.5), Space(1.25), Space(1.5));

    /// <summary>The space inside 1 menu row.</summary>
    public static Win.Thickness MenuRowPadding =>
        new(Space(2), Space(2.25), Space(6), Space(2.25));

    /// <summary>The width of the icon column in a menu row.</summary>
    public static Win.GridLength MenuIconColumn => new(Space(7));

    /// <summary>The space above and below a menu separator line.</summary>
    public static Win.Thickness MenuSeparatorMargin =>
        new(0, Space(1.5), 0, Space(1.5));

    /// <summary>The text size of the menu window. It is larger than the
    /// tray menu text.</summary>
    public static double WindowTextSize => Win.SystemFonts.MenuFontSize * WindowTextEm;
    private const double WindowTextEm = 1.3;

    /// <summary>The corner of the content area, where it meets the side
    /// panel and the title bar.</summary>
    public static Win.CornerRadius ContentCorner => new(Space(2), 0, 0, 0);

    /// <summary>The corner radius of 1 settings section card.</summary>
    public static Win.CornerRadius CardCorner => new(Space(1.5));

    /// <summary>The space between a section card edge and its rows.</summary>
    public static Win.Thickness SectionPadding => new(Space(1));

    /// <summary>The corner radius of 1 row inside a section card.</summary>
    public static Win.CornerRadius CardRowCorner => new(Space(1));

    /// <summary>The space inside 1 row of a section card.</summary>
    public static Win.Thickness CardRowPadding =>
        new(Space(3), Space(2.25), Space(3), Space(2.25));

    // The badge diameter as a fraction of the tray icon side.
    public const float BadgeFraction = 0.45f;

    // The state colors.
    public static readonly Media.Color Success = Media.Color.FromRgb(0xA0, 0xCA, 0x92);
    public static readonly Media.Color Info = Media.Color.FromRgb(0, 120, 212);

    /// <summary>The surface colors of 1 theme.</summary>
    public sealed record Palette(
        Media.Color Sidebar,
        Media.Color Content,
        Media.Color Text,
        Media.Color Hover,
        Media.Color Selected,
        Media.Color Border,
        Media.Color PopupHover,
        Media.Color Card,
        Media.Color CardHover);

    public static readonly Palette Dark = new(
        Sidebar: Media.Color.FromRgb(0x15, 0x16, 0x19),
        Content: Media.Color.FromRgb(0x2D, 0x2D, 0x2D),
        Text: Media.Color.FromRgb(0xE6, 0xE6, 0xE6),
        Hover: Media.Color.FromRgb(0x23, 0x25, 0x2A),
        Selected: Media.Color.FromRgb(0x2E, 0x31, 0x38),
        Border: Media.Color.FromRgb(0x3E, 0x3E, 0x3E),
        PopupHover: Media.Color.FromRgb(0x56, 0x56, 0x56),
        Card: Media.Color.FromRgb(0x33, 0x33, 0x33),
        CardHover: Media.Color.FromRgb(0x3A, 0x3A, 0x3A));

    public static readonly Palette Light = new(
        Sidebar: Media.Color.FromRgb(0xE3, 0xE5, 0xE8),
        Content: Media.Color.FromRgb(0xFF, 0xFF, 0xFF),
        Text: Media.Color.FromRgb(0x1B, 0x1C, 0x1F),
        Hover: Media.Color.FromRgb(0xD7, 0xDA, 0xDE),
        Selected: Media.Color.FromRgb(0xC9, 0xCC, 0xD2),
        Border: Media.Color.FromRgb(0xE1, 0xE2, 0xE5),
        PopupHover: Media.Color.FromRgb(0xDD, 0xE0, 0xE5),
        Card: Media.Color.FromRgb(0xF6, 0xF7, 0xF9),
        CardHover: Media.Color.FromRgb(0xEF, 0xF1, 0xF4));

    /// <summary>Picks the palette of 1 theme.</summary>
    /// <returns>The palette.</returns>
    public static Palette For(bool dark) => dark ? Dark : Light;

    /// <summary>Resolves 1 theme choice. "system" follows the Windows
    /// application theme.</summary>
    /// <returns>True for dark.</returns>
    public static bool IsDark(string theme) =>
        theme == "dark" || (theme != "light" && SystemIsDark());

    /// <summary>Reads the Windows application theme.</summary>
    /// <returns>True when Windows uses the dark application theme.</returns>
    private static bool SystemIsDark()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is 0;
    }

    /// <summary>Converts a color to its GDI form.</summary>
    /// <returns>The GDI color.</returns>
    public static Color Gdi(Media.Color color) =>
        Color.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>Makes a frozen brush from 1 color.</summary>
    /// <returns>The brush.</returns>
    public static Media.SolidColorBrush Brush(Media.Color color) =>
        Frozen(color);

    /// <summary>Makes a brush that no thread can change.</summary>
    /// <returns>The brush.</returns>
    private static Media.SolidColorBrush Frozen(Media.Color color)
    {
        Media.SolidColorBrush brush = new(color);
        brush.Freeze();
        return brush;
    }
}
