using FluentLegionToolbar.Hardware;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
namespace FluentLegionToolbar;

public sealed partial class MainWindow
{
    sealed record TileDef(string Id, string LabelKey, string Glyph);
    static readonly TileDef[] Tiles =
    [
        new("thermal", "tile.thermal", "\uE713"), new("mic", "tile.mic", "\uE720"), new("conserve", "tile.conserve", "\uEA93"),
        new("rapid", "tile.rapid", "\uE945"), new("touchpad", "tile.touchpad", "\uEFA5"),
        new("fn", "tile.fn", ""), new("refresh", "tile.refresh", "\uE7F4"), new("usb", "tile.usb", "\uE88E"),
    ];

    IEnumerable<TileDef> OrderedTiles() => settings.TileOrder.Distinct().Select(id => Tiles.FirstOrDefault(t => t.Id == id)).Where(t => t != null).Cast<TileDef>().Concat(Tiles.Where(t => !settings.TileOrder.Contains(t.Id)));

    // ---- device ----
    async Task Refresh()
    {
        if (busy || preview) return;
        busy = true;
        try { current = await device.ReadAsync(); Apply(); }
        catch (Exception e) { if (statusText != null) statusText.Text = e.Message; }
        finally { busy = false; }
    }

    async Task Run(Func<Task> action)
    {
        if (busy || preview || current == null) return;
        busy = true;
        foreach (var button in tileButtons.Values) button.IsEnabled = false;
        try { await action(); current = await device.ReadAsync(); Apply(); }
        catch (Exception e)
        {
            DiagnosticLog.Write("Control failed: " + e);
            try { current = await device.ReadAsync(); Apply(); } catch (Exception again) { DiagnosticLog.Write("Re-read after failure also failed: " + again.Message); }
            bool refused = e is DeviceMessageException;
            dialogOpen = true;
            try
            {
                await new ContentDialog
                {
                    XamlRoot = Root.XamlRoot,
                    Title = refused ? L.T("Can't change this setting", "تعذّر تغيير هذا الإعداد") : L.T("notconfirmed"),
                    Content = refused ? L.T(((DeviceMessageException)e).English, ((DeviceMessageException)e).Arabic) : (L.Ar ? "لم يتأكد تغيير الإعداد. أعد المحاولة، وإذا استمرت المشكلة افتح سجل التشخيص من الإعدادات وأرسله للدعم." : "The setting change could not be confirmed. Try again. If it continues, open the diagnostic log in Settings and send it to support."),
                    CloseButtonText = "OK"
                }.ShowAsync();
            }
            catch (Exception dialogError) { DiagnosticLog.Write("Dialog failed: " + dialogError.Message); }
            finally { dialogOpen = false; }
        }
        finally { busy = false; }
    }

    async Task ConfirmTouchpadAsync(bool lockNow)
    {
        if (lockNow)
        {
            dialogOpen = true;
            try
            {
                var dialog = new ContentDialog { XamlRoot = Root.XamlRoot, Title = L.T("dlg.touchpad.title"), Content = L.T("dlg.touchpad.body"), PrimaryButtonText = L.T("dlg.lock"), CloseButtonText = L.T("dlg.cancel"), DefaultButton = ContentDialogButton.Close };
                if (await dialog.ShowAsync() != ContentDialogResult.Primary) { await Refresh(); return; }
            }
            finally { dialogOpen = false; }
        }
        await Run(() => device.SetTouchpadAsync(lockNow));
    }

    async void OnTile(string id)
    {
        // Prevent ToggleButton from prematurely showing a toggled state before hardware confirms.
        Apply();
        try { await OnTileAsync(id); } catch (Exception ex) { DiagnosticLog.Write("Tile " + id + " failed: " + ex); }
    }

    async Task OnTileAsync(string id)
    {
        DiagnosticLog.Write($"Tile clicked: {id}, busy={busy}, stateLoaded={current != null}");
        if (busy || current == null) { Apply(); return; }
        var c = current;
        switch (id)
        {
            case "thermal": await Run(() => device.CycleThermalAsync()); break;
            case "fn": await Run(() => device.SetFnAsync(!(c?.FnLocked ?? false))); break;
            case "usb": await Run(() => device.SetUsbAsync(c?.UsbMode != 2)); break;
            case "refresh":
                var rates = c?.AvailableHz?.OrderBy(x => x).ToArray();
                if (rates is { Length: >= 2 }) await Run(() => device.SetRefreshAsync(c?.RefreshHz == rates[^1] ? rates[0] : rates[^1]));
                break;
            case "mic": await Run(() => device.SetMicrophoneAsync(!(c?.Muted ?? false))); break;
            case "conserve": await Run(() => device.SetModeAsync(c?.Mode == ChargeMode.Conservation ? ChargeMode.Normal : ChargeMode.Conservation)); break;
            case "rapid": await Run(() => device.SetModeAsync(c?.Mode == ChargeMode.Rapid ? ChargeMode.Normal : ChargeMode.Rapid)); break;
            case "touchpad": await ConfirmTouchpadAsync(c?.TouchpadLocked == false); break;
        }
    }

    FrameworkElement MakeTile(TileDef tile)
    {
        ButtonBase button;
        if (tile.Id == "thermal")
        {
            button = new Button { Width = 56, Height = 56, CornerRadius = new CornerRadius(28), HorizontalAlignment = HorizontalAlignment.Center, IsEnabled = false, Padding = new Thickness(0) };
        }
        else
        {
            var toggle = new ToggleButton { Width = 56, Height = 56, CornerRadius = new CornerRadius(28), HorizontalAlignment = HorizontalAlignment.Center, IsEnabled = false, Padding = new Thickness(0) };
            var accent = ParseAccent(settings.AccentColor) ?? Windows.UI.Color.FromArgb(255, 156, 218, 155);
            // Preserve the existing default state's tint steps, translated to the current accent.
            Windows.UI.Color StateTint(int r, int g, int b) => Windows.UI.Color.FromArgb(255,
                (byte)Math.Clamp(accent.R + r, 0, 255), (byte)Math.Clamp(accent.G + g, 0, 255), (byte)Math.Clamp(accent.B + b, 0, 255));
            toggle.Resources["ToggleButtonBackgroundChecked"] = new SolidColorBrush(accent);
            toggle.Resources["ToggleButtonBackgroundCheckedPointerOver"] = new SolidColorBrush(StateTint(-16, -13, -16));
            toggle.Resources["ToggleButtonBackgroundCheckedPressed"] = new SolidColorBrush(StateTint(-33, -28, -32));
            toggle.Resources["ToggleButtonForegroundChecked"] = DarkGreenInkBrush;
            toggle.Resources["ToggleButtonForegroundCheckedPointerOver"] = DarkGreenInkBrush;
            toggle.Resources["ToggleButtonForegroundCheckedPressed"] = DarkGreenInkBrush;
            button = toggle;
        }

        if (tile.Id == "fn") button.Content = MakeFnIcon();
        else if (tile.Id == "touchpad") button.Content = TouchpadIcon(false, Primary);
        else if (tile.Id == "thermal") button.Content = ThermalIcon(current?.Thermal);
        else button.Content = Glyph(tile.Glyph, 24);
        button.Click += (_, _) => OnTile(tile.Id);
        tileButtons[tile.Id] = button;
        var label = Text(tile.Id == "thermal" ? ThermalLabel(current?.Thermal) : L.T(tile.LabelKey), 10.5);
        label.TextAlignment = TextAlignment.Center; label.HorizontalAlignment = HorizontalAlignment.Center; label.MaxLines = 2;
        var panel = new StackPanel { Width = 86, Spacing = 8 };
        panel.Children.Add(button); panel.Children.Add(label);
        return panel;
    }

    const string MicOffPathData = "M3.28034 2.21968C2.98745 1.92678 2.51257 1.92677 2.21968 2.21966C1.92678 2.51255 1.92677 2.98743 2.21966 3.28032L8 9.06078V12C8 14.2091 9.79086 16 12 16C12.8335 16 13.6074 15.7451 14.2481 15.309L15.394 16.4549C14.5176 17.1112 13.4292 17.5 12.25 17.5H11.75L11.5336 17.4956C8.73445 17.3821 6.5 15.077 6.5 12.25V11.75L6.49315 11.6482C6.44349 11.2822 6.1297 11 5.75 11C5.33579 11 5 11.3358 5 11.75V12.25L5.00406 12.4863C5.12283 15.938 7.83323 18.7316 11.25 18.9818L11.25 21.25L11.2568 21.3518C11.3065 21.7178 11.6203 22 12 22C12.4142 22 12.75 21.6642 12.75 21.25L12.751 18.9817C14.15 18.8791 15.4305 18.35 16.4631 17.5241L20.7194 21.7805C21.0123 22.0734 21.4872 22.0734 21.7801 21.7805C22.073 21.4876 22.073 21.0127 21.7801 20.7198L3.28034 2.21968ZM13.1562 14.2171C12.8105 14.3978 12.4172 14.5 12 14.5C10.6193 14.5 9.5 13.3807 9.5 12V10.5608L13.1562 14.2171ZM14.5 6V11.3182L15.9301 12.7483C15.976 12.5059 16 12.2558 16 12V6C16 3.79086 14.2091 2 12 2C10.1521 2 8.59692 3.25302 8.13768 4.95575L9.5 6.3181V6C9.5 4.61929 10.6193 3.5 12 3.5C13.3807 3.5 14.5 4.61929 14.5 6ZM17.1962 14.0144L18.3421 15.1604C18.7638 14.2791 19 13.2921 19 12.25V11.75L18.9932 11.6482C18.9435 11.2822 18.6297 11 18.25 11C17.8358 11 17.5 11.3358 17.5 11.75V12.25L17.4956 12.4664C17.4737 13.0075 17.3698 13.5276 17.1962 14.0144Z";

    // Clean, crisp vector geometries for thermal modes (replaces 15 KB pixel-traced paths).
    const string ThermalQuietData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M12,3.6 A8.4,8.4 0 1,1 12,20.4 A8.4,8.4 0 1,1 12,3.6 Z M16.5,7.5 C12.5,7.5 9.2,9.8 8.3,13.4 L7,14.7 L8.1,15.8 L9.4,14.5 C13,13.6 15.3,10.3 16.5,7.5 Z";
    const string ThermalBalancedData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M12,3.6 A8.4,8.4 0 1,1 12,20.4 A8.4,8.4 0 1,1 12,3.6 Z M12,6.2 A5.8,5.8 0 0,0 6.2,12 H7.8 A4.2,4.2 0 0,1 16.2,12 H17.8 A5.8,5.8 0 0,0 12,6.2 Z M12,10.5 A1.5,1.5 0 1,0 12,13.5 A1.5,1.5 0 1,0 12,10.5 Z M11.3,11.5 L12,7.2 L12.7,11.5 Z";
    const string ThermalPerformanceData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M12,3.6 A8.4,8.4 0 1,1 12,20.4 A8.4,8.4 0 1,1 12,3.6 Z M12,6.2 A5.8,5.8 0 0,0 6.2,12 H7.8 A4.2,4.2 0 0,1 16.2,12 H17.8 A5.8,5.8 0 0,0 12,6.2 Z M12,10.5 A1.5,1.5 0 1,0 12,13.5 A1.5,1.5 0 1,0 12,10.5 Z M12.2,11.2 L16.2,8.2 L13.1,12.2 Z";
    const string ThermalCustomData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M12,3.6 A8.4,8.4 0 1,1 12,20.4 A8.4,8.4 0 1,1 12,3.6 Z M7.5,8.5 H16.5 V10 H7.5 Z M7.5,11.25 H16.5 V12.75 H7.5 Z M7.5,14 H16.5 V15.5 H7.5 Z";

    static readonly SolidColorBrush QuietBrush = new(Windows.UI.Color.FromArgb(255, 53, 123, 242));
    static readonly SolidColorBrush PerformanceBrush = new(Windows.UI.Color.FromArgb(255, 212, 51, 51));
    static readonly SolidColorBrush CustomBrush = new(Windows.UI.Color.FromArgb(255, 156, 77, 204));

    static UIElement VectorPath(string data, double size, Brush fill)
    {
        var icon = (Microsoft.UI.Xaml.Shapes.Path)XamlReader.Load($"<Path xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='{size}' Height='{size}' Stretch='Uniform' Data='{data}' />");
        icon.Fill = fill;
        return icon;
    }

    UIElement MicOffIcon(Brush ink) => VectorPath(MicOffPathData, 24, ink);

    UIElement TouchpadIcon(bool off, Brush ink)
    {
        var grid = new Grid { Width = 26, Height = 26, FlowDirection = FlowDirection.LeftToRight };
        var icon = Glyph("\uEFA5", 24); icon.Foreground = ink; grid.Children.Add(icon);
        if (off) grid.Children.Add(new Microsoft.UI.Xaml.Shapes.Line { X1 = 3, Y1 = 3, X2 = 23, Y2 = 23, Stroke = ink, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        return grid;
    }

    string ThermalLabel(ThermalMode? mode) => mode switch
    {
        ThermalMode.Quiet => L.Ar ? "هادئ" : "Quiet",
        ThermalMode.Balanced => L.Ar ? "متوازن" : "Balanced",
        ThermalMode.Performance => L.Ar ? "أداء" : "Performance",
        ThermalMode.Custom => L.Ar ? "مخصص" : "Custom",
        _ => L.Ar ? "غير متاح" : "Unavailable"
    };

    UIElement ThermalIcon(ThermalMode? mode)
    {
        Brush ink = mode switch
        {
            ThermalMode.Quiet => QuietBrush,
            ThermalMode.Performance => PerformanceBrush,
            ThermalMode.Custom => CustomBrush,
            _ => Primary
        };
        string data = mode switch
        {
            ThermalMode.Quiet => ThermalQuietData,
            ThermalMode.Balanced => ThermalBalancedData,
            ThermalMode.Performance => ThermalPerformanceData,
            ThermalMode.Custom => ThermalCustomData,
            _ => "M4,4 L20,20 M20,4 L4,20"
        };
        if (!mode.HasValue)
        {
            var cross = (Microsoft.UI.Xaml.Shapes.Path)XamlReader.Load($"<Path xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='24' Height='24' Stretch='Uniform' StrokeThickness='2' Data='{data}' />");
            cross.Stroke = ink;
            return cross;
        }
        return VectorPath(data, 26, ink);
    }

    Microsoft.UI.Xaml.Shapes.Path? fnShackle;
    UIElement MakeFnIcon()
    {
        var grid = new Grid { Width = 34, Height = 36, IsHitTestVisible = false, FlowDirection = FlowDirection.LeftToRight };
        fnShackle = new Microsoft.UI.Xaml.Shapes.Path { StrokeThickness = 2, Stroke = Primary, Data = LockShackle(false) };
        grid.Children.Add(fnShackle);
        grid.Children.Add(new Border { Width = 25, Height = 21, BorderThickness = new Thickness(2), BorderBrush = Primary, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom });
        grid.Children.Add(new TextBlock { Text = "Fn", FontFamily = new FontFamily("Segoe UI"), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Primary, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 3), TextWrapping = TextWrapping.NoWrap });
        return grid;
    }

    static PathGeometry LockShackle(bool locked)
    {
        var figure = new PathFigure { StartPoint = new Windows.Foundation.Point(9, 16), IsClosed = false };
        figure.Segments.Add(new LineSegment { Point = new Windows.Foundation.Point(9, 10) });
        figure.Segments.Add(new BezierSegment { Point1 = new Windows.Foundation.Point(9, 1), Point2 = new Windows.Foundation.Point(25, 1), Point3 = new Windows.Foundation.Point(25, 10) });
        if (locked) figure.Segments.Add(new LineSegment { Point = new Windows.Foundation.Point(25, 16) });
        var geometry = new PathGeometry(); geometry.Figures.Add(figure); return geometry;
    }
}
