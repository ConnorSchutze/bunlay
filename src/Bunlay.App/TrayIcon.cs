using System.Drawing;
using System.Windows.Forms;
using Bunlay.App.Settings;
using Bunlay.Core.Characters;

namespace Bunlay.App;

/// <summary>The tray icon and its menu. Owns 1 NotifyIcon.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;

    public TrayIcon(PetHost host, AppSettings settings,
        IReadOnlyList<CharacterManifest> characters, Action save)
    {
        ContextMenuStrip menu = new();

        ToolStripMenuItem character =
            BuildCharacterMenu(host, settings, characters, save);

        ToolStripMenuItem pause = new("Pause") { CheckOnClick = true };
        pause.CheckedChanged += (_, _) => host.SetPaused(pause.Checked);

        ToolStripMenuItem activity = BuildChoiceMenu("Activity",
            [("Calm", 0.5), ("Normal", 1), ("Lively", 2)],
            value => value == settings.Activity,
            value =>
            {
                host.SetActivity(value);
                settings.Activity = value;
                save();
            });

        ToolStripMenuItem size = BuildChoiceMenu("Size",
            [("Small", 0.75), ("Normal", 1), ("Large", 1.5)],
            value => value == settings.Scale,
            value =>
            {
                host.SetScale(value);
                settings.Scale = value;
                save();
            });

        ToolStripMenuItem opacity = BuildChoiceMenu("Opacity",
            [("Solid", 1), ("Soft", 0.75), ("Ghost", 0.5)],
            value => value == settings.Opacity,
            value =>
            {
                host.SetOpacity(value);
                settings.Opacity = value;
                save();
            });

        ToolStripMenuItem clickThrough = new("Click-through") { CheckOnClick = true };
        clickThrough.CheckedChanged += (_, _) => host.SetClickThrough(clickThrough.Checked);

        ToolStripMenuItem quit = new("Quit");
        quit.Click += (_, _) => System.Windows.Application.Current.Shutdown();

        menu.Items.Add(character);
        menu.Items.Add(pause);
        menu.Items.Add(activity);
        menu.Items.Add(size);
        menu.Items.Add(opacity);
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

    /// <summary>Builds the submenu of independent character checks.</summary>
    /// <returns>The submenu, with the active characters checked.</returns>
    private static ToolStripMenuItem BuildCharacterMenu(
        PetHost host,
        AppSettings settings,
        IReadOnlyList<CharacterManifest> characters,
        Action save)
    {
        ToolStripMenuItem submenu = new("Characters");
        foreach (CharacterManifest manifest in characters)
        {
            ToolStripMenuItem item = new(manifest.Name)
            {
                CheckOnClick = true,
                Checked = host.IsActive(manifest.Name),
            };
            item.CheckedChanged += (_, _) =>
            {
                if (item.Checked)
                {
                    host.Activate(manifest);
                }
                else
                {
                    host.Deactivate(manifest.Name);
                }
                settings.ActiveCharacters ??= [];
                settings.ActiveCharacters.RemoveAll(name =>
                    string.Equals(name, manifest.Name,
                        StringComparison.OrdinalIgnoreCase));
                if (item.Checked)
                {
                    settings.ActiveCharacters.Add(manifest.Name);
                }
                save();
            };
            submenu.DropDownItems.Add(item);
        }
        return submenu;
    }

    /// <summary>Builds a submenu of exclusive choices.</summary>
    /// <returns>The submenu, with the current value checked.</returns>
    private static ToolStripMenuItem BuildChoiceMenu<T>(
        string title,
        (string Label, T Value)[] choices,
        Func<T, bool> isCurrent,
        Action<T> apply)
    {
        ToolStripMenuItem submenu = new(title);
        foreach ((string label, T value) in choices)
        {
            ToolStripMenuItem item = new(label) { Checked = isCurrent(value) };
            item.Click += (_, _) =>
            {
                foreach (ToolStripMenuItem other in submenu.DropDownItems)
                {
                    other.Checked = false;
                }
                item.Checked = true;
                apply(value);
            };
            submenu.DropDownItems.Add(item);
        }
        return submenu;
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
