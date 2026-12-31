using Microsoft.UI.Xaml.Controls;

namespace PicoManager;

public sealed partial class MainWindow
{
    private BoardInfo? board;

    private void RenderBoard(PicoKey device)
    {
        var read = ActionButton(board == null ? Ui.ReadStatus : Ui.UpdateStatus, "\uE72C", async () =>
        {
            await Run(Ui.ReadingStatus, async () => board = await Task.Run(() => BoardInfo.Read(device.Device)));
        });
        read.IsEnabled = oath == null;
        body.Children.Add(Split(Label(Ui.Hardware, 20, true), read));
        if (oath != null)
            body.Children.Add(Label(Ui.ReaderInUse, 13, muted: true));
        if (board is not { } info)
        {
            body.Children.Add(Label(Ui.HardwareHint, 14, muted: true));
            return;
        }

        static string Size(uint bytes) => bytes >= 1048576 ? $"{bytes / 1048576.0:0.##} MiB" : $"{bytes / 1024.0:0.##} KiB";
        var usage = new ProgressBar { Maximum = Math.Max(1u, info.Total), Value = info.Used };
        body.Children.Add(Card(Column(10, Split(Label(Ui.DataPool, 16, true), Label(Ui.Files(info.Files), muted: true)),
            usage, Label(Ui.Space(Size(info.Used), Size(info.Free), Size(info.Total)), 13))));
        body.Children.Add(Fact(Ui.Build(info.Build), Ui.Flash(Size(info.Flash), Size(info.FirmwareBytes)), "\uE950"));
        body.Children.Add(Fact(Ui.SecureBoot, (info.SecureBoot ? Ui.Enabled : Ui.Disabled) +
            (info.BootLocked ? Ui.BootLocked : Ui.BootUnlocked), "\uEA18"));
        body.Children.Add(Fact(Ui.Led, info.Led, "\uE706"));
        body.Children.Add(Fact(Ui.UsbInterfaces, info.Interfaces + Ui.FirmwareAllowed, "\uE88E"));
        body.Children.Add(Fact(Ui.Slots, string.Join("\n", Enumerable.Range(0, 4)
            .Select(i => Ui.Slot(i + 1, info.Slot(i)))), "\uE823"));
    }
}
