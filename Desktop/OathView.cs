using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace PicoManager;

public sealed partial class MainWindow
{
    private readonly NavigationViewItem oathPage = Page(Ui.OathCodes, "\uE823");
    private readonly DispatcherTimer countdown = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private OathSession? oath;
    private (OathAccount Account, OathCode Code)? displayed;
    private EventHandler<object>? tick;

    private void ClearCode()
    {
        countdown.Stop();
        if (tick != null) countdown.Tick -= tick;
        tick = null;
        displayed = null;
    }

    private bool IsCurrentOath(OathSession session) =>
        !busy && !closed && oath == session && !autoLock.Expired &&
        (ReferenceEquals(nav.SelectedItem, oathPage) || ReferenceEquals(nav.SelectedItem, pinPage));

    private async Task<OathSession?> OpenOathSession()
    {
        if (key is not { } device || busy || closed || LockIfExpired()) return null;
        await Run(Ui.ConnectingOath, async () =>
        {
            oath = await Task.Run(() => new OathSession(device.Device));
            protection = oath.Protection;
            protectionError = null;
            if (oath.Unlocked) BeginSession();
        });
        if (oath is not { } session || !IsCurrentOath(session)) return null;
        if (session.Unlocked) return session;
        bool pin = session.Access == OathAccess.Pin;
        var input = PinBox(pin ? Ui.SeparatePin : Ui.OathPin);
        input.MaxLength = 127;
        try
        {
            var result = await Ask(Ui.UnlockOath, Column(12, Label(device.Device.Label, 16, true), input,
                Label(pin ? Ui.OtpPrompt :
                    Ui.OathPrompt, 13, muted: true)), Ui.Unlock,
                validate: () => { if (input.Password.Length == 0) throw new DeviceError(Ui.EnterSecret); });
            if (!IsCurrentOath(session)) return null;
            if (result != ContentDialogResult.Primary) { CloseOath(); Render(); return null; }
            string secret = input.Password;
            input.Password = "";
            await Run(Ui.Verifying, async () =>
            {
                await Task.Run(() => session.Unlock(secret));
                BeginSession();
            });
            return IsCurrentOath(session) && session.Unlocked ? session : null;
        }
        finally { input.Password = ""; }
    }

    private static string Summary(OathAccount account) =>
        (account.Hotp ? "HOTP" : Ui.TotpPeriod(account.Period)) + "  ·  " + account.Algorithm +
        (account.Touch ? Ui.Touch : "");

    private void RenderOath()
    {
        var title = Label(Ui.OathCodes, 28, true);
        if (oath is not { Unlocked: true } session)
        {
            body.Children.Add(title);
            body.Children.Add(Hero(Ui.GenerateOnKey,
                Ui.CodesHint,
                ActionButton(Ui.ReadAccounts, "\uE8D7", async () => await OpenOathSession(), true)));
            body.Children.Add(Fact(Ui.LocalOnly, Ui.OathLockHint(LockLabel(autoLock.Seconds)), "\uE72E"));
            body.Children.Add(Label(Ui.ProtectionHint, 13, muted: true));
            return;
        }
        var actions = Row(8);
        if (session.CanSetPassword)
            actions.Children.Add(ActionButton(session.Access == OathAccess.Open ? Ui.SetOath : Ui.ChangeOath,
                "\uE8D7", async () => await ProtectOath(session)));
        body.Children.Add(Split(title, actions));
        if (displayed is { } shown) RenderCode(shown.Account, shown.Code);
        string protection = session.Access switch
        {
            OathAccess.Password => Ui.PasswordVerified, OathAccess.Pin => Ui.OtpVerified, _ => Ui.NoProtection
        };
        body.Children.Add(Split(Column(4, Label(Ui.Accounts(session.Accounts.Count), 18, true),
            Label(protection, 13, muted: true)), ActionButton(Ui.AddAccount, "\uE710", () => AddOath(session), true)));
        if (session.Accounts.Count == 0)
        {
            body.Children.Add(Fact(Ui.NoAccounts, Ui.SetupHint, "\uE823"));
            return;
        }
        var filter = new TextBox { PlaceholderText = Ui.SearchOath };
        var rows = Column(8);
        void Filter()
        {
            rows.Children.Clear();
            foreach (var account in session.Accounts.Where(a => a.Name.Contains(filter.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var details = Column(4, Label(account.Name, 16, true),
                    Label(account.Supported ? Summary(account) : Ui.ReadOnly, 13, muted: true));
                var generate = ActionButton(account.Hotp ? Ui.NextCode : Ui.Generate, "\uE823", () => Generate(session, account));
                var edit = new Button { Content = Glyph("\uE712") };
                ToolTipService.SetToolTip(edit, Ui.RenameOrDelete);
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(edit, Ui.ManageAccount);
                edit.Click += (_, _) => EditOath(session, account);
                generate.IsEnabled = edit.IsEnabled = account.Supported;
                rows.Children.Add(Card(Split(details, Row(6, generate, edit))));
            }
            if (rows.Children.Count == 0) rows.Children.Add(Label(Ui.NoAccountMatches, muted: true));
        }
        filter.TextChanged += (_, _) => Filter();
        Filter();
        body.Children.Add(filter);
        body.Children.Add(rows);
    }

    private async void Generate(OathSession session, OathAccount account)
    {
        if (!IsCurrentOath(session)) return;
        if (account.Hotp && await Ask(Ui.GenerateNext, Column(10, Label(account.Name, 17, true),
            Label(Ui.CounterWarning)),
            Ui.GenerateOnce, destructive: true) != ContentDialogResult.Primary) return;
        if (!IsCurrentOath(session)) return;
        await Run(account.Touch ? Ui.PressBoot : Ui.Generating, async () =>
        {
            var result = await Task.Run(() => session.Calculate(account));
            if (!autoLock.Expired) displayed = (account, result);
        });
    }

    private void RenderCode(OathAccount account, OathCode code)
    {
        ClearCode();
        displayed = (account, code);
        var digits = Label(code.Value, 36, true);
        digits.CharacterSpacing = 100;
        digits.Foreground = Accent;
        var copy = ActionButton(Ui.Copy, "\uE8C8", () =>
        {
            if (displayed?.Code != code || autoLock.Expired ||
                code.ExpiresAt <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) return;
            try
            {
                var content = new DataPackage();
                content.SetText(code.Value);
                if (Clipboard.SetContentWithOptions(content, new ClipboardContentOptions
                    { IsAllowedInHistory = false, IsRoamable = false }))
                {
                    Notice(Ui.Copied, Ui.ClipboardHint);
                    return;
                }
            }
            catch (Exception) { }
            Notice(Ui.ClipboardFailed, Ui.TypeCode, InfoBarSeverity.Warning);
        });
        var description = Label(Ui.Advanced, 13, muted: true);
        var bar = new ProgressBar { Maximum = Math.Max(1, account.Period), Visibility = account.Hotp ? Visibility.Collapsed : Visibility.Visible };
        var hide = ActionButton(Ui.Hide, "\uE711", () => { ClearCode(); Render(); });
        body.Children.Add(Card(Column(8, Split(Label(account.Name, 16, true), hide), Split(digits, copy), bar, description)));
        if (code.ExpiresAt is not long until) return;
        void Update()
        {
            long left = until - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bar.Value = Math.Clamp(left, 0, account.Period);
            if (left <= 0 || left > account.Period)
            {
                copy.IsEnabled = false;
                digits.Text = Ui.Expired;
                description.Text = Ui.Regenerate;
                ClearCode();
            }
            else description.Text = Ui.TimeLeft(left);
        }
        tick = (_, _) => Update();
        countdown.Tick += tick;
        countdown.Start();
        Update();
    }
}
