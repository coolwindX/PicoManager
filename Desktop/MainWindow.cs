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
    private readonly ComboBox selector = new() { PlaceholderText = "未选择设备", MinWidth = 182 };
    private readonly TextBlock status = Label("正在检测", 13);
    private readonly StackPanel body = Column(18);
    private readonly InfoBar banner = new() { IsClosable = true };
    private readonly ProgressBar progress = new() { IsIndeterminate = true, Visibility = Visibility.Collapsed };
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly StackPanel toolbar = Row(8);
    private readonly ScrollViewer scroller = new();
    private readonly NavigationViewItem keysPage = Page("通行密钥", "\uE8D7");
    private readonly NavigationViewItem pinPage = Page("安全设置", "\uEA18");
    private readonly NavigationViewItem infoPage = Page("设备信息", "\uE946");
    private Device[] devices = [];
    private PicoKey? key;
    private Inventory? inventory;
    private ContentDialog? dialog;
    private CancellationTokenSource? reading;
    private bool busy, scanning, closed;
    private readonly AutoLock autoLock = new();
    private readonly DispatcherTimer lockTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly Button lockButton;

    public MainWindow()
    {
        Startup.Log("10a Window and controls created");
        Title = "PICO FIDO  ·  凭据管理器";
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
        lockButton = ActionButton("锁定", "\uE72E", () => { Clear(); banner.IsOpen = false; Render(); });
        lockButton.Visibility = Visibility.Collapsed;
        toolbar.Children.Add(lockButton);
        toolbar.Children.Add(selector);
        toolbar.Children.Add(ActionButton("刷新", "\uE72C", async () => await Scan(true)));
        var header = Split(Row(8, Glyph("\uE88E"), status), toolbar);
        var stack = Column(12, header, progress, banner, body);
        stack.Padding = new Thickness(28, 24, 28, 32);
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

    private void BeginSession()
    {
        autoLock.Begin();
        if (!closed) lockTimer.Start();
    }

    private void CloseOath()
    {
        ClearCode();
        oath?.Dispose();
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
        Notice("已自动锁定", $"已达到设置的 {LockLabel(autoLock.Seconds)} 时限，请重新解锁。");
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
        Notice("操作未完成", ex switch
        {
            DeviceError => ex.Message,
            DllNotFoundException or BadImageFormatException or EntryPointNotFoundException =>
                "无法加载 libfido2，请完整解压 x64 发布包，并安装 Microsoft Visual C++ x64 运行库。",
            _ => "请刷新设备后重试。若刚执行写入，请先核对设备上的实际状态。"
        }, InfoBarSeverity.Error);
    }

    private async Task Scan(bool force)
    {
        if (busy || scanning || closed) return;
        scanning = true;
        try
        {
            var found = await Task.Run(PicoKey.Discover);
            if (closed || busy || (!force && devices.SequenceEqual(found))) return;
            devices = found;
            var selected = devices.FirstOrDefault(d => d == key?.Device);
            if (selected != null && (!force || inventory != null || oath != null))
            {
                selector.ItemsSource = devices.Select(d => d.Label).ToArray();
                selector.SelectedIndex = Array.IndexOf(devices, selected);
                if (force && key is { } current)
                    await Run("正在刷新设备状态…", async () => { await Task.Run(current.Inspect); });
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

    private Task Connect(Device? d) => Run("正在连接安全密钥", async () =>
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
        if (busy || closed) return;
        busy = true;
        ClearCode();
        banner.IsOpen = false;
        nav.IsEnabled = false;
        progress.Visibility = Visibility.Visible;
        status.Text = message;
        scroller.ChangeView(null, 0, null, true);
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
                if (inventory == null && oath == null) EndSession();
                if (!LockIfExpired()) Render();
            }
        }
    }

    private void Render()
    {
        body.Children.Clear();
        scroller.ChangeView(null, 0, null, true);
        status.Text = key == null ? "未连接" : "已连接  ·  " + key.Info.Firmware;
        status.Foreground = key == null ? Muted : Accent;
        selector.IsEnabled = devices.Length > 1;
        lockButton.Visibility = inventory != null || oath?.Unlocked == true ? Visibility.Visible : Visibility.Collapsed;
        oathPage.IsEnabled = infoPage.IsEnabled = key != null;
        if (ReferenceEquals(nav.SelectedItem, pinPage)) RenderSecurity(key?.Info);
        else if (key == null)
        {
            bool many = devices.Length > 1;
            body.Children.Add(Label("凭据管理器", 28, true));
            body.Children.Add(Hero(many ? "选择一把安全密钥" : "连接 PICO FIDO",
                many ? "请从上方选择要管理的设备。编号来自本机 USB 路径。" :
                "请将运行 PICO FIDO 固件的安全密钥插入 USB 接口。连接后会自动识别设备。",
                ActionButton("重新检测", "\uE72C", async () => await Scan(true), true)));
            body.Children.Add(Fact("支持的接口", "USB HID   ·   FIDO2   ·   2E8A:10FE", "\uE88E"));
            body.Children.Add(Fact("本地管理", "PIN 仅用于本次操作，应用不会保存账户列表或导出私钥。", "\uE72E"));
        }
        else if (ReferenceEquals(nav.SelectedItem, oathPage)) RenderOath();
        else if (ReferenceEquals(nav.SelectedItem, infoPage)) RenderInfo(key);
        else RenderKeys(key.Info);
    }

    private void RenderKeys(DeviceInfo info)
    {
        var title = Label("通行密钥", 28, true);
        if (inventory == null)
        {
            body.Children.Add(title);
            string heading = !info.Management ? "固件未启用凭据管理" : !info.HasPin ? "设置 FIDO PIN" :
                info.Retries == 0 ? "FIDO PIN 已锁定" : info.MustChange ? "需要更新 PIN" : "验证 PIN 查看凭据";
            var button = info.CanRead ? ActionButton("解锁凭据", "\uE785", Unlock, true)
                : ActionButton("安全设置", "\uEA18", () => nav.SelectedItem = pinPage, true);
            body.Children.Add(Hero(heading, info.CanRead ?
                $"查看保存在这把安全密钥上的网站和账户。解锁 {LockLabel(autoLock.Seconds)} 后自动锁定。" :
                "请前往安全设置查看设备状态，完成设置后再读取通行密钥。", button));
            body.Children.Add(Fact("FIDO PIN 剩余尝试次数", Attempts(info), "\uE72E"));
            body.Children.Add(Label("这里只显示可发现凭据。请在对应网站的安全设置中创建新的通行密钥。", 13, muted: true));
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
        Stat("通行密钥", data.Keys.Count.ToString());
        Stat("网站", data.Sites.ToString());
        Stat("剩余可用", data.Remaining.ToString());
        body.Children.Add(stats);
        if (data.Keys.Count == 0)
        {
            body.Children.Add(Fact("还没有通行密钥", "在网站上添加通行密钥时，选择 USB 安全密钥。", "\uE8D7"));
            return;
        }
        var search = new TextBox { PlaceholderText = "搜索网站、账户、显示名称或凭据 ID" };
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
            if (rows.Children.Count == 0) rows.Children.Add(Label("没有符合条件的通行密钥。", 14, muted: true));
        }
        search.TextChanged += (_, _) => Filter();
        Filter();
        body.Children.Add(search);
        body.Children.Add(rows);
    }

    private static string Attempts(DeviceInfo s) => !s.HasPin ? "尚未设置" : s.Retries switch
    {
        0 => "0 次，FIDO PIN 已锁定",
        1 => "仅剩 1 次，再次输错将锁定 PIN",
        int n => $"{n} 次",
        _ => "设备未报告"
    };

    private void RenderInfo(PicoKey k)
    {
        body.Children.Add(Label("设备信息", 28, true));
        body.Children.Add(Hero("PICO FIDO", $"固件 {k.Info.Firmware}   ·   USB HID",
            ActionButton("管理通行密钥", "\uE8D7", () => nav.SelectedItem = keysPage, true)));
        body.Children.Add(Column(6, Fact("USB 标识", k.Device.Usb, "\uE88E"),
            Fact("AAGUID", DeviceInfo.Aaguid, "\uE946"),
            Fact("凭据管理", k.Info.Management ? "支持 CTAP2 Credential Management" : "未启用", "\uEA18")));
        RenderBoard(k);
        body.Children.Add(Label("设备编号由当前 USB 路径生成，仅用于区分连接的设备。AAGUID 表示认证器型号，不能证明设备真伪。", 13, muted: true));
    }
}
