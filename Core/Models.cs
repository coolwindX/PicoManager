using System.Text;

namespace PicoManager;

public sealed record Device(string Path, ushort Vendor, ushort Product)
{
    public bool IsPico => (Vendor, Product) == (0x2E8A, 0x10FE);
    public string Usb => $"{Vendor:X4} : {Product:X4}";
    public string Label => $"PICO FIDO  ·  {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Path)))[..6]}";
}

public sealed record DeviceInfo(ulong Version, bool HasPin, int? Retries, int Minimum,
    bool MustChange, bool Management, bool AlwaysUv)
{
    public const string Aaguid = "89fb94b7-06c9-3673-9b7e-30526d968145";
    public string Firmware => Version == 0 ? "未报告" : $"v{Version >> 8}.{Version & 255}";
    public bool CanRead => Management && HasPin && !MustChange && Retries != 0;
}

public sealed record Passkey(string Site, string Account, string Display, byte[] Id, byte[] UserId)
{
    // Pico FIDO v8.4 credential.h: CRED_PROTO_26_S with CRED_RESIDENT_LEN.
    public bool CanRename => Id.Length == 42 && Id.AsSpan(4, 4) is [0xf1, 0xd0, 0x02, 0x06];
    public string Identifier => Convert.ToHexString(Id);
    public string ShortId => Identifier.Length <= 12 ? Identifier : $"{Identifier[..6]}…{Identifier[^6..]}";
    public string Title => Account.Length != 0 ? Account : Display.Length != 0 ? Display : "未命名账户";
    public bool Matches(string search) =>
        new[] { Site, Account, Display, Identifier }.Any(x => x.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
}
public sealed record Inventory(IReadOnlyList<Passkey> Keys, ulong Remaining)
{
    public int Sites => Keys.Select(k => k.Site).Distinct(StringComparer.OrdinalIgnoreCase).Count();
}

public class DeviceError(string message) : Exception(message)
{
    public static void Check(int result)
    {
        if (result == 0) return;
        throw new DeviceError(result switch
        {
            0x31 => "PIN 不正确，已停止操作。请先查看剩余尝试次数。",
            0x32 => "PIN 已锁定。请勿继续尝试，请先确认各个网站的备用登录方式。",
            0x34 => "PIN 已暂时锁定。请重新插入安全密钥后再试。",
            0x33 or 0x38 => "PIN 授权失效，请重新验证。",
            0x35 or 0x36 => "设备需要 PIN，请前往“安全设置”。",
            0x37 => "PIN 不符合设备策略，请更换 PIN。",
            0x2e => "设备上已找不到此凭据，请重新读取列表。",
            0x27 or 0x30 or 0x40 => "设备拒绝了请求，请检查安全策略。",
            0x05 or 0x2f or 0x3a => "设备响应超时，请检查连接，必要时按下设备确认键。",
            0x06 => "设备正忙，请关闭其他正在使用安全密钥的程序。",
            -1 or -2 or -10 => "无法与安全密钥通信，请检查 USB 连接和管理员权限。",
            -4 or 0x12 or 0x26 => "无法解析设备返回的数据，固件或凭据算法可能不兼容。",
            _ => $"安全密钥操作失败（libfido2 错误码 {result}）。"
        });
    }
}

public static class Policy
{
    public static void Pin(string? pin)
    {
        if (string.IsNullOrEmpty(pin) || pin.Contains('\0') || Encoding.UTF8.GetByteCount(pin) > 63)
            throw new DeviceError("请输入有效的设备 PIN，最多 63 个 UTF-8 字节。");
    }

    public static string NewPin(string pin, string repeat, int min, string? current)
    {
        Pin(pin);
        if (pin != repeat) throw new DeviceError("两次输入的新 PIN 不一致。");
        var value = pin.Normalize();
        Pin(value);
        if (value.EnumerateRunes().Count() < Math.Max(min, 4)) throw new DeviceError($"新 PIN 至少需要 {Math.Max(min, 4)} 个字符。");
        if (value == current) throw new DeviceError("请使用与当前 PIN 不同的新 PIN。");
        return value;
    }

    public static void Name(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Any(char.IsControl) || Encoding.UTF8.GetByteCount(name) > 64)
            throw new DeviceError("名称不能为空、包含控制字符或超过 64 个 UTF-8 字节。");
    }
}
