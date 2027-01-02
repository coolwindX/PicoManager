using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PicoManager;

public sealed partial class MainWindow
{
    private readonly NavigationViewItem oathPage = Page(Ui.OathCodes, "\uE823");
    private OathSession? oath;

    private bool IsCurrentOath(OathSession session) =>
        !privacySuspended && !busy && !closed && calculating == null && oath == session && !autoLock.Expired &&
        (ReferenceEquals(nav.SelectedItem, oathPage) || ReferenceEquals(nav.SelectedItem, pinPage));

    private async Task<OathSession?> OpenOathSession()
    {
        if (key is not { } device || busy || closed || LockIfExpired()) return null;
        if (calculating != null) { Notice(Ui.Generating, Ui.Busy); return null; }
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
        var accounts = session.Accounts.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(a => (a.Name, Row: AccountRow(session, a))).ToArray();
        foreach (var account in accounts) rows.Children.Add(account.Row);
        var empty = Label(Ui.NoAccountMatches, muted: true);
        empty.Visibility = Visibility.Collapsed;
        rows.Children.Add(empty);
        filter.TextChanged += (_, _) =>
        {
            string query = filter.Text.Trim();
            bool any = false;
            foreach (var account in accounts)
            {
                bool match = account.Name.Contains(query, StringComparison.OrdinalIgnoreCase);
                account.Row.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                any |= match;
            }
            empty.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        };
        body.Children.Add(filter);
        body.Children.Add(rows);
    }

    private Border AccountRow(OathSession session, OathAccount account)
    {
        var name = Label(account.Name, 16, true);
        var summary = Label(account.Supported ? Summary(account) : Ui.ReadOnly, 13, muted: true);
        foreach (var line in new[] { name, summary })
        {
            line.TextWrapping = TextWrapping.NoWrap;
            line.TextTrimming = TextTrimming.CharacterEllipsis;
        }
        // Keep the account name on the protected XAML surface. A platform
        // tooltip may be hosted in a separate, unprotected popup window.
        name.PointerEntered += (_, _) =>
        {
            if (name.IsTextTrimmed) ShowAccountHint(name);
        };
        name.PointerExited += (_, _) => HideAccountHint(name);
        name.Unloaded += (_, _) => HideAccountHint(name);
        ToolTipService.SetToolTip(summary, summary.Text);
        var details = Column(4, name, summary);
        var slot = new Grid { Visibility = Visibility.Collapsed };
        string caption = account.Hotp ? Ui.NextCode : Ui.Generate;
        var generate = ActionButton(caption, "\uE823", () => Generate(session, account, slot));
        var edit = IconButton(Ui.RenameOrDelete, "\uE712", _ => EditOath(session, account));
        generate.IsEnabled = edit.IsEnabled = account.Supported;
        var controls = Row(6, slot, generate, edit);
        var layout = Split(details, controls);
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Keep the action area independent of the account name and code length.
        // In compact windows use the clock icon, then move all actions together.
        var fullButton = generate.Content;
        var fullPadding = generate.Padding;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(generate, caption);
        ToolTipService.SetToolTip(generate, caption);
        bool compact = false, stacked = false;
        layout.SizeChanged += (_, args) =>
        {
            double width = args.NewSize.Width;
            if (compact != (width < 470))
            {
                compact = width < 470;
                generate.Content = compact ? Glyph("\uE823") : fullButton;
                generate.Width = compact ? CommandHeight : double.NaN;
                generate.Padding = compact ? new Thickness(0) : fullPadding;
            }
            if (stacked != (width < 350))
            {
                stacked = width < 350;
                Grid.SetColumnSpan(details, stacked ? 2 : 1);
                Grid.SetRow(controls, stacked ? 1 : 0);
                Grid.SetColumn(controls, stacked ? 0 : 1);
                Grid.SetColumnSpan(controls, stacked ? 2 : 1);
                controls.Margin = new Thickness(0, stacked ? 8 : 0, 0, 0);
            }
        };
        return Card(layout);
    }
}
