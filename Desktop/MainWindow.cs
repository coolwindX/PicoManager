using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;

namespace PicoManager;

public sealed partial class MainWindow : Window
{
    private readonly NavigationView nav = new()
    {
        IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed, IsSettingsVisible = false,
        OpenPaneLength = 210, ExpandedModeThresholdWidth = 820, CompactModeThresholdWidth = 550,
        PaneTitle = "PICO FIDO", IsPaneOpen = true, AlwaysShowHeader = false
    };
    private readonly ComboBox selector = new()
    {
        PlaceholderText = Ui.NoDevice, MinWidth = 182, Height = CommandHeight,
        VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center
    };
    private readonly TextBlock status = Label(Ui.Detecting, 13);
    private readonly StackPanel body = Column(18);
    private readonly InfoBar banner = new() { IsClosable = true };
    private readonly ProgressBar progress = new() { IsIndeterminate = true, Visibility = Visibility.Collapsed };
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly StackPanel toolbar = Row(8);
    private readonly ScrollViewer scroller = new();
    private readonly NavigationViewItem keysPage = Page(Ui.Passkeys, "\uE8D7");
    private readonly NavigationViewItem pinPage = Page(Ui.Settings, "\uEA18");
    private readonly NavigationViewItem infoPage = Page(Ui.DeviceInfo, "\uE946");
    private Device[] devices = [];
    private PicoKey? key;
    private Inventory? inventory;
    private ContentDialog? dialog;
    private CancellationTokenSource? reading;
    private bool busy, scanning, closed, privacySuspended;
    private readonly AutoLock autoLock = new();
    private readonly DispatcherTimer lockTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private Button lockButton = null!;

    public MainWindow()
    {
        Startup.Log("10a Window and controls created");
        Title = Ui.WindowTitle;
        try { SystemBackdrop = new MicaBackdrop(); }
        catch (Exception ex) { Startup.Error("Optional Mica", ex); }
        try { AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico")); }
        catch (Exception ex) { Startup.Error("Optional icon", ex); }
        AppWindow.Resize(new SizeInt32(1060, 780));
        nav.MenuItems.Add(keysPage);
        nav.MenuItems.Add(oathPage);
        nav.MenuItems.Add(pinPage);
        nav.MenuItems.Add(infoPage);
        nav.SelectedItem = keysPage;
        nav.SelectionChanged += async (_, _) =>
        {
            if (busy) return;
            banner.IsOpen = false;
            if (!LockIfExpired()) Render();
            if (ReferenceEquals(nav.SelectedItem, pinPage)) await LoadOathStatus();
        };
        selector.SelectionChanged += async (_, _) =>
        {
            int index = selector.SelectedIndex;
            if (!busy && index >= 0 && index < devices.Length && devices[index] != key?.Device)
                await Connect(devices[index]);
        };
        BuildToolbar();
        var header = Split(Row(8, Glyph("\uE88E"), status), toolbar);
        var stack = Column(12, header, progress, banner, body);
        stack.Padding = new Thickness(28, 24, 28, 32);
        scroller.ViewChanged += (_, _) => HideAccountHint();
        scroller.Content = stack;
        nav.Content = scroller;
        nav.Loaded += async (_, _) =>
        {
            Startup.Log("13 NavigationView loaded");
            Render();
            Startup.Log("14 Initial view ready");
            await Scan(true);
            Startup.Log("15 Initial HID scan returned");
            if (!closed) timer.Start();
        };
        nav.ActualThemeChanged += (_, _) => { if (nav.IsLoaded && !busy) Render(); };
        Startup.Log("10b Assigning window content");
        AttachWindowContent();
        timer.Tick += async (_, _) => await Scan(false);
        lockTimer.Tick += (_, _) => LockIfExpired();
        // Recheck elapsed time after sleep or suspension. Focus never cancels a dialog.
        Activated += (_, args) =>
        {
            if (args.WindowActivationState != WindowActivationState.Deactivated) LockIfExpired();
        };
        Closed += (_, _) =>
        {
            closed = true;
            timer.Stop();
            lockTimer.Stop();
            countdown.Stop();
            dialog?.Hide();
            reading?.Cancel();
            if (!busy) { Clear(); key?.Dispose(); }
        };
    }

    internal bool CanRestoreLocally => !closed && !busy && dialog == null;

    internal void SuspendForPrivacy()
    {
        privacySuspended = true;
        HideAccountHint();
        dialog?.Hide();
        reading?.Cancel();
        ClearCode();
        banner.IsOpen = false;
        nav.Visibility = Visibility.Collapsed;
        body.Children.Clear();
        // A pending operation still owns the device. Run clears its results
        // before allowing the local window to return.
        if (!busy) Clear();
    }

    internal void RestoreLocally()
    {
        Clear();
        privacySuspended = false;
        banner.IsOpen = false;
        Render();
        nav.Visibility = Visibility.Visible;
        _ = Scan(true);
    }

    private void BuildToolbar()
    {
        toolbar.Children.Clear();
        lockButton = ActionButton(Ui.Lock, "\uE72E", () => { Clear(); banner.IsOpen = false; Render(); });
        lockButton.Visibility = Visibility.Collapsed;
        toolbar.Children.Add(lockButton);
        toolbar.Children.Add(selector);
        toolbar.Children.Add(ActionButton(Ui.Refresh, "\uE72C", async () => await Scan(true)));
    }

    private void BeginSession()
    {
        autoLock.Begin();
        if (!closed) lockTimer.Start();
    }

    private void CloseOath()
    {
        ClearCode();
        // PC/SC may still be waiting for a button press. In that case the
        // calculation owns the handle until it returns, even after a lock.
        if (oath != calculating) oath?.Dispose();
        oath = null;
        if (inventory == null) EndSession();
    }

    private void EndSession()
    {
        autoLock.End();
        lockTimer.Stop();
    }

    private bool LockIfExpired()
    {
        if (closed || busy || !autoLock.Expired) return false;
        dialog?.Hide();
        Clear();
        Render();
        Notice(Ui.AutoLocked, Ui.LockExpired(LockLabel(autoLock.Seconds)));
        return true;
    }

    private void Clear()
    {
        inventory = null;
        CloseOath();
        board = null;
        key?.Lock();
    }

    private void Notice(string title, string text, InfoBarSeverity severity = InfoBarSeverity.Informational)
    {
        banner.Title = title;
        banner.Message = text;
        banner.Severity = severity;
        banner.IsOpen = true;
    }

    private void Failed(Exception ex)
    {
        while (ex is TypeInitializationException && ex.InnerException != null) ex = ex.InnerException;
        Notice(Ui.Failed, ex switch
        {
            DeviceError => ex.Message,
            DllNotFoundException or BadImageFormatException or EntryPointNotFoundException =>
                Ui.MissingLibrary,
            _ => Ui.Retry
        }, InfoBarSeverity.Error);
    }

    private async Task Scan(bool force)
    {
        if (privacySuspended || busy || scanning || closed) return;
        scanning = true;
        try
        {
            var found = await Task.Run(PicoKey.Discover);
            if (privacySuspended || closed || busy || (!force && devices.SequenceEqual(found))) return;
            devices = found;
            var selected = devices.FirstOrDefault(d => d == key?.Device);
            if (selected != null && (!force || inventory != null || oath != null))
            {
                selector.ItemsSource = devices.Select(d => d.Label).ToArray();
                selector.SelectedIndex = Array.IndexOf(devices, selected);
                if (force && key is { } current)
                    await Run(Ui.Refreshing, async () => { await Task.Run(current.Inspect); });
                return;
            }
            dialog?.Hide();
            await Connect(selected ?? (found.Length == 1 ? found[0] : null));
        }
        catch (Exception e)
        {
            if (!closed && !busy) { Clear(); key?.Dispose(); key = null; Render(); Failed(e); }
        }
        finally { scanning = false; }
    }

    private Task Connect(Device? d) => Run(Ui.Connecting, async () =>
    {
        Clear();
        protection = null;
        protectionError = null;
        key?.Dispose();
        key = null;
        selector.ItemsSource = devices.Select(d => d.Label).ToArray();
        selector.SelectedIndex = d == null ? -1 : Array.IndexOf(devices, d);
        if (d != null)
        {
            key = await Task.Run(() => new PicoKey(d));
            if (ReferenceEquals(nav.SelectedItem, pinPage)) await ProbeOath(d);
        }
    });

    private async Task Run(string message, Func<Task> job)
    {
        if (privacySuspended || busy || closed) return;
        busy = true;
        ClearCode();
        banner.IsOpen = false;
        nav.IsEnabled = false;
        progress.Visibility = Visibility.Visible;
        status.Text = message;
        scroller.ChangeView(null, 0, null, true);
        HideAccountHint();
        body.Children.Clear();
        try { await job(); }
        catch (OperationCanceledException) { Clear(); }
        catch (Exception ex)
        {
            Clear();
            if (key != null)
            {
                try { await Task.Run(key.Inspect); }
                catch { key.Dispose(); key = null; devices = []; selector.ItemsSource = null; }
            }
            Failed(ex);
        }
        finally
        {
            busy = false;
            if (closed) { Clear(); key?.Dispose(); }
            else
            {
                nav.IsEnabled = true;
                progress.Visibility = Visibility.Collapsed;
                if (privacySuspended) Clear();
                if (inventory == null && oath == null) EndSession();
                if (!LockIfExpired()) Render();
            }
        }
    }

    private void Render()
    {
        if (privacySuspended) return;
        ClearCode();
        HideAccountHint();
        body.Children.Clear();
        scroller.ChangeView(null, 0, null, true);
        status.Text = key == null ? Ui.Disconnected : Ui.Connected + key.Info.Firmware;
        status.Foreground = key == null ? Muted : Accent;
        selector.IsEnabled = devices.Length > 1;
        lockButton.Visibility = inventory != null || oath?.Unlocked == true ? Visibility.Visible : Visibility.Collapsed;
        oathPage.IsEnabled = infoPage.IsEnabled = key != null;
        if (ReferenceEquals(nav.SelectedItem, pinPage)) RenderSecurity(key?.Info);
        else if (key == null)
        {
            bool many = devices.Length > 1;
            body.Children.Add(Label(Ui.Manager, 28, true));
            body.Children.Add(Hero(many ? Ui.SelectKey : Ui.ConnectPico,
                many ? Ui.SelectHint :
                Ui.ConnectHint,
                ActionButton(Ui.RetryDetection, "\uE72C", async () => await Scan(true), true)));
            body.Children.Add(Fact(Ui.Interfaces, "USB HID   ·   FIDO2   ·   2E8A:10FE", "\uE88E"));
            body.Children.Add(Fact(Ui.Local, Ui.Privacy, "\uE72E"));
        }
        else if (ReferenceEquals(nav.SelectedItem, oathPage)) RenderOath();
        else if (ReferenceEquals(nav.SelectedItem, infoPage)) RenderInfo(key);
        else RenderKeys(key.Info);
    }

    private void RenderKeys(DeviceInfo info)
    {
        var title = Label(Ui.Passkeys, 28, true);
        if (inventory == null)
        {
            body.Children.Add(title);
            string heading = !info.Management ? Ui.NoManagement : !info.HasPin ? Ui.SetFido :
                info.Retries == 0 ? Ui.FidoBlocked : info.MustChange ? Ui.UpdatePin : Ui.VerifyPin;
            var button = info.CanRead ? ActionButton(Ui.UnlockCredentials, "\uE785", Unlock, true)
                : ActionButton(Ui.Settings, "\uEA18", () => nav.SelectedItem = pinPage, true);
            body.Children.Add(Hero(heading, info.CanRead ?
                Ui.PasskeyHint(LockLabel(autoLock.Seconds)) :
                Ui.FinishSetup, button));
            body.Children.Add(Fact(Ui.FidoRetries, Attempts(info), "\uE72E"));
            body.Children.Add(Label(Ui.Discoverable, 13, muted: true));
            return;
        }

        var data = inventory;
        body.Children.Add(title);
        var stats = new Grid { ColumnSpacing = 12 };
        void Stat(string name, string value)
        {
            var card = Card(Column(3, Label(name, 13, muted: true), Label(value, 24, true)));
            Grid.SetColumn(card, stats.ColumnDefinitions.Count);
            stats.ColumnDefinitions.Add(new ColumnDefinition());
            stats.Children.Add(card);
        }
        Stat(Ui.Passkeys, data.Keys.Count.ToString());
        Stat(Ui.Sites, data.Sites.ToString());
        Stat(Ui.Available, data.Remaining.ToString());
        body.Children.Add(stats);
        if (data.Keys.Count == 0)
        {
            body.Children.Add(Fact(Ui.NoPasskeys, Ui.CreatePasskey, "\uE8D7"));
            return;
        }
        var search = new TextBox { PlaceholderText = Ui.SearchPasskeys };
        var rows = Column(6);
        void Filter()
        {
            rows.Children.Clear();
            foreach (var k in data.Keys.Where(k => k.Matches(search.Text)))
            {
                var details = Column(3, Label(k.Site, 16, true), Label(k.Title +
                    (k.Display == "" || k.Display == k.Title ? "" : "  ·  " + k.Display), 14, muted: true));
                var item = new Button
                {
                    Content = Split(details, Row(14, Label(k.ShortId, 12, muted: true), Glyph("\uE76C", 12))),
                    HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Padding = new Thickness(18, 14, 18, 14), CornerRadius = new CornerRadius(8)
                };
                item.Click += async (_, _) => await Details(k);
                rows.Children.Add(item);
            }
            if (rows.Children.Count == 0) rows.Children.Add(Label(Ui.NoMatches, 14, muted: true));
        }
        search.TextChanged += (_, _) => Filter();
        Filter();
        body.Children.Add(search);
        body.Children.Add(rows);
    }

    private static string Attempts(DeviceInfo s) => !s.HasPin ? Ui.NotSet : s.Retries switch
    {
        0 => Ui.ZeroLeft,
        1 => Ui.OneLeft,
        int n => Ui.Attempts(n),
        _ => Ui.Unreported
    };

    private void RenderInfo(PicoKey k)
    {
        body.Children.Add(Label(Ui.DeviceInfo, 28, true));
        body.Children.Add(Hero("PICO FIDO", Ui.Firmware(k.Info.Firmware),
            ActionButton(Ui.ManagePasskeys, "\uE8D7", () => nav.SelectedItem = keysPage, true)));
        body.Children.Add(Column(6, Fact(Ui.UsbId, k.Device.Usb, "\uE88E"),
            Fact("AAGUID", DeviceInfo.Aaguid, "\uE946"),
            Fact(Ui.Management, k.Info.Management ? Ui.SupportsCtap : Ui.Disabled, "\uEA18")));
        RenderBoard(k);
        body.Children.Add(Label(Ui.DeviceHint, 13, muted: true));
    }
}
