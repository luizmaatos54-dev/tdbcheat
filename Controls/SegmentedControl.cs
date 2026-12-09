using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TDBCheat.Controls;

/// <summary>Seletor segmentado (opções separadas por '|'), com SelectedIndex bindável.</summary>
public class SegmentedControl : UserControl
{
    public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(
        nameof(Options), typeof(string), typeof(SegmentedControl),
        new PropertyMetadata("", (d, _) => ((SegmentedControl)d).Rebuild()));

    public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
        nameof(SelectedIndex), typeof(int), typeof(SegmentedControl),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, _) => ((SegmentedControl)d).Sync()));

    public string Options { get => (string)GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }

    private readonly StackPanel _panel = new() { Orientation = Orientation.Horizontal };
    private readonly string _group = Guid.NewGuid().ToString();
    private bool _syncing;

    public SegmentedControl()
    {
        Focusable = false;
        HorizontalAlignment = HorizontalAlignment.Left;
        Content = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(3),
            BorderThickness = new Thickness(1),
            Background = (Brush)System.Windows.Application.Current.FindResource("Panel2Brush"),
            BorderBrush = (Brush)System.Windows.Application.Current.FindResource("LineBrush"),
            Child = _panel
        };
    }

    private void Rebuild()
    {
        _panel.Children.Clear();
        var parts = (Options ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
        var style = (Style)System.Windows.Application.Current.FindResource("SegButton");
        for (int i = 0; i < parts.Length; i++)
        {
            var rb = new RadioButton { Content = parts[i], GroupName = _group, Style = style, Tag = i };
            rb.Checked += (s, _) =>
            {
                if (_syncing) return;
                SelectedIndex = (int)((RadioButton)s).Tag;
            };
            _panel.Children.Add(rb);
        }
        Sync();
    }

    private void Sync()
    {
        _syncing = true;
        foreach (RadioButton rb in _panel.Children)
            rb.IsChecked = (int)rb.Tag == SelectedIndex;
        _syncing = false;
    }
}
