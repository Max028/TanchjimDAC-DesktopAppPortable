using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TanchjimDesk.Dac;

/// <summary>
/// Talks to the DAC through its HID interface (MI_02, standard Windows HID driver). The HID collection accepts the
/// 7-byte vendor command as an output report and returns the reply through HidD_GetInputReport, so no driver
/// replacement is needed (verified on a LUNA AT, firmware 7). Not thread-safe: callers serialise access.
/// </summary>
public sealed class HidDacTransport : IDacTransport
{
    SafeFileHandle? _handle;
    int _inputLength, _outputLength;

    public bool IsOpen => _handle is { IsInvalid: false, IsClosed: false };
    public bool IsSimulation => false;

    /// <summary>
    /// Opens the first supported DAC and returns its model, or null when none is plugged in.
    /// Other devices on the same vendor ID (LETECIEL DACs, other TANCHJIM models) are never opened or written to.
    /// </summary>
    public DacModel? TryOpen()
    {
        if (IsOpen) throw new InvalidOperationException("Already open.");
        string? accessError = null;
        foreach (var (path, devInst) in EnumerateHidInterfaces())
        {
            var h = Native.CreateFile(path, Native.GENERIC_READ | Native.GENERIC_WRITE,
                Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
            if (h.IsInvalid)
            {
                // Probe without access rights to learn whether this was our device.
                using var probe = Native.CreateFile(path, 0, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
                    IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                if (!probe.IsInvalid && Identify(probe, devInst) != null) accessError = L.ErrHidBusy;
                continue;
            }
            var model = Identify(h, devInst);
            if (model != null && ReadCaps(h, out _inputLength, out _outputLength) && _inputLength >= 9 && _outputLength >= 8)
            {
                _handle = h;
                return model;
            }
            h.Dispose();
        }
        if (accessError != null) throw new IOException(accessError);
        return null;
    }

    public void Send(byte commandId, byte value1 = 0, byte value2 = 0)
    {
        var handle = RequireHandle();
        var report = new byte[_outputLength]; // [0] = report ID 0
        LunaProtocol.CreatePayload(commandId, value1, value2).CopyTo(report, 1);
        if (!Native.WriteFile(handle, report, report.Length, out int written, IntPtr.Zero) || written != report.Length)
            throw new IOException(L.ErrCommand, new Win32Exception());
    }

    /// <summary>Sends a read command and returns the 8-byte reply (A1 A5 cmd d0 d1 d2 d3 x).</summary>
    public byte[] Read(byte commandId)
    {
        Send(commandId);
        var handle = RequireHandle();
        for (int attempt = 0; attempt < 5; attempt++)
        {
            Thread.Sleep(40 + attempt * 20);
            var buffer = new byte[_inputLength];
            if (!Native.HidD_GetInputReport(handle, buffer, buffer.Length))
                throw new IOException(L.ErrRead, new Win32Exception());
            if (buffer[1] == 0xA1 && buffer[2] == 0xA5 && buffer[3] == commandId)
                return buffer[1..9];
        }
        throw new IOException(L.F(L.ErrNoReply, commandId));
    }

    public void Close()
    {
        _handle?.Dispose();
        _handle = null;
    }

    public void Dispose() => Close();

    SafeFileHandle RequireHandle() => IsOpen ? _handle! : throw new IOException(L.ErrDisconnected);

    /// <summary>
    /// The model comes from the USB product name, which Windows exposes on the parent USB device, not on the HID node.
    /// Without a readable name only the LUNA AT's product ID is trusted.
    /// </summary>
    static DacModel? Identify(SafeFileHandle h, int devInst)
    {
        var attributes = new Native.HIDD_ATTRIBUTES { Size = Marshal.SizeOf<Native.HIDD_ATTRIBUTES>() };
        if (!Native.HidD_GetAttributes(h, ref attributes) || attributes.VendorID != LunaProtocol.VendorId) return null;
        int node = devInst;
        for (int depth = 0; depth < 4 && Native.CM_Get_Parent(out node, node, 0) == 0; depth++)
        {
            var model = LunaProtocol.FromProductName(BusReportedName(node));
            if (model != null) return model;
        }
        return attributes.ProductID == LunaProtocol.LunaAtProductId ? LunaProtocol.LunaAt : null;
    }

    static bool ReadCaps(SafeFileHandle h, out int input, out int output)
    {
        input = output = 0;
        if (!Native.HidD_GetPreparsedData(h, out var data)) return false;
        try
        {
            if (Native.HidP_GetCaps(data, out var caps) != Native.HIDP_STATUS_SUCCESS) return false;
            input = caps.InputReportByteLength;
            output = caps.OutputReportByteLength;
            return true;
        }
        finally { Native.HidD_FreePreparsedData(data); }
    }

    static string BusReportedName(int node)
    {
        // DEVPKEY_Device_BusReportedDeviceDesc: the USB iProduct string.
        var key = new Native.DEVPROPKEY { fmtid = new Guid("540b947e-8b40-45bc-a8a2-6a0b894cbda2"), pid = 4 };
        int size = 512;
        var buffer = new byte[size];
        if (Native.CM_Get_DevNode_Property(node, ref key, out _, buffer, ref size, 0) != 0) return "";
        return System.Text.Encoding.Unicode.GetString(buffer, 0, Math.Max(0, size - 2));
    }

    static List<(string Path, int DevInst)> EnumerateHidInterfaces()
    {
        var paths = new List<(string, int)>();
        Native.HidD_GetHidGuid(out var guid);
        var set = Native.SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, Native.DIGCF_PRESENT | Native.DIGCF_DEVICEINTERFACE);
        if (set == new IntPtr(-1)) return paths;
        try
        {
            var data = new Native.SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<Native.SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; Native.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref data); i++)
            {
                Native.SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out int size, IntPtr.Zero);
                var info = new Native.SP_DEVINFO_DATA { cbSize = Marshal.SizeOf<Native.SP_DEVINFO_DATA>() };
                if (size <= 0) continue;
                var detail = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                    if (Native.SetupDiGetDeviceInterfaceDetail(set, ref data, detail, size, out _, ref info))
                    {
                        var path = Marshal.PtrToStringUni(detail + 4);
                        // Cheap pre-filter on the vendor ID; the model is checked by name before opening for use.
                        if (path != null && path.Contains("vid_2fc6", StringComparison.OrdinalIgnoreCase)) paths.Add((path, info.DevInst));
                    }
                }
                finally { Marshal.FreeHGlobal(detail); }
            }
        }
        finally { Native.SetupDiDestroyDeviceInfoList(set); }
        return paths;
    }

    static class Native
    {
        public const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
        public const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, OPEN_EXISTING = 3;
        public const uint DIGCF_PRESENT = 0x2, DIGCF_DEVICEINTERFACE = 0x10;
        public const int HIDP_STATUS_SUCCESS = 0x00110000;

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDD_ATTRIBUTES { public int Size; public ushort VendorID, ProductID, VersionNumber; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVINFO_DATA { public int cbSize; public Guid ClassGuid; public int DevInst; public IntPtr Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        public struct DEVPROPKEY { public Guid fmtid; public int pid; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid InterfaceClassGuid; public int Flags; public IntPtr Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_CAPS
        {
            public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices,
                NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices,
                NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
        }

        [DllImport("hid.dll")] public static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetAttributes(SafeFileHandle h, ref HIDD_ATTRIBUTES a);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr data);
        [DllImport("hid.dll")] public static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] public static extern int HidP_GetCaps(IntPtr data, out HIDP_CAPS caps);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetInputReport(SafeFileHandle h, byte[] buffer, int length);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr parent, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid guid, uint index, ref SP_DEVICE_INTERFACE_DATA data);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, int size, out int required, IntPtr info);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, int size, out int required, ref SP_DEVINFO_DATA info);
        [DllImport("setupapi.dll")] public static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("cfgmgr32.dll")] public static extern int CM_Get_Parent(out int parent, int node, int flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        public static extern int CM_Get_DevNode_Property(int node, ref DEVPROPKEY key, out int type, byte[] buffer, ref int size, int flags);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool WriteFile(SafeFileHandle h, byte[] buffer, int length, out int written, IntPtr overlapped);
    }
}
