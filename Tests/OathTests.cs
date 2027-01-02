using PicoManager;
using System.Security.Cryptography;

internal sealed class ScriptCard : ICard
{
    internal readonly Queue<(string Request, string Reply)> Script = new();
    internal bool Closed;
    internal int Writes, Calculations;
    internal byte[]? LastRequest;
    internal Func<byte[], byte[]>? Authenticate;
    internal Action<byte[]>? OnSetCode;
    public void Dispose() => Closed = true;
    internal void Step(string command, string reply = "9000") => Script.Enqueue((command, reply));
    public byte[] Transmit(byte[] command)
    {
        ObjectDisposedException.ThrowIf(Closed, this);
        LastRequest = command;
        if (command[1] == 0xA3 && Authenticate != null) return Authenticate(command);
        if (command[1] == 3 && OnSetCode != null)
        {
            OnSetCode(command);
            return [0x90,0];
        }
        if (command[1] == 0xA2) Calculations++;
        if (command[1] is 1 or 2 or 5 && command[2] == 0) Writes++;
        var (request, reply) = Script.Dequeue();
        if (!command.SequenceEqual(Convert.FromHexString(request))) throw new Exception($"Unexpected APDU INS {command[1]:X2}");
        if (reply == "disconnect") throw new DeviceError("已断开");
        return Convert.FromHexString(reply);
    }
}

internal static class OathTests
{
    private const string Select = "00A4040007A000000527210100";
    private const string Version = "790308040071083132333435363738";
    private const string List = "00A10000010100";
    private const string Totp = "7203214100";
    private const string Hotp = "7203114201";
    private const string Secret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    internal static void Run(Action<bool> expect, Action<Action, string> reject)
    {
        using var data = OathRegistration.Parse($"otpauth://totp/Alice%40test?secret={Secret}&issuer=Example&algorithm=SHA256&digits=8&period=60", true);
        expect(data.Account is { Name: "60/Example:Alice@test", Period: 60, Type: 0x22, Touch: true } && data.Digits == 8);
        expect(data.Secret.SequenceEqual("12345678901234567890"u8.ToArray()));
        expect(data.Account.Renamed("Work") == "60/Work");
        data.Dispose();
        expect(data.Secret.All(b => b == 0));
        using var manual = OathRegistration.Parse("JBSW Y3DP-EHPK3PXP", false, "账户", algorithm: "SHA512");
        expect(manual.Account is { Type: 0x23, Period: 30 });
        reject(() => OathRegistration.Parse("AB", false, "A"), "Base32");
        reject(() => OathRegistration.Parse("ABC!", false, "A"), "Base32");
        reject(() => OathRegistration.Parse("otpauth://hotp/A?secret=AA", false), "计数器");
        reject(() => OathRegistration.Parse("otpauth://totp/A?secret=AA&SECRET=AA", false), "重复");
        reject(() => OathRegistration.Parse("otpauth://totp/A?secret=AA&period=0", false), "周期");
        reject(() => OathRegistration.Parse("otpauth://totp/A?secret=AA&digits=5", false), "位");
        reject(() => OathRegistration.Parse("otpauth://totp/A?secret=AA&algorithm=md5", false), "SHA");
        reject(() => OathRegistration.Parse(Secret, false, "60/name"), "斜杠");
        reject(() => OathRegistration.Parse(Secret, false, "a\nb"), "名称");

        var card = new ScriptCard();
        card.Step(Select, Version + "9000");
        card.Step(List);
        using var session = new OathSession(card);
        expect(session.Unlocked && session.Accounts.Count == 0);
        using var item = OathRegistration.Parse(Secret, false, "A", digits: "8");
        card.Step(List);
        card.Step("000100001B71014173162108313233343536373839303132333435363738393000");
        card.Step(List, Totp + "9000");
        session.Add(item);
        expect(session.Accounts.Single().Name == "A" && card.Writes == 1);
        card.Step(List, Totp + "9000");
        reject(() => session.Add(item), "同名");
        expect(card.Writes == 1);

        // RFC 6238 SHA-1, Unix time 59. The card supplies the truncated value.
        card.Step(List, Totp + "9000");
        card.Step("00A200010D7101417408000000000000000100", "76050841397EEA9000");
        var code = session.Calculate(session.Accounts.Single(), 59);
        expect(code.Value == "94287082" && code.ExpiresAt == 60);
        // A response may arrive after the step changes, or the PC clock
        // may move backwards while a code is visible. Neither may be copied.
        expect(!code.IsValidAt(29, 30));
        expect(code.IsValidAt(30, 30) && code.IsValidAt(59, 30));
        expect(!code.IsValidAt(60, 30) && !code.IsValidAt(61, 30));
        expect(!code.IsValidAt(59, 0));
        expect(code.IsValidAt(0, 60) && !code.IsValidAt(60, 60));
        expect(card.Calculations == 1 && card.Script.Count == 0);
        var old = session.Accounts.Single();
        card.Step(List, Totp + "9000");
        card.Step("000500000671014171014300");
        card.Step(List, "72032143009000");
        session.Rename(old, "C");
        reject(() => session.Delete(old), "过期");
        card.Step(List, "72032143009000");
        card.Step("000200000371014300");
        card.Step(List);
        session.Delete(session.Accounts.Single());
        expect(session.Accounts.Count == 0 && card.Writes == 3);

        using var eventBased = OathRegistration.Parse($"otpauth://hotp/B?secret={Secret}&counter=0", true);
        card.Step(List);
        card.Step("000100002771014273161106313233343536373839303132333435363738393078027A08000000000000000000");
        card.Step(List, Hotp + "9000");
        session.Add(eventBased);
        expect(session.Accounts.Single() is { Hotp: true, Touch: true });
        // RFC 4226 counter 0. The card uses its internal counter.
        const string next = "00A200010D7101427408000000000000000000";
        card.Step(List, Hotp + "9000");
        card.Step(next, "7605064C93CF189000");
        var eventCode = session.Calculate(session.Accounts.Single(), 1);
        expect(eventCode is { Value: "755224", ExpiresAt: null });
        expect(eventCode.IsValidAt(1, 0) && eventCode.IsValidAt(86400, 0));
        expect(card.Calculations == 2 && card.Script.Count == 0);
        card.Step(List, Hotp + "9000");
        card.Step(next, "disconnect");
        reject(() => session.Calculate(session.Accounts.Single()), "断开");
        expect(card.Calculations == 3 && card.Script.Count == 0);
        card.Step(List, Totp + "9000");
        reject(() => session.Delete(session.Accounts.Single()), "变化");
        expect(card.Writes == 4);

        var pages = new ScriptCard();
        pages.Step(Select, Version + "9000");
        pages.Step(List, Totp + "6100");
        pages.Step("00A5000000", Hotp + "9000");
        using var paged = new OathSession(pages);
        expect(paged.Accounts.Count == 2 && pages.Calculations == 0);
        foreach (var invalid in new[] { "720521419000", "720321FF009000", Totp + Totp + "9000", "6100" })
        {
            var bad = new ScriptCard();
            bad.Step(Select, Version + "9000");
            bad.Step(List, invalid);
            reject(() => new OathSession(bad), "");
            expect(bad.Closed && bad.Writes == 0);
        }

        // Settings must distinguish all three states without attempting any PIN.
        foreach (var (selected, list, expected) in new (string, string?, OathAccess)[]
        {
            (Version, Totp + "9000", OathAccess.Open),
            (Version, "6982", OathAccess.Pin),
            (Version + "820102", null, OathAccess.Pin),
            (Version + "740800010203040506077B0101", null, OathAccess.Password),
            (Version + "740800010203040506077B0101820103", null, OathAccess.Pin)
        })
        {
            var probe = new ScriptCard();
            probe.Step(Select, selected + "9000");
            if (list != null) probe.Step(List, list);
            expect(OathSession.ReadProtection(probe) == expected);
            expect(probe.Closed && probe.Script.Count == 0 && probe.Writes == 0 && probe.Calculations == 0);
        }
        var failedProbe = new ScriptCard();
        failedProbe.Step(Select, Version + "9000");
        failedProbe.Step(List, "disconnect");
        reject(() => OathSession.ReadProtection(failedProbe), "断开");
        expect(failedProbe.Closed);

        var pinCard = new ScriptCard();
        pinCard.Step(Select, Version + "9000");
        pinCard.Step(List, "6982");
        pinCard.Step("00B2000008800631323334353600", "6982");
        using var locked = new OathSession(pinCard);
        expect(!locked.Unlocked && locked.Access == OathAccess.Pin);
        reject(() => locked.Unlock("123456"), "OTP PIN");
        expect(pinCard.Closed && pinCard.LastRequest!.All(b => b == 0));

        var auth = new ScriptCard();
        auth.Step(Select, Version + "740800010203040506077B01019000");
        auth.Authenticate = cmd =>
        {
            var key = Rfc2898DeriveBytes.Pbkdf2("123456", "12345678"u8, 1000, HashAlgorithmName.SHA1, 16);
            expect(cmd.Length == 38 && cmd[5] == 0x75 && cmd[27] == 0x74);
            expect(cmd[7..27].SequenceEqual(HMACSHA1.HashData(key, new byte[]{0,1,2,3,4,5,6,7})));
            return [0x75,20,..HMACSHA1.HashData(key,cmd.AsSpan(29,8)),0x90,0];
        };
        auth.Step(List, Totp + "9000");
        using var protectedSession = new OathSession(auth);
        expect(!protectedSession.Unlocked && protectedSession.Access == OathAccess.Password);
        protectedSession.Unlock("123456");
        expect(protectedSession.Unlocked && protectedSession.Accounts.Count == 1);

        var legacy = new ScriptCard();
        legacy.Step(Select, Version + "9000");
        legacy.Step(List, "6982");
        legacy.Step("00B2000008800631323334353600");
        legacy.Step(List);
        using var verified = new OathSession(legacy);
        verified.Unlock("123456");
        expect(verified.Unlocked && !verified.CanSetPassword);
        reject(() => verified.SetPassword("password", "password"), "OTP PIN");
        reject(() => OathSession.ValidateNewPassword("example1", "example2"), "不一致");
        reject(() => OathSession.ValidateNewPassword("12345", "12345"), "6");
        reject(() => OathSession.ValidateNewPassword("🔑1234", "🔑1234"), "6");
        reject(() => OathSession.ValidateNewPassword("      ", "      "), "6");
        reject(() => OathSession.ValidateNewPassword(new string('测', 43), new string('测', 43)), "127");
        OathSession.ValidateNewPassword("🔑12345", "🔑12345");
        OathSession.ValidateNewPassword("012345", "012345");
        expect(OathSession.MinimumPinLength == 6);
        auth.Step(List, Totp + "9000");
        auth.OnSetCode = cmd =>
        {
            expect(cmd is [0, 3, 0, 0, 51, 0x73, 17, 0x21, .., 0] && cmd.Length == 57);
            var key = Rfc2898DeriveBytes.Pbkdf2("012345", "12345678"u8, 1000, HashAlgorithmName.SHA1, 16);
            expect(cmd[8..24].SequenceEqual(key));
            expect(cmd[36..56].SequenceEqual(HMACSHA1.HashData(key, cmd.AsSpan(26, 8))));
        };
        protectedSession.SetPassword("012345", "012345");
        expect(auth.Closed && !protectedSession.Unlocked && auth.LastRequest!.All(b => b == 0));

        var mismatch = new ScriptCard { Authenticate = _ => [0x75, 20, ..new byte[20], 0x90, 0] };
        mismatch.Step(Select, Version + "740800010203040506077B01019000");
        using var invalidProof = new OathSession(mismatch);
        reject(() => invalidProof.Unlock("example"), "双向验证");
        expect(mismatch.Closed && !invalidProof.Unlocked);

        const string board = "00A4040008A0583FC19B7E4F2100";
        var wrong = new ScriptCard();
        wrong.Step(board, "0105080400000000000000000000002A9000");
        reject(() => BoardInfo.Inspect(wrong), "v8.4");
        var hardware = new ScriptCard();
        hardware.Step(board, "0102080400000000000000000000002A9000");
        hardware.Step("801E020000", "0000030000000100000004000000001201000000001000009000");
        hardware.Step("801E030000", "0100009000");
        hardware.Step("801E010000", "04011605010A0B01070C0203029000");
        hardware.Step("00A4040007A000000527200100", "080400010500009000");
        hardware.Step("0001140000", "B004A0020000B304A00240009000");
        var report = BoardInfo.Inspect(hardware);
        expect(report is { Build: 42, Total: 1024, Free: 768, SecureBoot: true, BootLocked: false });
        expect(report.Led.Contains("WS2812") && report.Interfaces.Contains("CCID"));
        expect(report.Slot(0).Contains("按键") && report.Slot(1) == "未配置" && report.Slot(3) == "已配置");
        expect(hardware.Script.Count == 0 && hardware.Writes == 0);
    }
}
