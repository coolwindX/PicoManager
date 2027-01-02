using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PicoManager;

public sealed partial class MainWindow
{
    private OathAccess? protection;
    private string? protectionError;

    private static string LockLabel(int seconds) => seconds < 60 ? Ui.Seconds(seconds) : Ui.Minutes(seconds / 60);

    private void RenderLanguage()
    {
        var language = LanguageSettings.Current;
        var picker = new ComboBox
        {
            Height = CommandHeight, VerticalContentAlignment = VerticalAlignment.Center,
            MinWidth = 165,
            ItemsSource = new[] { Ui.FollowSystem, "English", "简体中文" },
            SelectedIndex = (int)language.Choice
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(picker, Ui.Language);
        picker.SelectionChanged += (_, _) =>
        {
            int index = picker.SelectedIndex;
            if (busy || closed || index < 0 || index == (int)language.Choice || LockIfExpired()) return;
            bool saved = language.Select((LanguageChoice)index);
            ApplyLanguage();
            if (!saved) Notice(Ui.Unsaved, Ui.LanguageSaveFailed, InfoBarSeverity.Warning);
        };
        body.Children.Add(Card(Split(Column(5, Label(Ui.Language, 17, true),
            Label(Ui.LanguageHint, 13, muted: true)), picker)));
    }

    private void ApplyLanguage()
    {
        Title = Ui.WindowTitle;
        if (titleBar != null) titleBar.Subtitle = Ui.Manager;
        if (Content is FrameworkElement root) root.Language = LanguageSettings.Current.Tag;
        keysPage.Content = Ui.Passkeys;
        oathPage.Content = Ui.OathCodes;
        pinPage.Content = Ui.Settings;
        infoPage.Content = Ui.DeviceInfo;
        selector.PlaceholderText = Ui.NoDevice;
        BuildToolbar();
        banner.IsOpen = false;
        // Discard formatted status strings without restarting the device sessions.
        board = null;
        if (protectionError != null) protectionError = Ui.CheckReader;
        Render();
    }

    private void RenderSecurity(DeviceInfo? info)
    {
        body.Children.Add(Label(Ui.Settings, 28, true));
        RenderLanguage();
        var interval = new ComboBox
        {
            Height = CommandHeight, VerticalContentAlignment = VerticalAlignment.Center,
            MinWidth = 110,
            ItemsSource = AutoLock.Options.Select(LockLabel).ToArray(),
            SelectedIndex = AutoLock.Options.ToList().IndexOf(autoLock.Seconds)
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(interval, Ui.LockDuration);
        interval.SelectionChanged += (_, _) =>
        {
            int index = interval.SelectedIndex;
            if (index < 0 || index >= AutoLock.Options.Count) return;
            int seconds = AutoLock.Options[index];
            if (seconds == autoLock.Seconds || LockIfExpired()) return;
            bool saved = autoLock.SetSeconds(seconds);
            LockIfExpired();
            if (!saved) Notice(Ui.Unsaved, Ui.LockSaveFailed, InfoBarSeverity.Warning);
        };
        body.Children.Add(Card(Split(Column(5, Label(Ui.AutoLock, 17, true),
            Label(Ui.TimerHint, 13, muted: true)), interval)));
        if (info == null)
        {
            body.Children.Add(Label(Ui.ConnectForPins, muted: true));
            return;
        }

        var fido = ActionButton(info.HasPin ? Ui.ChangePin : Ui.SetPin, "\uE8D7", EditPin);
        fido.IsEnabled = info.Retries != 0;
        string state = info.MustChange ? Ui.ChangeRequired : info.Retries == 0 ? Ui.Locked : info.HasPin ? Ui.Set : Ui.NotSet;
        body.Children.Add(Card(Split(Column(6, Label("FIDO PIN", 18, true),
            Label(Ui.PinState(state, info.Minimum), 14, muted: true),
            Label(Ui.RemainingAttempts(Attempts(info)), 13)), fido)));

        string description = protection switch
        {
            OathAccess.Open => Ui.NotSet,
            OathAccess.Password => Ui.Set,
            OathAccess.Pin => Ui.LegacyPin,
            _ => protectionError ?? Ui.Checking
        };
        var manage = ActionButton(protection switch
        {
            OathAccess.Open => Ui.SetPin,
            OathAccess.Password => Ui.ChangePin,
            OathAccess.Pin => Ui.ViewAccounts,
            _ => Ui.RetryDetection
        }, "\uE8D7", async () =>
        {
            if (protection == null) { await LoadOathStatus(); return; }
            if (protection == OathAccess.Pin) { nav.SelectedItem = oathPage; return; }
            await ManageOathPin();
        });
        var details = Column(6, Label(Ui.OathPin, 18, true), Label(description, 14, muted: true));
        if (protection is OathAccess.Open or OathAccess.Password)
            details.Children.Add(Label(Ui.OathMinimum(OathSession.MinimumPinLength), 13));
        body.Children.Add(Card(Split(details, manage)));
        body.Children.Add(Fact(Ui.AlwaysUv, info.AlwaysUv ? Ui.Enabled : Ui.Disabled, "\uEA18"));
        body.Children.Add(Label(Ui.AttemptsHint, 13, muted: true));
    }

    private Task LoadOathStatus()
    {
        if (key is not { } device || oath != null) return Task.CompletedTask;
        return Run(Ui.ReadingOath, () => ProbeOath(device.Device));
    }

    private async Task ProbeOath(Device device)
    {
        protection = null;
        protectionError = null;
        try { protection = await Task.Run(() => OathSession.ReadProtection(device)); }
        catch (DeviceError ex) { protectionError = ex.Message; }
        catch (Exception) { protectionError = Ui.CheckReader; }
    }

    private async Task ManageOathPin()
    {
        // A settings-only connection should not keep the exclusive reader after cancel.
        bool temporary = oath == null;
        var session = oath ?? await OpenOathSession();
        if (session == null) return;
        try
        {
            if (session.CanSetPassword) await ProtectOath(session);
            else Notice(Ui.CannotSetOath, Ui.PreservedOtp, InfoBarSeverity.Warning);
        }
        finally
        {
            if (temporary && oath == session && !busy && !closed) { CloseOath(); Render(); }
        }
    }
}
