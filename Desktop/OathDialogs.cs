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
            throw new DeviceError("该名称已存在，请使用其他名称。");
    }

    private async Task ProtectOath(OathSession session)
    {
        if (!IsCurrentOath(session) || !session.CanSetPassword) return;
        var password = PinBox("新 OATH PIN（访问密码）");
        var confirmation = PinBox("确认 OATH PIN");
        password.MaxLength = confirmation.MaxLength = 127;
        try
        {
            var result = await Ask(session.Access == OathAccess.Open ? "设置 OATH PIN" : "更改 OATH PIN", Column(10,
                Label(key!.Device.Label, 16, true), password, confirmation,
                Label($"至少 {OathSession.MinimumPinLength} 个字符，可使用 6 位数字。密码适用于这把密钥的所有 OATH 账户，与 FIDO PIN 无关。请先备份恢复码，忘记密码可能导致所有验证码无法使用。", 13),
                Label("v8.4 写入访问密码会撤销已有的 OTP PIN。如果曾设置独立 OTP PIN，请取消。", 13, true)),
                "保存并锁定", destructive: true, validate: () =>
                    OathSession.ValidateNewPassword(password.Password, confirmation.Password));
            if (result != ContentDialogResult.Primary || !IsCurrentOath(session)) return;
            var next = password.Password;
            var repeat = confirmation.Password;
            password.Password = confirmation.Password = "";
            await Run("正在保存 OATH 密码…", async () =>
            {
                await Task.Run(() => session.SetPassword(next, repeat));
                CloseOath();
                protection = OathAccess.Password;
                Notice("OATH 已锁定", "请重新读取账户并用新密码验证。", InfoBarSeverity.Success);
            });
        }
        finally { password.Password = confirmation.Password = ""; }
    }

    private async void AddOath(OathSession session)
    {
        if (!IsCurrentOath(session)) return;
        var secret = PinBox("Base32 密钥或 otpauth:// 链接");
        secret.MaxLength = 2048;
        var label = new TextBox { Header = "账户名称", PlaceholderText = "例如 Example:alice", MaxLength = 64 };
        var kind = Choices("类型", "TOTP", "HOTP");
        var hash = Choices("算法", "SHA1", "SHA256", "SHA512");
        var digits = Choices("位数", "6", "7", "8");
        var period = new TextBox { Header = "周期（秒）", Text = "30", MaxLength = 5 };
        var counter = new TextBox { Header = "初始计数器", Text = "0", MaxLength = 20, Visibility = Visibility.Collapsed };
        kind.SelectionChanged += (_, _) =>
        {
            period.Visibility = kind.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
            counter.Visibility = kind.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        };
        var manual = Column(8, label, Split(kind, hash), Split(Column(0, period, counter), digits));
        var touch = new CheckBox { Content = "每次生成前需按下设备按钮" };
        secret.PasswordChanged += (_, _) => manual.Visibility =
            secret.Password.TrimStart().StartsWith("otpauth:", StringComparison.OrdinalIgnoreCase)
                ? Visibility.Collapsed : Visibility.Visible;
        var inputs = Column(10, secret, Label("粘贴链接时自动使用链接中的账户与参数。请妥善保管原始密钥。", 13, muted: true),
            manual, touch);
        OathRegistration? entry = null;
        try
        {
            var choice = await Ask("添加 OATH 账户", new ScrollViewer { Content = inputs, MaxHeight = 430 }, "下一步",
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
                Label(Summary(account) + $"  ·  {entry.Digits} 位"),
                Label(account.Hotp ? $"初始计数器  ·  {entry.Counter}" : "生成时使用电脑的系统时间。"));
            if (session.Access == OathAccess.Open)
                preview.Children.Add(Label("此设备的 OATH 未设置访问保护，持有密钥的人可读取验证码。", 13, true));
            if (await Ask("确认写入安全密钥", preview, "添加账户", destructive: true) != ContentDialogResult.Primary ||
                !IsCurrentOath(session)) return;
            await Run("正在添加账户…", async () =>
            {
                await Task.Run(() => session.Add(entry));
                Notice("账户已添加", "请用新验证码在网站上完成验证。", InfoBarSeverity.Success);
            });
        }
        finally { secret.Password = ""; entry?.Dispose(); }
    }

    private async void EditOath(OathSession session, OathAccount account)
    {
        if (!IsCurrentOath(session)) return;
        var answer = await Ask("管理 OATH 账户", Column(10, Label(account.Name, 18, true), Label(Summary(account))),
            "重命名", "删除");
        if (!IsCurrentOath(session) || answer == ContentDialogResult.None) return;
        bool delete = answer == ContentDialogResult.Secondary;
        var name = new TextBox { Header = "新名称", MaxLength = 64,
            Text = !account.Hotp && account.Period != 30 ? account.Name[(account.Name.IndexOf('/') + 1)..] : account.Name };
        var content = Column(10, Label(key!.Device.Label, muted: true), Label(account.Name, 17, true));
        if (delete) content.Children.Add(Label("此操作永久删除密钥上的验证码账户。请先确认备用登录方式或恢复码可用。", 14, true));
        else content.Children.Add(name);
        var result = await Ask(delete ? "确认删除账户？" : "重命名账户", content, delete ? "永久删除" : "保存",
            destructive: delete, validate: () => { if (!delete) Unique(session, account.Renamed(name.Text)); });
        if (result != ContentDialogResult.Primary || !IsCurrentOath(session)) return;
        string label = name.Text;
        await Run("正在更新账户…", async () =>
        {
            await Task.Run(() =>
            {
                if (delete) session.Delete(account);
                else session.Rename(account, label);
            });
            Notice("操作成功", delete ? "账户已删除。" : "名称已更新。", InfoBarSeverity.Success);
        });
    }
}
