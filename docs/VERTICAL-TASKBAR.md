# Dynamic mode on vertical taskbars

Reported environment: Windows 11 25H2, build 26200.9457. Screenshots show a
continuous background between the app group and tray on left/right taskbars.

## Diagnosis and change

The 2026.3.11.0 taskbar engine explicitly rejected every non-horizontal taskbar
in `CanUseDynamicTaskbar`, `CheckDynamicUpdateIsValid` and the app-bound
calculation. The normal full-length region was therefore used even with Dynamic
mode enabled. An isolated reproduction against the original release DLL
confirmed that a valid 48 x 1080 taskbar was rejected.

`TaskbarAxis` now maps vertical geometry to the existing longitudinal layout
calculation, then maps every GDI segment back to physical window coordinates.
This includes the app group, tray, independent clock and Windows Widgets button.
Left/right/top/bottom margins retain their physical meaning; vertical app bounds
follow Explorer's actual positions independently of the horizontal alignment
setting. Shadows use the resulting physical app region. External Dev widgets
are still included using the original taskbar coordinates.

Legacy child-window measurement uses the correct longitudinal axis, and clock
bounds/DPI changes trigger region refreshes. Empty or out-of-window app snapshots
still fall back to the full taskbar instead of hiding unmeasured controls.
When the tray is enabled but its bounds are unavailable, the full taskbar is
also used until Explorer reports usable tray bounds. Tray-on-hover is temporary
per monitor and does not change the saved tray-visibility setting. New profiles
show the tray by default; existing saved preferences are preserved.

## Automated validation

Run `dotnet run --project tests/FluentTB.Tests -c Release` in either edition.
The new tests inspect actual GDI region hit areas without displaying windows or
modifying Explorer. They cover top/bottom/left/right, negative monitor origins,
100/150/200% scaling, both saved alignment values, tray/widget visibility,
independent clock display, asymmetric margins and invalid snapshots. The long
gap is outside the region, while the app buttons and enabled segments remain
inside. Existing horizontal geometry and settings tests run alongside them.

## Live verification still required

The screenshot environment has not been controlled or modified. On build
26200.9457, test the new build with Dynamic mode and each taskbar position:

1. Use a non-maximized window, or disable Fill on Maximize while checking gaps.
2. Check first/last app icons, Windows Widgets, tray icons and clock.
3. Open and close apps; switch position without restarting FluentTB.
4. Toggle tray visibility, then repeat with auto-hide and on each monitor.
5. Restore top/bottom and check both left and centered icon alignment.

Actual Explorer/UI Automation data on this Windows build, mixed-DPI hardware,
auto-hide animation and TranslucentTB composition require this live check.
