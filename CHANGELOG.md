## 2.1.0

### Changes
- Restored the original Lenovo Vantage thermal mode icons (`Quiet`, `Balanced`, `Performance`) verbatim without redrawing, now parsed once and cached in memory for zero runtime overhead.
- Deep Lenovo hardware event integration via native WMI watchers (`LENOVO_GAMEZONE_SMART_FAN_MODE_EVENT` and `LENOVO_UTILITY_EVENT`) so physical hotkeys (`Fn+Q`, `Fn+F10`, `Fn+Esc`, `Fn+R`) update the toolbar immediately.
- Added external `Fn+Esc` toggle tracking while preserving the initial UI state, expanded `FnInverted` coverage for newer `83xx` Legion/LOQ generations, added BIOS stepping fallback via Balanced for thermal transitions, and serialized `ReadAsync` against hardware writes to prevent WMI collisions.
- Zero-idle background footprint: the refresh timer now runs only while the flyout is open on the main screen, and reopening the flyout skips redundant visual-tree rebuilds when nothing has changed.
- Hardened Windows 11 & WinUI 3 stability: reliable `TrayMenuWindow` dismissal on focus loss and smart multi-monitor/DPI edge placement, Sleep/Modern Standby wake recovery (`PBT_APMRESUMEAUTOMATIC`), instant display/DPI change updates (`WM_DISPLAYCHANGE`, `WM_DPICHANGED`), DPI-aware tray icon loading, unified `ContentDialog` guard, `Escape` key navigation/dismiss, explicit DWM rounded corners and dark-mode sync, and Windows 11 `AppUserModelID` registration for native App Notifications.

## 2.0.0

### Changes
- Native Windows 11 tray context menu powered by WinUI 3 `MenuFlyout` and `NOTIFYICON_VERSION_4`, replacing legacy Win32 popup menus and undocumented theme hooks.
- Native Windows App Notifications (`AppNotificationManager`) for update alerts with interactive actions, while keeping the in-app verified downloader.
- Native Win32 CCD (`QueryDisplayConfig` / `ChangeDisplaySettingsEx`) display refresh control, removing the external `WindowsDisplayAPI` dependency.
- Native DXGI 64-bit dedicated GPU VRAM reporting in the device dashboard (matching Windows Task Manager).
- Event-driven battery, AC power (`WM_POWERBROADCAST` + WinRT `Battery.AggregateBattery`), microphone mute/device (`WASAPI`), and system theme (`UISettings.ColorValuesChanged`) updates for lower background CPU usage and instant UI response.
- GPU-accelerated WinUI Composition animations for flyout open/close and page transitions, replacing UI-thread dependent Storyboard animations.
- Native WinUI `ListView` drag-and-drop tile reordering in Settings.
- Faster flyout opening by skipping runtime `RenderTargetBitmap` pixel scans and caching theme brushes and crisp vector thermal mode icons.
- Added `Custom` thermal mode handling, single-IOCTL `EnergyDrv` reads, cached WMI probes, and safer button state handling (thermal tile as an action button, no premature toggle flips before hardware confirmation).
- Fixed cross-elevation IPC permissions (`EventWaitHandle` DACL), `Program Files` launch error logging path, `installButtons` memory leak, `schtasks` pipe deadlock, startup tray registration retries, hardcoded warranty fallback URL, Arabic touchpad label, and missing multi-language translations.

## 1.1.0

### Changes
- The battery percentage on the main screen now stays readable at every charge level: the digits draw white on the green fill and dark on the empty part.
- When the app runs without administrator rights, a clear notice under the battery explains that hardware controls need them and how to fix it, instead of every control failing silently. On startup the app now also waits a moment for the elevated instance before giving up.
- Clearer error messages: when Windows or the hardware refuses a change (for example a setting that needs AC power or the internal display), the message says so instead of a generic failure.
- Reordering tiles on the main screen is more reliable.
- Battery details now show a zero cycle count instead of hiding it, and no longer accept impossible manufacture dates.
- Device names that were wrongly rejected (some Lenovo model names) are now accepted.
- Empty readings no longer show stray units like " Wh" or "%".
- Settings are saved atomically, so a crash or power cut while saving can no longer corrupt them; an invalid accent color falls back to the default instead of breaking the theme.
- Updates are verified more strictly: a release file without a SHA-256 checksum is refused, and downloads are only accepted from GitHub release hosts.
- Release notes shown after an update now cover only the version you installed.
- Fixed rare crashes when closing the flyout, opening pages, or clicking tiles.
- The app now runs on .NET 10 and Windows App SDK 2.6, the currently supported Microsoft runtimes.

## 1.0.0

### Changes
- Update from inside the app: when a newer release exists, the app downloads the matching installer itself with live progress and a cancel button, verifies its size and SHA-256 checksum, and runs it only after "Install now". If the download or verification fails, nothing is run and the release page opens as a fallback.
- The automatic update notice now offers the same in-app download instead of only a download link.
- The tray icon follows the Windows taskbar theme: a dark glyph on a light taskbar and a white glyph on a dark one, updating live when Windows switches modes.

## 0.4.0

### Changes
- Fix "Check for updates" failing with a connection error even when the internet works. The updater now recognizes the current release file names.
- Add the battery green (#9CDA9B) as an accent color option.
- Fix the window not appearing when opened from the tray icon after a restart or sign-in.

## 0.3.10

### Changes
- Fix the window sometimes opening full-screen instead of its compact toolbar size after a restart or sign-in.

## 0.3.9

### Changes
- Show manual update-check results inline, including checking, up-to-date, available-update and connection-error states.
- Share update status between Settings and About, with a download link shown only when a newer release is available.
- Correct Arabic update-control alignment.
