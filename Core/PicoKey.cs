using System.Runtime.InteropServices;
using static PicoManager.Native;
using static PicoManager.DeviceError;

namespace PicoManager;

// One open HID handle per selection. All calls, including Dispose, are serialized by the window.
public sealed class PicoKey : IDisposable
{
    private nint handle;
    private Inventory? snapshot;
    public Device Device { get; }
    public DeviceInfo Info { get; private set; }

    // libfido2 stores initialization flags in thread-local storage.
    private static void InitializeThread() => fido_init(0x02); // FIDO_DISABLE_U2F_FALLBACK

    public static Device[] Discover()
    {
        InitializeThread();
        const int capacity = 64;
        using var list = new Owned(fido_dev_info_new(capacity),
            (ref nint p) => fido_dev_info_free(ref p, capacity));
        Check(fido_dev_info_manifest(list, capacity, out var count));
        List<Device> devices = [];
        for (nuint i = 0; i < count; i++)
        {
            nint item = fido_dev_info_ptr(list, i);
            if (item == 0) continue;
            var d = new Device(Text(fido_dev_info_path(item)), (ushort)fido_dev_info_vendor(item),
                (ushort)fido_dev_info_product(item));
            if (d.IsPico && d.Path.Length > 0) devices.Add(d);
        }
        return devices.OrderBy(x => x.Path, StringComparer.Ordinal).ToArray();
    }

    public PicoKey(Device device)
    {
        if (!device.IsPico) throw new DeviceError("设备 USB 标识不匹配。");
        Device = device;
        InitializeThread();
        handle = fido_dev_new();
        if (handle == 0) throw new OutOfMemoryException();
        try
        {
            Check(fido_dev_set_timeout(handle, 30000));
            Check(fido_dev_open(handle, device.Path));
            Info = Inspect();
        }
        catch { Dispose(); throw; }
    }

    public DeviceInfo Inspect()
    {
        InitializeThread();
        ObjectDisposedException.ThrowIf(handle == 0, this);
        using var info = new Owned(fido_cbor_info_new(), fido_cbor_info_free);
        Check(fido_dev_get_cbor_info(handle, info));
        var guid = Bytes(fido_cbor_info_aaguid_ptr(info), fido_cbor_info_aaguid_len(info));
        if (guid.Length != 16 || new Guid(guid, bigEndian: true) != Guid.Parse(DeviceInfo.Aaguid))
            throw new DeviceError("设备 AAGUID 与 PICO FIDO 不符，已阻止访问。");

        var options = new Dictionary<string, bool>();
        nint names = fido_cbor_info_options_name_ptr(info), flags = fido_cbor_info_options_value_ptr(info);
        var count = fido_cbor_info_options_len(info);
        if (names == 0 || flags == 0 || count > 256) throw new DeviceError("设备未报告有效的 FIDO 功能。");
        for (int i = 0; i < (int)count; i++)
            options[Text(Marshal.ReadIntPtr(names, i * IntPtr.Size))] = Marshal.ReadByte(flags, i) != 0;
        if (!options.TryGetValue("clientPin", out var hasPin)) throw new DeviceError("设备未报告 PIN 支持状态。");
        int? retries = hasPin && fido_dev_get_retry_count(handle, out int left) == 0 ? left : null;
        return Info = new(fido_cbor_info_fwversion(info), hasPin, retries,
            Math.Max(4, checked((int)fido_cbor_info_minpinlen(info))), fido_cbor_info_new_pin_required(info) != 0,
            options.GetValueOrDefault("credMgmt"), options.GetValueOrDefault("alwaysUv"));
    }

    public Inventory Read(string pin, CancellationToken stop = default)
    {
        Lock();
        if (!Inspect().CanRead) throw new DeviceError("请先检查设备 PIN 和凭据管理支持状态。");
        using var secret = new Secret(pin);
        using var meta = new Owned(fido_credman_metadata_new(), fido_credman_metadata_free);
        Check(fido_credman_get_dev_metadata(handle, meta, secret.Pointer));
        var existing = fido_credman_rk_existing(meta);
        if (fido_dev_get_retry_count(handle, out int left) == 0) Info = Info with { Retries = left };
        List<Passkey> keys = [];
        var remaining = fido_credman_rk_remaining(meta);
        // v8.4 uses an 8-bit count for 256 slots. Verify the ambiguous 0/256 response.
        if (existing != 0 || remaining == 256)
        {
            stop.ThrowIfCancellationRequested();
            using var sites = new Owned(fido_credman_rp_new(), fido_credman_rp_free);
            int result = fido_credman_get_dev_rp(handle, sites, secret.Pointer);
            if (result == 0x2e && existing == 0) return snapshot = new(keys, remaining);
            Check(result);
            if (existing == 0 && remaining == 256) (existing, remaining) = (256, 0);
            for (nuint i = 0; i < fido_credman_rp_count(sites); i++)
            {
                stop.ThrowIfCancellationRequested();
                string site = Text(fido_credman_rp_id(sites, i));
                if (site.Length == 0) throw new DeviceError("设备返回了空的网站标识。");
                using var rows = new Owned(fido_credman_rk_new(), fido_credman_rk_free);
                Check(fido_credman_get_dev_rk(handle, site, rows, secret.Pointer));
                for (nuint j = 0; j < fido_credman_rk_count(rows); j++)
                {
                    var row = fido_credman_rk(rows, j);
                    if (row == 0) throw new DeviceError("凭据数据不完整。");
                    keys.Add(new(site, Text(fido_cred_user_name(row)), Text(fido_cred_display_name(row)),
                        Bytes(fido_cred_id_ptr(row), fido_cred_id_len(row)),
                        Bytes(fido_cred_user_id_ptr(row), fido_cred_user_id_len(row))));
                }
            }
        }
        stop.ThrowIfCancellationRequested();
        if ((ulong)keys.Count != existing || keys.DistinctBy(x => x.Identifier).Count() != keys.Count)
            throw new DeviceError("凭据数量与设备报告不一致，请重新读取。");
        return snapshot = new(keys.OrderBy(x => x.Site).ThenBy(x => x.Title).ToArray(), remaining);
    }

    private void RequireCurrent(Passkey key)
    {
        InitializeThread();
        if (handle == 0 || snapshot?.Keys.Any(k => ReferenceEquals(k, key)) != true)
            throw new DeviceError("列表已过期，请重新读取后操作。");
        Lock();
    }

    public void Rename(Passkey key, string account, string display, string pin)
    {
        if (!key.CanRename) throw new DeviceError("无法确认此凭据使用稳定密钥，已禁止改名。");
        Policy.Name(account);
        Policy.Name(display);
        RequireCurrent(key);
        using var secret = new Secret(pin);
        using var cred = new Owned(fido_cred_new(), fido_cred_free);
        Check(fido_cred_set_id(cred, key.Id, (nuint)key.Id.Length));
        Check(fido_cred_set_user(cred, key.UserId, (nuint)key.UserId.Length, account, display, 0));
        Check(fido_credman_set_dev_rk(handle, cred, secret.Pointer));
    }

    public void Delete(Passkey key, string pin)
    {
        RequireCurrent(key);
        using var secret = new Secret(pin);
        Check(fido_credman_del_dev_rk(handle, key.Id, (nuint)key.Id.Length, secret.Pointer));
    }

    public void ChangePin(string? current, string next, string repeat)
    {
        Lock();
        var state = Inspect();
        if (state.HasPin != (current != null) || state.Retries == 0) throw new DeviceError("PIN 状态已变化，请检查设备。");
        using var oldPin = new Secret(current);
        using var newPin = new Secret(Policy.NewPin(next, repeat, state.Minimum, current));
        Check(fido_dev_set_pin(handle, newPin.Pointer, oldPin.Pointer));
    }

    public void Lock() => snapshot = null;
    public void Dispose()
    {
        Lock();
        if (handle == 0) return;
        InitializeThread();
        fido_dev_close(handle);
        fido_dev_free(ref handle);
    }

    private static string Text(nint p) => Marshal.PtrToStringUTF8(p) ?? "";
    private static byte[] Bytes(nint p, nuint n)
    {
        if (p == 0 || n is 0 or > 65535) throw new DeviceError("设备返回的标识无效。");
        var data = new byte[(int)n];
        Marshal.Copy(p, data, 0, data.Length);
        return data;
    }
}
