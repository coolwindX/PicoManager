using System.Buffers.Binary;

namespace PicoManager;

public sealed record BoardInfo(uint Build, uint Free, uint Used, uint Total, uint Files, uint Flash,
    uint FirmwareBytes, bool SecureBoot, bool BootLocked, byte? Slots, string Led, string Interfaces)
{
    public static BoardInfo Read(Device device)
    {
        using var card = new SmartCard(device);
        return Inspect(card);
    }

    internal static BoardInfo Inspect(ICard card)
    {
        // Only issue class 80 READ after checking the RP2350 Pico FIDO applet.
        // INS 1E has a different meaning on the management applet (class 00).
        var info = card.Select("A0583FC19B7E4F21");
        if (info.Length != 16 || info is not [1, 2, 8, 4, ..])
            throw new DeviceError(Ui.BoardUnsupported);
        var flash = card.Send(0x1E, cla: 0x80, p1: 2);
        var boot = card.Send(0x1E, cla: 0x80, p1: 3);
        uint Word(int i) => BinaryPrimitives.ReadUInt32BigEndian(flash.AsSpan(i * 4));
        if (flash.Length != 24 || boot is not [<= 1, <= 1, _] || (ulong)Word(0) + Word(1) != Word(2))
            throw new DeviceError(Ui.BadBoardStatus);
        var phy = ParseSettings(card.Send(0x1E, cla: 0x80, p1: 1));
        byte? slots = null;
        try
        {
            var otp = card.Select("A0000005272001");
            if (otp is [8, 4, _, _, var flags, _, _])
            {
                // The standard response covers only two slots. Pico FIDO's extended
                // status reports up to four, without triggering any OTP generation.
                byte mask = 0;
                foreach (var (tag, data) in Fields(card.Send(1, p1: 0x14)))
                {
                    if (tag is < 0xB0 or > 0xB3 || data is not [0xA0, 2, var ticket, var config, ..])
                        throw new DeviceError(Ui.BadSlot);
                    int index = tag - 0xB0;
                    mask |= (byte)(1 << index);
                    if ((ticket & 0x40) == 0 || (config & 8) != 0) mask |= (byte)(16 << index);
                }
                if ((mask & 3) == (flags & 3)) slots = mask;
            }
        }
        catch (CardError e) when (e.Status is 0x6A82 or 0x6D00) { }
        return new(BinaryPrimitives.ReadUInt32BigEndian(info.AsSpan(12)), Word(0), Word(1), Word(2),
            Word(3), Word(4), Word(5), boot[0] != 0, boot[1] != 0, slots, phy.Led, phy.Interfaces);
    }

    private static IEnumerable<(byte Tag, byte[] Value)> Fields(byte[] raw)
    {
        for (int i = 0; i < raw.Length;)
        {
            if (i + 2 > raw.Length || i + 2 + raw[i + 1] > raw.Length)
                throw new DeviceError(Ui.PartialConfig);
            byte tag = raw[i++], count = raw[i++];
            yield return (tag, raw[i..(i + count)]);
            i += count;
        }
    }

    private static (string Led, string Interfaces) ParseSettings(byte[] raw)
    {
        var led = new List<string>();
        var interfaces = new List<string>();
        foreach (var (tag, data) in Fields(raw))
        {
            if (data.Length == 0) continue;
            switch (tag)
            {
                case 4: led.Add($"GPIO {data[0]}"); break;
                case 5: led.Add(Ui.Brightness(data[0])); break;
                case 12:
                    led.Add(data[0] switch { 1 => "Pico", 2 => "Pimoroni", 3 => "WS2812", 255 => Ui.Off, _ => Ui.LedDriver(data[0]) });
                    string[] orders = ["RGB", "RBG", "GRB", "GBR", "BRG", "BGR"];
                    if (data.Length == 2 && data[1] < orders.Length) led.Add(orders[data[1]]);
                    break;
                case 11:
                    string[] names = ["CCID", "WebCCID", "HID", Ui.Keyboard, Ui.Network];
                    for (int i = 0; i < names.Length; i++)
                        if ((data[0] & (1 << i)) != 0) interfaces.Add(names[i]);
                    break;
            }
        }
        return (led.Count == 0 ? Ui.FirmwareDefault : string.Join("  ·  ", led),
            interfaces.Count == 0 ? Ui.NotReported : string.Join("  ·  ", interfaces));
    }

    public string Slot(int index)
    {
        if (Slots is not byte flags) return Ui.SlotUnavailable;
        if ((flags & (1 << index)) == 0) return Ui.Unconfigured;
        return (flags & (16 << index)) != 0 ? Ui.ButtonSlot : Ui.Configured;
    }
}
