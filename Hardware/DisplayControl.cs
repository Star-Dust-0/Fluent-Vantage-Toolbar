using System.Runtime.InteropServices;

namespace FluentLegionToolbar.Hardware;

internal sealed record DisplaySnapshot(string DeviceName, int Width, int Height, int Frequency, int[] SupportedRates);

/// <summary>Native Win32 CCD + GDI display control (replaces external WindowsDisplayAPI).</summary>
static unsafe partial class DisplayControl
{
    const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;
    const int DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1;
    const uint DISPLAYCONFIG_OUTPUT_TECHNOLOGY_INTERNAL = 0x80000000;
    const uint DISPLAYCONFIG_OUTPUT_TECHNOLOGY_DISPLAYPORT_EMBEDDED = 11;
    const int ENUM_CURRENT_SETTINGS = -1;
    const uint DM_DISPLAYFREQUENCY = 0x00400000;
    const uint DM_DISPLAYFLAGS = 0x00200000;
    const uint DM_BITSPERPEL = 0x00040000;
    const uint DM_PELSWIDTH = 0x00080000;
    const uint DM_PELSHEIGHT = 0x00100000;
    const uint CDS_UPDATEREGISTRY = 0x00000001;
    const int DISP_CHANGE_SUCCESSFUL = 0;

    [StructLayout(LayoutKind.Sequential)]
    struct LUID { public uint LowPart; public int HighPart; }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_RATIONAL { public uint Numerator; public uint Denominator; }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_PATH_SOURCE_INFO
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_PATH_TARGET_INFO
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint outputTechnology;
        public uint rotation;
        public uint scaling;
        public DISPLAYCONFIG_RATIONAL refreshRate;
        public uint scanLineOrdering;
        public int targetAvailable;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_PATH_INFO
    {
        public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
        public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
        public uint flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_MODE_INFO
    {
        public uint infoType;
        public uint id;
        public LUID adapterId;
        public fixed byte payload[48];
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_DEVICE_INFO_HEADER
    {
        public int type;
        public uint size;
        public LUID adapterId;
        public uint id;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
    {
        public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
        public fixed char viewGdiDeviceName[32];
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DEVMODEW
    {
        public fixed char dmDeviceName[32];
        public ushort dmSpecVersion;
        public ushort dmDriverVersion;
        public ushort dmSize;
        public ushort dmDriverExtra;
        public uint dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public uint dmDisplayOrientation;
        public uint dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        public fixed char dmFormName[32];
        public ushort dmLogPixels;
        public uint dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public uint dmDisplayFlags;
        public uint dmDisplayFrequency;
        public uint dmICMMethod;
        public uint dmICMIntent;
        public uint dmMediaType;
        public uint dmDitherType;
        public uint dmReserved1;
        public uint dmReserved2;
        public uint dmPanningWidth;
        public uint dmPanningHeight;
    }

    [LibraryImport("user32.dll")]
    private static partial int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

    [LibraryImport("user32.dll")]
    private static partial int QueryDisplayConfig(uint flags, ref uint numPathArrayElements, DISPLAYCONFIG_PATH_INFO* pathArray, ref uint numModeInfoArrayElements, DISPLAYCONFIG_MODE_INFO* modeInfoArray, IntPtr currentTopologyId);

    [LibraryImport("user32.dll")]
    private static partial int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME requestPacket);

    [LibraryImport("user32.dll", EntryPoint = "EnumDisplaySettingsExW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumDisplaySettingsEx(string deviceName, int modeNum, ref DEVMODEW devMode, uint flags);

    [LibraryImport("user32.dll", EntryPoint = "ChangeDisplaySettingsExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int ChangeDisplaySettingsEx(string deviceName, ref DEVMODEW devMode, IntPtr hwnd, uint flags, IntPtr lParam);

    static (string gdiName, uint outputTechnology)[] GetActivePaths()
    {
        int err = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out uint pathCount, out uint modeCount);
        if (err != 0 || pathCount == 0) return [];
        var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
        var modes = new DISPLAYCONFIG_MODE_INFO[Math.Max(1u, modeCount)];
        fixed (DISPLAYCONFIG_PATH_INFO* pPaths = paths)
        fixed (DISPLAYCONFIG_MODE_INFO* pModes = modes)
        {
            err = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, pPaths, ref modeCount, pModes, IntPtr.Zero);
        }
        if (err != 0) return [];

        var result = new List<(string, uint)>((int)pathCount);
        for (int i = 0; i < pathCount; i++)
        {
            var req = new DISPLAYCONFIG_SOURCE_DEVICE_NAME
            {
                header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
                {
                    type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME,
                    size = (uint)sizeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME),
                    adapterId = paths[i].sourceInfo.adapterId,
                    id = paths[i].sourceInfo.id
                }
            };
            if (DisplayConfigGetDeviceInfo(ref req) == 0)
            {
                string name = new string(req.viewGdiDeviceName);
                if (!string.IsNullOrEmpty(name))
                    result.Add((name, paths[i].targetInfo.outputTechnology));
            }
        }
        return result.ToArray();
    }

    static bool TryGetCurrentMode(string deviceName, out DEVMODEW mode)
    {
        mode = new DEVMODEW { dmSize = (ushort)sizeof(DEVMODEW) };
        return EnumDisplaySettingsEx(deviceName, ENUM_CURRENT_SETTINGS, ref mode, 0);
    }

    static int[] GetSupportedRates(string deviceName, in DEVMODEW current)
    {
        var rates = new HashSet<int>();
        var dm = new DEVMODEW { dmSize = (ushort)sizeof(DEVMODEW) };
        for (int i = 0; EnumDisplaySettingsEx(deviceName, i, ref dm, 0); i++)
        {
            if (dm.dmPelsWidth == current.dmPelsWidth &&
                dm.dmPelsHeight == current.dmPelsHeight &&
                dm.dmBitsPerPel == current.dmBitsPerPel &&
                (dm.dmDisplayFlags & 0x00000002) == (current.dmDisplayFlags & 0x00000002) &&
                dm.dmDisplayFrequency > 0)
            {
                rates.Add((int)dm.dmDisplayFrequency);
            }
            dm.dmSize = (ushort)sizeof(DEVMODEW);
        }
        return rates.OrderBy(x => x).ToArray();
    }

    static string InternalDeviceName()
    {
        var paths = GetActivePaths();
        foreach (var (name, tech) in paths)
            DiagnosticLog.Write($"Display path source={name} output=0x{tech:X}");
        var internalNames = paths
            .Where(p => p.outputTechnology is DISPLAYCONFIG_OUTPUT_TECHNOLOGY_INTERNAL or DISPLAYCONFIG_OUTPUT_TECHNOLOGY_DISPLAYPORT_EMBEDDED)
            .Select(p => p.gdiName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (internalNames.Length == 1) return internalNames[0];
        // No arbitrary primary-screen fallback: that could change an external monitor.
        throw new DeviceMessageException("The laptop screen could not be identified safely, so nothing was changed. External displays are never changed.", "تعذّر تحديد شاشة الحاسوب المحمول بأمان، لذلك لم يتم تغيير شيء. لا يتم تغيير الشاشات الخارجية أبدًا.");
    }

    public static DisplaySnapshot[] EnumerateAll()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<DisplaySnapshot>();
        foreach (var (name, _) in GetActivePaths())
        {
            if (!seen.Add(name)) continue;
            if (!TryGetCurrentMode(name, out var cur)) continue;
            list.Add(new DisplaySnapshot(name, (int)cur.dmPelsWidth, (int)cur.dmPelsHeight, (int)cur.dmDisplayFrequency, GetSupportedRates(name, cur)));
        }
        return list.ToArray();
    }

    public static (int, int[]) Read()
    {
        string name = InternalDeviceName();
        if (!TryGetCurrentMode(name, out var cur))
            throw new InvalidOperationException("Unable to read current display settings.");
        var rates = GetSupportedRates(name, cur);
        DiagnosticLog.Write($"Refresh current={cur.dmDisplayFrequency} supported={string.Join(",", rates)}");
        return ((int)cur.dmDisplayFrequency, rates);
    }

    public static void Set(int hz)
    {
        string name = InternalDeviceName();
        if (!TryGetCurrentMode(name, out var cur))
            throw new InvalidOperationException("Unable to read current display settings.");
        var rates = GetSupportedRates(name, cur);
        if (!rates.Contains(hz))
            throw new NotSupportedException("Requested refresh rate is not available at the current resolution.");

        cur.dmDisplayFrequency = (uint)hz;
        cur.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_BITSPERPEL | DM_DISPLAYFLAGS | DM_DISPLAYFREQUENCY;
        int result = ChangeDisplaySettingsEx(name, ref cur, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
        if (result != DISP_CHANGE_SUCCESSFUL)
            throw new InvalidOperationException($"Display mode change failed (code {result}).");

        // The mode change can take a moment to show up; poll briefly before calling it unconfirmed.
        for (int i = 0; i < 10; i++)
        {
            if (TryGetCurrentMode(name, out var check) && check.dmDisplayFrequency == hz) return;
            Thread.Sleep(100);
        }
        if (!TryGetCurrentMode(name, out var finalMode) || finalMode.dmDisplayFrequency != hz)
            throw new InvalidOperationException("Refresh rate change was not confirmed.");
    }
}
