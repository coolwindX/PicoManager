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
    public string Firmware => Version == 0 ? Ui.NotReported : $"v{Version >> 8}.{Version & 255}";
    public bool CanRead => Management && HasPin && !MustChange && Retries != 0;
}

public sealed record Passkey(string Site, string Account, string Display, byte[] Id, byte[] UserId)
{
    // Pico FIDO v8.4 credential.h: CRED_PROTO_26_S with CRED_RESIDENT_LEN.
    public bool CanRename => Id.Length == 42 && Id.AsSpan(4, 4) is [0xf1, 0xd0, 0x02, 0x06];
    public string Identifier => Convert.ToHexString(Id);
    public string ShortId => Identifier.Length <= 12 ? Identifier : $"{Identifier[..6]}…{Identifier[^6..]}";
    public string Title => Account.Length != 0 ? Account : Display.Length != 0 ? Display : Ui.Unnamed;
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
            0x31 => Ui.PinIncorrect,
            0x32 => Ui.PinBlocked,
            0x34 => Ui.PinTemporary,
            0x33 or 0x38 => Ui.PinExpired,
            0x35 or 0x36 => Ui.PinRequired,
            0x37 => Ui.PinPolicy,
            0x2e => Ui.CredentialMissing,
            0x27 or 0x30 or 0x40 => Ui.Rejected,
            0x05 or 0x2f or 0x3a => Ui.Timeout,
            0x06 => Ui.Busy,
            -1 or -2 or -10 => Ui.Communication,
            -4 or 0x12 or 0x26 => Ui.BadResponse,
            _ => Ui.FidoError(result)
        });
    }
}

public static class Policy
{
    public static void Pin(string? pin)
    {
        if (string.IsNullOrEmpty(pin) || pin.Contains('\0') || Encoding.UTF8.GetByteCount(pin) > 63)
            throw new DeviceError(Ui.InvalidPin);
    }

    public static string NewPin(string pin, string repeat, int min, string? current)
    {
        Pin(pin);
        if (pin != repeat) throw new DeviceError(Ui.PinMismatch);
        var value = pin.Normalize();
        Pin(value);
        if (value.EnumerateRunes().Count() < Math.Max(min, 4)) throw new DeviceError(Ui.ShortPin(Math.Max(min, 4)));
        if (value == current) throw new DeviceError(Ui.SamePin);
        return value;
    }

    public static void Name(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Any(char.IsControl) || Encoding.UTF8.GetByteCount(name) > 64)
            throw new DeviceError(Ui.InvalidName);
    }
}
