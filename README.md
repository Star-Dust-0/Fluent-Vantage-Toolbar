<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="app-icon.png">
  <img src="app-icon-light.png" width="96" alt="Fluent Vantage Toolbar icon">
</picture>

# Fluent Vantage Toolbar

**Battery status and quick controls for Legion and LOQ laptops, by the taskbar.**

![Platform](https://img.shields.io/badge/platform-Windows%2011-blue)
![Version](https://img.shields.io/badge/version-2.1.0-orange)
![License](https://img.shields.io/badge/license-MIT-green)
[![Website](https://img.shields.io/badge/website-star--dust--0.github.io-00A6A6)](https://star-dust-0.github.io/Fluent-Vantage-Toolbar/)

[**Website**](https://star-dust-0.github.io/Fluent-Vantage-Toolbar/) · [Download](https://github.com/Star-Dust-0/Fluent-Vantage-Toolbar/releases/latest) · [Features](#features) · [Screenshots](#screenshots) · [Install](#download-and-install) · [العربية](README.ar.md)

</div>

Fluent Vantage Toolbar is an independent replacement for the Lenovo Vantage Toolbar: battery information and quick controls right by the taskbar, in the Windows 11 design language, with quick controls you can rearrange. It is not an official Lenovo product and not a replacement for the full Vantage app.

## Features

| Feature | What it does |
| --- | --- |
| **Battery at a glance** | Charge, health, design and full-charge capacity, cycle count and manufacture date. The fill turns yellow at 20% and red at 5%. |
| **Thermal modes** | Quiet, Balanced and Performance with the original Lenovo Vantage icons, switched through the same hardware paths Vantage uses. |
| **Hardware hotkeys** | Native WMI watchers on the Lenovo game-zone and utility events, so Fn+Q, Fn+10 and Fn+Esc update the toolbar the moment you press them. |
| **Quick controls** | Fn Lock, mic mute, conservation mode, rapid charge, touchpad lock, refresh rate and always-on USB, in the order you drag them. |
| **Device details** | CPU and GPU cards, dedicated video memory read through DXGI, device identity, Windows version, BIOS, and a serial number that stays masked until you reveal it. |
| **Tray menu** | A WinUI 3 `MenuFlyout` on the tray icon, placed on the right monitor and kept crisp across DPI and display changes. |
| **Windows 11 notifications** | Update alerts arrive as native app notifications, with the in-app verified downloader behind them. |
| **Theme and accent** | Light and dark, seven accent swatches and a custom colour, with the battery indicator keeping its own green. |
| **Language** | Ten languages, with the Arabic layout mirrored right to left. |
| **Zero idle cost** | The refresh timer runs only while the flyout is open, and reopening it skips a rebuild when nothing changed. |

## Screenshots

<div align="center">

| Main flyout, light | Main flyout, dark |
| --- | --- |
| <img src="assets/screenshots/flyout-light.webp" width="420" alt="Main flyout in the light theme with the battery bar and quick settings tiles"> | <img src="assets/screenshots/flyout-dark.webp" width="420" alt="Main flyout in the dark theme with the battery bar and quick settings tiles"> |
| **Settings and accent** | **Battery details** |
| <img src="assets/screenshots/settings-accent.webp" width="360" alt="Toolbar settings showing language, theme, accent swatches and the buttons list"> | <img src="assets/screenshots/battery-details.webp" width="360" alt="Battery details page showing charge, health, capacities, cycle count and manufacture date"> |
| **Device details** | **Reordering the controls** |
| <img src="assets/screenshots/device-details.webp" width="360" alt="About your device page showing the device card and warranty"> | <img src="assets/screenshots/toolbar-settings.webp" width="360" alt="Toolbar settings in reorder mode, with drag handles and the Done button"> |
| **About and updates** | |
| <img src="assets/screenshots/about.webp" width="360" alt="About page showing the version, credits and the manual update check"> | |

</div>

## Download and install

The current version is **2.1.0**. Download a package from the [releases page](https://github.com/Star-Dust-0/Fluent-Vantage-Toolbar/releases/latest). Every package is self-contained, so no .NET installation is needed, and file names start with `FluentVantageToolbar-v<version>-`.

| Package | Use it when |
| --- | --- |
| `installer-win-x64.exe` | You want Start menu and desktop shortcuts, and the old build removed for you. |
| `portable-win-x64.zip` | You want to unzip and run. Keep every file in the same folder. |
| `full-offline-win-x64.zip` | The machine has no internet: it bundles the Microsoft runtimes. |

## Requirements

- Windows 11 on a Lenovo Legion or LOQ laptop.
- No runtime installation: everything the app needs is bundled.
- Administrator rights for the hardware controls, granted once by the installer.

## Project structure

```
Fluent-Vantage-Toolbar/
├── App.xaml, MainWindow.xaml     the WinUI 3 shell and the flyout
├── *.cs                          the hardware and settings services
├── Hardware/                     device, display and Lenovo driver access
├── assets/screenshots/           the screenshots above
├── docs/                         the landing page published on GitHub Pages
├── app-icon.png, app-icon-light.png               the app icon
├── THIRD-PARTY-NOTICES.txt       third-party notices
└── .dockur-test/                 the real Windows 11 VM test
```

## Branches and releases

`main` is the only branch, and every change lands on it. Releases are cut from `main` as self-contained packages published on the [releases page](https://github.com/Star-Dust-0/Fluent-Vantage-Toolbar/releases), and the notes for each one live in `CHANGELOG.md`, not in this file.

## Credits and license

Dashboard icons come from Microsoft's MIT-licensed [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons); see [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). LenovoLegionToolkit was used as a hardware-interface reference, not as copied implementation.

Lenovo, Legion, LOQ and Vantage, and the Legion logo used as the app icon and tray glyph, are trademarks of Lenovo, used only to show which devices this project works with.

MIT. See [LICENSE](LICENSE).

<div align="center">

**brought to you by [Instinct](https://instinct.com)**

</div>
