using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PicoManager;

public sealed partial class MainWindow
{
    private TitleBar? titleBar;
    private Border? accountHint;
    private TextBlock? hintOwner;

    private void ShowAccountHint(TextBlock name)
    {
        if (privacySuspended || Content is not Grid root || root.ActualWidth < 64) return;
        HideAccountHint();
        var hint = new Border
        {
            Child = Label(name.Text, 13), MaxWidth = Math.Min(400, root.ActualWidth - 24),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Dark
                ? Microsoft.UI.Colors.Black : Microsoft.UI.Colors.White),
            BorderBrush = Muted, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5),
            Padding = new Thickness(10, 6, 10, 6), IsHitTestVisible = false
        };
        hint.Measure(new Windows.Foundation.Size(hint.MaxWidth, double.PositiveInfinity));
        var point = name.TransformToVisual(root).TransformPoint(default);
        double x = Math.Clamp(point.X, 0, Math.Max(0, root.ActualWidth - hint.DesiredSize.Width - 8));
        double y = point.Y + name.ActualHeight + 4;
        if (y + hint.DesiredSize.Height > root.ActualHeight) y = Math.Max(0, point.Y - hint.DesiredSize.Height - 4);
        hint.Margin = new Thickness(x, y, 0, 0);
        Grid.SetRowSpan(hint, 2);
        root.Children.Add(hint);
        accountHint = hint;
        hintOwner = name;
    }

    private void HideAccountHint(TextBlock? owner = null)
    {
        if (accountHint == null || (owner != null && owner != hintOwner)) return;
        if (Content is Grid root) root.Children.Remove(accountHint);
        accountHint = null;
        hintOwner = null;
    }

    private void AttachWindowContent()
    {
        var root = new Grid { Language = LanguageSettings.Current.Tag };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(nav, 1);
        root.Children.Add(nav);

        // Keep the window caption controls native so Windows handles Snap and system menus.
        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            try
            {
                var bar = new TitleBar
                {
                    Title = "PICO FIDO",
                    Subtitle = Ui.Manager,
                    IconSource = new BitmapIconSource
                    {
                        UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "icon.png")),
                        ShowAsMonochrome = false
                    },
                    IsPaneToggleButtonVisible = true
                };
                bar.PaneToggleRequested += (_, _) => nav.IsPaneOpen = !nav.IsPaneOpen;
                nav.IsTitleBarAutoPaddingEnabled = false;
                nav.IsPaneToggleButtonVisible = false;
                nav.PaneTitle = "";
                root.Children.Add(bar);
                ExtendsContentIntoTitleBar = true;
                Content = root;
                SetTitleBar(bar);
                root.ActualThemeChanged += (_, _) => MatchCaptionTheme(root.ActualTheme);
                MatchCaptionTheme(root.ActualTheme);
                titleBar = bar;
                Startup.Log("10c WinUI TitleBar attached");
                return;
            }
            catch (Exception ex)
            {
                Startup.Error("WinUI TitleBar fallback", ex);
                SetTitleBar(null);
                ExtendsContentIntoTitleBar = false;
                if (root.Children.Count > 1) root.Children.RemoveAt(1);
                nav.IsTitleBarAutoPaddingEnabled = true;
                nav.IsPaneToggleButtonVisible = true;
                nav.PaneTitle = "PICO FIDO";
            }
        }
        if (Content == null) Content = root;
        Startup.Log("10c System title bar fallback");
    }

    private void MatchCaptionTheme(ElementTheme theme)
    {
        try
        {
            var caption = AppWindow.TitleBar;
            caption.PreferredTheme = theme == ElementTheme.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;
            caption.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
            caption.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
        }
        catch (Exception ex) { Startup.Error("Optional caption theme", ex); }
    }
}
