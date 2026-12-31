using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
namespace PicoManager;

// The PIN is never passed through the default string marshaller.
internal sealed class Secret : IDisposable
{
    public nint Pointer { get; private set; }
    private readonly int length;
    public Secret(string? value)
    {
        if (value is null) return;
        Policy.Pin(value);
        var bytes = new byte[Encoding.UTF8.GetByteCount(value) + 1];
        Encoding.UTF8.GetBytes(value, bytes);
        try
        {
            length = bytes.Length;
            Pointer = Marshal.AllocHGlobal(length);
            Marshal.Copy(bytes, 0, Pointer, length);
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
    public void Dispose()
    {
        if (Pointer == 0) return;
        for (int i = 0; i < length; i++) Marshal.WriteByte(Pointer, i, 0);
        Marshal.FreeHGlobal(Pointer);
        Pointer = 0;
    }
}

internal static class Native
{
    internal delegate void Release(ref nint handle);

    internal sealed class Owned(nint handle, Release release) : IDisposable
    {
        private nint pointer = handle != 0 ? handle : throw new OutOfMemoryException();
        public static implicit operator nint(Owned item) => item.pointer;
        public void Dispose() { if (pointer != 0) release(ref pointer); }
    }

    private const string Lib = "fido2";
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void fido_init(int arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_dev_info_new(nuint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void fido_dev_info_free(ref nint arg0, nuint arg1);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_dev_info_manifest(nint arg0, nuint arg1, out nuint arg2);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_dev_info_ptr(nint arg0, nuint arg1);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern short fido_dev_info_vendor(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern short fido_dev_info_product(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_dev_info_path(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_dev_new();
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void fido_dev_free(ref nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_dev_open(nint arg0, [MarshalAs(UnmanagedType.LPUTF8Str)] string arg1);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_dev_close(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_dev_set_timeout(nint arg0, int arg1);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_dev_get_cbor_info(nint arg0, nint arg1);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_dev_get_retry_count(nint arg0, out int arg1);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_dev_set_pin(nint arg0, nint arg1, nint arg2);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cbor_info_new();
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void fido_cbor_info_free(ref nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong fido_cbor_info_fwversion(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cbor_info_aaguid_ptr(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nuint fido_cbor_info_aaguid_len(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong fido_cbor_info_minpinlen(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte fido_cbor_info_new_pin_required(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nuint fido_cbor_info_options_len(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cbor_info_options_name_ptr(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cbor_info_options_value_ptr(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_credman_metadata_new();
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void fido_credman_metadata_free(ref nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_credman_get_dev_metadata(nint arg0, nint arg1, nint arg2);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong fido_credman_rk_existing(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong fido_credman_rk_remaining(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_credman_rp_new();
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void fido_credman_rp_free(ref nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_credman_get_dev_rp(nint arg0, nint arg1, nint arg2);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nuint fido_credman_rp_count(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_credman_rp_id(nint arg0, nuint arg1);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_credman_rk_new();
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void fido_credman_rk_free(ref nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_credman_get_dev_rk(nint arg0, [MarshalAs(UnmanagedType.LPUTF8Str)] string arg1, nint arg2, nint arg3);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nuint fido_credman_rk_count(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_credman_rk(nint arg0, nuint arg1);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cred_id_ptr(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nuint fido_cred_id_len(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cred_user_id_ptr(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nuint fido_cred_user_id_len(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cred_display_name(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cred_user_name(nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint fido_cred_new();
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void fido_cred_free(ref nint arg0);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_cred_set_user(nint arg0, byte[] arg1, nuint arg2, [MarshalAs(UnmanagedType.LPUTF8Str)] string arg3, [MarshalAs(UnmanagedType.LPUTF8Str)] string arg4, nint arg5);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_cred_set_id(nint arg0, byte[] arg1, nuint arg2);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_credman_del_dev_rk(nint arg0, byte[] arg1, nuint arg2, nint arg3);
    [DllImport(Lib, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int fido_credman_set_dev_rk(nint arg0, nint arg1, nint arg2);
}
