# Windows 10 experimental support

Targets: Windows 10 22H2 (19045) and Enterprise LTSC 2021 (19044), x64 only.
Windows 11 retains x64 and ARM64 support. Older Windows 10 builds and Windows 10 ARM64 are excluded.
This is an experimental compatibility path, not a claim of Microsoft runtime support for every Windows 10 edition.

Available: basic taskbar corners and margins, taskbar shaping on/off, wheel volume and lock-key/Insert notifications.
Dynamic segments and their tray/widget controls are unavailable. Dev media features (including capture and visualization) do not start; their pages and search entries are hidden.
Dev battery mode remains applicable to flyout animation. Existing Windows 11 media and dynamic preferences are preserved.
Windows 10 uses an opaque settings/flyout background instead of Windows 11 backdrops.
Auto-hide continues to suspend shaping to avoid flicker.

## Validation boundary

No Windows 10 test machine or VM is available. Builds and automated policy/geometry tests do not verify Explorer behavior on Windows 10.
Before declaring support stable, test both 19044 and 19045:

- Clean MSI install, first launch, tray/background startup, then upgrade with existing settings.
- Enable/disable shape; change radius and individual margins on all four taskbar edges.
- Multiple monitors, mixed DPI, maximize/restore, auto-hide and Explorer restart.
- Wheel volume over app icons; no interception outside the taskbar or with keyboard modifiers.
- Caps/Num/Scroll Lock and Insert flyouts; disabled switches remain silent.
- Import settings with Dynamic/media enabled: no media capture or dynamic clipping; switching back to Windows 11 retains preferences.
- Dev: no hidden media pages in search; battery mode preserves settings.
- Windows 11 x64/ARM64 regression: Dynamic, media features and existing geometry remain available.

Installer build minimums: x64 MSIX/Inno 19044, ARM64 22000. MSI and runtime additionally restrict Windows 10 to builds 19044/19045. The API target is 19041; it is not the supported installation minimum.
