using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Bunlay.App.Controls;

/// <summary>A labelled slider with a text box for exact entry. The slider
/// moves in steps of 0.1; the text box accepts any value in the range.</summary>
public partial class SettingField : UserControl
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string),
            typeof(SettingField), new PropertyMetadata("",
                (d, e) => ((SettingField)d).LabelText.Text = (string)e.NewValue));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string),
            typeof(SettingField), new PropertyMetadata("",
                (d, e) => ((SettingField)d).SyncDescription((string)e.NewValue)));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double),
            typeof(SettingField), new PropertyMetadata(0.0,
                (d, e) => ((SettingField)d).Track.Minimum = (double)e.NewValue));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double),
            typeof(SettingField), new PropertyMetadata(1.0,
                (d, e) => ((SettingField)d).Track.Maximum = (double)e.NewValue));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double),
            typeof(SettingField), new PropertyMetadata(0.0,
                (d, e) => ((SettingField)d).SyncControls()));

    private bool _syncing;
    private bool _dragging;

    public SettingField()
    {
        InitializeComponent();
        Loaded += (_, _) => SyncControls();
    }

    /// <summary>The text before the slider.</summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>The dim line under the label. Empty hides the line.</summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>The lowest accepted value.</summary>
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>The highest accepted value.</summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>The current value.</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Fires on every user change, for a live preview.</summary>
    public event Action<double>? Applied;

    /// <summary>Fires when a user change is final, as the save point.</summary>
    public event Action<double>? Committed;

    /// <summary>Shows the description line, or hides an empty one.</summary>
    private void SyncDescription(string description)
    {
        DescriptionText.Text = description;
        DescriptionText.Visibility = description.Length == 0
            ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Moves the slider and the text to the current value.</summary>
    private void SyncControls()
    {
        _syncing = true;
        Track.Minimum = Minimum;
        Track.Maximum = Maximum;
        Track.Value = Value;
        Entry.Text = Value.ToString("0.##");
        _syncing = false;
    }

    /// <summary>Applies a user change and raises the events.</summary>
    private void Push(double value, bool commit)
    {
        Value = value;
        Applied?.Invoke(value);
        if (commit)
        {
            Committed?.Invoke(value);
        }
    }

    private void OnTrackChanged(object sender,
        RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing)
        {
            return;
        }
        Push(Math.Round(e.NewValue, 1), commit: !_dragging);
    }

    private void OnDragStarted(object sender, DragStartedEventArgs e)
    {
        _dragging = true;
    }

    private void OnDragCompleted(object sender, DragCompletedEventArgs e)
    {
        _dragging = false;
        Committed?.Invoke(Value);
    }

    private void OnEntryKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitEntry();
        }
    }

    private void OnEntryLostFocus(object sender, RoutedEventArgs e)
    {
        CommitEntry();
    }

    /// <summary>Parses the text box. A bad entry restores the value; a
    /// value outside the range moves to the nearest bound.</summary>
    private void CommitEntry()
    {
        if (double.TryParse(Entry.Text, out double value)
            && !double.IsNaN(value) && !double.IsInfinity(value))
        {
            Push(Math.Clamp(value, Minimum, Maximum), commit: true);
        }
        SyncControls();
    }
}
