using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Ultimate2CBattery;

/// <summary>Windows calls for HID devices and for the Bluetooth battery level.</summary>
static unsafe class NativeMethods
{
    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "CreateFileW")]
    public static extern SafeFileHandle CreateFile(string name, uint access, uint share, nint sec, uint disposition, uint flags, nint template);
    [DllImport("kernel32", SetLastError = true)] public static extern bool ReadFile(SafeFileHandle h, byte* b, int size, nint read, NativeOverlapped* ov);
    [DllImport("kernel32", SetLastError = true)] public static extern bool WriteFile(SafeFileHandle h, byte* b, int size, nint written, NativeOverlapped* ov);
    [DllImport("kernel32", SetLastError = true)] public static extern bool GetOverlappedResult(SafeFileHandle h, NativeOverlapped* ov, out int n, bool wait);
    [DllImport("kernel32", SetLastError = true)] public static extern bool CancelIoEx(SafeFileHandle h, NativeOverlapped* ov);
    [DllImport("hid")] public static extern bool HidD_FlushQueue(SafeFileHandle h);

    [StructLayout(LayoutKind.Sequential)] struct PropKey { public Guid Id; public uint Pid; }
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out int len, in Guid cls, string? id, int flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(in Guid cls, string? id, char[] buffer, int len, int flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out int len, string filter, int flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string filter, char[] buffer, int len, int flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out int node, string id, int flags);
    [DllImport("cfgmgr32")] static extern int CM_Get_Parent(out int parent, int node, int flags);
    [DllImport("cfgmgr32")] static extern int CM_Get_DevNode_PropertyW(int node, in PropKey key, out int type, byte[] buffer, ref int size, int flags);

    static readonly Guid HidClass = new("4d1e55b2-f16f-11cf-88cb-001111000030");
    static readonly PropKey Battery = new() { Id = new("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), Pid = 2 };

    public static string[] HidPaths()
    {
        if (CM_Get_Device_Interface_List_SizeW(out int len, HidClass, null, 0) != 0 || len < 2) return [];
        var buffer = new char[len];
        return CM_Get_Device_Interface_ListW(HidClass, null, buffer, len, 0) != 0 ? [] : new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>The percentage Windows shows in its Bluetooth settings (parent node of the controller's HID service).</summary>
    public static int? BluetoothBattery()
    {
        const int ByEnumerator = 1, Phantom = 1;
        if (CM_Get_Device_ID_List_SizeW(out int len, "BTHLEDEVICE", ByEnumerator) != 0 || len < 2) return null;
        var buffer = new char[len];
        if (CM_Get_Device_ID_ListW("BTHLEDEVICE", buffer, len, ByEnumerator) != 0) return null;
        foreach (string id in new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!id.Contains("VID&022DC8_PID&301", StringComparison.OrdinalIgnoreCase)) continue;
            if (CM_Locate_DevNodeW(out int node, id, Phantom) != 0 || CM_Get_Parent(out int parent, node, 0) != 0) continue;
            var value = new byte[4]; int size = 4;
            if (CM_Get_DevNode_PropertyW(parent, Battery, out _, value, ref size, 0) == 0 && size >= 1 && value[0] is >= 0 and <= 100) return value[0];
        }
        return null;
    }
}
