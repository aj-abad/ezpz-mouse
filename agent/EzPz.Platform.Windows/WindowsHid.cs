using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using EzPz.Platform;

namespace EzPz.Platform.Windows;

[SupportedOSPlatform("windows")]
public sealed class WindowsHid : IHidBackend
{
    public IReadOnlyList<HidDeviceInfo> Enumerate(ushort vendorId)
    {
        HidNative.HidD_GetHidGuid(out var guid);
        if (HidNative.CM_Get_Device_Interface_List_Size(out var length, ref guid, null, HidNative.InterfacesPresent) != 0)
            return [];
        var buffer = new char[length];
        if (HidNative.CM_Get_Device_Interface_List(ref guid, null, buffer, length, HidNative.InterfacesPresent) != 0)
            return [];

        var found = new List<HidDeviceInfo>();
        foreach (var path in new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            if (TryDescribe(path) is { } device && device.VendorId == vendorId)
                found.Add(device);
        }
        return found;
    }

    public Stream Open(HidDeviceInfo device)
    {
        var handle = HidNative.CreateFile(device.Path, HidNative.GenericRead | HidNative.GenericWrite,
            HidNative.FileShareReadWrite, IntPtr.Zero, HidNative.OpenExisting, HidNative.FileFlagOverlapped, IntPtr.Zero);
        if (handle.IsInvalid)
            throw new IOException($"Could not open {device.Product} ({device.UsagePage:X4}:{device.Usage:X4})",
                Marshal.GetHRForLastWin32Error());
        return new FileStream(handle, FileAccess.ReadWrite, bufferSize: 0, isAsync: true);
    }

    private static HidDeviceInfo? TryDescribe(string path)
    {
        // Zero access is enough for attributes and caps, even on collections Windows keeps for itself.
        using SafeFileHandle handle = HidNative.CreateFile(path, 0, HidNative.FileShareReadWrite,
            IntPtr.Zero, HidNative.OpenExisting, 0, IntPtr.Zero);
        if (handle.IsInvalid)
            return null;

        var attributes = new HidNative.Attributes { Size = Marshal.SizeOf<HidNative.Attributes>() };
        if (!HidNative.HidD_GetAttributes(handle, ref attributes))
            return null;
        if (!HidNative.HidD_GetPreparsedData(handle, out var preparsed))
            return null;
        HidNative.Caps caps;
        try
        {
            if (HidNative.HidP_GetCaps(preparsed, out caps) != HidNative.HidpStatusSuccess)
                return null;
        }
        finally
        {
            HidNative.HidD_FreePreparsedData(preparsed);
        }

        Span<char> name = stackalloc char[128];
        var product = HidNative.HidD_GetProductString(handle, name, (uint)(name.Length * sizeof(char)))
            ? new string(name).TrimEnd('\0')
            : "";
        return new HidDeviceInfo(path, attributes.VendorId, attributes.ProductId, caps.UsagePage, caps.Usage, product, GroupOf(path));
    }

    // Collections of one interface differ in the "&colNN" of the hardware ID and the last number of the instance ID:
    // \\?\hid#vid_046d&pid_c548&mi_02&col01#8&1a2b3c4d&0&0000#{guid}
    private static string GroupOf(string path)
    {
        var parts = path.ToLowerInvariant().Split('#');
        if (parts.Length < 3)
            return path;
        int collection = parts[1].IndexOf("&col", StringComparison.Ordinal);
        int number = parts[2].LastIndexOf('&');
        return collection < 0 || number < 0 ? path : $"{parts[1][..collection]}#{parts[2][..number]}";
    }
}
