using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
namespace FluentLegionToolbar;

public sealed partial class MainWindow
{
    // Event-handler entry points: an exception here would reach the XAML UnhandledException handler and end the process, so it is logged instead.
    async void HideFlyout()
    {
        try { await HideFlyoutAsync(); } catch (Exception ex) { Hardware.DiagnosticLog.Write("HideFlyout failed: " + ex); }
    }

    async Task HideFlyoutAsync()
    {
        if (!flyoutVisible && !showingFlyout) return;
        CloseActiveDialog();
        int generation = ++animationGeneration; lastHidden = DateTime.UtcNow;
        showingFlyout = false;
        if (flyoutVisible) await AnimateElementAsync(Root, show: false, distance: 42, durationMs: 170);
        if (generation != animationGeneration) return;
        flyoutVisible = false; SyncTimer(); SetCloaked(true);
        ResetCompositionVisual(Root);
    }

    static void ResetCompositionVisual(UIElement element)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.StopAnimation("Translation.Y");
        visual.StopAnimation("Opacity");
        visual.Properties.InsertVector3("Translation", Vector3.Zero);
        visual.Opacity = 1f;
    }

    /// <summary>GPU-accelerated Composition slide + fade animation (replaces UI-thread Storyboard EnableDependentAnimation).</summary>
    Task AnimateElementAsync(UIElement element, bool show, float distance, double durationMs)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.StopAnimation("Translation.Y");
        visual.StopAnimation("Opacity");
        if (!MotionEnabled)
        {
            visual.Properties.InsertVector3("Translation", Vector3.Zero);
            visual.Opacity = 1f;
            return Task.CompletedTask;
        }
        var compositor = visual.Compositor;
        var ease = show
            ? compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1.0f))
            : compositor.CreateCubicBezierEasingFunction(new Vector2(0.7f, 0.0f), new Vector2(1.0f, 0.5f));
        var duration = TimeSpan.FromMilliseconds(durationMs);

        var slide = compositor.CreateScalarKeyFrameAnimation();
        slide.InsertKeyFrame(0f, show ? distance : 0f);
        slide.InsertKeyFrame(1f, show ? 0f : distance, ease);
        slide.Duration = duration;

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, show ? 0f : 1f);
        fade.InsertKeyFrame(1f, show ? 1f : 0f, ease);
        fade.Duration = duration;

        var done = new TaskCompletionSource<bool>();
        var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        batch.Completed += (_, _) => done.TrySetResult(true);
        visual.StartAnimation("Translation.Y", slide);
        visual.StartAnimation("Opacity", fade);
        batch.End();
        return Task.WhenAny(done.Task, Task.Delay((int)durationMs + 150));
    }

    async Task PresentPreparedAsync()
    {
        // Cloaking keeps DWM composition alive, unlike SW_HIDE. Wait for the XAML
        // render and composition commit before exposing the already-painted surface.
        Root.UpdateLayout(); await NextFrameAsync();
        await ElementCompositionPreview.GetElementVisual(Root).Compositor.RequestCommitAsync();
        DwmFlush();
    }

    async void ShowFlyout(string? target, bool toggle)
    {
        if (toggle && (flyoutVisible || showingFlyout || (DateTime.UtcNow - lastHidden).TotalMilliseconds < 350)) { HideFlyout(); return; }
        int generation = ++animationGeneration; showingFlyout = true;
        try
        {
            SetCloaked(true); flyoutVisible = false;
            string desiredView = target ?? "main";
            bool needsRender = preview || view != desiredView || renderedSignature != CurrentRenderSignature();
            view = desiredView;
            if (needsRender)
            {
                Render();
                if (preview) await geometryReady; else await Task.WhenAny(geometryReady, Task.Delay(2500));
            }
            else if (view == "main")
            {
                Apply();
            }
            var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
            int x = area.X + area.Width - AppWindow.Size.Width / 2 - 12, y = area.Y + area.Height + 4;
            if (tray.TryGetAnchor(out int anchorX, out int anchorY)) { x = anchorX; y = anchorY; area = DisplayArea.GetFromPoint(new PointInt32(x, y), DisplayAreaFallback.Nearest).WorkArea; }
            int left = Math.Clamp(x - AppWindow.Size.Width / 2, area.X, Math.Max(area.X, area.X + area.Width - AppWindow.Size.Width));
            int top = Math.Clamp(y - AppWindow.Size.Height - 16, area.Y, Math.Max(area.Y, area.Y + area.Height - AppWindow.Size.Height - 12));
            AppWindow.Move(new PointInt32(left, top)); HideFromTaskbar();
            if (!AppWindow.IsVisible) AppWindow.Show(false);

            var rootVisual = ElementCompositionPreview.GetElementVisual(Root);
            rootVisual.StopAnimation("Translation.Y");
            rootVisual.StopAnimation("Opacity");
            rootVisual.Opacity = MotionEnabled ? 0f : 1f;
            rootVisual.Properties.InsertVector3("Translation", new Vector3(0f, MotionEnabled ? 42f : 0f, 0f));

            await PresentPreparedAsync();
            if (generation != animationGeneration) return;
            SetCloaked(false); flyoutVisible = true; SyncTimer(); Activate(); SetForegroundWindow(hwnd);
            await AnimateElementAsync(Root, show: true, distance: 42, durationMs: 220);
            _ = Refresh();
            if (preview && args.Contains("--interactive"))
            {
                if (SystemBackdrop is not MicaBackdrop || Root.Background is not SolidColorBrush bg || bg.Color.A != 0) throw new InvalidOperationException("Mica obscured");
                if (AppWindow.Position.Y + AppWindow.Size.Height > area.Y + area.Height - 12) throw new InvalidOperationException("Taskbar gap lost");
            }
        }
        catch (Exception ex) when (!preview)
        {
            Hardware.DiagnosticLog.Write("ShowFlyout failed: " + ex);
            try { if (!flyoutVisible) { SetCloaked(false); Activate(); SetForegroundWindow(hwnd); flyoutVisible = true; SyncTimer(); } } catch { }
        }
        finally { if (generation == animationGeneration) showingFlyout = false; }
    }

    void ListenForShowRequests()
    {
        try
        {
            showSignal = Startup.CreateSharedEvent(Startup.ShowEventName);
            var signal = showSignal;
            var queue = DispatcherQueue.GetForCurrentThread();
            new Thread(() => { try { while (!exiting) { signal.WaitOne(); if (!exiting) queue.TryEnqueue(() => ShowFlyout(null, false)); } } catch { } }) { IsBackground = true }.Start();
        }
        catch { }
    }

    (int, string)[] TrayItems() => [(1, L.T("menu.open")), (2, L.T("menu.settings")), (5, UpdateLabel), (3, L.T("menu.about")), (4, L.Ar ? "إغلاق التطبيق" : "Close app")];

    void ExitApp() { ++animationGeneration; exiting = true; CloseActiveDialog(); dashboard = null; contextMenu?.Close(); contextMenu = null; Close(); }

    void ListenForExitRequests()
    {
        try
        {
            exitSignal = Startup.CreateSharedEvent(Startup.ExitEventName);
            var signal = exitSignal;
            var queue = DispatcherQueue.GetForCurrentThread();
            new Thread(() => { try { while (!exiting) { signal.WaitOne(); if (!exiting) queue.TryEnqueue(ExitApp); } } catch { } }) { IsBackground = true }.Start();
        }
        catch { }
    }

    bool OpenTrayContext(int x, int y)
    {
        contextMenu?.Close();
        contextMenu = new TrayMenuWindow(settings.Theme, TrayItems(), OnTrayMenu, x, y);
        contextMenu.Closed += (_, _) => contextMenu = null;
        contextMenu.Activate();
        return true;
    }

    void OnTrayMenu(int id)
    {
        if (id == 5) { ShowFlyout("about", false); _ = CheckForUpdatesAsync(); return; }
        if (id == 4) { ExitApp(); return; }
        ShowFlyout(id switch { 2 => "settings", 3 => "about", _ => "main" }, false);
    }

    public void OpenInitial() => ShowFlyout(null, false);

    /// <summary>Windows taskbar theme ("Windows mode"), independent of the app's own theme setting. The white glyph vanishes on a light taskbar.</summary>
    internal static bool TaskbarIsLight()
    {
        try { return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0) is int v && v == 1; }
        catch { return false; }
    }
    internal static string TrayIconPath() => Path.Combine(AppContext.BaseDirectory, TaskbarIsLight() ? "tray-dark.ico" : "tray-white.ico");
}
