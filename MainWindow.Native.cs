using System.Runtime.InteropServices;

namespace FluentLegionToolbar;

public sealed partial class MainWindow
{
    [StructLayout(LayoutKind.Sequential)] struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct NativeRect { public int Left, Top, Right, Bottom; }

    [LibraryImport("user32.dll")] static partial int GetSystemMetrics(int index);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static partial bool ClientToScreen(IntPtr hwnd, ref NativePoint point);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static partial bool SetCursorPos(int x, int y);
    [LibraryImport("user32.dll")] static partial void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
    [LibraryImport("user32.dll")] static partial uint GetDpiForWindow(IntPtr hwnd);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static partial bool SetForegroundWindow(IntPtr hwnd);
    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static partial IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static partial IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [LibraryImport("dwmapi.dll")] static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);
    [LibraryImport("dwmapi.dll")] static partial int DwmFlush();
    [LibraryImport("dwmapi.dll")] static partial int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out uint value, int size);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static partial bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static partial bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    [LibraryImport("user32.dll")] static partial int GetWindowRgn(IntPtr hwnd, IntPtr region);
    [LibraryImport("gdi32.dll")] static partial IntPtr CreateRectRgn(int left, int top, int right, int bottom);
    [LibraryImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static partial bool DeleteObject(IntPtr handle);
}
