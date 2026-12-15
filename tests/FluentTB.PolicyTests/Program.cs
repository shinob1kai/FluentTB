using FluentTB;
int count = 0;
void Check(bool value, string message) { if (!value) throw new Exception(message); count++; }
var steps = new WheelSteps();
var primary = new IntPtr(1); var secondary = new IntPtr(2);
Check(steps.Add(120, primary, 0) == 1, "One wheel notch");
Check(steps.Add(-240, primary, 1) == -2, "Two downward notches");
Check(steps.Add(30, primary, 2) == 0, "Partial notch");
Check(steps.Add(30, primary, 3) == 0, "Partial notch preserved");
Check(steps.Add(60, primary, 4) == 1, "High resolution wheel accumulated");
steps.Add(60, primary, 5);
Check(steps.Add(60, secondary, 6) == 0, "No remainder transferred across monitors");
Check(steps.Add(60, secondary, 1000) == 0, "Idle gap clears partial gesture");
steps.Reset();
Check(steps.Add(60, secondary, 1001) == 0, "Disabling resets partial gesture");
Check(steps.Add(-60, secondary, 1002) == 0, "Reverse direction cancels remainder");
Check(steps.Add(32767, primary, 1003) == 10, "Bound abnormal or merged input");
foreach (string taskbar in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
{
    Check(WheelSteps.IsTaskbarSurface(taskbar, 42, 42), "Native taskbar and app icons accepted");
    Check(!WheelSteps.IsTaskbarSurface(taskbar, 42, 99), "Child media widget not processed twice");
    Check(!WheelSteps.IsTaskbarSurface(taskbar, 0, 0), "Invalid HWND rejected");
}
foreach (string other in new[] { "Progman", "WorkerW", "Chrome_WidgetWin_1", "HwndWrapper", "", "#32768" })
    Check(!WheelSteps.IsTaskbarSurface(other, 42, 42), "Desktop, apps and flyouts ignored");
Console.WriteLine($"PASS: {count} wheel/power policy assertions; no desktop or audio changes.");
