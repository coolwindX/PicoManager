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
        if (dialog != null || busy || closed || LockIfExpired()) return ContentDialogResult.None;
        var error = Label("");
        error.Visibility = Visibility.Collapsed;
        var prompt = new ContentDialog
        {
            XamlRoot = nav.XamlRoot, Title = title, Content = Column(10, content, error),
            PrimaryButtonText = primary, SecondaryButtonText = secondary, CloseButtonText = "取消",
            DefaultButton = destructive ? ContentDialogButton.Close : ContentDialogButton.Primary
        };
        prompt.PrimaryButtonClick += (_, args) =>
        {
            try { validate?.Invoke(); }
            catch (DeviceError ex) { error.Text = ex.Message; error.Visibility = Visibility.Visible; args.Cancel = true; }
        };
        dialog = prompt;
        try { return await prompt.ShowAsync(); }
        finally { dialog = null; }
    }

    private async void Unlock()
    {
        if (key is not { } device) return;
        var input = PinBox();
        try
        {
            var answer = await Ask("解锁通行密钥", Column(12, Label(device.Device.Label, 16, true), input,
                Label($"剩余尝试次数  ·  {Attempts(device.Info)}", 13, muted: true)), "读取凭据",
                validate: () => Policy.Pin(input.Password));
            if (answer != ContentDialogResult.Primary || device != key || closed || autoLock.Expired) return;
            string pin = input.Password;
            input.Password = "";
            await Run("正在读取凭据…", async () =>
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
        var current = PinBox("当前 FIDO PIN");
        var next = PinBox("新 FIDO PIN");
        var repeat = PinBox("确认新 FIDO PIN");
        if (!info.HasPin) current.Visibility = Visibility.Collapsed;
        try
        {
            var answer = await Ask(info.HasPin ? "更改 FIDO PIN" : "设置 FIDO PIN",
                Column(10, Label(device.Device.Label, 16, true), current, next, repeat,
                    Label($"至少 {info.Minimum} 个字符，最多 63 个 UTF-8 字节。请妥善保管，应用无法找回 PIN。", 13, muted: true)),
                "保存", validate: () =>
                {
                    if (info.HasPin) Policy.Pin(current.Password);
                    Policy.NewPin(next.Password, repeat.Password, info.Minimum, current.Password);
                });
            if (answer != ContentDialogResult.Primary || device != key || closed || autoLock.Expired) return;
            string? old = info.HasPin ? current.Password : null;
            string value = next.Password, confirm = repeat.Password;
            current.Password = next.Password = repeat.Password = "";
            await Run("正在保存 PIN…", async () =>
            {
                inventory = null;
                await Task.Run(() => device.ChangePin(old, value, confirm));
                await Task.Run(device.Inspect);
                Notice("PIN 已保存", "请使用新 FIDO PIN 解锁通行密钥。", InfoBarSeverity.Success);
            });
        }
        finally { current.Password = next.Password = repeat.Password = ""; }
    }

    private async Task Details(Passkey item)
    {
        if (key is not { } device) return;
        var id = Label(item.Identifier, 12);
        id.IsTextSelectionEnabled = true;
        var choice = await Ask("凭据详情", Column(8, Label(item.Site, 19, true),
            Label("账户", 12, muted: true), Label(item.Account == "" ? "未提供" : item.Account),
            Label("显示名称", 12, muted: true), Label(item.Display == "" ? "未提供" : item.Display),
            Label(item.CanRename ? "凭据 ID" : "旧版或未知格式，不能安全改名。凭据 ID", 12, muted: true), new ScrollViewer { MaxHeight = 105, Content = id }),
            item.CanRename ? "编辑名称" : "", "删除");
        if (choice == ContentDialogResult.None || device != key || inventory == null || closed || autoLock.Expired) return;
        bool delete = choice == ContentDialogResult.Secondary;
        var user = new TextBox { Header = "账户名称", Text = item.Account, MaxLength = 64 };
        var display = new TextBox { Header = "显示名称", Text = item.Display, MaxLength = 64 };
        var pin = PinBox();
        var content = Column(10, Label(item.Site, 18, true), Label(item.Title), Label("ID  " + item.ShortId, 13, muted: true));
        if (delete)
            content.Children.Add(Label("将从设备永久删除此通行密钥，无法撤销。请先确认可用其他方式登录该网站。", 14, true));
        else
        {
            content.Children.Add(user);
            content.Children.Add(display);
            content.Children.Add(Label("仅更改安全密钥记录的名称，不改变网站账户。", 13, muted: true));
        }
        content.Children.Add(pin);
        try
        {
            var result = await Ask(delete ? "确认删除通行密钥？" : "编辑名称", content,
                delete ? "永久删除" : "保存", destructive: delete, validate: () =>
                {
                    Policy.Pin(pin.Password);
                    if (!delete) { Policy.Name(user.Text); Policy.Name(display.Text); }
                });
            if (result != ContentDialogResult.Primary || key != device || inventory == null || closed || autoLock.Expired) return;
            string auth = pin.Password, account = user.Text, name = display.Text;
            pin.Password = "";
            await Run(delete ? "正在删除凭据…" : "正在保存名称…", async () =>
            {
                inventory = null;
                await Task.Run(() =>
                {
                    if (delete) device.Delete(item, auth);
                    else device.Rename(item, account, name, auth);
                });
                Notice(delete ? "通行密钥已删除" : "名称已更新", "列表已锁定，重新解锁可查看设备最新状态。", InfoBarSeverity.Success);
            });
        }
        finally { pin.Password = ""; }
    }
}
