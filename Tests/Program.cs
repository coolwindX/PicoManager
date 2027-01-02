using System.Runtime.InteropServices;
using PicoManager;

int passed = 0;
void Expect(bool condition)
{
    if (!condition) throw new Exception($"Check {passed + 1} failed");
    passed++;
}
void Reject(Action action, string message)
{
    try { action(); }
    catch (DeviceError ex) { Expect(ex.Message.Contains(message)); return; }
    throw new Exception("Expected failure");
}

SessionPrivacyTests.Run(Expect);
LanguageTests.Run(Expect, Reject);
Expect(Policy.NewPin("🔐abc", "🔐abc", 4, null) == "🔐abc");
Reject(() => Policy.NewPin("🔐ab", "🔐ab", 4, null), "至少");
Reject(() => Policy.Pin(new string('好', 22)), "63");
Reject(() => Policy.Pin("123\0"), "有效");
Reject(() => Policy.NewPin("abcd", "abce", 4, null), "不一致");
Reject(() => Policy.NewPin("abcd", "abcd", 4, "abcd"), "不同");
Reject(() => Policy.NewPin("abcd", "abcd", 6, null), "6");
Reject(() => Policy.Name("   "), "名称");
Reject(() => Policy.Name("hello\nthere"), "名称");
Expect(!new Device("other", 0x2e8a, 0x0005).IsPico);
Reject(() => DeviceError.Check(0x32), "锁定");
Reject(() => DeviceError.Check(0x34), "暂时");
if (OperatingSystem.IsLinux())
{
    [DllImport("fido2")] static extern void fixture(int mode);
    [DllImport("fido2")] static extern int count(int which);
    fixture(0);
    var device = PicoKey.Discover().Single();
    Expect(device.IsPico && device.Path == "test");
    fixture(1);
    Reject(() => new PicoKey(device), "AAGUID");
    fixture(0);
    using var key = new PicoKey(device);
    Expect(key.Info.CanRead && key.Info.Firmware == "v8.4" && key.Info.Retries == 8);
    Reject(() => key.Read("wrong"), "不正确");
    Expect(count(0) == 1 && key.Inspect().Retries == 7);
    var list = key.Read("1234");
    Expect(key.Info.Retries == 8);
    var item = list.Keys.Single();
    Expect(list.Sites == 1 && list.Remaining == 99 && item.Identifier.StartsWith("00FA20") && item.CanRename);
    Expect(item.Matches("USER") && item.Matches("测试") && item.Matches("example") && !item.Matches("other"));
    Reject(() => key.Rename(item with { Id = new byte[42] }, "a", "b", "1234"), "禁止改名");
    key.Rename(item, "edited", "新名称", "1234");
    Expect(count(1) == 1);
    Reject(() => key.Delete(item, "1234"), "过期");
    Expect(count(2) == 0);
    item = key.Read("1234").Keys.Single();
    key.Delete(item, "1234");
    Expect(count(2) == 1);
    Reject(() => key.Delete(item, "1234"), "过期");
    key.ChangePin("1234", "12345", "12345");
    fixture(2);
    Reject(() => key.Read("1234"), "通信");
    fixture(3);
    Expect(key.Read("1234").Keys.Count == 0);
    fixture(7);
    var full = key.Read("1234");
    Expect(full.Keys.Count == 256 && full.Remaining == 0);
    fixture(4);
    Reject(() => key.Read("1234"), "不一致");
    fixture(5);
    Expect(!key.Inspect().HasPin);
    key.ChangePin(null, "12345", "12345");
    Expect(count(3) == 2);
    fixture(8);
    var reads = count(0);
    Expect(key.Inspect() is { Retries: 0, CanRead: false });
    Reject(() => key.Read("1234"), "PIN");
    Reject(() => key.ChangePin("1234", "12345", "12345"), "PIN");
    Expect(count(0) == reads && count(3) == 2);
    fixture(6);
    Reject(() => key.Read("1234"), "PIN");
}
AutoLockTests.Run(Expect);
OathTests.Run(Expect, Reject);
Console.WriteLine($"{passed} checks passed");
