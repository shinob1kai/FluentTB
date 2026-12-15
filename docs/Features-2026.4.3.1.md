# Battery profile, adaptive widget and diagnostics — local Alpha

This document describes the original Alpha behavior. The current Public edition
automatically saves taskbar and lock-key changes after a short pause, including
when navigating away or hiding Settings. Battery edits are saved without forcing
a battery preview; the actual Windows power source selects the active profile.

## Battery-only profile (Public and Dev)

Open Taskbar shape → Battery profile. Enable the profile, choose a uniform margin,
corner radius and Dynamic mode, or disable taskbar shaping for battery operation.
The battery shape applies to all monitors; normal per-monitor overrides are kept
and resume when the AC adapter is connected. Lock-key and volume features are unaffected.
This is independent of Dev's existing battery-saving option for visualization/animations.

Battery edits temporarily preview the battery state even on AC power. Keep saves
them and restores the actual power source; Revert, navigation, 15 seconds without
confirmation or an actual power-source transition cancels the preview. Automatic
switching requires Windows to report a present battery and disconnected AC power.
Unknown power readings and desktops without batteries use the normal profile.
Windows 10 continues to suppress Dynamic mode without deleting the saved preference.
The feature is off for existing and fresh settings until explicitly enabled.

## Adaptive widget (Dev only)

Enable adaptive sizing under Widget customization. The setting defaults to off.
The available interval is measured along the taskbar, on the selected monitor, in
physical pixels. App buttons, Widgets and notification/clock regions are excluded.
Text shrinks first; optional playback controls and visualization are then removed;
the cover remains if it fits, otherwise the widget hides. The original configured
content returns when space is available again. User preferences are never overwritten.
Existing orientation, DPI, margins and automatic −10/−14 px offsets still apply.

Measurements use the existing bounded asynchronous UI Automation cache. During
temporary missing measurements the last placement is retained; a measured absence
of room hides it. Changes follow the existing position-update cadence, so layout
is not synchronized frame-by-frame with Explorer's animations. Genuine overlap,
jitter or an incorrectly identified native button should be reported with the
taskbar alignment, monitor scaling and a screenshot.

## Diagnostics (Public and Dev)

Open Diagnostics in the settings sidebar. Refresh checks root runtime/application
DLLs, EXEs and runtime metadata against the package's SHA-256 inventory off the UI
thread. It reports version, OS/process architecture, power/profile state, per-monitor
geometry, worker state, native auto-hide and external TranslucentTB detection.
The technical report is in English; page controls/help are translated in all 29
languages. It does not collect settings files, logs, user names or application titles.
Preview the text before exporting it through the save dialog; nothing is uploaded.

Reconnect cancels a pending settings preview, waits for the shape worker to stop,
clears owned regions/shadows, rescans taskbars, renews the shell/wheel hooks and
reapplies saved preferences. It may briefly change taskbar appearance. Explorer is
not restarted. Recovery failure is reported and the command can be retried.

If the app cannot start, use the independently runnable checker from the installed
folder or this source tree (substitute the actual registered installation path):

```powershell
./tools/Test-Installation.ps1 -Directory 'C:\Program Files\FluentTB'
```

The inventory detects accidental missing/changed files; it is not a signature or
authenticity check. Older packages and ordinary dotnet builds have no inventory.
Signing application binaries after inventory creation requires regenerating the
inventory before packaging. Signing an enclosing MSI/MSIX does not alter its files.

## Validation and manual checklist

Automated coverage: battery/AC/no-battery/unknown policy, preserved per-monitor
settings, old JSON and round-trip, preview rollback; healthy/missing/changed/invalid
file manifests; real WPF NumberBox bindings; widget reduction stages and physical
bounds at 100/125/150/200% DPI; translated-resource presence in 29 languages.
Package validation covers inventory hashes, edition separation, versions, native
architecture, licenses, source snapshots and the retained Dev MSI upgrade identity.

Device tests still required (no desktop control or app restart was performed):

1. On a laptop, save a visibly different battery shape. Unplug and reconnect AC;
   verify normal monitor-specific shapes return. Also test startup on battery and
   canceling a battery preview while changing the power source.
2. In Dev, enable adaptive sizing while playing music. Open/close apps until text,
   controls and cover reduce and then return. Repeat left/center alignment, all four
   edges, primary/secondary monitors and mixed DPI. Check clicks stay on the intended
   widget/native buttons. Toggle adaptive sizing off to restore ordinary sizing.
3. Open Diagnostics, check the preview and save a report. Use Reconnect once; verify
   shaping and enabled wheel controls recover. Never delete runtime files from a
   real installation to test the checker; missing-file tests use temporary fixtures.
4. Install the matching MSI over the previous version. Dev must retain the existing
   installation path and preferences. ARM64 runtime and Windows 10 behavior require
   their respective devices; successful cross-builds do not establish those results.
