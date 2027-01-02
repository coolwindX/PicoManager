using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace PicoManager;

public sealed partial class MainWindow
{
    private const double CommandHeight = 36;
    private bool Dark => nav.ActualTheme == ElementTheme.Dark;
    private SolidColorBrush Muted => new(Dark ? Color.FromArgb(255, 193, 202, 212) : Color.FromArgb(255, 83, 96, 108));
    private SolidColorBrush Accent => new(Dark ? Color.FromArgb(255, 101, 229, 209) : Color.FromArgb(255, 0, 104, 104));
    private static FontIcon Glyph(string glyph, double size = 16) => new() { Glyph = glyph, FontSize = size };
    private static NavigationViewItem Page(string label, string glyph) => new() { Content = label, Icon = Glyph(glyph) };
    private static TextBlock Label(string text, double size = 14, bool bold = false, bool muted = false)
    {
        var label = new TextBlock
        {
            Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center, Opacity = muted ? .72 : 1
        };
        if (bold) label.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        return label;
    }

    private static StackPanel Column(double spacing, params UIElement[] children)
    {
        var panel = new StackPanel { Spacing = spacing };
        foreach (var item in children) panel.Children.Add(item);
        return panel;
    }

    private static StackPanel Row(double spacing, params UIElement[] children)
    {
        var row = Column(spacing, children);
        row.Orientation = Orientation.Horizontal;
        row.VerticalAlignment = VerticalAlignment.Center;
        return row;
    }

    private static Grid Split(FrameworkElement left, FrameworkElement right)
    {
        var grid = new Grid { ColumnSpacing = 16 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(right, 1);
        left.VerticalAlignment = right.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(left);
        grid.Children.Add(right);
        return grid;
    }

    private Border Card(UIElement child) => new()
    {
        Background = new SolidColorBrush(Dark ? Color.FromArgb(14, 255, 255, 255) : Color.FromArgb(185, 255, 255, 255)),
        BorderBrush = new SolidColorBrush(Dark ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(18, 0, 0, 0)),
        BorderThickness = new Thickness(1), Padding = new Thickness(20, 16, 20, 16), CornerRadius = new CornerRadius(10),
        Child = child
    };

    private Border Fact(string title, string value, string glyph)
    {
        var icon = Glyph(glyph, 19);
        icon.Foreground = Accent;
        var content = Split(Column(4, Label(title, 14, true), Label(value, 13, muted: true)), icon);
        return Card(content);
    }

    private Border Hero(string title, string description, Button button)
    {
        var image = new Image
        {
            Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "key.png"))),
            Width = 228, Height = 155, Stretch = Stretch.Uniform
        };
        var layout = Split(Column(12, Label(title, 22, true), Label(description, 14, muted: true), button), image);
        layout.SizeChanged += (_, args) => image.Visibility = args.NewSize.Width < 480 ? Visibility.Collapsed : Visibility.Visible;
        var card = Card(layout);
        card.Padding = new Thickness(28, 32, 28, 32);
        card.Background = new LinearGradientBrush
        {
            StartPoint = new Windows.Foundation.Point(0, 0), EndPoint = new Windows.Foundation.Point(1, 1),
            GradientStops =
            {
                new GradientStop { Offset = 0, Color = Dark ? Color.FromArgb(255, 35, 48, 54) : Color.FromArgb(255, 244, 252, 252) },
                new GradientStop { Offset = 1, Color = Dark ? Color.FromArgb(255, 14, 66, 66) : Color.FromArgb(255, 198, 239, 232) }
            }
        };
        return card;
    }

    private static Button IconButton(string name, string glyph, Action<Button> action)
    {
        var button = new Button
        {
            Content = Glyph(glyph), Width = CommandHeight, Height = CommandHeight,
            Padding = new Thickness(0), VerticalAlignment = VerticalAlignment.Center
        };
        ToolTipService.SetToolTip(button, name);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, name);
        button.Click += (_, _) => action(button);
        return button;
    }

    private static Button ActionButton(string name, string glyph, Action action, bool primary = false)
    {
        var button = new Button
        {
            Content = Row(8, Glyph(glyph, 15), Label(name)), Height = CommandHeight,
            Padding = new Thickness(14, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center
        };
        if (primary && Application.Current.Resources.TryGetValue("AccentButtonStyle", out var style)
            && style is Style accent) button.Style = accent;
        button.Click += (_, _) => action();
        return button;
    }
}
