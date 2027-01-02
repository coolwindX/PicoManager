using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;

namespace PicoManager;

public sealed partial class MainWindow
{
    private readonly DispatcherTimer countdown = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private EventHandler<object>? tick;
    private OathSession? calculating;
    private Grid? codeSlot;

    private void ClearCode()
    {
        countdown.Stop();
        if (tick != null) countdown.Tick -= tick;
        tick = null;
        if (codeSlot == null) return;
        codeSlot.Children.Clear();
        codeSlot.Visibility = Visibility.Collapsed;
        codeSlot = null;
    }

    private async void Generate(OathSession session, OathAccount account, Grid slot)
    {
        if (!IsCurrentOath(session)) return;
        if (account.Hotp && await Ask(Ui.GenerateNext, Column(10, Label(account.Name, 17, true),
            Label(Ui.CounterWarning)), Ui.GenerateOnce, destructive: true) != ContentDialogResult.Primary) return;
        if (!IsCurrentOath(session) || slot.Parent is not FrameworkElement { IsLoaded: true }) return;

        // This request owns only its row. Do not invoke Run, which resets the
        // scroll position, clears the search box and rebuilds the entire page.
        ClearCode();
        codeSlot = slot;
        calculating = session;
        try
        {
            var request = Task.Run(() => session.Calculate(account));
            // Fast calculations should not flash a progress indicator.
            if (account.Touch || await Task.WhenAny(request, Task.Delay(160)) != request)
            {
                if (codeSlot == slot && !closed && !autoLock.Expired)
                {
                    slot.Children.Add(Row(6, new ProgressRing { Width = 16, Height = 16, IsActive = true },
                        Label(account.Touch ? Ui.PressBoot : Ui.Generating, 13)));
                    slot.Visibility = Visibility.Visible;
                }
            }
            var code = await request;
            if (closed || oath != session || LockIfExpired() || codeSlot != slot) return;
            ShowCode(account, code, slot);
        }
        catch (Exception ex)
        {
            if (closed || oath != session || LockIfExpired()) return;
            ClearCode();
            Failed(ex);
        }
        finally
        {
            calculating = null;
            if (oath != session) session.Dispose();
        }
    }

    private void ShowCode(OathAccount account, OathCode code, Grid slot)
    {
        if (!code.IsValidAt(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), account.Period))
        {
            // A hardware confirmation can cross a TOTP boundary. Never issue
            // a second command without an explicit click.
            slot.Children.Clear();
            var expired = Label(Ui.Expired, muted: true);
            ToolTipService.SetToolTip(expired, Ui.Regenerate);
            slot.Children.Add(expired);
            slot.Visibility = Visibility.Visible;
            return;
        }
        var digits = Label(code.Value, 21, true);
        digits.FontFamily = new FontFamily("Consolas");
        digits.Foreground = Accent;
        digits.CharacterSpacing = 30;
        digits.TextWrapping = TextWrapping.NoWrap;
        digits.HorizontalAlignment = HorizontalAlignment.Center;
        var value = Column(0, digits);
        value.MinWidth = 100;
        var copy = IconButton(Ui.Copy, "\uE8C8", button => CopyCode(account, code, slot, button));
        ToolTipService.SetToolTip(copy, Ui.Copy + "\n" + Ui.ClipboardHint);
        var hide = IconButton(Ui.Hide, "\uE711", _ => ClearCode());
        slot.Children.Clear();
        slot.Children.Add(Row(6, value, copy, hide));
        slot.Visibility = Visibility.Visible;
        if (code.ExpiresAt is not long until)
        {
            ToolTipService.SetToolTip(digits, Ui.Advanced);
            return;
        }

        var bar = new ProgressBar { Maximum = account.Period, VerticalAlignment = VerticalAlignment.Center };
        var remaining = Label("", 11, muted: true);
        var time = Split(bar, remaining);
        time.ColumnSpacing = 6;
        value.Children.Add(time);
        long last = -1;
        void Update()
        {
            if (codeSlot != slot) return;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!code.IsValidAt(now, account.Period) || autoLock.Expired)
            {
                ClearCode();
                return;
            }
            if (last == now) return;
            last = now;
            bar.Value = until - now;
            remaining.Text = Ui.TimeLeft(until - now);
        }
        tick = (_, _) => Update();
        countdown.Tick += tick;
        countdown.Start();
        Update();
    }

    private void CopyCode(OathAccount account, OathCode code, Grid slot, Button copy)
    {
        if (codeSlot != slot || closed || LockIfExpired() || !copy.IsLoaded) return;
        if (!code.IsValidAt(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), account.Period))
        {
            ClearCode();
            return;
        }
        try
        {
            var content = new DataPackage();
            content.SetText(code.Value);
            if (Clipboard.SetContentWithOptions(content, new ClipboardContentOptions
                { IsAllowedInHistory = false, IsRoamable = false }))
            {
                ShowCopied(copy);
                return;
            }
        }
        catch (Exception) { }
        Notice(Ui.ClipboardFailed, Ui.TypeCode, InfoBarSeverity.Warning);
    }

    private async void ShowCopied(Button copy)
    {
        var check = Glyph("\uE73E");
        copy.Content = check;
        ToolTipService.SetToolTip(copy, Ui.Copied + "\n" + Ui.ClipboardHint);
        await Task.Delay(1300);
        if (closed || !copy.IsLoaded || !ReferenceEquals(copy.Content, check)) return;
        copy.Content = Glyph("\uE8C8");
        ToolTipService.SetToolTip(copy, Ui.Copy + "\n" + Ui.ClipboardHint);
    }
}
