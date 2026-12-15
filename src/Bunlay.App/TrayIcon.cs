using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Interop;
using Bunlay.App.Interop;
using Bunlay.App.Settings;
using Bunlay.App.Updates;
using ContextMenu = System.Windows.Controls.ContextMenu;
using Media = System.Windows.Media;
using MenuItem = System.Windows.Controls.MenuItem;
using Shapes = System.Windows.Shapes;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Bunlay.App;

/// <summary>The tray icon and its menu. Holds 1 NotifyIcon. The menu is
/// a styled WPF menu; TrayMenu.xaml and Theme.cs define its look.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly Icon _baseIcon;
    private readonly PetHost _host;
    private readonly AppSettings _settings;
    private readonly Action _openMenu;
    private ReleaseInfo? _release;
    private bool _updating;
    private bool _focused;

    /// <summary>Shows the tray icon and connects the click handlers.</summary>
    public TrayIcon(PetHost host, AppSettings settings, Action openMenu)
    {
        _host = host;
        _settings = settings;
        _openMenu = openMenu;
        _baseIcon = LoadIcon();
        _icon = new NotifyIcon
        {
            Text = AppInfo.Name,
            Icon = _baseIcon,
            Visible = true,
        };
        _icon.MouseUp += OnIconMouseUp;
        _icon.DoubleClick += (_, _) => openMenu();
    }

    /// <summary>Shows the menu on a right click.</summary>
    private void OnIconMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            ShowMenu();
        }
    }

    /// <summary>Builds the menu with the current state and opens it at
    /// the cursor.</summary>
    private void ShowMenu()
    {
        System.Windows.Application application = System.Windows.Application.Current;
        ContextMenu menu = new()
        {
            Placement = PlacementMode.MousePoint,
            StaysOpen = false,
            Style = (System.Windows.Style)application.FindResource("TrayMenuStyle"),
        };
        Theme.Palette palette = Theme.For(Theme.IsDark(_settings.Theme));
        Media.SolidColorBrush text = Theme.Brush(palette.Text);
        Media.SolidColorBrush hover = Theme.Brush(palette.PopupHover);
        menu.Background = Theme.Brush(palette.Content);
        menu.BorderBrush = Theme.Brush(palette.Border);
        menu.Foreground = text;
        System.Windows.Style row =
            (System.Windows.Style)application.FindResource("TrayMenuItemStyle");
        menu.Items.Add(Item(row, hover, "Menu", Glyph(Theme.GearGlyph), _openMenu));
        menu.Items.Add(Item(row, hover, _focused ? "Unfocus" : "Focus",
            Moon(_focused, text), ToggleFocus));
        menu.Items.Add(new System.Windows.Controls.Separator
        {
            Style = (System.Windows.Style)application
                .FindResource("TrayMenuSeparatorStyle"),
            Background = menu.BorderBrush,
        });
        menu.Items.Add(_release is null
            ? Item(row, hover, "Up to date", Dot(Theme.Success),
                () => _ = CheckForUpdateAsync())
            : Item(row, hover, $"Update to {_release.Version}", Dot(Theme.Info),
                () => _ = InstallUpdateAsync()));
        menu.Items.Add(Item(row, hover, "Restart", Glyph(Theme.RestartGlyph), Restart));
        menu.Items.Add(Item(row, hover, "Quit", Glyph(Theme.PowerGlyph),
            () => System.Windows.Application.Current.Shutdown()));
        menu.IsOpen = true;
        // The menu closes on an outside click only when it has the
        // foreground.
        if (System.Windows.PresentationSource.FromVisual(menu) is HwndSource source)
        {
            WindowServices.TakeForeground(source.Handle);
        }
    }

    /// <summary>Builds 1 menu row. The Background property carries the
    /// hover color; the template applies it on highlight.</summary>
    /// <returns>The row.</returns>
    private static MenuItem Item(System.Windows.Style style,
        Media.SolidColorBrush hover, string text, object icon, Action action)
    {
        MenuItem item = new()
        {
            Header = text,
            Icon = icon,
            Style = style,
            Background = hover,
        };
        item.Click += (_, _) => action();
        return item;
    }

    /// <summary>Makes 1 icon-font symbol in the menu text color. Every
    /// icon fills the same box, so the icons align.</summary>
    /// <returns>The symbol.</returns>
    private static TextBlock Glyph(string symbol) => new()
    {
        Text = symbol,
        FontFamily = Theme.IconFontFamily,
        FontSize = Theme.MenuIconSize,
        Width = Theme.MenuIconSize,
        TextAlignment = System.Windows.TextAlignment.Center,
    };

    /// <summary>Draws the moon from 1 crescent geometry: filled when
    /// focused, outlined when not. The 2 states stay identical in shape,
    /// size, and direction.</summary>
    /// <returns>The shape.</returns>
    private static Shapes.Path Moon(bool filled, Media.SolidColorBrush brush)
    {
        double s = Theme.MenuIconSize / 16;
        Media.CombinedGeometry crescent = new(Media.GeometryCombineMode.Exclude,
            new Media.EllipseGeometry(
                new System.Windows.Point(8 * s, 8 * s), 5.35 * s, 5.35 * s),
            new Media.EllipseGeometry(
                new System.Windows.Point(12 * s, 5.7 * s), 5.35 * s, 5.35 * s));
        Shapes.Path shape = new()
        {
            Data = crescent,
            Width = Theme.MenuIconSize,
            Height = Theme.MenuIconSize,
        };
        if (filled)
        {
            shape.Fill = brush;
        }
        else
        {
            shape.Stroke = brush;
            shape.StrokeThickness = 1.25 * s;
        }
        return shape;
    }

    /// <summary>Makes 1 small filled circle, centered in the shared icon
    /// box.</summary>
    /// <returns>The boxed circle.</returns>
    private static System.Windows.Controls.Grid Dot(Media.Color color)
    {
        System.Windows.Controls.Grid box = new() { Width = Theme.MenuIconSize };
        box.Children.Add(new Shapes.Ellipse
        {
            Width = Theme.Space(2.25),
            Height = Theme.Space(2.25),
            Fill = Theme.Brush(color),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        });
        return box;
    }

    /// <summary>Hides every pet, or shows them again.</summary>
    private void ToggleFocus()
    {
        _focused = !_focused;
        _host.SetFocused(_focused);
    }

    /// <summary>Starts a new instance and ends this one.</summary>
    private static void Restart()
    {
        if (Environment.ProcessPath is string path)
        {
            _ = Process.Start(path);
        }
        System.Windows.Application.Current.Shutdown();
    }

    /// <summary>Looks for a newer release and reports the result. The
    /// notifications answer the update-row click.</summary>
    private async Task CheckForUpdateAsync()
    {
        ReleaseInfo? release = await Updater.CheckAsync();
        if (release is not null)
        {
            OfferUpdate(release);
            ShowNotification($"Version {release.Version} is ready to install.");
        }
        else
        {
            ShowNotification($"{AppInfo.Name} is up to date.");
        }
    }

    /// <summary>Downloads and installs the offered update. A second click
    /// during the download changes nothing.</summary>
    private async Task InstallUpdateAsync()
    {
        if (_release is null || _updating)
        {
            return;
        }
        _updating = true;
        try
        {
            await Updater.DownloadAndInstallAsync(_release);
        }
        catch (Exception)
        {
            _updating = false;
            ShowNotification("The update download failed.");
        }
    }

    /// <summary>Turns the update row into the install action and puts
    /// the badge on the tray icon. No notification: no user action
    /// causes this call.</summary>
    public void OfferUpdate(ReleaseInfo release)
    {
        _release = release;
        ShowBadge();
    }

    /// <summary>Draws the update badge: a dot at the bottom right of the
    /// tray icon.</summary>
    private void ShowBadge()
    {
        int size = SystemInformation.SmallIconSize.Width;
        using Bitmap image = new(size, size);
        using (Graphics graphics = Graphics.FromImage(image))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using Bitmap frame = IconFrame(size);
            graphics.DrawImage(frame, new Rectangle(0, 0, size, size));
            float diameter = size * Theme.BadgeFraction;
            using SolidBrush brush = new(Theme.Gdi(Theme.Info));
            graphics.FillEllipse(brush,
                size - diameter, size - diameter, diameter, diameter);
        }
        IntPtr handle = image.GetHicon();
        try
        {
            using Icon badged = Icon.FromHandle(handle);
            _icon.Icon = (Icon)badged.Clone();
        }
        finally
        {
            _ = DestroyIcon(handle);
        }
    }

    /// <summary>Releases an icon handle.</summary>
    /// <returns>True on success.</returns>
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    /// <summary>Shows a short notification near the tray.</summary>
    public void ShowNotification(string text)
    {
        _icon.ShowBalloonTip(5000, AppInfo.Name, text, ToolTipIcon.None);
    }

    /// <summary>Removes the icon from the tray.</summary>
    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    /// <summary>The path of the application icon file, beside the
    /// executable file.</summary>
    private static string IconPath =>
        Path.Combine(AppContext.BaseDirectory, "Assets", "bunlay.ico");

    /// <summary>Loads the application icon.</summary>
    /// <returns>The icon.</returns>
    /// <exception cref="FileNotFoundException">The icon file is absent.</exception>
    private static Icon LoadIcon() => new(IconPath);

    /// <summary>Reads the smallest icon frame with a side not below the
    /// given size. The frames hold PNG data that the Icon class cannot
    /// rasterize.</summary>
    /// <returns>The frame image. The caller disposes it.</returns>
    private static Bitmap IconFrame(int size)
    {
        byte[] bytes = File.ReadAllBytes(IconPath);
        int count = BitConverter.ToUInt16(bytes, 4);
        int bestOffset = 0;
        int bestLength = 0;
        int bestSide = 0;
        for (int i = 0; i < count; i++)
        {
            int entry = 6 + (i * 16);
            // A stored width of 0 means 256.
            int side = bytes[entry] == 0 ? 256 : bytes[entry];
            bool better = bestSide < size
                ? side > bestSide
                : side >= size && side < bestSide;
            if (better)
            {
                bestSide = side;
                bestLength = BitConverter.ToInt32(bytes, entry + 8);
                bestOffset = BitConverter.ToInt32(bytes, entry + 12);
            }
        }
        using MemoryStream stream = new(bytes, bestOffset, bestLength);
        return new Bitmap(stream);
    }
}
