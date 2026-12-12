using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
namespace FluentLegionToolbar;

/// <summary>Elevated start without a UAC prompt: a scheduled task that runs with highest privileges (SkipUAC pattern).</summary>
static partial class Startup
{
    public const string OpenTask = "FluentLegionToolbar-Open";
    public const string BackgroundTask = "FluentLegionToolbar";
    public const string ShowEventName = @"Local\FluentLegionToolbar.Show";
    public const string ExitEventName = @"Local\FluentLegionToolbar.Exit";

    [StructLayout(LayoutKind.Sequential)]
    struct SECURITY_ATTRIBUTES
    {
        public int nLength;
        public IntPtr lpSecurityDescriptor;
        [MarshalAs(UnmanagedType.Bool)] public bool bInheritHandle;
    }

    [LibraryImport("advapi32.dll", EntryPoint = "ConvertStringSecurityDescriptorToSecurityDescriptorW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static partial bool ConvertStringSecurityDescriptorToSecurityDescriptor(string stringSecurityDescriptor, uint revision, out IntPtr securityDescriptor, IntPtr securityDescriptorSize);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateEventW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    static partial SafeWaitHandle CreateEvent(ref SECURITY_ATTRIBUTES lpEventAttributes, [MarshalAs(UnmanagedType.Bool)] bool bManualReset, [MarshalAs(UnmanagedType.Bool)] bool bInitialState, string lpName);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    static partial IntPtr LocalFree(IntPtr hMem);

    /// <summary>Creates a named auto-reset event with a DACL granting Interactive Users modify/synchronize access so non-elevated instances can signal an elevated instance.</summary>
    public static EventWaitHandle CreateSharedEvent(string name)
    {
        // EVENT_MODIFY_STATE (0x0002) | SYNCHRONIZE (0x00100000) for Interactive Users (IU), full access for Administrators (BA) and SYSTEM (SY).
        const string sddl = "D:(A;;0x00100002;;;IU)(A;;0x001F0003;;;BA)(A;;0x001F0003;;;SY)";
        if (ConvertStringSecurityDescriptorToSecurityDescriptor(sddl, 1, out var sd, IntPtr.Zero))
        {
            try
            {
                var sa = new SECURITY_ATTRIBUTES { nLength = Marshal.SizeOf<SECURITY_ATTRIBUTES>(), lpSecurityDescriptor = sd, bInheritHandle = false };
                var handle = CreateEvent(ref sa, false, false, name);
                if (!handle.IsInvalid)
                {
                    var ev = new EventWaitHandle(false, EventResetMode.AutoReset);
                    ev.SafeWaitHandle.Dispose();
                    ev.SafeWaitHandle = handle;
                    return ev;
                }
                handle.Dispose();
            }
            finally { LocalFree(sd); }
        }
        return new EventWaitHandle(false, EventResetMode.AutoReset, name);
    }

    public static void SignalExit() { try { using var handle = EventWaitHandle.OpenExisting(ExitEventName); handle.Set(); } catch { } }

    public static bool IsAdmin()
    {
        try { using var identity = WindowsIdentity.GetCurrent(); return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator); }
        catch { return false; }
    }

    static int RunSchtasks(string arguments)
    {
        try
        {
            var info = new ProcessStartInfo("schtasks.exe", arguments) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            using var process = Process.Start(info);
            if (process == null) return -1;
            // Read stderr asynchronously to prevent stdout/stderr pipe deadlocks.
            var errTask = process.StandardError.ReadToEndAsync();
            process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(8000)) { try { process.Kill(true); } catch { } return -1; }
            errTask.Wait(1000);
            return process.ExitCode;
        }
        catch { return -1; }
    }

    /// <summary>Starts the elevated scheduled task when it exists. Returns false when it is not installed.</summary>
    public static bool TryRunTask(string name)
    {
        if (RunSchtasks($"/query /tn \"{name}\"") != 0) return false;
        return RunSchtasks($"/run /tn \"{name}\"") == 0;
    }

    public static void SignalShow()
    {
        try { using var handle = EventWaitHandle.OpenExisting(ShowEventName); handle.Set(); } catch { }
    }
}
