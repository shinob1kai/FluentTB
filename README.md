# FluentTB

## Local Public version 2026.4.4.0

Optional **battery-only taskbar profile**: use separate margins, rounding and Dynamic
mode while unplugged, or switch shaping off on battery. Normal per-monitor settings
return on AC power. Taskbar settings are saved and applied automatically.

The **Diagnostics** page previews a technical report, checks installation files
and can reconnect the taskbar engine without restarting Explorer. Export is local;
no report is uploaded automatically.

See [feature details and remaining device tests](docs/Features-2026.4.3.1.md).
Version 2026.4.4.0 is a local version and has not yet been published.



**Customize your Windows 11 taskbar with rounded corners, margins and dynamic segments — with optional lock-key notifications.**

[![Version](https://img.shields.io/badge/version-2026.3.11.0-blue)](https://github.com/shinob1kai/FluentTB/releases/latest)
[![Windows 11](https://img.shields.io/badge/platform-Windows%2011-0078D4)](https://www.microsoft.com/windows)
[![License](https://img.shields.io/badge/license-GPL--3.0--or--later-green)](LICENSE)

This is the **Public edition** of FluentTB, developed by **Shinob1Kai** as a continuation of RoundedTB. It includes taskbar shaping and the lock-key flyout. Transparency and blur can be provided by the separate TranslucentTB application.

## ✨ Features

- **Rounded Corners** — Customize the taskbar corner radius.
- **Custom Margins** — Adjust the overall spacing or individual top, bottom, left and right margins.
- **Basic & Advanced Modes** — Use simple controls or fine-tune each margin independently.
- **Dynamic Mode** — Fit visible taskbar segments around app icons, with support for left and centered Windows alignment.
- **Show/Hide System Tray** — Control tray visibility, including the Win+F2 shortcut.
- **TranslucentTB Compatibility** — A compatibility option for use alongside TranslucentTB's transparency and blur.
- **Fill on Maximize** — Expand the taskbar when a window is maximized; also supports filling during task switching.
- **Multiple Monitors** — Monitor-aware taskbar geometry and DPI handling.
- **Optional Taskbar Shaping** — Disable taskbar shaping while continuing to use the lock-key flyout.
- **Lock-Key Flyout** — Show Caps Lock, Num Lock and Scroll Lock status, plus an Insert keypress notification. Insert reports a keypress, not an application's insert/overwrite mode.
- **Background Startup** — Launch quietly into the notification area; open Settings from the tray icon.
- **Translations** — Taskbar settings are available in all 29 offered app languages.

## 📥 Download

Download **FluentTB Public 2026.3.11.0** from [GitHub Releases](https://github.com/shinob1kai/FluentTB/releases/latest):

| Download | Purpose |
| --- | --- |
| [FluentTB-Public-2026.3.11.0-x64-Setup.exe](https://github.com/shinob1kai/FluentTB/releases/download/v2026.3.11.0/FluentTB-Public-2026.3.11.0-x64-Setup.exe) | Recommended EXE installer; launches the same MSI installation wizard. |
| [FluentTB-Public-2026.3.11.0-x64.msi](https://github.com/shinob1kai/FluentTB/releases/download/v2026.3.11.0/FluentTB-Public-2026.3.11.0-x64.msi) | Direct Windows Installer package. |
| [FluentTB-Public-2026.3.11.0-x64.msix](https://github.com/shinob1kai/FluentTB/releases/download/v2026.3.11.0/FluentTB-Public-2026.3.11.0-x64.msix) | **Unsigned packaging artifact**, requiring signing and publisher identity configuration before deployment. Use MSI/EXE for installation. |
| [Exact build source ZIP](https://github.com/shinob1kai/FluentTB/releases/download/v2026.3.11.0/FluentTB-Public-2026.3.11.0-source.zip) | Archived source used to build the installers, including its hash manifest. |
| [SHA256SUMS.txt](https://github.com/shinob1kai/FluentTB/releases/download/v2026.3.11.0/SHA256SUMS.txt) | Checksums for the installers and exact-source archive. |

The MSI and EXE are currently not code-signed; Windows may show an unknown publisher.

This release targets **Windows 11 x64** and includes its .NET runtime. There is no portable application package for this version. GitHub's automatic “Source code” archives contain source, not a portable executable.

## 🚀 Installation

### Using the Installer (Recommended)

1. Download the Public EXE installer above.
2. Run it and follow the Windows Installer wizard, including the license agreement.
3. Launch **FluentTB** from the Start menu.
4. Open Settings from the FluentTB tray icon. It may be under **Show hidden icons**.

### Using MSI

1. Download the Public MSI above.
2. Double-click it and complete the installation wizard.
3. Launch FluentTB from the Start menu and open Settings from the tray icon.

The application creates its per-user settings directory automatically on first launch. Existing settings are retained during updates. A newer Public MSI upgrades the previous Public installation; Public and Dev use separate installer identities. Run only one edition at a time.

## 📖 Usage for the current source version

These instructions describe 2026.4.4.0. The older published download may still
require an Apply button.

### Basic Margin Mode

1. Open **Taskbar shape** in Settings and enable shaping.
2. Adjust **Margin** and **Corner radius**.
3. Changes are saved and applied automatically.

### Advanced Margin Mode

1. Enable the advanced margin controls.
2. Set top, bottom, left and right spacing individually.
3. Changes are saved and applied automatically; check the result on each monitor.

### Dynamic Mode

Enable dynamic mode to fit taskbar segments around the app icons. Configure tray and widget visibility as needed. For transparency or blur, configure TranslucentTB separately and enable the FluentTB compatibility option.

### Lock-Key Flyout

Open the lock-key flyout settings and choose which keys should show notifications. Num Lock displays its current on/off status. Insert displays a keypress because editing mode is controlled by individual applications.

### Keyboard Shortcuts

- **Win+F2** — Toggle system tray visibility.

## 🛠️ Building from Source

### Prerequisites

- Windows 11 and the **.NET 10 SDK**.
- For MSI packaging: **WiX Toolset 3.14**, at the path checked by the build script.
- For the EXE wrapper: **Inno Setup**, with `ISCC.exe` on PATH.
- For MSIX packaging: the **Windows SDK**, including `makeappx.exe`.

### Build Steps

```powershell
# Clone the latest public source
 git clone https://github.com/shinob1kai/FluentTB.git
 cd FluentTB

# Build the application
 dotnet build FluentTB.slnx -c Release -p:Platform=x64

# Create Public MSI, EXE and MSIX packages
 ./src/Installer/Build-Editions.ps1
```

The source tree is self-contained. The build creates a versioned output directory beside the checkout: `../Outputs/<version>/`. Its `src/` folder preserves the source used to build the installers. Changed source requires a new version if that version's snapshot already exists.

See [build and release details](docs/BUILDING.md) for settings paths, tests, MSI upgrade identities and archive rules.

## 📂 Project Structure

```text
FluentTB/                         # Git checkout (locally also named Source/)
├── src/
│   ├── FluentTB.Public/          # Public WPF application and lock-key flyout
│   ├── FluentTB/                 # Taskbar engine and settings persistence
│   ├── FluentTB.Desktop/         # Linked taskbar UI/resources only; no Dev host
│   ├── Shared/                   # Keyboard and release helpers
│   └── Installer/                # Installer, license and source archive scripts
├── tests/                        # Geometry, settings, archive and package checks
├── licenses/                     # Preserved component license notices
├── Directory.Build.props         # Application version
├── edition.json                  # Public edition identity
├── LICENSE                       # GNU GPL v3 text
├── THIRD_PARTY_NOTICES.md         # Credits and component notices
├── README.md
└── VERSION.txt
```

## 🌿 Editions & Branches

- **[main](https://github.com/shinob1kai/FluentTB/tree/main)** — Latest public source.
- **[release/2026.3.11.0](https://github.com/shinob1kai/FluentTB/tree/release/2026.3.11.0)** — Preserved source branch for this public version.
- **[Dev-Edition](https://github.com/shinob1kai/FluentTB/tree/Dev-Edition)** — Separate source-only edition with the full FluentFlyout integration, media widgets, audio visualization and additional flyouts. Build it yourself; Dev installers are not offered as public downloads.

## 🐛 Known Issues & Testing

Taskbar behavior can differ between Windows builds, Explorer replacements, auto-hide and mixed-DPI monitor configurations. Not every combination has been tested. TranslucentTB compatibility also depends on the active Windows/taskbar setup.

Version 2026.3.11.0 passed 165 core assertions, plus package, license-dialog and source-snapshot verification. Fresh-profile storage initialization was tested in isolated directories; a full clean-machine installation still needs confirmation.

When reporting a problem, include the Windows build, FluentTB version, monitor/DPI configuration, taskbar alignment, auto-hide state and whether TranslucentTB is running.

## 🤝 Contributing

Contributions are welcome! Submit focused pull requests and include relevant tests. Target `main` for Public changes and `Dev-Edition` for Dev-only changes. Keep installer output, local settings and signing keys out of commits.

## 📝 License

The current combined application includes FluentFlyout-derived GPL code and is distributed under **GPL-3.0-or-later**. See [LICENSE](LICENSE) and [component notices](THIRD_PARTY_NOTICES.md).

The original FluentTB [MIT notice](licenses/FluentTB-MIT.txt) is preserved. It does not replace the license of the combined application. The interactive MSI installer includes the complete license text and requires acknowledgement before continuing.

## 👤 Author

**Shinob1Kai** — creator of FluentTB, the continuation of RoundedTB.

- GitHub: [@shinob1kai](https://github.com/shinob1kai)

## 🙏 Acknowledgments

- [RoundedTB](https://github.com/torchgm/RoundedTB) by torchgm and contributors — original taskbar architecture.
- [FluentFlyout](https://github.com/unchihugo/FluentFlyout) by Hugo Li (unchihugo) and contributors — adapted UI, translations and flyout components. This is separate from the unrelated FluentFlyouts application.
- WPF-UI and its maintained fork, Hardcodet.NotifyIcon.Wpf, Newtonsoft.Json and other dependencies retain their respective notices. The current Public UI uses WPF-UI; ModernWPF belonged to the earlier application.
- [TranslucentTB](https://github.com/TranslucentTB/TranslucentTB) — separate taskbar transparency application.

## 📊 Version History

See [GitHub Releases](https://github.com/shinob1kai/FluentTB/releases) for published versions and [VERSION.txt](VERSION.txt) for the local version.

### Current Public Version: 2026.3.11.0

- Independent Public edition with taskbar shaping and lock-key notifications.
- Optional shaping, background startup and updated tray branding.
- Dynamic taskbar geometry and translated settings.
- Correct installer license text and versioned source snapshots.
- **First-start fix:** create the AppData directory before opening configuration/log files; preserve existing settings and tolerate a locked log file.

## Windows on ARM builds

Use PowerShell 7 and the .NET 10 SDK:
```powershell
./src/Installer/Build-Editions.ps1 -Architecture arm64
./tests/Release.Tests.ps1 -Architecture arm64
```
The default remains x64. Both architectures share one versioned source snapshot;
artifact names and intermediate publish directories distinguish architectures.
The ARM64 app and .NET/WPF runtime are native, self-contained ARM64. The Public
EXE is an Inno bootstrapper permitted on ARM64 that launches the ARM64 MSI; the
bootstrapper itself can use Windows emulation. Public MSIX declares arm64, not
neutral, and is unsigned locally. Dev produces only a private MSI.
MSI upgrade identity is retained for migration from an older x64 installation.
Native PE payload, MSI platform, MSIX architecture, licenses and source hashes
are checked. Running on an actual ARM64 device (including Explorer hooks,
auto-hide, mixed DPI and, for Dev, audio capture) remains a required manual test.

## Optional wheel volume control

In **Taskbar shape**, enable **Volume with the mouse wheel** and click **Apply**.
Scroll up/down over the visible taskbar, including app icons to change Windows system volume
in Windows volume-key steps. This works independently of taskbar shaping.
Clicks and modified wheel gestures retain their normal behavior; ordinary wheel
input over Explorer taskbar buttons controls volume. Other applications are excluded. The Dev media widget keeps its own volume mode.
The default is off for both new and existing profiles.

The hook uses native HWND, process and clipping-region checks; it does not depend
on UI Automation FromPoint, which can return the tray root for every XAML button.
Only claimed wheel input is consumed. Desktop gaps, unrelated windows and the
Dev media widget are excluded. No additional audio package is required.

Validation and a manual test checklist: [wheel and battery checks](docs/WHEEL-AND-BATTERY.md).

## Windows 10 preview

Experimental x64 support for Windows 10 22H2 (19045) and LTSC 2021 (19044), without Dynamic mode or Dev media features. Windows 11 retains x64/ARM64 support. No live Windows 10 validation has been performed. See [scope and test checklist](docs/Windows10-preview.md).

Version naming: `YEAR.QUARTER.VERSION.KIND` (`1` alpha, `2` beta, `3+` bugfix), with `-dev` for Dev displays/installers. See [version rules and flyout regression notes](docs/Versioning.md).
