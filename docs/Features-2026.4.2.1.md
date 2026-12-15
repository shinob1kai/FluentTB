# 2026.4.2.1 Alpha — monitor profiles and preview

Date: 2026-10-03. Local build only; not published.

This document describes the original Alpha behavior. In the current Public
edition, taskbar edits save automatically after a short pause and are flushed
when leaving or hiding the page; no confirmation or timed rollback is required.
The separate Dev edition retains its own behavior.

## Per-monitor taskbar shape (both editions)

Taskbar shape now has a monitor selector. All monitors (defaults) edits the shared
fallback. Enable a monitor override to choose its margins, corner radius and
Dynamic mode independently. Tray visibility, fill conditions, compatibility and
wheel settings remain global. Unknown or remote displays inherit defaults.
Windows display-interface identities are stored rather than DISPLAY1/2 ordinals;
changing the physical connection or driver may produce a new identity. Disconnected
profiles remain in JSON. Refresh the monitor list after changing the display setup.
Windows 10 restrictions still apply to each resolved profile.

## Reversible live preview (both editions)

Edits preview after 300 ms. Keep confirms and saves; Revert restores the last
confirmed state. After 15 seconds without another edit, an unconfirmed preview
rolls back. Leaving the page or hiding Settings also rolls back. Previous previews
the preceding confirmed configuration, which must also be kept within 15 seconds.
Unconfirmed values are never written over the saved configuration, including on exit.
Old settings without monitor profiles continue to use their original global shape.

## Validation

- Each edition: 3440 core assertions for geometry, settings migration/serialization,
  profile isolation/inheritance and preview timeout/rollback.
- Dev: 99 wheel/power policy assertions; 18 NumberBox binding checks.
- Dev: 48 taskbar/widget resource keys present once in all 29 offered locales.
- Dev: audio recovery, widget alignment, vertical collision limits, deferred UIA
  lifecycle and 16 additional widget stability/automatic spacing checks passed.
- Release compilation: Public without warnings; Dev retains 54 existing warnings.
- Live test could not reach the new executable: the desktop launcher resolved the
  explicit build path to the installed Dev 2026.3.26.0. No new live behavior claimed.
- Installer/architecture/hash validation is recorded in the accompanying build logs.

## Manual acceptance checks still required

1. On two monitors, change only one override; verify both shapes and widget rounding.
   Disable the override, disconnect/reconnect the display, and test mixed DPI.
2. Edit without confirming; check rollback after 15 seconds, on navigation and when
   closing Settings. Keep an edit, restart, then check Previous and Revert.
3. Repeat basic shaping on Windows 10 19044/19045. No Windows 10 test device is
   available; Dynamic and media features stay disabled there.
4. Exercise x64 and native ARM64 machines. Cross-compilation does not validate
   Windows on ARM shell behavior.
