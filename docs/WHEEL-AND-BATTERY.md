# Wheel volume and battery policy

## Automated validation

- `dotnet run --project tests/FluentTB.Tests -c Release`: geometry, legacy JSON,
  both settings copy paths and wheel option persistence.
- `dotnet run --project tests/FluentTB.PolicyTests -c Release`: high-resolution
  wheel deltas, direction changes, monitor changes, stale partial gestures, input
  bounds and native taskbar recognition and exclusion of child widgets and other windows. Does not install a hook or change audio.
- Dev policy tests also cover AC/battery/no-battery/unknown power states, failed
  reads, opt-out and audio capture stop/recovery with an injected fake backend.
- x64 and ARM64 Release builds and installer payload architecture checks.

## Manual validation (not performed by the automated tests)

1. Enable Taskbar shape > Volume with the mouse wheel and Apply. Scroll over the
   visible taskbar, including app icons. Windows volume should rise/fall; high-resolution
   wheels should accumulate partial steps. No change when the option is off.
2. Repeat with shaping off/on, dynamic mode, each taskbar edge, alignment,
   secondary monitors and mixed DPI. Clipped-out gaps and a hidden taskbar must
   not change volume. App icons remain eligible in dynamic mode.
3. Scroll on app icons, Start, Widgets, the clock/tray, flyouts and other apps;
   taskbar buttons should change volume; other apps/flyouts remain unaffected. Also check Ctrl/Shift/Alt/Win + wheel and
   dragging. Dev widget volume should run only its existing handler, not twice.
4. Disable the option or close FluentTB: no
   delayed volume changes. Restart Explorer and repeat step 1.
5. Dev laptop: play music with visualizer and scrolling text enabled. Enable
   System > Save energy on battery. Unplug AC: capture/bars and scrolling text
   should stop, cover/playback/volume remain usable, flyout transitions stop.
6. Reconnect AC or disable battery saving: configured effects resume. Repeat
   after sleep/resume and an audio-output change while on battery. An explicitly
   disabled visualizer must stay disabled. Restart on battery and repeat.

Actual pointer interaction, battery drain measurements and native ARM64 hardware
execution require manual validation. A successful cross-build is not that validation.

## Windows APIs

- [WM_APPCOMMAND](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-appcommand)
- [SYSTEM_POWER_STATUS](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-system_power_status)

## 2026-09-24 regression diagnosis

On the user's two monitors, UI Automation FromPoint returned Shell_TrayWnd /
Shell_SecondaryTrayWnd even over app icons. The former TaskbarFrame-only filter
rejected these points. Native hit testing now accepts visible Explorer taskbar
surfaces, including icons, and excludes the separate-process media widget.
Read-only samples confirmed primary and secondary app areas are eligible,
primary clipped desktop gaps and the Dev widget are excluded. No volume changes
were sent during this diagnostic. Actual wheel-to-volume behavior still needs
manual confirmation after installation.
