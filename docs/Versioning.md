# Version naming

Display: YEAR.QUARTER.VERSION.KIND, with `-dev` appended only for Dev.
Quarter is 1–4. KIND 1 = alpha, 2 = beta, >=3 = hotfix/bugfix.
KIND 0 retains the existing ordinary-release meaning. Increase VERSION when graduating
from beta to a release ending in 0 so installer versions never move backwards.
The first release in Q4 2026 with this fix is 2026.4.1.3 (Dev: 2026.4.1.3-dev).

AssemblyVersion, FileVersion and MSIX identities remain numeric. InformationalVersion,
Dev UI and Dev MSI filename include the suffix. MSI uses YEAR-2000.QUARTER.(VERSION*100+KIND),
so KIND must remain below 100; bump VERSION for further fixes. Source/output directories
use the numeric identity, independently in each edition tree. Historical archives remain unchanged.
Use Update-Version.ps1 with the numeric version; the edition suffix is applied automatically.

# Shell flyout regression

Taskbar filling formerly inferred Alt+Tab solely from the shared XAML window class at
screen coordinate (0,0), without checking the taskbar monitor. The new path inspects visible,
uncloaked windows on the taskbar monitor and requires known switcher identifiers. Ordinary
XAML hosts cannot trigger maximized-window fill either. Unknown switcher titles fail closed
(no fill); test localized/new Windows builds before claiming complete Task View coverage.

Manual verification required on the reported laptop build: repeatedly open/close Win+A,
expand WLAN, use Win+N, Alt+Tab and Win+Tab, then maximize/restore an app. Repeat with fill-on-switch
and fill-on-maximize toggled separately, plus mixed-DPI monitors. Dynamic geometry may have
other transient failure sources; this fix is not a verified reproduction of the laptop symptom.
