using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using FluentLegionToolbar.Hardware;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
namespace FluentLegionToolbar;

public sealed partial class MainWindow : Window
{
    readonly LegionDevice device = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(30) };
    readonly TrayIcon tray;
    readonly AppSettings settings;
    readonly string[] args = Environment.GetCommandLineArgs();
    readonly bool preview;
    readonly IntPtr hwnd;
    Grid canvas = null!;
    readonly Grid titleBar = new() { MinHeight = 36 };
    readonly ContentControl body = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    readonly Dictionary<string, ButtonBase> tileButtons = new();
    DeviceState? current;
    DeviceDashboardWindow? dashboard;
    TrayMenuWindow? contextMenu;
    ContentDialog? activeDialog;
    BatteryDetails? batteryDetails;
    WarrantyResult? warranty;
    string? warrantyError;
    bool warrantyLoading;
    bool busy, dialogOpen, exiting, checkingUpdates;
    readonly List<Button> updateButtons = new();
    readonly List<Button> installButtons = new();
    readonly List<TextBlock> updateResults = new();
    readonly List<HyperlinkButton> updateLinks = new();
    string manualUpdateState = "idle";
    string? manualUpdateUrl, manualUpdateVersion;
    UpdateAsset? manualUpdateAsset;
    UpdateToast? updateToast;
    readonly CancellationTokenSource updateLifetime = new();
    EventWaitHandle? showSignal, exitSignal;
    int pendingEventRefresh, pendingResumeRefresh;
    bool flyoutVisible, showingFlyout, reorderMode, reordering;
    ListView? reorderList;
    int reorderPresses, reorderMoves, reorderReleases;
    string reorderTrace = "";
    int animationGeneration;
    string view = "main";
    string? renderedSignature;
    DateTime lastHidden = DateTime.MinValue;
    TextBlock? percentText, chargeText, statusText, percentTextDark;
    FontIcon? plugIconDark;
    StackPanel? batteryCentre, batteryCentreDark;
    FontIcon? plugIcon;
    Border? batteryFill; Grid? batteryFillHost;
    Windows.UI.Color batteryColor = Windows.UI.Color.FromArgb(255, 156, 218, 155);

    // Cached theme brushes (avoid allocating new SolidColorBrush on every property access)
    static readonly SolidColorBrush TransparentBrush = new(Colors.Transparent);
    static readonly SolidColorBrush WhiteBrush = new(Colors.White);
    static readonly SolidColorBrush DarkGreenInkBrush = new(Windows.UI.Color.FromArgb(255, 20, 55, 27));
    static readonly SolidColorBrush DarkPrimaryBrush = new(Windows.UI.Color.FromArgb(255, 255, 255, 255));
    static readonly SolidColorBrush LightPrimaryBrush = new(Windows.UI.Color.FromArgb(0xE4, 0, 0, 0));
    static readonly SolidColorBrush DarkSecondaryBrush = new(Windows.UI.Color.FromArgb(0xC5, 255, 255, 255));
    static readonly SolidColorBrush LightSecondaryBrush = new(Windows.UI.Color.FromArgb(0x9E, 0, 0, 0));
    static readonly SolidColorBrush DarkCardBgBrush = new(Windows.UI.Color.FromArgb(0x0D, 255, 255, 255));
    static readonly SolidColorBrush LightCardBgBrush = new(Windows.UI.Color.FromArgb(0xB3, 255, 255, 255));
    static readonly SolidColorBrush DarkCardStrokeBrush = new(Windows.UI.Color.FromArgb(0x29, 255, 255, 255));
    static readonly SolidColorBrush LightCardStrokeBrush = new(Windows.UI.Color.FromArgb(0x0F, 0, 0, 0));

    public MainWindow(bool startHidden)
    {
        InitializeComponent();
        preview = args.Contains("--capture");
        if (preview) Hardware.DeviceInfo.Override = "Legion 5 15ITH6H";
        settings = preview ? new AppSettings { Language = args.Contains("--arabic") ? "ar" : "en", Theme = args.Contains("--dark") ? "dark" : "light" } : AppSettings.Load();
        L.Set(settings.Language);
        Title = "Fluent Vantage Toolbar";
        SystemBackdrop = new MicaBackdrop();
        ExtendsContentIntoTitleBar = true;
        hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        SetCloaked(true); // Compose while invisible; SW_SHOW exposes an unpainted XAML surface.
        uint disableTransitions = 1; DwmSetWindowAttribute(hwnd, 3, ref disableTransitions, 4);
        try { AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "app.ico")); } catch { }
        if (AppWindow.Presenter is OverlappedPresenter presenter) { presenter.SetBorderAndTitleBar(false, false); presenter.IsResizable = false; presenter.IsMaximizable = false; presenter.IsMinimizable = false; presenter.IsAlwaysOnTop = true; }
        // Presenter flag setters may restore WS_BORDER after SetBorderAndTitleBar.
        var windowStyle = GetWindowLongPtr(hwnd, -16).ToInt64() & ~0x00C40000L;
        SetWindowLongPtr(hwnd, -16, new IntPtr(windowStyle));
        SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0037);
        uint noBorder = 0xFFFFFFFE; DwmSetWindowAttribute(hwnd, 34, ref noBorder, 4);
        uint roundCorners = 2; DwmSetWindowAttribute(hwnd, 33, ref roundCorners, 4); // DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND
        HideFromTaskbar();
        double scale = GetDpiForWindow(hwnd) / 96d;
        AppWindow.ResizeClient(new SizeInt32((int)(520 * scale), (int)(520 * scale)));

        ElementCompositionPreview.SetIsTranslationEnabled(Root, true);
        ElementCompositionPreview.SetIsTranslationEnabled(body, true);

        Root.Padding = new Thickness(24, 15, 24, 24);
        canvas = new Grid { Height = 492, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Top };
        canvas.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        canvas.RowDefinitions.Add(new RowDefinition());
        canvas.Children.Add(titleBar); Grid.SetRow(body, 1); canvas.Children.Add(body);
        Root.Children.Add(canvas);
        // Paint the entire borderless client, including pixels allocated by resizing.
        Root.Background = TransparentBrush;
        Root.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Escape && !preview && !dialogOpen)
            {
                e.Handled = true;
                if (view != "main") Navigate("main");
                else HideFlyout();
            }
        };
        ApplyTheme();

        tray = new TrayIcon(hwnd, TrayIconPath(), TrayItems(), () => ShowFlyout(null, true), OnTrayMenu, OpenTrayContext);
        tray.IsDark = () => Dark;
        tray.OnSystemThemeChanged = () => DispatcherQueue.TryEnqueue(() => { if (!exiting) tray.SetIcon(TrayIconPath()); });
        tray.OnPowerStatusChanged = RequestEventRefresh;
        tray.OnDisplayChanged = RequestEventRefresh;
        tray.OnSystemResumed = RequestResumeRefresh;
        tray.OnDpiChanged = () => DispatcherQueue.TryEnqueue(() =>
        {
            if (exiting) return;
            tray.SetIcon(TrayIconPath());
            if (flyoutVisible) ResizeForContent();
        });
        tray.NativeTip = true; tray.SetTip("Fluent Vantage Toolbar");

        AppWindow.Closing += (_, e) => { if (!exiting && !preview) { e.Cancel = true; HideFlyout(); } };
        Closed += (_, _) =>
        {
            updateLifetime.Cancel();
            CloseActiveDialog();
            try { updateToast?.Close(); } catch { }
            contextMenu?.Close();
            timer.Stop();
            tray.Dispose();
            device.Dispose();
            try { showSignal?.Dispose(); } catch { }
            try { exitSignal?.Dispose(); } catch { }
            UnregisterAppNotifications();
        };
        Activated += (_, e) => { if (e.WindowActivationState == WindowActivationState.Deactivated && !preview && !dialogOpen && !pageNavigating && !showingFlyout && !reordering) HideFlyout(); };
        Root.ActualThemeChanged += (_, _) =>
        {
            SyncDwmTheme();
            if (!preview) Render();
        };
        timer.Tick += async (_, _) => { if (flyoutVisible && view == "main") await Refresh(); };
        Root.SizeChanged += (_, _) => DiagnosticLog.Write($"Layout dpi={GetDpiForWindow(hwnd)} outer={AppWindow.Size.Width}x{AppWindow.Size.Height} client={AppWindow.ClientSize.Width}x{AppWindow.ClientSize.Height} root={Root.ActualWidth}x{Root.ActualHeight} canvas={canvas.ActualWidth}x{canvas.ActualHeight}");
        Root.Loaded += async (_, _) => { if (preview) { await Capture(); } };

        Render();
        if (!preview)
        {
            device.StateChanged += RequestEventRefresh;
            device.StartMonitoring();
            _ = EnsureTrayReadyAsync(updateLifetime.Token);
            _ = AutomaticUpdatesAsync(updateLifetime.Token);
            _ = Refresh();
            ListenForShowRequests();
            ListenForExitRequests();
            AppWindow.Show(false);
        }
    }

    void SyncTimer()
    {
        if (preview || exiting) { timer.Stop(); return; }
        if (flyoutVisible && view == "main") { if (!timer.IsEnabled) timer.Start(); }
        else { if (timer.IsEnabled) timer.Stop(); }
    }

    void SyncDwmTheme()
    {
        try
        {
            uint dark = Dark ? 1u : 0u;
            DwmSetWindowAttribute(hwnd, 20, ref dark, 4); // DWMWA_USE_IMMERSIVE_DARK_MODE
        }
        catch { }
    }

    async Task<ContentDialogResult> ShowDialogSafeAsync(ContentDialog dialog)
    {
        if (exiting || activeDialog != null || Root.XamlRoot == null) return ContentDialogResult.None;
        dialog.XamlRoot = Root.XamlRoot;
        dialogOpen = true;
        activeDialog = dialog;
        try { return await dialog.ShowAsync(); }
        catch (Exception ex) { DiagnosticLog.Write("Dialog failed: " + ex.Message); return ContentDialogResult.None; }
        finally { if (ReferenceEquals(activeDialog, dialog)) activeDialog = null; dialogOpen = false; }
    }

    void CloseActiveDialog()
    {
        var d = activeDialog;
        if (d == null) return;
        activeDialog = null;
        dialogOpen = false;
        try { d.Hide(); } catch { }
    }

    async Task EnsureTrayReadyAsync(CancellationToken token)
    {
        try
        {
            for (int i = 0; i < 10 && !tray.IsAdded && !token.IsCancellationRequested; i++)
            {
                await Task.Delay(1000, token);
                DispatcherQueue.TryEnqueue(() => { if (!exiting) tray.EnsureAdded(); });
            }
        }
        catch (OperationCanceledException) { }
    }

    void RequestEventRefresh()
    {
        if (preview || exiting) return;
        if (Interlocked.Exchange(ref pendingEventRefresh, 1) == 1) return;
        DispatcherQueue.TryEnqueue(async () =>
        {
            try
            {
                await Task.Delay(120);
                Interlocked.Exchange(ref pendingEventRefresh, 0);
                if (!exiting && flyoutVisible && view == "main") await Refresh();
            }
            catch { Interlocked.Exchange(ref pendingEventRefresh, 0); }
        });
    }

    void RequestResumeRefresh()
    {
        if (preview || exiting) return;
        if (Interlocked.Exchange(ref pendingResumeRefresh, 1) == 1) return;
        DispatcherQueue.TryEnqueue(async () =>
        {
            try
            {
                // Allow EnergyDrv and WMI providers a brief moment to settle after Modern Standby / Sleep resume.
                await Task.Delay(1500);
                Interlocked.Exchange(ref pendingResumeRefresh, 0);
                if (!exiting) await Refresh();
            }
            catch { Interlocked.Exchange(ref pendingResumeRefresh, 0); }
        });
    }

    string CurrentRenderSignature() =>
        $"{view}|{settings.Language}|{settings.Theme}|{settings.AccentColor}|{string.Join(",", settings.TileOrder)}|{string.Join(",", settings.HiddenTiles)}|{settings.ShowWarranty}|{settings.ShowBatteryDetails}|{Dark}|{Hardware.DeviceInfo.Name}";

    // ---- window behaviour ----
    void HideFromTaskbar()
    {
        try
        {
            AppWindow.IsShownInSwitchers = false;
            long style = GetWindowLongPtr(hwnd, -20).ToInt64();
            style = (style | 0x80L) & ~0x40000L; // WS_EX_TOOLWINDOW on, WS_EX_APPWINDOW off
            SetWindowLongPtr(hwnd, -20, new IntPtr(style));
        }
        catch { }
    }

    void SetCloaked(bool cloak)
    {
        uint value = cloak ? 1u : 0u;
        Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(hwnd, 13, ref value, 4));
        if (DwmGetWindowAttribute(hwnd, 14, out uint actual, 4) >= 0 && ((actual & 1) != 0) != cloak)
            throw new InvalidOperationException("DWM cloak state differs from requested state");
    }

    void ApplyTheme()
    {
        ApplyAccent();
        Root.Background = TransparentBrush;
        Root.RequestedTheme = settings.Theme switch { "light" => ElementTheme.Light, "dark" => ElementTheme.Dark, _ => ElementTheme.Default };
        Root.FlowDirection = L.Ar ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        SyncDwmTheme();
    }

    static Windows.UI.Color? ParseAccent(string? hex)
    {
        if (hex == null || hex.Length != 7 || hex[0] != '#') return null;
        var digits = hex.Substring(1, hex.Length - 1);
        if (!uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb)) return null;
        return Windows.UI.Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }

    void ApplyAccent()
    {
        var resources = Application.Current.Resources;
        string[] names = { "SystemAccentColor", "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3", "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3" };
        var color = ParseAccent(settings.AccentColor);
        foreach (string name in names) { if (color.HasValue) resources[name] = color.Value; else resources.Remove(name); }
        string[] brushes = { "SystemControlHighlightAccentBrush", "AccentFillColorDefaultBrush", "AccentFillColorSecondaryBrush", "AccentFillColorTertiaryBrush", "HyperlinkForeground", "ToggleSwitchFillOn" };
        var brush = color.HasValue ? new SolidColorBrush(color.Value) : null;
        foreach (string name in brushes) { if (brush != null) resources[name] = brush; else resources.Remove(name); }
    }

    // Only web links and the app's own diagnostic log are handed to the shell; anything else is ignored.
    static void OpenUrl(string url)
    {
        try
        {
            bool web = Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
            bool log = string.Equals(url, DiagnosticLog.Path, StringComparison.OrdinalIgnoreCase) && File.Exists(url);
            if (web || log) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch { }
    }

    // ---- colours (cached brushes) ----
    bool Dark => Root.ActualTheme == ElementTheme.Dark;
    static SolidColorBrush Rgb(byte r, byte g, byte b, byte a = 255) => new(Windows.UI.Color.FromArgb(a, r, g, b));
    Brush SecondaryText => Dark ? DarkSecondaryBrush : LightSecondaryBrush;
    Brush CardBackground => Dark ? DarkCardBgBrush : LightCardBgBrush;
    Brush CardStroke => Dark ? DarkCardStrokeBrush : LightCardStrokeBrush;
    Brush Primary => Dark ? DarkPrimaryBrush : LightPrimaryBrush;

    // ---- view building ----
    static readonly FontFamily FluentIconsFont = new("Segoe Fluent Icons");
    static FontIcon Glyph(string glyph, double size) => new() { Glyph = glyph, FontSize = size, FontFamily = FluentIconsFont };

    TextBlock Text(string text, double size = 14, bool bold = false, Brush? brush = null) =>
        new() { Text = text, FontSize = size, FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal, Foreground = brush ?? Primary, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };

    Border Card(UIElement child, Thickness padding) =>
        new() { Child = child, Padding = padding, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), BorderBrush = CardStroke, Background = CardBackground };

    Button IconButton(string glyph, string tip, Action click)
    {
        var icon = Glyph(glyph, 18); icon.MirroredWhenRightToLeft = glyph == "\uE72B";
        var button = new Button { Content = icon, Width = 36, Height = 36, Padding = new Thickness(0), Background = TransparentBrush, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(8), VerticalAlignment = VerticalAlignment.Center, UseSystemFocusVisuals = true };
        ToolTipService.SetToolTip(button, tip);
        button.Click += (_, _) => click();
        return button;
    }

    bool pageNavigating;
    static readonly Windows.UI.ViewManagement.UISettings UiSettings = new();
    bool MotionEnabled => preview ? args.Contains("--interactive") : UiSettings.AnimationsEnabled;

    void Render()
    {
        canvas.Margin = new Thickness(0);
        L.Set(settings.Language);
        ApplyTheme();
        if (tray != null) tray.SetItems(TrayItems());
        titleBar.Children.Clear(); titleBar.ColumnDefinitions.Clear();
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        string titleText = view switch { "settings" => L.T("settings.title"), "about" => L.T("about.title"), "battery" => L.T("bat.title"), "warranty" => L.T("war.title"), "device" => L.Ar ? "عن جهازك" : "About your device", _ => L.T("title") };
        if (view != "main")
        {
            var back = IconButton("\uE72B", L.T("back"), () => Navigate("main"));
            titleBar.Children.Add(back);
        }
        var title = Text(titleText, 20, true);
        title.Margin = new Thickness(view == "main" ? 0 : 4, 0, 0, 0);
        Grid.SetColumn(title, 1); titleBar.Children.Add(title);
        if (view == "main")
        {
            var gear = IconButton("\uE713", L.T("settings.gear"), () => Navigate("settings"));
            Grid.SetColumn(gear, 2); titleBar.Children.Add(gear);
        }
        var close = IconButton("\uE8BB", L.Ar ? "إغلاق النافذة" : "Close window", HideFlyout);
        Grid.SetColumn(close, 3); titleBar.Children.Add(close);
        titleBar.Margin = new Thickness(0);

        // Detach cached icons before discarding old tile buttons so WinUI 3 never hits duplicate-parent errors.
        foreach (var oldButton in tileButtons.Values) oldButton.Content = null;
        tileButtons.Clear(); updateButtons.Clear(); installButtons.Clear(); updateResults.Clear(); updateLinks.Clear();
        body.Content = view switch { "settings" => BuildSettings(), "about" => BuildAbout(), "battery" => BuildBattery(), "warranty" => BuildWarranty(), "device" => dashboard ??= new DeviceDashboardWindow(settings.Theme, current, preview), _ => BuildMain() };
        renderedSignature = CurrentRenderSignature();
        if (view == "main") Apply();
        SyncTimer();
        ResizeForContent();
    }

    Task geometryReady = Task.CompletedTask;
    readonly SemaphoreSlim geometryLock = new(1, 1);
    int geometryGeneration;
    int nativeResizeCount;
    double frameWidthPixels = double.NaN, frameHeightPixels = double.NaN;

    UIElement HeaderRow(string header, string? linkText, Action? click)
    {
        var grid = new Grid();
        grid.Children.Add(Text(header, 14, true));
        if (linkText != null && click != null)
        {
            var link = new HyperlinkButton { Content = linkText, HorizontalAlignment = HorizontalAlignment.Right };
            link.Click += (_, _) => click();
            grid.Children.Add(link);
        }
        return grid;
    }

    void Apply()
    {
        if (view != "main" || percentText == null) return;
        var value = current;
        if (value == null) { if (statusText != null) statusText.Text = preview ? L.T("preview") : ""; UpdateBatteryFill(); return; }
        percentText.Text = value.Percent.HasValue ? $"{value.Percent}%" : "--%";
        plugIcon!.Visibility = value.Plugged ? Visibility.Visible : Visibility.Collapsed;
        chargeText!.Text = value.Charging ? L.T("charging") : value.Plugged ? L.T("plugged") : L.T("onbattery");
        UpdateBatteryFill();
        var checkedInk = ParseAccent(settings.AccentColor).HasValue && string.Equals(settings.AccentColor, "#9CDA9B", StringComparison.OrdinalIgnoreCase) ? DarkGreenInkBrush : WhiteBrush;

        void Set(string id, bool? state, bool supported, string? tip)
        {
            if (!tileButtons.TryGetValue(id, out var button)) return;
            button.IsEnabled = supported && !preview;
            if (button is ToggleButton toggle) toggle.IsChecked = state ?? false;
            if (button.Content is FontIcon glyph) glyph.Foreground = state == true ? checkedInk : Primary;
            if (id == "fn" && button.Content is Grid lockGrid)
            {
                Brush ink = state == true ? checkedInk : Primary;
                foreach (var child in lockGrid.Children)
                {
                    if (child is Microsoft.UI.Xaml.Shapes.Path path) path.Stroke = ink;
                    if (child is Border outline) outline.BorderBrush = ink;
                    if (child is TextBlock fnLabel) fnLabel.Foreground = ink;
                }
            }
            if (tip != null) ToolTipService.SetToolTip(button, tip);
        }

        Set("thermal", false, value.Thermal.HasValue, L.Ar ? "اضغط للتبديل بين المتوازن والأداء والهادئ" : "Click to cycle Balanced, Performance, Quiet");
        if (tileButtons.TryGetValue("thermal", out var thermalButton))
        {
            AssignButtonContent(thermalButton, ThermalIcon(value.Thermal));
            if (thermalButton.Parent is StackPanel thermalPanel && thermalPanel.Children[1] is TextBlock thermalLabel)
                thermalLabel.Text = ThermalLabel(value.Thermal);
        }
        Set("fn", value.FnLocked, value.FnLocked.HasValue, L.T("tip.fn"));
        if (fnShackle != null) fnShackle.Data = LockShackle(value.FnLocked == true);
        Set("usb", value.UsbMode == 2, value.UsbMode.HasValue, L.T("tip.usb"));
        var panelRates = value.AvailableHz?.OrderBy(x => x).ToArray() ?? [];
        bool exactRates = panelRates.Length >= 2;
        Set("refresh", exactRates && value.RefreshHz == panelRates[^1], exactRates, exactRates ? L.T("tip.refresh.ok") : L.T("tip.refresh.no"));
        Set("mic", value.Muted, value.Muted.HasValue, L.T("tip.mic"));
        Set("conserve", value.Mode == ChargeMode.Conservation, value.Mode.HasValue, L.T("tip.conserve"));
        Set("rapid", value.Mode == ChargeMode.Rapid, value.Mode.HasValue, L.T("tip.rapid"));
        Set("touchpad", value.TouchpadLocked.HasValue ? !value.TouchpadLocked.Value : null, value.TouchpadLocked.HasValue, L.T("tip.touchpad"));
        if (tileButtons.TryGetValue("mic", out var microphone)) AssignButtonContent(microphone, value.Muted == true ? MicOffIcon(checkedInk) : Glyph("\uE720", 24));
        if (tileButtons.TryGetValue("touchpad", out var pad)) pad.Content = TouchpadIcon(value.TouchpadLocked == true, value.TouchpadLocked == false ? checkedInk : Primary);
        if (tileButtons.TryGetValue("refresh", out var refreshButton) && refreshButton.Parent is StackPanel panel && panel.Children.Count > 1 && panel.Children[1] is TextBlock label)
            label.Text = exactRates ? $"{panelRates[0]} / {panelRates[^1]} Hz" : value.RefreshHz.HasValue ? $"{value.RefreshHz} Hz" : "-- Hz";
        if (statusText != null) statusText.Text = preview ? L.T("preview") : value.Problems.Length > 0 ? L.T("status.some") : L.T("status.ok");
    }
}

internal sealed class UpdateToastCaptureScope : IDisposable
{
    public UpdateToast Window { get; }
    public UpdateToastCaptureScope(UpdateToast window) { Window = window; }
    public void Dispose() => Window.Close();
}
