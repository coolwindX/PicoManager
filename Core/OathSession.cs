using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PicoManager;

public enum OathAccess { Open, Password, Pin }
public sealed record OathCode(string Value, long? ExpiresAt)
{
    // Check the same window for both display and copy. A clock jump back
    // before the generating time step also invalidates the code.
    public bool IsValidAt(long now, int period) => ExpiresAt is not long end ||
        (period > 0 && now >= end - period && now < end);

    public override string ToString() => "[OATH]";
}

// Owns one exclusive PC/SC handle. No PIN, password, or enrollment secret is cached.
public sealed class OathSession : IDisposable
{
    private readonly ICard card;
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly byte[] salt, challenge;
    public const int MinimumPinLength = 6;
    private readonly bool pinReported;
    public bool CanSetPassword => Unlocked && Access != OathAccess.Pin && !pinReported;
    public OathAccess Access { get; }
    public OathAccess Protection => pinReported ? OathAccess.Pin : Access;
    public bool Unlocked { get; private set; }
    public IReadOnlyList<OathAccount> Accounts { get; private set; } = [];
    public OathSession(Device device) : this(new SmartCard(device)) { }

    // A settings probe never submits a PIN or retains an account list.
    public static OathAccess ReadProtection(Device device) => ReadProtection(new SmartCard(device));

    internal static OathAccess ReadProtection(ICard card)
    {
        using var probe = new OathSession(card, statusOnly: true);
        return probe.Protection;
    }

    internal OathSession(ICard connection, bool statusOnly = false)
    {
        card = connection;
        try
        {
            var selected = card.Select("A0000005272101");
            var fields = new Dictionary<int, byte[]>();
            foreach (var (tag, value) in Fields(selected))
                if (!fields.TryAdd(tag, value)) throw Invalid();
            if (fields.GetValueOrDefault(0x79) is not [8, 4, _] || fields.GetValueOrDefault(0x71) is not { Length: 8 } id)
                throw new DeviceError(Ui.BadApplet);
            salt = id;
            pinReported = fields.ContainsKey(0x82);
            challenge = fields.GetValueOrDefault(0x74, []);
            if (fields.ContainsKey(0x74))
            {
                if (challenge.Length != 8 || fields.GetValueOrDefault(0x7B) is not [1]) throw Invalid();
                Access = OathAccess.Password;
                return;
            }
            try
            {
                if (statusOnly)
                {
                    // v8.4 can omit the OTP PIN flag from SELECT. LIST then returns
                    // 6982 if a PIN is required. Discard its bytes without decoding names.
                    if (!pinReported) CryptographicOperations.ZeroMemory(card.Send(0xA1, [1]));
                }
                else { Accounts = List(); Unlocked = true; }
            }
            catch (CardError e) when (e.Status == 0x6982) { Access = OathAccess.Pin; }
        }
        catch { Dispose(); throw; }
    }

    private static DeviceError Invalid() => new(Ui.InvalidOath);

    private static IEnumerable<(byte Tag, byte[] Value)> Fields(byte[] data)
    {
        for (int i = 0; i < data.Length;)
        {
            if (data.Length - i < 2) throw Invalid();
            byte tag = data[i++], length = data[i++];
            if (length > data.Length - i) throw Invalid();
            yield return (tag, data[i..(i + length)]);
            i += length;
        }
    }

    public void Unlock(string value)
    {
        if (Unlocked || string.IsNullOrEmpty(value) || Utf8.GetByteCount(value) > 127)
            throw new DeviceError(Ui.CheckOath);
        try
        {
            if (Access == OathAccess.Pin)
            {
                var data = new byte[2 + Utf8.GetByteCount(value)];
                data[0] = 0x80;
                data[1] = (byte)(data.Length - 2);
                try { Utf8.GetBytes(value, data.AsSpan(2)); card.Send(0xB2, data); }
                finally { CryptographicOperations.ZeroMemory(data); }
            }
            else if (Access == OathAccess.Password) ValidatePassword(value);
            else throw Invalid();
            Accounts = List();
            Unlocked = true;
        }
        catch { Dispose(); throw; } // A new attempt must start with a fresh SELECT.
    }

    private void ValidatePassword(string password)
    {
        // YKOATH password derivation and mutual challenge/response.
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 1000, HashAlgorithmName.SHA1, 16);
        var data = new byte[32];
        Span<byte> expected = stackalloc byte[20];
        try
        {
            data[0] = 0x75;
            data[1] = 20;
            HMACSHA1.HashData(key, challenge, data.AsSpan(2, 20));
            data[22] = 0x74;
            data[23] = 8;
            RandomNumberGenerator.Fill(data.AsSpan(24));
            HMACSHA1.HashData(key, data.AsSpan(24), expected);
            var response = card.Send(0xA3, data);
            try
            {
                if (response is not [0x75, 20, ..] || !CryptographicOperations.FixedTimeEquals(response.AsSpan(2), expected))
                    throw new DeviceError(Ui.MutualAuth);
            }
            finally { CryptographicOperations.ZeroMemory(response); }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(data);
            CryptographicOperations.ZeroMemory(expected);
        }
    }

    public static void ValidateNewPassword(string value, string confirm)
    {
        if (value != confirm) throw new DeviceError(Ui.PasswordMismatch);
        if (string.IsNullOrWhiteSpace(value) || value.EnumerateRunes().Count() < MinimumPinLength || value.Any(char.IsControl) ||
            Encoding.UTF8.GetByteCount(value) > 127)
            throw new DeviceError(Ui.ShortOathPin(MinimumPinLength));
    }

    public void SetPassword(string value, string confirm)
    {
        // SET CODE revokes a legacy OTP PIN on this firmware. Do not convert PIN sessions.
        if (!CanSetPassword) throw new DeviceError(Ui.CannotChange);
        ValidateNewPassword(value, confirm);
        Check();
        var packet = new byte[51];
        try
        {
            packet[0] = 0x73;
            packet[1] = 17;
            packet[2] = 0x21;
            Rfc2898DeriveBytes.Pbkdf2(value, salt, packet.AsSpan(3, 16), 1000, HashAlgorithmName.SHA1);
            packet[19] = 0x74;
            packet[20] = 8;
            RandomNumberGenerator.Fill(packet.AsSpan(21, 8));
            packet[29] = 0x75;
            packet[30] = 20;
            HMACSHA1.HashData(packet.AsSpan(3, 16), packet.AsSpan(21, 8), packet.AsSpan(31, 20));
            card.Send(3, packet);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(packet);
            Dispose();
        }
    }

    private List<OathAccount> List()
    {
        var accounts = new List<OathAccount>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        // v8.4 extended LIST: type/algorithm, UTF-8 name, properties.
        foreach (var (tag, bytes) in Fields(card.Send(0xA1, [1])))
        {
            if (tag != 0x72 || bytes.Length is < 3 or > 129 || accounts.Count >= 255) throw Invalid();
            string name;
            try { name = Utf8.GetString(bytes, 1, bytes.Length - 2); }
            catch (DecoderFallbackException) { throw Invalid(); }
            if (string.IsNullOrWhiteSpace(name) || name.Any(char.IsControl) || !names.Add(name)) throw Invalid();
            accounts.Add(new(name, bytes[0], bytes[^1]));
        }
        return accounts;
    }

    private void Check(OathAccount? target = null, string? newName = null)
    {
        if (!Unlocked || (target != null && (!target.Supported || !Accounts.Any(a => ReferenceEquals(a, target)))))
            throw new DeviceError(Ui.StaleAccount);
        var current = List();
        if (!current.SequenceEqual(Accounts)) throw new DeviceError(Ui.AccountsChanged);
        if (newName != null && current.Any(a => a.Name.Equals(newName, StringComparison.OrdinalIgnoreCase)))
            throw new DeviceError(Ui.DuplicateAccount);
    }

    private static byte[] Name(string name)
    {
        var raw = Utf8.GetBytes(name);
        if (raw.Length is < 1 or > 127) throw Invalid();
        return [0x71, (byte)raw.Length, .. raw];
    }

    public void Add(OathRegistration entry)
    {
        var account = entry.Account;
        Check(newName: account.Name);
        if (Accounts.Count >= 255) throw new DeviceError(Ui.OathFull);
        var name = Name(account.Name);
        var packet = new byte[name.Length + 4 + entry.Secret.Length + (account.Touch ? 2 : 0) + (account.Hotp ? 10 : 0)];
        try
        {
            name.CopyTo(packet, 0);
            int pos = name.Length;
            packet[pos++] = 0x73;
            packet[pos++] = (byte)(2 + entry.Secret.Length);
            packet[pos++] = account.Type;
            packet[pos++] = entry.Digits;
            entry.Secret.CopyTo(packet, pos);
            pos += entry.Secret.Length;
            if (account.Touch) { packet[pos++] = 0x78; packet[pos++] = 2; }
            if (account.Hotp)
            {
                packet[pos++] = 0x7A;
                packet[pos++] = 8;
                BinaryPrimitives.WriteUInt64BigEndian(packet.AsSpan(pos), entry.Counter);
            }
            card.Send(1, packet);
        }
        finally { CryptographicOperations.ZeroMemory(packet); }
        Verify(null, account);
    }

    public void Rename(OathAccount target, string label)
    {
        string name = target.Renamed(label);
        Check(target, name);
        card.Send(5, [.. Name(target.Name), .. Name(name)]);
        Verify(target, target with { Name = name });
    }

    public void Delete(OathAccount target)
    {
        Check(target);
        card.Send(2, Name(target.Name));
        Verify(target, null);
    }

    private void Verify(OathAccount? removed, OathAccount? added)
    {
        var expected = Accounts.ToHashSet();
        if (removed != null) expected.Remove(removed);
        if (added != null) expected.Add(added);
        Accounts = List();
        if (!expected.SetEquals(Accounts)) throw new DeviceError(Ui.WriteMismatch);
    }

    public OathCode Calculate(OathAccount account) => Calculate(account, DateTimeOffset.UtcNow.ToUnixTimeSeconds());

    internal OathCode Calculate(OathAccount account, long now)
    {
        Check(account);
        var challenge = new byte[8];
        long? expires = null;
        if (!account.Hotp)
        {
            long step = now / account.Period;
            BinaryPrimitives.WriteInt64BigEndian(challenge, step);
            expires = (step + 1) * account.Period;
        }
        var result = card.Send(0xA2, [.. Name(account.Name), 0x74, 8, .. challenge], p2: 1);
        try
        {
            if (result is not [0x76, 5, >= 6 and <= 8, < 128, _, _, _]) throw Invalid();
            int digits = result[2];
            uint value = BinaryPrimitives.ReadUInt32BigEndian(result.AsSpan(3));
            value %= digits switch { 6 => 1000000u, 7 => 10000000u, _ => 100000000u };
            return new(value.ToString("D" + digits, CultureInfo.InvariantCulture), expires);
        }
        finally { CryptographicOperations.ZeroMemory(result); }
    }

    public void Dispose()
    {
        Unlocked = false;
        Accounts = [];
        card.Dispose();
    }
}
