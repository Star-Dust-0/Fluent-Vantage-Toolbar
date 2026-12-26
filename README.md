<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="app-icon.png">
  <img src="app-icon-light.png" width="96" alt="Fluent Vantage Toolbar icon">
</picture>

# Fluent Vantage Toolbar

**Battery status and quick controls for Legion and LOQ laptops, by the taskbar.**

![Platform](https://img.shields.io/badge/platform-Windows%2011-blue)
![Version](https://img.shields.io/badge/version-2.0.0-orange)
![License](https://img.shields.io/badge/license-MIT-green)

[Download](https://github.com/Star-Dust-0/Fluent-Vantage-Toolbar/releases/latest) · [Features](#features) · [Screenshots](#screenshots) · [Install](#download-and-install) · [العربية](README.ar.md)

</div>

Fluent Vantage Toolbar is an independent replacement for the Lenovo Vantage Toolbar: battery information and quick controls right by the taskbar, in the Windows 11 design language, with quick controls you can rearrange. It is not an official Lenovo product and not a replacement for the full Vantage app.

## Features

| Feature | What it does |
| --- | --- |
| **Battery at a glance** | Charge, health, design and full-charge capacity, cycle count and manufacture date. |
| **Quick controls** | Tiles for the settings you change most, in the order you choose. |
| **Device details** | CPU and GPU cards, device identity, Windows version, BIOS, and a serial number that stays masked until you reveal it. |
| **Theme and accent** | Light and dark, with accent swatches and a custom colour. |
| **Language** | English and Arabic, the Arabic layout mirrored right to left. |
| **Settings and about** | Language, theme and accent, buttons, links, diagnostics, and updates at the bottom, with a manual update check. |

## Screenshots

<div align="center">

| Main flyout, light | Main flyout, dark |
| --- | --- |
| <img src="1-hero-light-8d5eba51.jpg" width="420"> | <img src="2-hero-dark-a551f007.jpg" width="420"> |
| **Settings and accent** | **Battery details** |
| <img src="3-settings-accent-76738e5d.jpg" width="360"> | <img src="6-battery-details-dbcb9a9e.jpg" width="360"> |
| **Device details** | **Reordering the controls** |
| <img src="4-device-details-d3809785.jpg" width="360"> | <img src="5-reorder-controls-79b5f67c.jpg" width="360"> |

</div>

## Download and install

The current version is **2.0.0**. Download a package from the [releases page](https://github.com/Star-Dust-0/Fluent-Vantage-Toolbar/releases/latest). Every package is self-contained, so no .NET installation is needed, and file names start with `FluentVantageToolbar-v<version>-`.

## Requirements

- Windows 11 on a Lenovo Legion or LOQ laptop.
- No runtime installation: everything the app needs is bundled.

## Project structure

```
Fluent-Vantage-Toolbar/
├── App.xaml, MainWindow.xaml     the WinUI 3 shell and the flyout
├── *.cs                          the hardware and settings services
├── 1-hero-light-*.jpg … 6-battery-details-*.jpg   the screenshots above
├── app-icon.png, app-icon-light.png               the app icon
├── THIRD-PARTY-NOTICES.txt       third-party notices
└── .dockur-test/                 the real Windows 11 VM test
```

## Branches and releases

`main` is the only branch, and every change lands on it. Releases are cut from `main` as self-contained packages published on the [releases page](https://github.com/Star-Dust-0/Fluent-Vantage-Toolbar/releases), and the notes for each one live in `RELEASE_NOTES.md`, not in this file.

## Credits and license

Dashboard icons come from Microsoft's MIT-licensed [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons); see [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). LenovoLegionToolkit was used as a hardware-interface reference, not as copied implementation.

Lenovo, Legion, LOQ and Vantage, and the Legion logo used as the app icon and tray glyph, are trademarks of Lenovo, used only to show which devices this project works with.

MIT. See [LICENSE](LICENSE).

<div align="center">

**brought to you by [Instinct](https://instinct.com)**

</div>
