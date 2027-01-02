using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PicoManager;

public sealed partial class MainWindow
{
    private static PasswordBox PinBox(string title = "FIDO PIN") =>
        new() { Header = title, PasswordRevealMode = PasswordRevealMode.Hidden, MaxLength = 63 };

    private async Task<ContentDialogResult> Ask(string title, UIElement content, string primary,
        string secondary = "", bool destructive = false, Action? validate = null)
    {
        if (privacySuspended || dialog != null || busy || closed || LockIfExpired()) return ContentDialogResult.None;
        var error = Label("");
        error.Visibility = Visibility.Collapsed;
        var prompt = new ContentDialog
        {
            Language = LanguageSettings.Current.Tag, XamlRoot = nav.XamlRoot, Title = title, Content = Column(10, content, error),
            PrimaryButtonText = primary, SecondaryButtonText = secondary, CloseButtonText = Ui.Cancel,
            DefaultButton = destructive ? ContentDialogButton.Close : ContentDialogButton.Primary
        };
        prompt.PrimaryButtonClick += (_, args) =>
        {
            try { validate?.Invoke(); }
            catch (DeviceError ex) { error.Text = ex.Message; error.Visibility = Visibility.Visible; args.Cancel = true; }
        };
        dialog = prompt;
        try
        {
            var answer = await prompt.ShowAsync();
            return privacySuspended ? ContentDialogResult.None : answer;
        }
        finally { dialog = null; }
    }

    private async void Unlock()
    {
        if (key is not { } device) return;
        var input = PinBox();
        try
        {
            var answer = await Ask(Ui.UnlockPasskeys, Column(12, Label(device.Device.Label, 16, true), input,
                Label(Ui.RemainingAttempts(Attempts(device.Info)), 13, muted: true)), Ui.ReadCredentials,
                validate: () => Policy.Pin(input.Password));
            if (answer != ContentDialogResult.Primary || device != key || closed || autoLock.Expired) return;
            string pin = input.Password;
            input.Password = "";
            await Run(Ui.ReadingCredentials, async () =>
            {
                using var stop = new CancellationTokenSource();
                reading = stop;
                try
                {
                    inventory = await Task.Run(() => device.Read(pin, stop.Token));
                    BeginSession();
                }
                finally { reading = null; }
            });
        }
        finally { input.Password = ""; }
    }

    private async void EditPin()
    {
        if (key is not { } device) return;
        var info = device.Info;
        var current = PinBox(Ui.CurrentPin);
        var next = PinBox(Ui.NewPin);
        var repeat = PinBox(Ui.ConfirmPin);
        if (!info.HasPin) current.Visibility = Visibility.Collapsed;
        try
        {
            var answer = await Ask(info.HasPin ? Ui.ChangeFido : Ui.SetFido,
                Column(10, Label(device.Device.Label, 16, true), current, next, repeat,
                    Label(Ui.PinHint(info.Minimum), 13, muted: true)),
                Ui.Save, validate: () =>
                {
                    if (info.HasPin) Policy.Pin(current.Password);
                    Policy.NewPin(next.Password, repeat.Password, info.Minimum, current.Password);
                });
            if (answer != ContentDialogResult.Primary || device != key || closed || autoLock.Expired) return;
            string? old = info.HasPin ? current.Password : null;
            string value = next.Password, confirm = repeat.Password;
            current.Password = next.Password = repeat.Password = "";
            await Run(Ui.SavingPin, async () =>
            {
                inventory = null;
                await Task.Run(() => device.ChangePin(old, value, confirm));
                await Task.Run(device.Inspect);
                Notice(Ui.SavedPin, Ui.NewPinHint, InfoBarSeverity.Success);
            });
        }
        finally { current.Password = next.Password = repeat.Password = ""; }
    }

    private async Task Details(Passkey item)
    {
        if (key is not { } device) return;
        var id = Label(item.Identifier, 12);
        id.IsTextSelectionEnabled = true;
        var choice = await Ask(Ui.CredentialDetails, Column(8, Label(item.Site, 19, true),
            Label(Ui.Account, 12, muted: true), Label(item.Account == "" ? Ui.NotProvided : item.Account),
            Label(Ui.DisplayName, 12, muted: true), Label(item.Display == "" ? Ui.NotProvided : item.Display),
            Label(item.CanRename ? Ui.CredentialId : Ui.LegacyId, 12, muted: true), new ScrollViewer { MaxHeight = 105, Content = id }),
            item.CanRename ? Ui.EditNames : "", Ui.Delete);
        if (choice == ContentDialogResult.None || device != key || inventory == null || closed || autoLock.Expired) return;
        bool delete = choice == ContentDialogResult.Secondary;
        var user = new TextBox { Header = Ui.AccountName, Text = item.Account, MaxLength = 64 };
        var display = new TextBox { Header = Ui.DisplayName, Text = item.Display, MaxLength = 64 };
        var pin = PinBox();
        var content = Column(10, Label(item.Site, 18, true), Label(item.Title), Label("ID  " + item.ShortId, 13, muted: true));
        if (delete)
            content.Children.Add(Label(Ui.DeleteWarning, 14, true));
        else
        {
            content.Children.Add(user);
            content.Children.Add(display);
            content.Children.Add(Label(Ui.RenameHint, 13, muted: true));
        }
        content.Children.Add(pin);
        try
        {
            var result = await Ask(delete ? Ui.DeletePasskey : Ui.EditNames, content,
                delete ? Ui.DeleteForever : Ui.Save, destructive: delete, validate: () =>
                {
                    Policy.Pin(pin.Password);
                    if (!delete) { Policy.Name(user.Text); Policy.Name(display.Text); }
                });
            if (result != ContentDialogResult.Primary || key != device || inventory == null || closed || autoLock.Expired) return;
            string auth = pin.Password, account = user.Text, name = display.Text;
            pin.Password = "";
            await Run(delete ? Ui.Deleting : Ui.SavingNames, async () =>
            {
                inventory = null;
                await Task.Run(() =>
                {
                    if (delete) device.Delete(item, auth);
                    else device.Rename(item, account, name, auth);
                });
                Notice(delete ? Ui.PasskeyDeleted : Ui.NamesUpdated, Ui.ListLocked, InfoBarSeverity.Success);
            });
        }
        finally { pin.Password = ""; }
    }
}
