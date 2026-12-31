using Microsoft.UI.Xaml.Controls;

namespace PicoManager;

public sealed partial class MainWindow
{
    private BoardInfo? board;

    private void RenderBoard(PicoKey device)
    {
        var read = ActionButton(board == null ? "读取状态" : "更新状态", "\uE72C", async () =>
        {
            await Run("读取设备状态…", async () => board = await Task.Run(() => BoardInfo.Read(device.Device)));
        });
        read.IsEnabled = oath == null;
        body.Children.Add(Split(Label("硬件与存储", 20, true), read));
        if (oath != null)
            body.Children.Add(Label("OATH 会话正在使用智能卡接口。请先点击上方的“锁定”再读取硬件状态。", 13, muted: true));
        if (board is not { } info)
        {
            body.Children.Add(Label("通过智能卡接口读取存储用量、启动保护和 OTP 槽位的状态。", 14, muted: true));
            return;
        }

        static string Size(uint bytes) => bytes >= 1048576 ? $"{bytes / 1048576.0:0.##} MiB" : $"{bytes / 1024.0:0.##} KiB";
        var usage = new ProgressBar { Maximum = Math.Max(1u, info.Total), Value = info.Used };
        body.Children.Add(Card(Column(10, Split(Label("设备数据区", 16, true), Label($"{info.Files} 个文件", muted: true)),
            usage, Label($"已用 {Size(info.Used)}    ·    可用 {Size(info.Free)}    ·    总计 {Size(info.Total)}", 13))));
        body.Children.Add(Fact($"RP2350  ·  构建 {info.Build}", $"Flash {Size(info.Flash)}    ·    固件 {Size(info.FirmwareBytes)}", "\uE950"));
        body.Children.Add(Fact("安全启动", (info.SecureBoot ? "已启用" : "未启用") +
            (info.BootLocked ? "    ·    启动配置已锁定" : "    ·    启动配置未锁定"), "\uEA18"));
        body.Children.Add(Fact("LED 配置", info.Led, "\uE706"));
        body.Children.Add(Fact("USB 接口配置", info.Interfaces + "（固件允许的接口）", "\uE88E"));
        body.Children.Add(Fact("OTP 槽位", string.Join("\n", Enumerable.Range(0, 4)
            .Select(i => $"槽位 {i + 1}   {info.Slot(i)}")), "\uE823"));
    }
}
