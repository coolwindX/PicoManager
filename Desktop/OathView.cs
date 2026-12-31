using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace PicoManager;

public sealed partial class MainWindow
{
    private readonly NavigationViewItem oathPage = Page("OATH 验证码", "\uE823");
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
        await Run("连接 OATH…", async () =>
        {
            oath = await Task.Run(() => new OathSession(device.Device));
            protection = oath.Protection;
            protectionError = null;
            if (oath.Unlocked) BeginSession();
        });
        if (oath is not { } session || !IsCurrentOath(session)) return null;
        if (session.Unlocked) return session;
        bool pin = session.Access == OathAccess.Pin;
        var input = PinBox(pin ? "独立 OTP PIN" : "OATH PIN（访问密码）");
        input.MaxLength = 127;
        try
        {
            var result = await Ask("解锁 OATH", Column(12, Label(device.Device.Label, 16, true), input,
                Label(pin ? "请使用独立的 OTP PIN。固件限制尝试次数，请勿输入 FIDO PIN 试错。" :
                    "请使用此密钥的 OATH 访问密码，应用不会保存密码。", 13, muted: true)), "解锁",
                validate: () => { if (input.Password.Length == 0) throw new DeviceError("请输入验证信息。"); });
            if (!IsCurrentOath(session)) return null;
            if (result != ContentDialogResult.Primary) { CloseOath(); Render(); return null; }
            string secret = input.Password;
            input.Password = "";
            await Run("验证 OATH…", async () =>
            {
                await Task.Run(() => session.Unlock(secret));
                BeginSession();
            });
            return IsCurrentOath(session) && session.Unlocked ? session : null;
        }
        finally { input.Password = ""; }
    }

    private static string Summary(OathAccount account) =>
        (account.Hotp ? "HOTP" : $"TOTP  ·  {account.Period} 秒") + "  ·  " + account.Algorithm +
        (account.Touch ? "  ·  按键确认" : "");

    private void RenderOath()
    {
        var title = Label("OATH 验证码", 28, true);
        if (oath is not { Unlocked: true } session)
        {
            body.Children.Add(title);
            body.Children.Add(Hero("在安全密钥上生成验证码",
                "查看和管理 TOTP 与 HOTP 账户。需要启用 CCID，已设置访问保护的设备还需单独验证。",
                ActionButton("读取账户", "\uE8D7", async () => await OpenOathSession(), true)));
            body.Children.Add(Fact("仅在本机显示", $"首次解锁 {LockLabel(autoLock.Seconds)} 后自动锁定。添加账户时可切换窗口复制并粘贴密钥。", "\uE72E"));
            body.Children.Add(Label("OATH 与 FIDO PIN 相互独立。列表锁定仅关闭本次访问，未设保护的密钥仍可被重新读取。", 13, muted: true));
            return;
        }
        var actions = Row(8);
        if (session.CanSetPassword)
            actions.Children.Add(ActionButton(session.Access == OathAccess.Open ? "设置 OATH PIN" : "更改 OATH PIN",
                "\uE8D7", async () => await ProtectOath(session)));
        body.Children.Add(Split(title, actions));
        if (displayed is { } shown) RenderCode(shown.Account, shown.Code);
        string protection = session.Access switch
        {
            OathAccess.Password => "访问密码已验证", OathAccess.Pin => "OTP PIN 已验证", _ => "未设置访问保护"
        };
        body.Children.Add(Split(Column(4, Label($"账户  ·  {session.Accounts.Count}", 18, true),
            Label(protection, 13, muted: true)), ActionButton("添加账户", "\uE710", () => AddOath(session), true)));
        if (session.Accounts.Count == 0)
        {
            body.Children.Add(Fact("还没有 OATH 账户", "从网站的两步验证设置中获取 Base32 密钥或 otpauth 链接。", "\uE823"));
            return;
        }
        var filter = new TextBox { PlaceholderText = "搜索发行方或账户" };
        var rows = Column(8);
        void Filter()
        {
            rows.Children.Clear();
            foreach (var account in session.Accounts.Where(a => a.Name.Contains(filter.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var details = Column(4, Label(account.Name, 16, true),
                    Label(account.Supported ? Summary(account) : "含附加数据或格式不受支持，仅供查看", 13, muted: true));
                var generate = ActionButton(account.Hotp ? "生成下一码" : "生成验证码", "\uE823", () => Generate(session, account));
                var edit = new Button { Content = Glyph("\uE712") };
                ToolTipService.SetToolTip(edit, "重命名或删除");
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(edit, "管理账户");
                edit.Click += (_, _) => EditOath(session, account);
                generate.IsEnabled = edit.IsEnabled = account.Supported;
                rows.Children.Add(Card(Split(details, Row(6, generate, edit))));
            }
            if (rows.Children.Count == 0) rows.Children.Add(Label("没有符合条件的账户。", muted: true));
        }
        filter.TextChanged += (_, _) => Filter();
        Filter();
        body.Children.Add(filter);
        body.Children.Add(rows);
    }

    private async void Generate(OathSession session, OathAccount account)
    {
        if (!IsCurrentOath(session)) return;
        if (account.Hotp && await Ask("生成下一条 HOTP？", Column(10, Label(account.Name, 17, true),
            Label("每次生成都会推进密钥的计数器。请只在网站需要时生成，连续生成可能导致不同步。")),
            "生成一次", destructive: true) != ContentDialogResult.Primary) return;
        if (!IsCurrentOath(session)) return;
        await Run(account.Touch ? "请短按 BOOT 确认…" : "正在生成验证码…", async () =>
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
        var copy = ActionButton("复制", "\uE8C8", () =>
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
                    Notice("已复制验证码", "剪贴板内容可被其他本机程序读取。使用后请清空剪贴板。");
                    return;
                }
            }
            catch (Exception) { }
            Notice("无法访问剪贴板", "请手动输入验证码。", InfoBarSeverity.Warning);
        });
        var description = Label("已推进 HOTP 计数器", 13, muted: true);
        var bar = new ProgressBar { Maximum = Math.Max(1, account.Period), Visibility = account.Hotp ? Visibility.Collapsed : Visibility.Visible };
        var hide = ActionButton("隐藏", "\uE711", () => { ClearCode(); Render(); });
        body.Children.Add(Card(Column(8, Split(Label(account.Name, 16, true), hide), Split(digits, copy), bar, description)));
        if (code.ExpiresAt is not long until) return;
        void Update()
        {
            long left = until - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bar.Value = Math.Clamp(left, 0, account.Period);
            if (left <= 0 || left > account.Period)
            {
                copy.IsEnabled = false;
                digits.Text = "已过期";
                description.Text = "请重新生成验证码。";
                ClearCode();
            }
            else description.Text = $"剩余 {left} 秒";
        }
        tick = (_, _) => Update();
        countdown.Tick += tick;
        countdown.Start();
        Update();
    }
}
