using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Bunlay.App.Characters;
using Bunlay.App.Interop;
using Bunlay.App.Settings;
using Bunlay.App.Updates;
using Bunlay.Core.Characters;
using Bunlay.Core.Settings;

namespace Bunlay.App;

/// <summary>The menu window. It holds every customization control and
/// exists only while open.</summary>
public partial class MenuWindow : Window
{
    private readonly PetHost _host;
    private readonly AppSettings _settings;
    private readonly List<CharacterManifest> _characters;
    private readonly Action _save;
    private IntPtr _handle;
    private string? _pickedName;
    private bool _syncing = true;

    public MenuWindow(PetHost host, AppSettings settings,
        List<CharacterManifest> characters, Action save)
    {
        _host = host;
        _settings = settings;
        _characters = characters;
        _save = save;
        InitializeComponent();
        Title = AppInfo.Name;
        Icon = BitmapFrame.Create(new Uri(Path.Combine(
            AppContext.BaseDirectory, "Assets", "bunlay.ico")));
        ApplyTheme(settings.Theme);

        OpacityField.Minimum = SettingDefinitions.Opacity.Min;
        OpacityField.Maximum = SettingDefinitions.Opacity.Max;
        OpacityField.Value = settings.Opacity;
        OpacityField.Applied += _host.SetOpacity;
        OpacityField.Committed += value =>
        {
            _settings.Opacity = value;
            _save();
        };

        SizeMultiplierField.Minimum = SettingDefinitions.SizeMultiplier.Min;
        SizeMultiplierField.Maximum = SettingDefinitions.SizeMultiplier.Max;
        SizeMultiplierField.Value = settings.SizeMultiplier;
        SizeMultiplierField.Applied += value =>
        {
            _settings.SizeMultiplier = value;
            _host.ApplyAll();
            if (Picked() is { } manifest)
            {
                UpdateScaleNote(manifest, SizeField.Value);
            }
        };
        SizeMultiplierField.Committed += value =>
        {
            _settings.SizeMultiplier = value;
            _save();
        };

        ActivityMultiplierField.Minimum = SettingDefinitions.ActivityMultiplier.Min;
        ActivityMultiplierField.Maximum = SettingDefinitions.ActivityMultiplier.Max;
        ActivityMultiplierField.Value = settings.ActivityMultiplier;
        ActivityMultiplierField.Applied += value =>
        {
            _settings.ActivityMultiplier = value;
            _host.ApplyAll();
        };
        ActivityMultiplierField.Committed += value =>
        {
            _settings.ActivityMultiplier = value;
            _save();
        };

        ActivityField.Minimum = SettingDefinitions.Activity.Min;
        ActivityField.Maximum = SettingDefinitions.Activity.Max;
        ActivityField.Applied += value =>
        {
            if (Picked() is { } manifest)
            {
                _host.SetActivity(manifest.Name, value);
            }
        };
        ActivityField.Committed += value =>
        {
            if (Picked() is { } manifest)
            {
                _settings.For(manifest.Name).Activity = value;
                _save();
            }
        };

        SizeField.Minimum = SettingDefinitions.Scale.Min;
        SizeField.Maximum = SettingDefinitions.Scale.Max;
        SizeField.Applied += value =>
        {
            if (Picked() is { } manifest)
            {
                _host.SetScale(manifest.Name, value);
                UpdateScaleNote(manifest, value);
            }
        };
        SizeField.Committed += value =>
        {
            if (Picked() is { } manifest)
            {
                _settings.For(manifest.Name).Scale = value;
                _save();
            }
        };

        RefreshUpdateCard();
        ClickThroughBox.IsChecked = _host.ClickThrough;
        AutoStartBox.IsChecked = AutoStart.IsEnabled();
        ThemePicker.SelectedIndex = settings.Theme switch
        {
            "light" => 1,
            "dark" => 2,
            _ => 0,
        };
        CharacterPicker.AddHandler(TextBoxBase.TextChangedEvent,
            new TextChangedEventHandler(OnPickerTextChanged));
        _syncing = false;
        RebuildPicker();
        if (CharacterPicker.Items.Count > 0)
        {
            CharacterPicker.SelectedIndex = 0;
        }
    }

    /// <summary>Asks for a character file and imports it.</summary>
    private void OnImportBrowse(object sender, RoutedEventArgs e)
    {
        Microsoft.Win32.OpenFileDialog dialog = new()
        {
            Title = "Import character",
            Filter = "Character (manifest.json, *.zip)|manifest.json;*.zip",
        };
        if (dialog.ShowDialog(this) == true)
        {
            ImportPath(dialog.FileName);
        }
    }

    /// <summary>Imports every dropped path.</summary>
    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            foreach (string path in paths)
            {
                ImportPath(path);
            }
        }
    }

    /// <summary>Imports 1 character and shows the pet. A failed import
    /// shows its errors and changes nothing.</summary>
    private void ImportPath(string path)
    {
        try
        {
            CharacterManifest manifest = Install(path);
            _characters.Add(manifest);
            _settings.ActiveCharacters ??= [];
            _settings.ActiveCharacters.Add(manifest.Name);
            _save();
            _host.Activate(manifest);
            ShowNewCharacter(manifest);
        }
        catch (ManifestException exception)
        {
            MessageBox.Show(this,
                FormatFailure(path, exception.Errors), AppInfo.Name);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, AppInfo.Name);
        }
    }

    /// <summary>Routes 1 path to the matching import.</summary>
    /// <returns>The manifest of the installed character.</returns>
    /// <exception cref="ImportException">The path is not a character
    /// folder, a manifest file, or a zip archive.</exception>
    private CharacterManifest Install(string path)
    {
        if (Directory.Exists(path))
        {
            return CharacterImporter.Import(path, _characters);
        }
        if (string.Equals(Path.GetFileName(path), "manifest.json",
            StringComparison.OrdinalIgnoreCase))
        {
            return CharacterImporter.Import(
                Path.GetDirectoryName(path)!, _characters);
        }
        if (string.Equals(Path.GetExtension(path), ".zip",
            StringComparison.OrdinalIgnoreCase))
        {
            return CharacterImporter.ImportArchive(path, _characters);
        }
        throw new ImportException(
            "The path is not a character folder, a manifest file, or a zip archive.");
    }

    /// <summary>Formats 1 broken character for display.</summary>
    /// <returns>The path and its errors as a list.</returns>
    private static string FormatFailure(string path, IReadOnlyList<string> errors) =>
        $"The character at '{path}' is not valid:" + Environment.NewLine
        + "- " + string.Join(Environment.NewLine + "- ", errors);

    /// <summary>Shows a character that arrived while the window was open,
    /// and picks it.</summary>
    private void ShowNewCharacter(CharacterManifest manifest)
    {
        RebuildPicker();
        CharacterPicker.SelectedItem = DisplayOf(manifest);
    }

    /// <summary>The name this window shows for 1 character.</summary>
    /// <returns>The stored name, or the manifest name.</returns>
    private string DisplayOf(CharacterManifest manifest) =>
        _settings.For(manifest.Name).DisplayName ?? manifest.Name;

    /// <summary>Finds the manifest of the picked character.</summary>
    /// <returns>The manifest, or null when nothing is picked.</returns>
    private CharacterManifest? Picked() =>
        _pickedName is null
            ? null
            : _characters.FirstOrDefault(manifest =>
                string.Equals(DisplayOf(manifest), _pickedName,
                    StringComparison.OrdinalIgnoreCase)
                || string.Equals(manifest.Name, _pickedName,
                    StringComparison.OrdinalIgnoreCase));

    /// <summary>Fills the picker with every character and restores the
    /// picked one.</summary>
    private void RebuildPicker()
    {
        _syncing = true;
        CharacterPicker.Items.Clear();
        foreach (CharacterManifest manifest in _characters)
        {
            CharacterPicker.Items.Add(DisplayOf(manifest));
        }
        CharacterPicker.SelectedItem = _pickedName;
        _syncing = false;
    }

    /// <summary>Narrows the picker list while the user types. The picked
    /// character keeps its settings on screen.</summary>
    private void OnPickerTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncing)
        {
            return;
        }
        string query = CharacterPicker.Text;
        if (string.Equals(query, _pickedName, StringComparison.OrdinalIgnoreCase))
        {
            RebuildPicker();
            return;
        }
        _syncing = true;
        CharacterPicker.Items.Clear();
        foreach (CharacterManifest manifest in _characters)
        {
            if (DisplayOf(manifest).Contains(query.Trim(),
                StringComparison.OrdinalIgnoreCase))
            {
                CharacterPicker.Items.Add(DisplayOf(manifest));
            }
        }
        CharacterPicker.Text = query;
        _syncing = false;
        CharacterPicker.IsDropDownOpen = true;
        if (CharacterPicker.Template.FindName(
            "PART_EditableTextBox", CharacterPicker) is TextBox editor)
        {
            editor.CaretIndex = query.Length;
        }
    }

    /// <summary>Restores the full list when the closed-dropdown arrow
    /// opens it without a search.</summary>
    private void OnPickerOpened(object sender, EventArgs e)
    {
        if (string.Equals(CharacterPicker.Text, _pickedName,
            StringComparison.OrdinalIgnoreCase))
        {
            RebuildPicker();
        }
    }

    private void OnCharacterPicked(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || CharacterPicker.SelectedItem is not string name)
        {
            return;
        }
        _pickedName = name;
        RefreshPicked();
    }

    /// <summary>Shows the picked character's settings.</summary>
    private void RefreshPicked()
    {
        CharacterManifest? manifest = Picked();
        PerCharacter.IsEnabled = manifest is not null;
        if (manifest is null)
        {
            return;
        }
        CharacterSettings character = _settings.For(manifest.Name);
        HeaderName.Text = DisplayOf(manifest);
        ShowPortrait(manifest);
        NameBox.Text = DisplayOf(manifest);
        DisplaySizeBox.Text = (character.DisplaySize ?? manifest.DisplaySize)
            .ToString(CultureInfo.InvariantCulture);
        _syncing = true;
        ActiveBox.IsChecked = _host.IsActive(manifest.Name);
        _syncing = false;
        ActivityField.Value = character.Activity;
        SizeField.Value = character.Scale;
        UpdateScaleNote(manifest, character.Scale);
        BuildBehaviorRows(manifest, character);
        BuildFidgetRows(manifest, character);
    }

    // The widths of 1 numeric column and 1 dropdown column.
    private const double NumberColumn = 68;
    private const double PickColumn = 118;

    /// <summary>Fills the action rows: the column titles, the idle row,
    /// then 1 row per action.</summary>
    private void BuildBehaviorRows(
        CharacterManifest manifest, CharacterSettings character)
    {
        double[] widths = [NumberColumn, NumberColumn, NumberColumn];
        BehaviorRows.Children.Clear();
        BehaviorRows.Children.Add(TableRow(widths, false,
            Head("Action", first: true),
            Head("Chance"), Head("Min (s)"), Head("Max (s)")));
        double idleMin = character.IdleMinSeconds
            ?? manifest.Idle?.MinSeconds ?? 20;
        double idleMax = character.IdleMaxSeconds
            ?? manifest.Idle?.MaxSeconds ?? 90;
        BehaviorRows.Children.Add(TableRow(widths, true,
            new TextBlock
            {
                Text = "Idle",
                VerticalAlignment = VerticalAlignment.Center,
            },
            null,
            ChangeBox(idleMin, manifest.Idle?.MinSeconds ?? 20,
                SettingDefinitions.Seconds,
                value => character.IdleMinSeconds = value, manifest),
            ChangeBox(idleMax, manifest.Idle?.MaxSeconds ?? 90,
                SettingDefinitions.Seconds,
                value => character.IdleMaxSeconds = value, manifest)));
        foreach ((string name, BehaviorSpec spec) in manifest.Behaviors)
        {
            character.Behaviors.TryGetValue(name, out BehaviorOverride? entry);
            BehaviorRows.Children.Add(TableRow(widths, true,
                NameCell(entry?.DisplayName ?? name, name, value =>
                {
                    BehaviorEntry(character, name).DisplayName = value;
                    CommitManifestChanges(manifest, reattach: false);
                    BuildFidgetRows(manifest, character);
                }),
                ChangeBox(entry?.Weight ?? spec.Weight, spec.Weight,
                    SettingDefinitions.Weight,
                    value => BehaviorEntry(character, name).Weight = value,
                    manifest),
                ChangeBox(entry?.MinSeconds ?? spec.MinSeconds, spec.MinSeconds,
                    SettingDefinitions.Seconds,
                    value => BehaviorEntry(character, name).MinSeconds = value,
                    manifest),
                ChangeBox(entry?.MaxSeconds ?? spec.MaxSeconds, spec.MaxSeconds,
                    SettingDefinitions.Seconds,
                    value => BehaviorEntry(character, name).MaxSeconds = value,
                    manifest)));
        }
    }

    /// <summary>Finds the stored changes of 1 action, or starts an empty
    /// entry.</summary>
    /// <returns>The entry.</returns>
    private static BehaviorOverride BehaviorEntry(
        CharacterSettings character, string name) =>
        character.Behaviors.TryGetValue(name, out BehaviorOverride? entry)
            ? entry
            : character.Behaviors[name] = new BehaviorOverride();

    /// <summary>Finds the stored changes of 1 fidget, or starts an empty
    /// entry.</summary>
    /// <returns>The entry.</returns>
    private static FidgetOverride FidgetEntry(
        CharacterSettings character, string name) =>
        character.Fidgets.TryGetValue(name, out FidgetOverride? entry)
            ? entry
            : character.Fidgets[name] = new FidgetOverride();

    /// <summary>Fills the fidget rows: the column titles, then 1 row per
    /// fidget.</summary>
    private void BuildFidgetRows(
        CharacterManifest manifest, CharacterSettings character)
    {
        FidgetRows.Children.Clear();
        if (manifest.Fidgets is null || manifest.Fidgets.Count == 0)
        {
            return;
        }
        double[] widths = [PickColumn, NumberColumn, NumberColumn];
        FidgetRows.Children.Add(TableRow(widths, false,
            Head("Fidget", first: true),
            Head("During"), Head("Min (s)"), Head("Max (s)")));
        foreach ((string name, FidgetSpec spec) in manifest.Fidgets)
        {
            character.Fidgets.TryGetValue(name, out FidgetOverride? entry);
            FidgetRows.Children.Add(TableRow(widths, true,
                NameCell(entry?.DisplayName ?? name, name, value =>
                {
                    FidgetEntry(character, name).DisplayName = value;
                    CommitManifestChanges(manifest, reattach: false);
                }),
                DuringBox(manifest, character, name, spec),
                ChangeBox(entry?.MinSeconds ?? spec.MinSeconds, spec.MinSeconds,
                    SettingDefinitions.Seconds,
                    value => FidgetEntry(character, name).MinSeconds = value,
                    manifest),
                ChangeBox(entry?.MaxSeconds ?? spec.MaxSeconds, spec.MaxSeconds,
                    SettingDefinitions.Seconds,
                    value => FidgetEntry(character, name).MaxSeconds = value,
                    manifest)));
        }
    }

    /// <summary>Builds 1 table row: a star name column, then the given
    /// cells in fixed columns. A null cell leaves its column empty.</summary>
    /// <returns>The row, with a hover surface for a value row.</returns>
    private Border TableRow(double[] widths, bool hover,
        params FrameworkElement?[] cells)
    {
        Grid grid = new();
        grid.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(1, GridUnitType.Star),
        });
        foreach (double width in widths)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(width),
            });
        }
        for (int column = 0; column < cells.Length; column++)
        {
            if (cells[column] is { } cell)
            {
                Grid.SetColumn(cell, column);
                grid.Children.Add(cell);
            }
        }
        Border row = new() { Child = grid };
        if (hover)
        {
            row.Style = (Style)FindResource("HoverRow");
        }
        else
        {
            row.Padding = Theme.CardRowPadding;
        }
        return row;
    }

    /// <summary>Builds 1 column title, left-aligned over its column.</summary>
    /// <returns>The title.</returns>
    private static TextBlock Head(string text, bool first = false) => new()
    {
        Text = text,
        FontSize = 12,
        FontWeight = FontWeights.SemiBold,
        Opacity = 0.75,
        Margin = first ? new Thickness(0) : new Thickness(8, 0, 0, 0),
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Builds 1 editable name cell that stores a shown name. An
    /// empty box or the file name itself stores nothing.</summary>
    /// <returns>The box.</returns>
    private static TextBox NameCell(string initial, string key,
        Action<string?> store)
    {
        TextBox box = new()
        {
            Text = initial,
            MinWidth = 90,
            MaxWidth = 170,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        string current = initial;
        void Commit()
        {
            string text = box.Text.Trim();
            string? value = text.Length == 0
                || string.Equals(text, key, StringComparison.Ordinal)
                ? null : text;
            box.Text = value ?? key;
            if (box.Text == current)
            {
                return;
            }
            current = box.Text;
            store(value);
        }
        box.LostFocus += (_, _) => Commit();
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Commit();
            }
        };
        return box;
    }

    /// <summary>Builds the dropdown that assigns 1 fidget to 1 action, or
    /// to no action.</summary>
    /// <returns>The dropdown.</returns>
    private ComboBox DuringBox(CharacterManifest manifest,
        CharacterSettings character, string fidget, FidgetSpec spec)
    {
        // Idle counts as an action here: a fidget can play during it.
        List<string> keys = ["idle", .. manifest.Behaviors.Keys];
        ComboBox box = new()
        {
            Width = PickColumn - 8,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        foreach (string key in keys)
        {
            box.Items.Add(key == "idle"
                ? "Idle" : BehaviorDisplay(character, key));
        }
        box.Items.Add("No action");
        character.Fidgets.TryGetValue(fidget, out FidgetOverride? entry);
        IReadOnlyList<string> active = entry?.Behaviors ?? spec.Behaviors;
        int index = active.Count == 0
            ? keys.Count
            : keys.FindIndex(key => string.Equals(
                key, active[0], StringComparison.OrdinalIgnoreCase));
        box.SelectedIndex = index < 0 ? keys.Count : index;
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0)
            {
                return;
            }
            List<string> picked = box.SelectedIndex >= keys.Count
                ? [] : [keys[box.SelectedIndex]];
            FidgetEntry(character, fidget).Behaviors =
                picked.SequenceEqual(spec.Behaviors, StringComparer.OrdinalIgnoreCase)
                    ? null : picked;
            CommitManifestChanges(manifest);
        };
        return box;
    }

    /// <summary>The name this window shows for 1 action.</summary>
    /// <returns>The stored name, or the manifest key.</returns>
    private static string BehaviorDisplay(CharacterSettings character, string key) =>
        character.Behaviors.TryGetValue(key, out BehaviorOverride? entry)
            ? entry.DisplayName ?? key
            : key;

    /// <summary>Builds 1 numeric box that stores a manifest change. A
    /// value equal to the manifest stores nothing.</summary>
    /// <returns>The box.</returns>
    private TextBox ChangeBox(double initial, double manifestValue,
        SettingDefinition definition, Action<double?> store,
        CharacterManifest manifest)
    {
        TextBox box = new()
        {
            Width = 60,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Text = initial.ToString("0.##", CultureInfo.InvariantCulture),
        };
        double current = initial;
        void Commit()
        {
            if (!double.TryParse(box.Text, NumberStyles.Float,
                CultureInfo.InvariantCulture, out double parsed)
                || double.IsNaN(parsed) || double.IsInfinity(parsed))
            {
                box.Text = current.ToString("0.##", CultureInfo.InvariantCulture);
                return;
            }
            parsed = definition.Clamp(parsed);
            box.Text = parsed.ToString("0.##", CultureInfo.InvariantCulture);
            if (parsed == current)
            {
                return;
            }
            current = parsed;
            store(parsed == manifestValue ? null : parsed);
            CommitManifestChanges(manifest);
        }
        box.LostFocus += (_, _) => Commit();
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Commit();
            }
        };
        return box;
    }

    /// <summary>Saves the manifest changes, drops the empty entries, and
    /// rebuilds the active pet. A shown-name change skips the rebuild.</summary>
    private void CommitManifestChanges(
        CharacterManifest manifest, bool reattach = true)
    {
        CharacterSettings character = _settings.For(manifest.Name);
        foreach (string key in character.Behaviors
            .Where(pair => pair.Value.IsEmpty)
            .Select(pair => pair.Key).ToList())
        {
            character.Behaviors.Remove(key);
        }
        foreach (string key in character.Fidgets
            .Where(pair => pair.Value.IsEmpty)
            .Select(pair => pair.Key).ToList())
        {
            character.Fidgets.Remove(key);
        }
        _save();
        if (reattach)
        {
            _host.Reattach(manifest);
        }
    }

    /// <summary>Stores the shown name. An empty box or the manifest name
    /// returns the character to its file name.</summary>
    private void OnNameCommitted(object sender, RoutedEventArgs e)
    {
        if (Picked() is not { } manifest)
        {
            return;
        }
        CharacterSettings character = _settings.For(manifest.Name);
        string text = NameBox.Text.Trim();
        character.DisplayName =
            text.Length == 0 || string.Equals(
                text, manifest.Name, StringComparison.Ordinal)
                ? null : text;
        _save();
        _pickedName = DisplayOf(manifest);
        NameBox.Text = _pickedName;
        HeaderName.Text = _pickedName;
        RebuildPicker();
    }

    private void OnNameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OnNameCommitted(sender, e);
        }
    }

    /// <summary>Stores the base size in pixels and rebuilds the pet.</summary>
    private void OnDisplaySizeCommitted(object sender, RoutedEventArgs e)
    {
        if (Picked() is not { } manifest)
        {
            return;
        }
        CharacterSettings character = _settings.For(manifest.Name);
        int fallback = character.DisplaySize ?? manifest.DisplaySize;
        if (!int.TryParse(DisplaySizeBox.Text, NumberStyles.Integer,
            CultureInfo.InvariantCulture, out int parsed))
        {
            DisplaySizeBox.Text = fallback.ToString(CultureInfo.InvariantCulture);
            return;
        }
        parsed = (int)SettingDefinitions.DisplaySize.Clamp(parsed);
        DisplaySizeBox.Text = parsed.ToString(CultureInfo.InvariantCulture);
        character.DisplaySize = parsed == manifest.DisplaySize ? null : parsed;
        _save();
        _host.Reattach(manifest);
        UpdateScaleNote(manifest, SizeField.Value);
    }

    private void OnDisplaySizeKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OnDisplaySizeCommitted(sender, e);
        }
    }

    /// <summary>Removes every change that lays over the character file,
    /// then rebuilds the pet and this pane.</summary>
    private void OnRestoreDefaults(object sender, RoutedEventArgs e)
    {
        if (Picked() is not { } manifest)
        {
            return;
        }
        _settings.For(manifest.Name).RestoreDefaults();
        _save();
        _host.Reattach(manifest);
        _pickedName = manifest.Name;
        RebuildPicker();
        RefreshPicked();
    }

    /// <summary>Tells whether the art stays sharp at the full size: the
    /// character size times the size for every character.</summary>
    private void UpdateScaleNote(CharacterManifest manifest, double scale)
    {
        double effective = scale * _settings.SizeMultiplier;
        CharacterManifest tuned = CharacterTuner.Tune(
            manifest, _settings.For(manifest.Name));
        SizeField.Description = effective == 0
            ? "Size 0 hides the pet."
            : tuned.RendersClean(effective)
                ? "The art is sharp at this size."
                : "⚠ The art is less sharp at this size.";
    }

    /// <summary>Shows the pane that the side panel names.</summary>
    private void OnNavChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GeneralPane is null)
        {
            return;
        }
        string? tag = (Nav.SelectedItem as ListBoxItem)?.Tag as string;
        GeneralPane.Visibility = tag == "General"
            ? Visibility.Visible : Visibility.Collapsed;
        AppearancePane.Visibility = tag == "Appearance"
            ? Visibility.Visible : Visibility.Collapsed;
        AllPane.Visibility = tag == "All"
            ? Visibility.Visible : Visibility.Collapsed;
        CharacterPane.Visibility = tag == "Character"
            ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Checks for a newer release, or installs the release the
    /// last check found.</summary>
    private async void OnCheckUpdate(object sender, RoutedEventArgs e)
    {
        UpdateButton.IsEnabled = false;
        if (Updater.FoundRelease is { } release)
        {
            UpdateStatus.Text = "The download runs now.";
            try
            {
                await Updater.DownloadAndInstallAsync(release);
            }
            catch (Exception)
            {
                UpdateStatus.Text = "The update download failed.";
                UpdateButton.IsEnabled = true;
            }
            return;
        }
        UpdateStatus.Text = "Bunlay looks for a new version now.";
        await Updater.CheckAsync();
        RefreshUpdateCard();
        UpdateButton.IsEnabled = true;
    }

    /// <summary>Shows the update state, the last check time, and the
    /// version.</summary>
    private void RefreshUpdateCard()
    {
        UpdateVersion.Text = $"Version {AppInfo.Version}";
        if (Updater.FoundRelease is { } release)
        {
            UpdateIcon.Text = Theme.SyncGlyph;
            UpdateIcon.Foreground = Theme.Brush(Theme.Info);
            UpdateHeadline.Text = "Update available";
            UpdateStatus.Text = $"Version {release.Version} is ready to install.";
            UpdateButton.Content = "Install";
            return;
        }
        UpdateIcon.Text = Theme.CompletedGlyph;
        UpdateIcon.Foreground = Theme.Brush(Theme.Success);
        UpdateHeadline.Text = Updater.LastCheck is null
            ? AppInfo.Name
            : $"{AppInfo.Name} is up to date";
        UpdateStatus.Text = Updater.LastCheck is { } time
            ? $"Last checked: {HumanTime(time)}"
            : "No check has run yet.";
        UpdateButton.Content = "Check for updates";
    }

    /// <summary>Writes 1 time in day-relative words.</summary>
    /// <returns>The text.</returns>
    private static string HumanTime(DateTime time) =>
        time.Date == DateTime.Today
            ? $"today at {time:HH:mm}"
            : time.Date == DateTime.Today.AddDays(-1)
                ? $"yesterday at {time:HH:mm}"
                : time.ToString("d MMMM yyyy");

    /// <summary>Paints the first idle frame of the picked character, with
    /// hard pixel edges. A missing sheet leaves the box plain.</summary>
    private void ShowPortrait(CharacterManifest manifest)
    {
        try
        {
            AnimationSpec idle = manifest.Animations["idle"];
            BitmapImage sheet = new();
            sheet.BeginInit();
            sheet.UriSource = new Uri(idle.Sheet);
            sheet.CacheOption = BitmapCacheOption.OnLoad;
            sheet.EndInit();
            CroppedBitmap frame = new(sheet, new Int32Rect(
                0, 0, manifest.FrameWidth, manifest.FrameHeight));
            ImageBrush brush = new(frame) { Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(
                brush, BitmapScalingMode.NearestNeighbor);
            Portrait.Background = brush;
        }
        catch (Exception)
        {
            Portrait.SetResourceReference(
                Border.BackgroundProperty, "CardHoverBrush");
        }
    }

    private void OnClickThroughToggled(object sender, RoutedEventArgs e)
    {
        if (!_syncing)
        {
            _host.SetClickThrough(ClickThroughBox.IsChecked == true);
        }
    }

    private void OnAutoStartToggled(object sender, RoutedEventArgs e)
    {
        if (!_syncing)
        {
            AutoStart.SetEnabled(AutoStartBox.IsChecked == true);
        }
    }

    /// <summary>Activates or deactivates the picked character and stores
    /// the choice.</summary>
    private void OnActiveToggled(object sender, RoutedEventArgs e)
    {
        if (_syncing || Picked() is not { } manifest)
        {
            return;
        }
        bool active = ActiveBox.IsChecked == true;
        if (active)
        {
            _host.Activate(manifest);
        }
        else
        {
            _host.Deactivate(manifest.Name);
        }
        _settings.ActiveCharacters ??= [];
        _settings.ActiveCharacters.RemoveAll(name =>
            string.Equals(name, manifest.Name, StringComparison.OrdinalIgnoreCase));
        if (active)
        {
            _settings.ActiveCharacters.Add(manifest.Name);
        }
        _save();
    }

    private void OnThemePicked(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing)
        {
            return;
        }
        string theme = ThemePicker.SelectedIndex switch
        {
            1 => "light",
            2 => "dark",
            _ => "system",
        };
        ApplyTheme(theme);
        _settings.Theme = theme;
        _save();
    }

    /// <summary>Applies the Win32 window styles when the handle exists.</summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        bool dark = Theme.IsDark(_settings.Theme);
        WindowServices.SetDarkTitleBar(_handle, dark);
        WindowServices.SetTitleBarColor(_handle, Theme.For(dark).Sidebar);
    }

#pragma warning disable WPF0001
    /// <summary>Applies the theme: the control colors of the whole
    /// application, the title bar, and the 2 surfaces, with the sidebar
    /// the darker one. "system" resolves here through the Windows
    /// registry, because the built-in System mode does not.</summary>
    private void ApplyTheme(string theme)
    {
        bool dark = Theme.IsDark(theme);
        Application.Current.ThemeMode = dark ? ThemeMode.Dark : ThemeMode.Light;
        Theme.Palette palette = Theme.For(dark);
        if (_handle != IntPtr.Zero)
        {
            WindowServices.SetDarkTitleBar(_handle, dark);
            WindowServices.SetTitleBarColor(_handle, palette.Sidebar);
        }
        Resources["SidebarBrush"] = Theme.Brush(palette.Sidebar);
        Resources["ContentBrush"] = Theme.Brush(palette.Content);
        Resources["SidebarTextBrush"] = Theme.Brush(palette.Text);
        Resources["SidebarHoverBrush"] = Theme.Brush(palette.Hover);
        Resources["SidebarSelectedBrush"] = Theme.Brush(palette.Selected);
        Resources["CardBrush"] = Theme.Brush(palette.Card);
        Resources["CardHoverBrush"] = Theme.Brush(palette.CardHover);
        Resources["CardBorderBrush"] = Theme.Brush(palette.Border);
    }
#pragma warning restore WPF0001
}
