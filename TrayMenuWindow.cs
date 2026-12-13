using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.Graphics;

namespace FluentLegionToolbar;

/// <summary>Hosts a native WinUI 3 MenuFlyout anchored at the tray right-click cursor position.</summary>
internal sealed partial class TrayMenuWindow : Window
{
    [LibraryImport("user32.dll")] private static partial uint GetDpiForWindow(IntPtr h);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetForegroundWindow(IntPtr h);
    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static partial IntPtr GetWindowLongPtr(IntPtr h, int i);
    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static partial IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);

    readonly Grid anchor = new() { Background = new SolidColorBrush(Colors.Transparent), Width = 1, Height = 1 };
    readonly MenuFlyout flyout = new();
    bool closed;

    public TrayMenuWindow(string theme, (int id, string text)[] items, Action<int> choose, int x, int y)
    {
        Title = "Fluent Vantage Toolbar";
        ExtendsContentIntoTitleBar = true;
        anchor.RequestedTheme = theme switch { "light" => ElementTheme.Light, "dark" => ElementTheme.Dark, _ => ElementTheme.Default };
        anchor.FlowDirection = L.Ar ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Content = anchor;

        foreach (var item in items)
        {
            if (item.id == 4) flyout.Items.Add(new MenuFlyoutSeparator());
            int id = item.id;
            var menuItem = new MenuFlyoutItem
            {
                Text = item.text,
                Icon = new FontIcon
                {
                    Glyph = id switch
                    {
                        1 => "\uE8A7",
                        2 => "\uE713",
                        5 => "\uE895",
                        3 => "\uE946",
                        _ => "\uE7E8"
                    }
                }
            };
            menuItem.Click += (_, _) => { SafeClose(); choose(id); };
            flyout.Items.Add(menuItem);
        }

        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.IsAlwaysOnTop = true;
        }
        AppWindow.IsShownInSwitchers = false;
        IntPtr hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        long ex = GetWindowLongPtr(hwnd, -20).ToInt64();
        SetWindowLongPtr(hwnd, -20, new IntPtr((ex | 0x80L) & ~0x40000L)); // WS_EX_TOOLWINDOW

        AppWindow.MoveAndResize(new RectInt32(x, y, 1, 1));
        flyout.Closed += (_, _) => SafeClose();
        anchor.Loaded += (_, _) =>
        {
            if (closed) return;
            SetForegroundWindow(hwnd);
            flyout.ShowAt(anchor, new FlyoutShowOptions
            {
                Position = new Point(0, 0),
                Placement = FlyoutPlacementMode.TopEdgeAlignedLeft
            });
        };
    }

    void SafeClose()
    {
        if (closed) return;
        closed = true;
        try { Close(); } catch { }
    }
}