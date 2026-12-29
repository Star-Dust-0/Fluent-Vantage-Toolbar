using System.Runtime.InteropServices;
using Windows.UI.ViewManagement;

namespace FluentLegionToolbar;

/// <summary>Notification-area icon built on Shell_NotifyIcon (NOTIFYICON_VERSION_4), hooked to an existing window via a subclass.</summary>
sealed partial class TrayIcon : IDisposable
{
    const uint WM_TRAY = 0x8001;
    const uint WM_LBUTTONUP = 0x0202, WM_RBUTTONUP = 0x0205, WM_CONTEXTMENU = 0x007B;
    const uint NIN_SELECT = 0x0400, NIN_KEYSELECT = 0x0401;
    const uint WM_DISPLAYCHANGE = 0x007E;
    const uint WM_DPICHANGED = 0x02E0;
    const uint WM_POWERBROADCAST = 0x0218;
    const int PBT_APMRESUMESUSPEND = 0x0007;
    const int PBT_APMPOWERSTATUSCHANGE = 0x000A;
    const int PBT_APMRESUMEAUTOMATIC = 0x0012;
    const uint NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2, NIM_SETVERSION = 4;
    const uint NOTIFYICON_VERSION_4 = 4;
    const uint NIF_MESSAGE = 1, NIF_ICON = 2, NIF_TIP = 4, NIF_INFO = 0x10, NIF_GUID = 0x20, NIF_SHOWTIP = 0x80;

    // Stable identity: Windows remembers placement/promotion per GUID, so the icon keeps its tray position across restarts.
    static readonly Guid TrayGuid = new("3F6E2A41-7C5B-4D2E-9A18-5B0C4D7E9F01");
    /// <summary>Test-only override set before the first TrayIcon is created; production always uses TrayGuid.</summary>
    public static Guid? OverrideGuid;
    Guid IconGuid => OverrideGuid ?? TrayGuid;

    delegate IntPtr SubclassProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NOTIFYICONDATA
    {
        public uint cbSize; public IntPtr hWnd; public uint uID; public uint uFlags; public uint uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState; public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)] struct NOTIFYICONIDENTIFIER { public uint cbSize; public IntPtr hWnd; public uint uID; public Guid guidItem; }

    [LibraryImport("shell32.dll")] private static partial int Shell_NotifyIconGetRect(ref NOTIFYICONIDENTIFIER id, out RECT r);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool Shell_NotifyIconW(uint msg, ref NOTIFYICONDATA d);
    [DllImport("comctl32.dll")] static extern bool SetWindowSubclass(IntPtr h, SubclassProc p, UIntPtr id, UIntPtr data);
    [DllImport("comctl32.dll")] static extern bool RemoveWindowSubclass(IntPtr h, SubclassProc p, UIntPtr id);
    [LibraryImport("comctl32.dll")] private static partial IntPtr DefSubclassProc(IntPtr h, uint m, IntPtr w, IntPtr l);
    [LibraryImport("user32.dll", EntryPoint = "LoadImageW", StringMarshalling = StringMarshalling.Utf16)] private static partial IntPtr LoadImageW(IntPtr inst, string name, uint type, int cx, int cy, uint flags);
    [LibraryImport("user32.dll")] private static partial int GetSystemMetrics(int i);
    [LibraryImport("user32.dll")] private static partial int GetSystemMetricsForDpi(int index, uint dpi);
    [LibraryImport("user32.dll")] private static partial uint GetDpiForWindow(IntPtr h);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool DestroyIcon(IntPtr h);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetCursorPos(out POINT p);
    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)] private static partial uint RegisterWindowMessageW(string s);

    public Func<bool>? IsDark;
    /// <summary>Fired on any tray button press; used by capture tests to prove callback routing.</summary>
    public Action? OnTrayButton;
    public Action? OnPowerStatusChanged;
    public Action? OnSystemResumed;
    public Action? OnDisplayChanged;
    public Action? OnDpiChanged;
    public bool NativeTip = false;
    int _lastX = int.MinValue, _lastY = int.MinValue;
    long _lastClickTick;

    /// <summary>Center of the tray icon on screen (physical pixels). Falls back to the cursor position at the last tray event.</summary>
    public bool TryGetAnchor(out int x, out int y)
    {
        try
        {
            var id = new NOTIFYICONIDENTIFIER { hWnd = _hwnd, uID = 1, guidItem = IconGuid };
            id.cbSize = (uint)Marshal.SizeOf<NOTIFYICONIDENTIFIER>();
            if (Shell_NotifyIconGetRect(ref id, out var r) == 0 && r.right > r.left && r.bottom > r.top)
            {
                x = (r.left + r.right) / 2; y = (r.top + r.bottom) / 2; return true;
            }
        }
        catch { }
        if (_lastX != int.MinValue) { x = _lastX; y = _lastY; return true; }
        x = 0; y = 0; return false;
    }

    readonly IntPtr _hwnd;
    readonly Action _onClick;
    readonly Action<int> _onMenu;
    readonly Func<int, int, bool>? _onContext;
    readonly UISettings _uiSettings = new();
    public Action? OnSystemThemeChanged;
    (int id, string text)[] _items;
    public void SetItems((int id, string text)[] items) => _items = items;
    readonly SubclassProc _proc;
    readonly uint _taskbarCreated;
    IntPtr _icon;
    string _tip = "";
    bool _added;

    int TrayIconSize()
    {
        try
        {
            uint dpi = GetDpiForWindow(_hwnd);
            if (dpi >= 96)
            {
                int dpiSz = GetSystemMetricsForDpi(49, dpi);
                if (dpiSz > 0) return dpiSz;
            }
        }
        catch { }
        int sz = GetSystemMetrics(49);
        return sz > 0 ? sz : 16;
    }

    public TrayIcon(IntPtr hwnd, string icoPath, (int id, string text)[] items, Action onClick, Action<int> onMenu, Func<int, int, bool>? onContext = null)
    {
        _hwnd = hwnd; _items = items; _onClick = onClick; _onMenu = onMenu; _onContext = onContext;
        int sz = TrayIconSize();
        _icon = LoadImageW(IntPtr.Zero, icoPath, 1, sz, sz, 0x10);
        _taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
        _proc = WndProc;
        SetWindowSubclass(_hwnd, _proc, new UIntPtr(1), UIntPtr.Zero);
        _uiSettings.ColorValuesChanged += OnColorValuesChanged;
        Add();
    }

    void OnColorValuesChanged(UISettings sender, object args)
    {
        try { OnSystemThemeChanged?.Invoke(); } catch { }
    }

    NOTIFYICONDATA Data(uint flags)
    {
        var d = new NOTIFYICONDATA { hWnd = _hwnd, uID = 1, uFlags = flags | NIF_GUID, uCallbackMessage = WM_TRAY, hIcon = _icon, szTip = _tip, szInfo = "", szInfoTitle = "", guidItem = IconGuid };
        d.cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>();
        return d;
    }

    void SetVersion4()
    {
        var d = Data(0);
        d.uVersion = NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION, ref d);
    }

    void Add()
    {
        var d = Data(NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        _added = Shell_NotifyIconW(NIM_ADD, ref d);
        if (!_added) LastAddError = Marshal.GetLastWin32Error();
        // With a GUID identity the shell can still hold the previous registration after an
        // unclean exit, which makes NIM_ADD fail; NIM_MODIFY re-attaches it to this window.
        if (!_added) { d = Data(NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP); _added = Shell_NotifyIconW(NIM_MODIFY, ref d); if (!_added) LastModifyError = Marshal.GetLastWin32Error(); }
        if (_added) SetVersion4();
    }

    /// <summary>Retries registration when the shell was not ready at startup (e.g. explorer restarting).</summary>
    public void EnsureAdded()
    {
        if (_added) return;
        Add();
        // The shell can hold a stale or known-but-unregistered GUID entry that makes both ADD and
        // MODIFY fail; deleting it and adding fresh recovers that state.
        if (!_added) { var d = Data(0); Shell_NotifyIconW(NIM_DELETE, ref d); Add(); }
    }
    public bool IsAdded => _added;
    public bool IconLoaded => _icon != IntPtr.Zero;
    public int LastAddError;
    public int LastModifyError;

    /// <summary>Fallback Windows balloon notification when AppNotificationManager is unavailable.</summary>
    public void Notify(string title, string text)
    {
        if (!_added) return;
        if (title.Length > 60) title = title[..60];
        if (text.Length > 250) text = text[..250];
        var d = Data(NIF_INFO);
        d.szInfoTitle = title; d.szInfo = text; d.dwInfoFlags = 0;
        Shell_NotifyIconW(NIM_MODIFY, ref d);
    }

    /// <summary>Swaps the tray icon image (e.g. dark glyph for a light taskbar) and refreshes the shell icon in place.</summary>
    public void SetIcon(string icoPath)
    {
        try
        {
            int sz = TrayIconSize();
            var next = LoadImageW(IntPtr.Zero, icoPath, 1, sz, sz, 0x10);
            if (next == IntPtr.Zero) return;
            var old = _icon;
            _icon = next;
            if (old != IntPtr.Zero) DestroyIcon(old);
            if (_added) { var d = Data(NIF_ICON | NIF_SHOWTIP); Shell_NotifyIconW(NIM_MODIFY, ref d); }
        }
        catch { }
    }

    public void SetTip(string tip)
    {
        if (!NativeTip) return;
        if (tip.Length > 120) tip = tip[..120];
        if (tip == _tip) return;
        _tip = tip;
        if (!_added) return;
        var d = Data(NIF_TIP | NIF_SHOWTIP);
        Shell_NotifyIconW(NIM_MODIFY, ref d);
    }

    IntPtr WndProc(IntPtr h, uint msg, IntPtr w, IntPtr l, UIntPtr id, UIntPtr data)
    {
        if (msg == WM_TRAY)
        {
            uint ev = (uint)((long)l & 0xFFFF);
            if (GetCursorPos(out var lp)) { _lastX = lp.x; _lastY = lp.y; }
            if (ev is WM_LBUTTONUP or NIN_SELECT or NIN_KEYSELECT or WM_RBUTTONUP or WM_CONTEXTMENU)
            {
                try { OnTrayButton?.Invoke(); } catch { }
            }
            if (ev is WM_LBUTTONUP or NIN_SELECT or NIN_KEYSELECT)
            {
                long now = Environment.TickCount64;
                if (now - _lastClickTick > 80) { _lastClickTick = now; _onClick(); }
            }
            else if (ev is WM_RBUTTONUP or WM_CONTEXTMENU)
            {
                long now = Environment.TickCount64;
                if (now - _lastClickTick > 80)
                {
                    _lastClickTick = now;
                    int cx = _lastX, cy = _lastY;
                    if (GetCursorPos(out var cp)) { cx = cp.x; cy = cp.y; }
                    if (_onContext != null) { try { _onContext(cx, cy); } catch { } }
                }
            }
            return IntPtr.Zero;
        }
        if (_taskbarCreated != 0 && msg == _taskbarCreated) { Add(); try { OnSystemThemeChanged?.Invoke(); } catch { } }
        if (msg == WM_POWERBROADCAST)
        {
            int evt = (int)w;
            if (evt == PBT_APMPOWERSTATUSCHANGE) { try { OnPowerStatusChanged?.Invoke(); } catch { } }
            else if (evt is PBT_APMRESUMEAUTOMATIC or PBT_APMRESUMESUSPEND) { try { OnSystemResumed?.Invoke(); } catch { } }
        }
        if (msg == WM_DISPLAYCHANGE) { try { OnDisplayChanged?.Invoke(); } catch { } }
        if (msg == WM_DPICHANGED) { try { OnDpiChanged?.Invoke(); } catch { } }
        return DefSubclassProc(h, msg, w, l);
    }

    public void Dispose()
    {
        try { _uiSettings.ColorValuesChanged -= OnColorValuesChanged; } catch { }
        if (_added) { var d = Data(0); Shell_NotifyIconW(NIM_DELETE, ref d); _added = false; }
        RemoveWindowSubclass(_hwnd, _proc, new UIntPtr(1));
        if (_icon != IntPtr.Zero) { DestroyIcon(_icon); _icon = IntPtr.Zero; }
    }
}
