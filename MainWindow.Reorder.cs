using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
namespace FluentLegionToolbar;

public sealed partial class MainWindow
{
    async Task VerifyPointerReorderAsync(string dir)
    {
        reorderMode = true; await NavigateAsync("settings"); Render(); await geometryReady;
        if (body.Content is ScrollViewer scroll && reorderList is { } list)
        {
            Activate(); SetForegroundWindow(hwnd); Root.UpdateLayout(); await Task.Delay(150);
            double offset = list.TransformToVisual((UIElement)scroll.Content).TransformPoint(new Windows.Foundation.Point()).Y;
            scroll.ChangeView(null, Math.Max(0, offset - 80), null, true); await Task.Delay(200);
            for (int pass = 0; pass < 2; pass++)
            {
                var from = (FrameworkElement)list.Items[pass == 0 ? 0 : 2];
                var to = (FrameworkElement)list.Items[pass == 0 ? 2 : 0];
                string id = (string)from.Tag;
                var h = (FrameworkElement)((Grid)from).Children[0];
                var start = h.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point(h.ActualWidth / 2, h.ActualHeight / 2));
                var end = to.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point(h.ActualWidth / 2, to.ActualHeight / 2 + (pass == 0 ? 16 : -16)));
                if (!GetWindowRect(hwnd, out var rect)) throw new InvalidOperationException("Drag bounds unavailable");
                double scale = GetDpiForWindow(hwnd) / 96d;
                var origin = new NativePoint(); ClientToScreen(hwnd, ref origin); rect.Left = origin.X; rect.Top = origin.Y;
                if (Root.FlowDirection == FlowDirection.RightToLeft) { start.X = Root.ActualWidth - start.X; end.X = Root.ActualWidth - end.X; }
                SetCursorPos(rect.Left + (int)(start.X * scale), rect.Top + (int)(start.Y * scale)); mouse_event(2, 0, 0, 0, UIntPtr.Zero); await Task.Delay(150);
                for (int step = 1; step <= 14; step++)
                {
                    mouse_event(0x8001, (uint)((rect.Left + (start.X + (end.X - start.X) * step / 14) * scale) * 65535 / (GetSystemMetrics(0) - 1)), (uint)((rect.Top + (start.Y + (end.Y - start.Y) * step / 14) * scale) * 65535 / (GetSystemMetrics(1) - 1)), 0, UIntPtr.Zero);
                    await Task.Delay(30);
                }
                mouse_event(4, 0, 0, 0, UIntPtr.Zero); await Task.Delay(250);
                await SaveImage(Path.Combine(dir, $"reorder-attempt-{pass}.png"));
                File.AppendAllText(Path.Combine(dir, "reorder-input.txt"), $"pass={pass}; start={start}; end={end}; rect={rect.Left},{rect.Top}; pressed={reorderPresses}; moved={reorderMoves}; released={reorderReleases}; order={string.Join(",", settings.TileOrder)}; trace={reorderTrace}\n");
                if (settings.TileOrder.Count != Tiles.Length || settings.TileOrder[pass == 0 ? 2 : 0] != id) { Close(); throw new InvalidOperationException("Actual pointer reorder did not move expected row"); }
                await SaveImage(Path.Combine(dir, $"reorder-pointer-{pass}.png"));
            }
            string saved = System.Text.Json.JsonSerializer.Serialize(settings); var loaded = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(saved)!;
            if (!loaded.TileOrder.SequenceEqual(settings.TileOrder)) throw new InvalidOperationException("Order serialization failed");
            File.WriteAllText(Path.Combine(dir, "reorder-pointer.txt"), $"PASS actual mouse press/move/release twice; administrator={Startup.IsAdmin()}; order={string.Join(",", settings.TileOrder)}; serialization roundtrip passed\n");
        }
        else throw new InvalidOperationException("Reorder rows missing");
        reorderMode = false; await NavigateAsync("main");
    }
}
