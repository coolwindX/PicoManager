using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PicoManager;

public sealed partial class MainWindow
{
    private OathAccess? protection;
    private string? protectionError;

    private static string LockLabel(int seconds) => seconds < 60 ? $"{seconds} 秒" : $"{seconds / 60} 分钟";

    private void RenderSecurity(DeviceInfo? info)
    {
        body.Children.Add(Label("安全设置", 28, true));
        var interval = new ComboBox
        {
            MinWidth = 110,
            ItemsSource = AutoLock.Options.Select(LockLabel).ToArray(),
            SelectedIndex = AutoLock.Options.ToList().IndexOf(autoLock.Seconds)
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(interval, "自动锁定时间");
        interval.SelectionChanged += (_, _) =>
        {
            int index = interval.SelectedIndex;
            if (index < 0 || index >= AutoLock.Options.Count) return;
            int seconds = AutoLock.Options[index];
            if (seconds == autoLock.Seconds || LockIfExpired()) return;
            bool saved = autoLock.SetSeconds(seconds);
            LockIfExpired();
            if (!saved) Notice("设置未保存", "本次运行已应用新时限，但无法写入本地设置。", InfoBarSeverity.Warning);
        };
        body.Children.Add(Card(Split(Column(5, Label("自动锁定", 17, true),
            Label("从首次解锁开始计时。切换窗口或页面不会锁定，也不会重置计时。", 13, muted: true)), interval)));
        if (info == null)
        {
            body.Children.Add(Label("连接并选择安全密钥后，可管理 FIDO PIN 和 OATH PIN。", muted: true));
            return;
        }

        var fido = ActionButton(info.HasPin ? "更改 PIN" : "设置 PIN", "\uE8D7", EditPin);
        fido.IsEnabled = info.Retries != 0;
        string state = info.MustChange ? "需要更改" : info.Retries == 0 ? "已锁定" : info.HasPin ? "已设置" : "尚未设置";
        body.Children.Add(Card(Split(Column(6, Label("FIDO PIN", 18, true),
            Label($"{state}  ·  最少 {info.Minimum} 个字符", 14, muted: true),
            Label($"剩余尝试次数  ·  {Attempts(info)}", 13)), fido)));

        string description = protection switch
        {
            OathAccess.Open => "尚未设置",
            OathAccess.Password => "已设置",
            OathAccess.Pin => "使用独立 OTP PIN 保护，无法直接改为访问密码。",
            _ => protectionError ?? "正在读取保护状态…"
        };
        var manage = ActionButton(protection switch
        {
            OathAccess.Open => "设置 PIN",
            OathAccess.Password => "更改 PIN",
            OathAccess.Pin => "查看账户",
            _ => "重新检测"
        }, "\uE8D7", async () =>
        {
            if (protection == null) { await LoadOathStatus(); return; }
            if (protection == OathAccess.Pin) { nav.SelectedItem = oathPage; return; }
            await ManageOathPin();
        });
        var details = Column(6, Label("OATH PIN（访问密码）", 18, true), Label(description, 14, muted: true));
        if (protection is OathAccess.Open or OathAccess.Password)
            details.Children.Add(Label($"最少 {OathSession.MinimumPinLength} 个字符  ·  独立于 FIDO PIN", 13));
        body.Children.Add(Card(Split(details, manage)));
        body.Children.Add(Fact("FIDO 始终验证用户", info.AlwaysUv ? "已启用" : "未启用", "\uEA18"));
        body.Children.Add(Label("FIDO PIN 的尝试次数由设备保存，重新插拔不会补回。次数耗尽后 PIN 将锁定，重置 FIDO 会清除原有凭据。", 13, muted: true));
    }

    private Task LoadOathStatus()
    {
        if (key is not { } device || oath != null) return Task.CompletedTask;
        return Run("正在读取 OATH 保护状态…", () => ProbeOath(device.Device));
    }

    private async Task ProbeOath(Device device)
    {
        protection = null;
        protectionError = null;
        try { protection = await Task.Run(() => OathSession.ReadProtection(device)); }
        catch (DeviceError ex) { protectionError = ex.Message; }
        catch (Exception) { protectionError = "无法读取 OATH 状态，请检查智能卡服务和 CCID 接口。"; }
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
            else Notice("无法设置 OATH PIN", "检测到独立 OTP PIN，已保留现有保护。", InfoBarSeverity.Warning);
        }
        finally
        {
            if (temporary && oath == session && !busy && !closed) { CloseOath(); Render(); }
        }
    }
}
