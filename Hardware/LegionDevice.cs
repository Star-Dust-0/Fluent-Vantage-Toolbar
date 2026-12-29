using System.ComponentModel;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using Windows.Devices.Power;
namespace FluentLegionToolbar.Hardware;

// Protocol facts are documented in SOURCES.md. No Lenovo services are stopped or replaced.
public enum ThermalMode { Quiet = 1, Balanced = 2, Performance = 3, Custom = 255 }
public enum ChargeMode { Normal, Conservation, Rapid }
public sealed record DeviceState(int? Percent, bool Plugged, bool Charging, ChargeMode? Mode, bool? Muted, bool? TouchpadLocked, string Model, string[] Problems, bool? FnLocked = null, int? UsbMode = null, int? RefreshHz = null, int[]? AvailableHz = null, ThermalMode? Thermal = null);

public sealed partial class LegionDevice : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] struct PowerStatus { public byte AC, Flags, Percent, Reserved; public uint Life, FullLife; }
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetSystemPowerStatus(out PowerStatus status);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(SafeFileHandle handle, uint code, ref uint input, uint inputLength, out uint output, uint outputLength, out uint returned, IntPtr overlapped);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(SafeFileHandle handle, uint code, ref uint input, uint inputLength, [Out] byte[] output, uint outputLength, out uint returned, IntPtr overlapped);

    readonly SemaphoreSlim gate = new(1, 1);
    readonly object driverQueue = new();
    bool? precisionTouchpadSupported;
    bool targetModel;
    bool fnDisplayState = true; // Owner-requested initial UI assumption, not a firmware write.
    bool? lastRawFnBit;
    bool FnInverted => DeviceInfo.FnInverted;

    // Native event-driven monitoring (battery report + WASAPI mic notifications + Lenovo WMI hardware events)
    public event Action? StateChanged;
    MMDeviceEnumerator? audioMonitor;
    AudioEndpointCallback? audioCallback;
    ManagementEventWatcher? smartFanWatcher;
    ManagementEventWatcher? utilityWatcher;
    readonly List<MMDevice> watchedMics = new();
    readonly object monitorLock = new();
    bool monitoring, disposed;

    sealed class AudioEndpointCallback(Action onChanged) : IMMNotificationClient
    {
        public void OnDeviceStateChanged(string deviceId, NAudio.CoreAudioApi.DeviceState newState) => onChanged();
        public void OnDeviceAdded(string pwstrDeviceId) => onChanged();
        public void OnDeviceRemoved(string deviceId) => onChanged();
        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId) { if (flow == DataFlow.Capture) onChanged(); }
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }
    }

    public void StartMonitoring()
    {
        if (monitoring || disposed) return;
        monitoring = true;
        try { Battery.AggregateBattery.ReportUpdated += OnBatteryReportUpdated; } catch { }
        try
        {
            audioMonitor = new MMDeviceEnumerator();
            audioCallback = new AudioEndpointCallback(() => { AttachMicHooks(); NotifyStateChanged(); });
            audioMonitor.RegisterEndpointNotificationCallback(audioCallback);
            AttachMicHooks();
        }
        catch { }

        // Start Lenovo WMI event watchers asynchronously so startup never blocks on WMI initialization.
        _ = Task.Run(StartLenovoWmiWatchers);
    }

    void StartLenovoWmiWatchers()
    {
        if (disposed || !DeviceInfo.IsSupported) return;
        lock (monitorLock)
        {
            if (disposed) return;
            smartFanWatcher = TryStartWmiWatcher("SELECT * FROM LENOVO_GAMEZONE_SMART_FAN_MODE_EVENT", "SmartFanEvent");
            utilityWatcher = TryStartWmiWatcher("SELECT * FROM LENOVO_UTILITY_EVENT", "UtilityEvent");
        }
    }

    ManagementEventWatcher? TryStartWmiWatcher(string query, string label)
    {
        try
        {
            var watcher = new ManagementEventWatcher(new ManagementScope(@"root\WMI"), new EventQuery(query));
            watcher.EventArrived += (_, _) =>
            {
                DiagnosticLog.Write($"Lenovo WMI event received: {label}");
                NotifyStateChanged();
            };
            watcher.Start();
            DiagnosticLog.Write($"Lenovo WMI watcher started: {label}");
            return watcher;
        }
        catch (Exception ex)
        {
            DiagnosticLog.Write($"Lenovo WMI watcher {label} unavailable: {ex.Message}");
            return null;
        }
    }

    void OnBatteryReportUpdated(Battery sender, object args) => NotifyStateChanged();
    void OnMicVolumeNotification(AudioVolumeNotificationData data) => NotifyStateChanged();
    void NotifyStateChanged() { if (!disposed) try { StateChanged?.Invoke(); } catch { } }

    void AttachMicHooks()
    {
        lock (monitorLock)
        {
            foreach (var d in watchedMics) { try { d.AudioEndpointVolume.OnVolumeNotification -= OnMicVolumeNotification; d.Dispose(); } catch { } }
            watchedMics.Clear();
            if (disposed || audioMonitor == null) return;
            try
            {
                foreach (var d in audioMonitor.EnumerateAudioEndPoints(DataFlow.Capture, NAudio.CoreAudioApi.DeviceState.Active))
                {
                    try { d.AudioEndpointVolume.OnVolumeNotification += OnMicVolumeNotification; watchedMics.Add(d); }
                    catch { d.Dispose(); }
                }
            }
            catch { }
        }
    }

    static void DisposeWatcher(ref ManagementEventWatcher? watcher)
    {
        if (watcher == null) return;
        try { watcher.Stop(); } catch { }
        try { watcher.Dispose(); } catch { }
        watcher = null;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try { Battery.AggregateBattery.ReportUpdated -= OnBatteryReportUpdated; } catch { }
        lock (monitorLock)
        {
            DisposeWatcher(ref smartFanWatcher);
            DisposeWatcher(ref utilityWatcher);
            foreach (var d in watchedMics) { try { d.AudioEndpointVolume.OnVolumeNotification -= OnMicVolumeNotification; d.Dispose(); } catch { } }
            watchedMics.Clear();
            if (audioMonitor != null && audioCallback != null)
            {
                try { audioMonitor.UnregisterEndpointNotificationCallback(audioCallback); } catch { }
            }
            try { audioMonitor?.Dispose(); } catch { }
            audioMonitor = null;
            audioCallback = null;
        }
        try { gate.Dispose(); } catch { }
    }

    /// <summary>Reads one Lenovo battery record (EnergyDrv IOCTL 0x83102138). Offsets: temperature 14, manufacture date 16, first use 18.</summary>
    public static (ushort Temperature, ushort Manufacture, ushort FirstUse)? ReadLenovoBatteryRecord(uint index)
    {
        using var h = CreateFile(@"\\.\EnergyDrv", 3, 3, IntPtr.Zero, 3, 0x80, IntPtr.Zero);
        if (h.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
        var buffer = new byte[84];
        if (!DeviceIoControl(h, 0x83102138, ref index, 4, buffer, (uint)buffer.Length, out _, IntPtr.Zero)) throw new Win32Exception(Marshal.GetLastWin32Error());
        ushort Read(int offset) => BitConverter.ToUInt16(buffer, offset);
        return (Read(14), Read(16), Read(18));
    }

    uint Exchange(uint command, uint ioctl = 0x831020F8)
    {
        lock (driverQueue)
        {
            if (!targetModel) throw new InvalidOperationException("This device is not a recognised Lenovo Legion model, so hardware writes are disabled.");
            using var h = CreateFile(@"\\.\EnergyDrv", 3, 3, IntPtr.Zero, 3, 0x80, IntPtr.Zero);
            if (h.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
            bool success = DeviceIoControl(h, ioctl, ref command, 4, out uint response, 4, out uint returned, IntPtr.Zero);
            int error = success ? 0 : Marshal.GetLastWin32Error();
            DiagnosticLog.Write($"EnergyDrv ioctl=0x{ioctl:X} command=0x{command:X} success={success} bytes={returned} error={error}");
            if (!success) throw new Win32Exception(error);
            bool query = (ioctl == 0x831020F8 && command == 255) || (ioctl == 0x831020E8 && command == 2);
            if (query && returned < 4) throw new InvalidOperationException($"EnergyDrv query returned {returned} bytes instead of a state value.");
            // Setter success has no output-payload requirement. Separate state queries verify the effect.
            DiagnosticLog.Write($"EnergyDrv ioctl=0x{ioctl:X} in=0x{command:X} out=0x{response:X}");
            Thread.Sleep(20); return response;
        }
    }

    ChargeMode ReadMode()
    {
        uint raw = Exchange(255);
        if ((raw & 0x20) != 0) return ChargeMode.Conservation;
        if ((raw & 0x04) != 0) return ChargeMode.Rapid;
        return ChargeMode.Normal;
    }

    int Touchpad(string method, int? input = null)
    {
        if (!targetModel) throw new InvalidOperationException("This device is not a recognised Lenovo Legion model.");
        using var search = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM LENOVO_GAMEZONE_DATA");
        search.Options.Timeout = TimeSpan.FromSeconds(5);
        using var rows = search.Get();
        var instance = rows.Cast<ManagementObject>().FirstOrDefault() ?? throw new InvalidOperationException("Lenovo WMI provider is unavailable.");
        using (instance)
        {
            using var parameters = instance.GetMethodParameters(method);
            if (input.HasValue) parameters["Data"] = input.Value;
            using var result = instance.InvokeMethod(method, parameters, null);
            return input.HasValue ? input.Value : Convert.ToInt32(result["Data"]);
        }
    }

    bool ReadMicrophone()
    {
        using var audio = new MMDeviceEnumerator();
        var endpoints = audio.EnumerateAudioEndPoints(DataFlow.Capture, NAudio.CoreAudioApi.DeviceState.Active);
        if (endpoints.Count == 0) throw new InvalidOperationException("No active microphone endpoint.");
        bool muted = true;
        foreach (var device in endpoints) { using (device) muted &= device.AudioEndpointVolume.Mute; }
        return muted;
    }

    public async Task<DeviceState> ReadAsync()
    {
        if (disposed) throw new ObjectDisposedException(nameof(LegionDevice));
        await gate.WaitAsync();
        try
        {
            return await Task.Run(() =>
            {
                var errors = new List<string>();
                string model = DeviceInfo.Name;
                targetModel = DeviceInfo.IsSupported;

                int? percent = null; bool plugged = false, charging = false;
                if (GetSystemPowerStatus(out var power)) { percent = power.Percent <= 100 ? power.Percent : null; plugged = power.AC == 1; charging = power.Flags != 255 && (power.Flags & 8) != 0; }
                ChargeMode? mode = null; bool? muted = null, locked = null;
                try { mode = ReadMode(); } catch (Exception e) { errors.Add("Battery mode: " + e.Message); }
                try { locked = ReadTouchpad(); } catch (Exception e) { errors.Add("Touchpad: " + e.Message); }
                try { muted = ReadMicrophone(); } catch (Exception e) { errors.Add("Microphone: " + e.Message); }
                bool? fn = null; int? usb = null, hz = null; int[] rates = [];
                // Read Fn Lock and Always-on USB from a single EnergyDrv IOCTL call.
                try
                {
                    uint settings = Exchange(2, 0x831020E8);
                    bool rawFnBit = (settings & 1024) != 0;
                    fn = rawFnBit ^ FnInverted;
                    // Keep owner-requested initial UI state at launch, but stay in sync if the user toggles Fn+Esc externally.
                    if (lastRawFnBit.HasValue && rawFnBit != lastRawFnBit.Value) fnDisplayState = !fnDisplayState;
                    lastRawFnBit = rawFnBit;
                    usb = (settings & 128) == 0 ? 0 : (settings & 32768) != 0 ? 2 : 1;
                }
                catch (Exception e) { errors.Add("Fn Lock / USB: " + e.Message); }
                try { (hz, rates) = DisplayControl.Read(); } catch (Exception e) { errors.Add("Display: " + e.Message); }
                ThermalMode? thermal = null;
                try { if (Touchpad("IsSupportSmartFan") > 0) thermal = DecodeThermal(Touchpad("GetSmartFanMode")); } catch (Exception e) { errors.Add("Thermal mode: " + e.Message); }
                foreach (var error in errors) DiagnosticLog.Write(error);
                DiagnosticLog.Write($"State model={model} type={DeviceInfo.MachineType} supported={targetModel} fn={fn} micMuted={muted} touchpadLocked={locked} usb={usb} hz={hz} mode={mode} thermal={thermal}");
                return new DeviceState(percent, plugged, charging, mode, muted, locked, model, errors.ToArray(), fn.HasValue ? fnDisplayState : null, usb, hz, rates, thermal);
            });
        }
        finally { if (!disposed) try { gate.Release(); } catch { } }
    }

    public Task SetFnAsync(bool locked) => Task.Run(async () =>
    {
        await gate.WaitAsync();
        try
        {
            Exchange(2, 0x831020E8);
            bool hardwareLocked = locked ^ FnInverted;
            Exchange(hardwareLocked ? 14u : 15u, 0x831020E8);
            for (int i = 0; i < 10; i++)
            {
                await Task.Delay(100);
                bool currentBit = (Exchange(2, 0x831020E8) & 1024) != 0;
                if (currentBit == hardwareLocked) { fnDisplayState = locked; lastRawFnBit = currentBit; return; }
            }
            throw new InvalidOperationException("Fn Lock state was not confirmed.");
        }
        finally { if (!disposed) try { gate.Release(); } catch { } }
    });

    public Task SetUsbAsync(bool enabled) => Task.Run(async () =>
    {
        await gate.WaitAsync();
        try
        {
            Exchange(2, 0x831020E8);
            Exchange(enabled ? 10u : 11u, 0x831020E8); Exchange(enabled ? 19u : 18u, 0x831020E8);
            uint raw = Exchange(2, 0x831020E8); int mode = (raw & 128) == 0 ? 0 : (raw & 32768) != 0 ? 2 : 1;
            if (mode != (enabled ? 2 : 0)) throw new InvalidOperationException("Always-on USB setting was not confirmed.");
        }
        finally { if (!disposed) try { gate.Release(); } catch { } }
    });

    public static ThermalMode DecodeThermal(int raw) => raw switch
    {
        1 => ThermalMode.Quiet,
        2 => ThermalMode.Balanced,
        3 => ThermalMode.Performance,
        255 => ThermalMode.Custom,
        _ => throw new InvalidOperationException($"Unknown thermal mode value: {raw}")
    };

    public static ThermalMode NextThermal(ThermalMode current) => current switch
    {
        ThermalMode.Balanced => ThermalMode.Performance,
        ThermalMode.Performance => ThermalMode.Quiet,
        ThermalMode.Quiet => ThermalMode.Balanced,
        ThermalMode.Custom => ThermalMode.Balanced,
        _ => throw new InvalidOperationException("Unknown thermal mode cannot be changed")
    };

    public Task CycleThermalAsync() => Task.Run(async () =>
    {
        await gate.WaitAsync();
        try
        {
            if (Touchpad("IsSupportSmartFan") <= 0) throw new InvalidOperationException("Thermal mode is not supported by the provider");
            var previous = DecodeThermal(Touchpad("GetSmartFanMode")); var next = NextThermal(previous);
            if (next == ThermalMode.Performance && (!GetSystemPowerStatus(out var power) || power.AC != 1)) throw new DeviceMessageException("Performance mode needs the charger plugged in.", "يتطلب وضع الأداء توصيل الشاحن.");
            Touchpad("SetSmartFanMode", (int)next);
            for (int attempt = 0; attempt < 10; attempt++)
            {
                await Task.Delay(100);
                if (DecodeThermal(Touchpad("GetSmartFanMode")) == next) { DiagnosticLog.Write($"Thermal mode verified: {previous} -> {next}"); return; }
                // Firmware workaround: some Legion BIOS versions require stepping through Balanced before switching directly between non-Balanced modes.
                if (attempt == 4 && previous != ThermalMode.Balanced && next != ThermalMode.Balanced)
                {
                    Touchpad("SetSmartFanMode", (int)ThermalMode.Balanced);
                    await Task.Delay(400);
                    Touchpad("SetSmartFanMode", (int)next);
                }
            }
            throw new InvalidOperationException("Thermal mode change was not confirmed by the firmware");
        }
        finally { if (!disposed) try { gate.Release(); } catch { } }
    });

    public Task SetRefreshAsync(int hz) => Task.Run(() => DisplayControl.Set(hz));

    public async Task SetModeAsync(ChargeMode next)
    {
        await gate.WaitAsync();
        try
        {
            await Task.Run(async () =>
            {
                var before = ReadMode();
                if (before == next) return;
                uint[] commands = next switch { ChargeMode.Conservation => [8u, 3u], ChargeMode.Rapid => [5u, 7u], _ => [5u, 8u] };
                foreach (var command in commands) Exchange(command);
                for (int i = 0; i < 10; i++) { await Task.Delay(100); if (ReadMode() == next) return; }
                throw new InvalidOperationException("Firmware did not confirm the requested mode. Lenovo Vantage may be overriding it.");
            });
        }
        finally { if (!disposed) try { gate.Release(); } catch { } }
    }

    bool PrecisionTouchpadSupported()
    {
        if (precisionTouchpadSupported.HasValue) return precisionTouchpadSupported.Value;
        try
        {
            using var search = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM LENOVO_UTILITY_DATA");
            search.Options.Timeout = TimeSpan.FromSeconds(5);
            using var rows = search.Get();
            foreach (ManagementObject row in rows) using (row)
            {
                using var input = row.GetMethodParameters("GetIfSupportOrVersion"); input["datatype"] = 0x12;
                using var result = row.InvokeMethod("GetIfSupportOrVersion", input, null);
                uint value = Convert.ToUInt32(result["Data"]); DiagnosticLog.Write($"PrecisionTouchpad version=0x{value:X}");
                precisionTouchpadSupported = value >= 0x18;
                return precisionTouchpadSupported.Value;
            }
            // Query succeeded with no LENOVO_UTILITY_DATA instance -> legacy path.
            precisionTouchpadSupported = false;
        }
        catch (Exception e) { DiagnosticLog.Write("PrecisionTouchpad probe (will retry next read): " + e.Message); }
        return false;
    }

    bool ReadTouchpad()
    {
        if (PrecisionTouchpadSupported())
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\PrecisionTouchPad\Status");
            if (key?.GetValue("Enabled") is int enabled) return enabled == 0;
            throw new InvalidOperationException("Precision touchpad status is absent for the current Windows user.");
        }
        if (Touchpad("IsSupportDisableTP") <= 0) throw new NotSupportedException("No supported touchpad control path.");
        int value = Touchpad("GetTPStatus");
        if (value is not (0 or 1)) throw new InvalidOperationException("Unknown touchpad state: " + value);
        return value == 1;
    }

    [StructLayout(LayoutKind.Sequential)] struct KeyInput { public ushort key, scan; public uint flags, time; public UIntPtr extra; }
    [StructLayout(LayoutKind.Explicit, Size = 40)] struct Input
    {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public KeyInput keyboard;
    }
    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial uint SendInput(uint count, Input[] input, int size);

    public Task SetTouchpadAsync(bool locked) => Task.Run(async () =>
    {
        await gate.WaitAsync();
        try
        {
            if (ReadTouchpad() == locked) return;
            if (PrecisionTouchpadSupported())
            {
                const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
                const uint KEYEVENTF_KEYUP = 0x0002;
                ushort[] keys = [0x11, 0x5B, 0x87, 0x87, 0x5B, 0x11];
                var inputs = keys.Select((key, i) => new Input
                {
                    type = 1,
                    keyboard = new KeyInput
                    {
                        key = key,
                        flags = (i >= 3 ? KEYEVENTF_KEYUP : 0u) | (key == 0x5B ? KEYEVENTF_EXTENDEDKEY : 0u)
                    }
                }).ToArray();
                uint sent = SendInput(6, inputs, Marshal.SizeOf<Input>());
                DiagnosticLog.Write($"Touchpad Ctrl+Win+F24 sent={sent}/6 error={Marshal.GetLastWin32Error()}");
                if (sent != 6) throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            else Touchpad("SetTPStatus", locked ? 1 : 0);
            for (int i = 0; i < 10; i++) { await Task.Delay(100); if (ReadTouchpad() == locked) return; }
            throw new InvalidOperationException("Touchpad state was not confirmed. Check diagnostic.log.");
        }
        finally { if (!disposed) try { gate.Release(); } catch { } }
    });

    public Task SetMicrophoneAsync(bool muted) => Task.Run(() =>
    {
        using var audio = new MMDeviceEnumerator(); var endpoints = audio.EnumerateAudioEndPoints(DataFlow.Capture, NAudio.CoreAudioApi.DeviceState.Active);
        if (endpoints.Count == 0) throw new InvalidOperationException("No active microphone.");
        var failures = new List<string>();
        foreach (var device in endpoints)
        {
            using (device)
            {
                try
                {
                    bool before = device.AudioEndpointVolume.Mute;
                    device.AudioEndpointVolume.Mute = muted; bool after = device.AudioEndpointVolume.Mute;
                    DiagnosticLog.Write($"Microphone {device.FriendlyName} id={device.ID} before={before} requested={muted} after={after}");
                    if (after != muted) failures.Add(device.FriendlyName + ": mute readback mismatch");
                }
                catch (Exception e) { failures.Add(device.FriendlyName + ": " + e.Message); }
            }
        }
        if (failures.Count > 0) throw new InvalidOperationException(string.Join("; ", failures));
    });
}
