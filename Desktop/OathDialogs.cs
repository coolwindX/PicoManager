using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PicoManager;

public sealed partial class MainWindow
{
    private static ComboBox Choices(string label, params string[] values) => new()
    {
        Header = label, ItemsSource = values, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private static void Unique(OathSession session, string name)
    {
        if (session.Accounts.Any(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new DeviceError(Ui.NameTaken);
    }

    private async Task ProtectOath(OathSession session)
    {
        if (!IsCurrentOath(session) || !session.CanSetPassword) return;
        var password = PinBox(Ui.NewOathPin);
        var confirmation = PinBox(Ui.ConfirmOathPin);
        password.MaxLength = confirmation.MaxLength = 127;
        try
        {
            var result = await Ask(session.Access == OathAccess.Open ? Ui.SetOath : Ui.ChangeOath, Column(10,
                Label(key!.Device.Label, 16, true), password, confirmation,
                Label(Ui.OathPinHint(OathSession.MinimumPinLength), 13),
                Label(Ui.OtpWarning, 13, true)),
                Ui.SaveLock, destructive: true, validate: () =>
                    OathSession.ValidateNewPassword(password.Password, confirmation.Password));
            if (result != ContentDialogResult.Primary || !IsCurrentOath(session)) return;
            var next = password.Password;
            var repeat = confirmation.Password;
            password.Password = confirmation.Password = "";
            await Run(Ui.SavingOath, async () =>
            {
                await Task.Run(() => session.SetPassword(next, repeat));
                CloseOath();
                protection = OathAccess.Password;
                Notice(Ui.LockedOath, Ui.VerifyOath, InfoBarSeverity.Success);
            });
        }
        finally { password.Password = confirmation.Password = ""; }
    }

    private async void AddOath(OathSession session)
    {
        if (!IsCurrentOath(session)) return;
        var secret = PinBox(Ui.Secret);
        secret.MaxLength = 2048;
        var label = new TextBox { Header = Ui.AccountName, PlaceholderText = Ui.Example, MaxLength = 64 };
        var kind = Choices(Ui.Type, "TOTP", "HOTP");
        var hash = Choices(Ui.Algorithm, "SHA1", "SHA256", "SHA512");
        var digits = Choices(Ui.Digits, "6", "7", "8");
        var period = new TextBox { Header = Ui.Period, Text = "30", MaxLength = 5 };
        var counter = new TextBox { Header = Ui.Counter, Text = "0", MaxLength = 20, Visibility = Visibility.Collapsed };
        kind.SelectionChanged += (_, _) =>
        {
            period.Visibility = kind.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
            counter.Visibility = kind.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        };
        var manual = Column(8, label, Split(kind, hash), Split(Column(0, period, counter), digits));
        var touch = new CheckBox { Content = Ui.RequireTouch };
        secret.PasswordChanged += (_, _) => manual.Visibility =
            secret.Password.TrimStart().StartsWith("otpauth:", StringComparison.OrdinalIgnoreCase)
                ? Visibility.Collapsed : Visibility.Visible;
        var inputs = Column(10, secret, Label(Ui.LinkHint, 13, muted: true),
            manual, touch);
        OathRegistration? entry = null;
        try
        {
            var choice = await Ask(Ui.AddOath, new ScrollViewer { Content = inputs, MaxHeight = 430 }, Ui.Next,
                validate: () =>
                {
                    entry?.Dispose();
                    entry = OathRegistration.Parse(secret.Password, touch.IsChecked == true, label.Text,
                        kind.SelectedIndex == 1, (string)hash.SelectedItem, (string)digits.SelectedItem, period.Text, counter.Text);
                    Unique(session, entry.Account.Name);
                });
            secret.Password = "";
            if (!IsCurrentOath(session) || choice != ContentDialogResult.Primary || entry == null) return;
            var account = entry.Account;
            var preview = Column(8, Label(key!.Device.Label, muted: true), Label(account.Name, 18, true),
                Label(Summary(account) + Ui.CodeDigits(entry.Digits)),
                Label(account.Hotp ? Ui.StartingAt(entry.Counter) : Ui.SystemTime));
            if (session.Access == OathAccess.Open)
                preview.Children.Add(Label(Ui.Unprotected, 13, true));
            if (await Ask(Ui.ConfirmWrite, preview, Ui.AddAccount, destructive: true) != ContentDialogResult.Primary ||
                !IsCurrentOath(session)) return;
            await Run(Ui.Adding, async () =>
            {
                await Task.Run(() => session.Add(entry));
                Notice(Ui.AccountAdded, Ui.CompleteSetup, InfoBarSeverity.Success);
            });
        }
        finally { secret.Password = ""; entry?.Dispose(); }
    }

    private async void EditOath(OathSession session, OathAccount account)
    {
        if (!IsCurrentOath(session)) return;
        var answer = await Ask(Ui.ManageOath, Column(10, Label(account.Name, 18, true), Label(Summary(account))),
            Ui.Rename, Ui.Delete);
        if (!IsCurrentOath(session) || answer == ContentDialogResult.None) return;
        bool delete = answer == ContentDialogResult.Secondary;
        var name = new TextBox { Header = Ui.NewName, MaxLength = 64,
            Text = !account.Hotp && account.Period != 30 ? account.Name[(account.Name.IndexOf('/') + 1)..] : account.Name };
        var content = Column(10, Label(key!.Device.Label, muted: true), Label(account.Name, 17, true));
        if (delete) content.Children.Add(Label(Ui.DeleteAccountWarning, 14, true));
        else content.Children.Add(name);
        var result = await Ask(delete ? Ui.ConfirmDelete : Ui.RenameAccount, content, delete ? Ui.DeleteForever : Ui.Save,
            destructive: delete, validate: () => { if (!delete) Unique(session, account.Renamed(name.Text)); });
        if (result != ContentDialogResult.Primary || !IsCurrentOath(session)) return;
        string label = name.Text;
        await Run(Ui.Updating, async () =>
        {
            await Task.Run(() =>
            {
                if (delete) session.Delete(account);
                else session.Rename(account, label);
            });
            Notice(Ui.Success, delete ? Ui.AccountRemoved : Ui.NameSaved, InfoBarSeverity.Success);
        });
    }
}
