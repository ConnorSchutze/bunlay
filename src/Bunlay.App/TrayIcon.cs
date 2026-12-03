using System.Drawing;
using System.Windows.Forms;

namespace Bunlay.App;

/// <summary>The tray icon and its menu. Owns 1 NotifyIcon.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;

    public TrayIcon(PetWindow window)
    {
        ContextMenuStrip menu = new();

        ToolStripMenuItem pause = new("Pause") { CheckOnClick = true };
        pause.CheckedChanged += (_, _) => window.SetPaused(pause.Checked);

        ToolStripMenuItem activity = BuildActivityMenu(window);

        ToolStripMenuItem clickThrough = new("Click-through") { CheckOnClick = true };
        clickThrough.CheckedChanged += (_, _) => window.SetClickThrough(clickThrough.Checked);

        ToolStripMenuItem quit = new("Quit");
        quit.Click += (_, _) => System.Windows.Application.Current.Shutdown();

        menu.Items.Add(pause);
        menu.Items.Add(activity);
        menu.Items.Add(clickThrough);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(quit);

        _icon = new NotifyIcon
        {
            Text = AppInfo.Name,
            Icon = DrawPlaceholderIcon(),
            ContextMenuStrip = menu,
            Visible = true,
        };
    }

    /// <summary>Builds the activity submenu with 1 checked level.</summary>
    /// <returns>The submenu.</returns>
    private static ToolStripMenuItem BuildActivityMenu(PetWindow window)
    {
        ToolStripMenuItem activity = new("Activity");
        (string Label, double Value)[] levels = [("Calm", 0.5), ("Normal", 1), ("Lively", 2)];
        foreach ((string label, double value) in levels)
        {
            ToolStripMenuItem item = new(label) { Checked = value == 1 };
            item.Click += (_, _) =>
            {
                foreach (ToolStripMenuItem other in activity.DropDownItems)
                {
                    other.Checked = false;
                }
                item.Checked = true;
                window.SetActivity(value);
            };
            activity.DropDownItems.Add(item);
        }
        return activity;
    }

    /// <summary>Shows a short notification near the tray.</summary>
    public void ShowNotification(string text)
    {
        _icon.ShowBalloonTip(5000, AppInfo.Name, text, ToolTipIcon.Warning);
    }

    /// <summary>Removes the icon from the tray.</summary>
    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    /// <summary>Draws the icon in code until a real icon file exists.</summary>
    /// <returns>A 16 by 16 icon.</returns>
    private static Icon DrawPlaceholderIcon()
    {
        // The icon handle stays alive for the process lifetime; Windows
        // frees it at process exit.
        using Bitmap bitmap = new(16, 16);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.FillEllipse(Brushes.Pink, 1, 1, 14, 14);
        return Icon.FromHandle(bitmap.GetHicon());
    }
}
