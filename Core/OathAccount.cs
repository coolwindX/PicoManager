using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PicoManager;

public sealed record OathAccount(string Name, byte Type, byte Properties)
{
    public bool Hotp => (Type & 0xF0) == 0x10;
    public bool Touch => (Properties & 1) != 0;
    public bool HasExtraData => (Properties & 4) != 0;
    public string Algorithm => (Type & 15) switch { 1 => "SHA1", 2 => "SHA256", 3 => "SHA512", _ => "未知" };
    public int Period
    {
        get
        {
            if (Hotp) return 0;
            int slash = Name.IndexOf('/');
            if (slash <= 0 || !Name[..slash].All(char.IsAsciiDigit)) return 30;
            return int.TryParse(Name[..slash], out var seconds) && seconds is >= 1 and <= 86400 ? seconds : -1;
        }
    }
    public bool Supported => (Type >> 4) is 1 or 2 && Algorithm != "未知" && Period >= 0 && !HasExtraData;

    public string Renamed(string label)
    {
        label = label.Trim();
        Policy.Name(label);
        if (!Hotp && Period != 30) label = $"{Period}/{label}";
        if ((this with { Name = label }).Period != Period) throw new DeviceError("名称不能改变验证码周期。");
        return label;
    }
}

// Only the account metadata survives registration. Avoid a record ToString containing a seed.
public sealed class OathRegistration : IDisposable
{
    public OathAccount Account { get; }
    public byte Digits { get; }
    public ulong Counter { get; }
    internal byte[] Secret { get; }

    private OathRegistration(OathAccount account, byte digits, ulong counter, byte[] secret)
    {
        Account = account;
        Digits = digits;
        Counter = counter;
        Secret = secret;
    }
    public void Dispose() => CryptographicOperations.ZeroMemory(Secret);

    public static OathRegistration Parse(string input, bool touch, string label = "", bool hotp = false,
        string algorithm = "SHA1", string digits = "6", string period = "30", string counter = "0")
    {
        input = input.Trim();
        if (input.StartsWith("otpauth:", StringComparison.OrdinalIgnoreCase))
        {
            if (input.Length > 2048 || !Uri.TryCreate(input, UriKind.Absolute, out var uri) ||
                uri.Host is not ("totp" or "hotp") || uri.UserInfo != "" || uri.Port != -1 ||
                uri.Fragment != "" || uri.AbsolutePath.Length < 2)
                throw new DeviceError("请输入完整的 otpauth://totp/ 或 otpauth://hotp/ 链接。");
            hotp = uri.Host == "hotp";
            label = Uri.UnescapeDataString(uri.AbsolutePath[1..]).Trim();
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var part in uri.Query.TrimStart('?').Split('&'))
            {
                var pair = part.Split('=', 2);
                if (pair.Length != 2 || !fields.TryAdd(Uri.UnescapeDataString(pair[0]), Uri.UnescapeDataString(pair[1])))
                    throw new DeviceError("链接包含重复或不完整的参数。");
            }
            string issuer = fields.GetValueOrDefault("issuer", "").Trim();
            if (issuer != "")
            {
                if (!label.Contains(':')) label = issuer + ":" + label;
                else if (label.Split(':', 2)[0].Trim() != issuer) throw new DeviceError("链接中的发行方不一致。");
            }
            if (fields.ContainsKey("encoder") || fields.ContainsKey("t0") ||
                (hotp ? fields.ContainsKey("period") : fields.ContainsKey("counter")))
                throw new DeviceError("此链接包含不支持的验证码参数。");
            input = fields.GetValueOrDefault("secret", "");
            algorithm = fields.GetValueOrDefault("algorithm", "SHA1");
            digits = fields.GetValueOrDefault("digits", "6");
            period = fields.GetValueOrDefault("period", "30");
            counter = fields.GetValueOrDefault("counter", "");
        }

        label = label.Trim();
        Policy.Name(label);
        byte hash = algorithm.ToUpperInvariant() switch
        {
            "SHA1" or "SHA-1" => 1, "SHA256" or "SHA-256" => 2, "SHA512" or "SHA-512" => 3,
            _ => throw new DeviceError("仅支持 SHA1、SHA256 和 SHA512。")
        };
        if (digits is not ("6" or "7" or "8")) throw new DeviceError("验证码须为 6、7 或 8 位。");
        ulong initial = 0;
        int seconds = 30;
        if (hotp)
        {
            if (!ulong.TryParse(counter, NumberStyles.None, CultureInfo.InvariantCulture, out initial) || initial == ulong.MaxValue)
                throw new DeviceError("请填写有效的 HOTP 初始计数器。");
        }
        else
        {
            if (!int.TryParse(period, NumberStyles.None, CultureInfo.InvariantCulture, out seconds) || seconds is < 1 or > 86400)
                throw new DeviceError("周期须为 1 至 86400 秒。");
            if (seconds != 30) label = $"{seconds}/{label}";
        }
        var account = new OathAccount(label, (byte)((hotp ? 0x10 : 0x20) | hash), (byte)(touch ? 1 : 0));
        if (!hotp && account.Period != seconds) throw new DeviceError("名称不能以数字和斜杠开头。");
        return new(account, (byte)(digits[0] - '0'), initial, Decode(input));
    }

    private static byte[] Decode(string input)
    {
        var compact = input.Replace(" ", "").Replace("-", "").ToUpperInvariant();
        var text = compact.TrimEnd('=');
        int padding = compact.Length - text.Length;
        if (text.Length is < 2 or > 103 || text.Length % 8 is 1 or 3 or 6 ||
            (padding != 0 && (padding > 6 || compact.Length % 8 != 0)))
            throw new DeviceError("请输入有效的 Base32 密钥，解码后最多 64 字节。");
        var bytes = new byte[text.Length * 5 / 8];
        int offset = 0, bits = 0, buffer = 0;
        try
        {
            foreach (char c in text)
            {
                int digit = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".IndexOf(c);
                if (digit < 0) throw new DeviceError("Base32 密钥只能包含 A–Z 和 2–7。");
                buffer = (buffer << 5) | digit;
                bits += 5;
                if (bits < 8) continue;
                bits -= 8;
                bytes[offset++] = (byte)(buffer >> bits);
                buffer &= (1 << bits) - 1;
            }
            if (buffer != 0) throw new DeviceError("Base32 密钥末尾无效，请检查是否粘贴完整。");
            return bytes;
        }
        catch { CryptographicOperations.ZeroMemory(bytes); throw; }
    }
}
