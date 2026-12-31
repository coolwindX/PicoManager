using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tests")]
namespace PicoManager;

internal interface ICard : IDisposable
{
    byte[] Transmit(byte[] command);
}

// Match both interfaces through their shared physical USB devnode. Never pick
// a reader by enumeration order, by its display name, or by VID/PID alone.
internal sealed class SmartCard : ICard
{
    private nint context, card;
    private const uint Exclusive = 1, T1 = 2, Reset = 1;
    private const string Pcsc = "winscard.dll", Cfg = "cfgmgr32.dll";
    private const string NoReader = "未找到与所选密钥匹配的 CCID 接口。请检查智能卡读卡器驱动和固件的 CCID 设置。";
    [StructLayout(LayoutKind.Sequential)]
    private struct Property { public Guid Format; public uint Id; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Pci { public uint Protocol, Size; }

    [DllImport(Pcsc)] private static extern uint SCardEstablishContext(uint scope, nint a, nint b, out nint context);
    [DllImport(Pcsc)] private static extern uint SCardReleaseContext(nint context);
    [DllImport(Pcsc)] private static extern uint SCardDisconnect(nint card, uint disposition);
    [DllImport(Pcsc, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint SCardListReadersW(nint context, nint groups, [Out] char[]? names, ref uint size);
    [DllImport(Pcsc, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint SCardGetReaderDeviceInstanceIdW(nint context, string reader, StringBuilder id, ref uint size);
    [DllImport(Pcsc, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint SCardConnectW(nint context, string reader, uint mode, uint protocols, out nint card, out uint active);
    [DllImport(Pcsc)] private static extern uint SCardTransmit(nint card, ref Pci protocol, byte[] send,
        uint length, nint recvProtocol, [Out] byte[] result, ref uint count);
    [DllImport(Cfg, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint CM_Get_Device_Interface_PropertyW(string path, ref Property property, out uint type,
        [Out] byte[] value, ref uint length, uint flags);
    [DllImport(Cfg, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint CM_Locate_DevNodeW(out uint dev, string id, uint flags);
    [DllImport(Cfg, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint CM_Get_Device_IDW(uint dev, StringBuilder id, uint count, uint flags);
    [DllImport(Cfg)] private static extern uint CM_Get_Parent(out uint parent, uint dev, uint flags);

    private static uint? UsbParent(string instance)
    {
        if (CM_Locate_DevNodeW(out var dev, instance, 0) != 0) return null;
        for (int level = 0; level < 10; level++)
        {
            var id = new StringBuilder(512);
            if (CM_Get_Device_IDW(dev, id, 512, 0) != 0) break;
            if (id.ToString().StartsWith(@"USB\VID_2E8A&PID_10FE\", StringComparison.OrdinalIgnoreCase))
                return dev;
            if (CM_Get_Parent(out var parent, dev, 0) != 0) break;
            dev = parent;
        }
        return null;
    }

    private static uint HidParent(Device device)
    {
        // DEVPKEY_Device_InstanceId
        var property = new Property { Format = new("78c34fc8-104a-4aca-9ea4-524d52996e57"), Id = 256 };
        var buffer = new byte[1024];
        uint size = (uint)buffer.Length;
        if (!device.IsPico || CM_Get_Device_Interface_PropertyW(device.Path, ref property, out var type, buffer, ref size, 0) != 0 ||
            type != 18 || size is < 4 or > 1024)
            throw new DeviceError("无法核对 HID 设备实例，请重新连接密钥。");
        return UsbParent(Encoding.Unicode.GetString(buffer, 0, (int)size).TrimEnd('\0')) ?? throw new DeviceError(NoReader);
    }

    private uint? ReaderParent(string name)
    {
        var id = new StringBuilder(512);
        uint count = 512;
        return SCardGetReaderDeviceInstanceIdW(context, name, id, ref count) == 0 ? UsbParent(id.ToString()) : null;
    }

    internal SmartCard(Device device)
    {
        var parent = HidParent(device);
        Check(SCardEstablishContext(0, 0, 0, out context));
        try
        {
            uint size = 0;
            Check(SCardListReadersW(context, 0, null, ref size));
            if (size is 0 or > 65536) throw new DeviceError(NoReader);
            var names = new char[size];
            Check(SCardListReadersW(context, 0, names, ref size));
            var matches = new string(names).Split('\0', StringSplitOptions.RemoveEmptyEntries)
                .Where(name => ReaderParent(name) == parent).ToArray();
            if (matches.Length != 1) throw new DeviceError(NoReader);
            Check(SCardConnectW(context, matches[0], Exclusive, T1, out card, out var active));
            if (active != T1 || HidParent(device) != parent || ReaderParent(matches[0]) != parent)
                throw new DeviceError("读卡器已更换或协议不匹配，已停止访问。");
        }
        catch { Dispose(); throw; }
    }

    private static void Check(uint code)
    {
        if (code == 0) return;
        throw new DeviceError(code switch
        {
            0x8010001D or 0x8010001E => "请检查 Windows 智能卡服务（SCardSvr）是否正在运行。",
            0x8010002E or 0x8010000C => NoReader,
            0x8010000B => "读卡器正被占用，请关闭其他管理工具后重试。",
            _ => $"智能卡连接中断（0x{code:X8}）。请重新连接并检查操作结果，避免重复写入。"
        });
    }

    public byte[] Transmit(byte[] command)
    {
        ObjectDisposedException.ThrowIf(card == 0, this);
        var pci = new Pci { Protocol = T1, Size = 8 };
        var result = new byte[65538];
        uint count = (uint)result.Length;
        try
        {
            Check(SCardTransmit(card, ref pci, command, (uint)command.Length, 0, result, ref count));
            if (count < 2 || count > result.Length) throw new DeviceError("智能卡响应长度错误。");
            return result[..(int)count];
        }
        finally { CryptographicOperations.ZeroMemory(result); }
    }

    public void Dispose()
    {
        if (card != 0) SCardDisconnect(card, Reset);
        if (context != 0) SCardReleaseContext(context);
        card = context = 0;
    }
}

internal sealed class CardError(ushort status) : DeviceError(status switch
{
    0x6982 => "OATH 未解锁或 OTP PIN 错误。请勿反复尝试。",
    0x6985 => "未检测到按键确认，或设备状态不允许此操作。",
    0x6984 => "账户已变化或 OATH 密码不正确，请重新读取。",
    0x6A82 or 0x6D00 => "固件未启用此智能卡应用或命令。",
    0x6A84 => "密钥存储空间不足。",
    _ => $"设备返回状态 {status:X4}。若刚执行写入，请先核对设备状态。"
})
{
    internal ushort Status => status;
}

internal static class Apdu
{
    internal static byte[] Select(this ICard card, string aid) => card.Send(0xA4, Convert.FromHexString(aid), p1: 4);

    internal static byte[] Send(this ICard card, byte ins, ReadOnlySpan<byte> data = default,
        byte p1 = 0, byte p2 = 0, byte cla = 0)
    {
        if (data.Length > 255) throw new DeviceError("命令长度超限。");
        var packet = new byte[data.Length == 0 ? 5 : data.Length + 6];
        packet[0] = cla;
        packet[1] = ins;
        packet[2] = p1;
        packet[3] = p2;
        packet[4] = (byte)data.Length;
        data.CopyTo(packet.AsSpan(5));
        using var output = new MemoryStream();
        try
        {
            for (int part = 0; part < 256; part++)
            {
                var response = card.Transmit(packet);
                try
                {
                    if (response.Length < 2 || output.Length + response.Length > 65538)
                        throw new DeviceError("智能卡响应无效。");
                    ushort sw = BinaryPrimitives.ReadUInt16BigEndian(response.AsSpan()[^2..]);
                    output.Write(response, 0, response.Length - 2);
                    if (sw == 0x9000) return output.ToArray();
                    // Pico FIDO's OATH LIST uses its own SEND REMAINING command.
                    if (ins != 0xA1 || sw != 0x6100 || response.Length == 2) throw new CardError(sw);
                    packet = [0, 0xA5, 0, 0, 0];
                }
                finally { CryptographicOperations.ZeroMemory(response); }
            }
            throw new DeviceError("智能卡分页过多。");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(packet);
            CryptographicOperations.ZeroMemory(output.GetBuffer());
        }
    }
}
