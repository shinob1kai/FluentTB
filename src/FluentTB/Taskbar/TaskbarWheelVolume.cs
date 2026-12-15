using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace FluentTB
{
    // Native hit testing respects clipped taskbars and child widget HWNDs. UIA
    // FromPoint can return only Shell_TrayWnd, even over XAML app buttons.
    internal sealed class TaskbarWheelVolume : IDisposable
    {
        private readonly Dispatcher dispatcher;
        private readonly Action<string> log;
        private readonly HookProc callback;
        private readonly WheelSteps steps = new WheelSteps();
        private IntPtr hook;
        private int generation;
        private bool masterEnabled, appEnabled;

        internal TaskbarWheelVolume(Dispatcher dispatcher, Action<string> log)
        {
            this.dispatcher = dispatcher;
            this.log = log;
            callback = OnMouse;
        }

        internal void SetEnabled(bool enabled, bool applications = false)
        {
            masterEnabled = enabled; appEnabled = applications;
            generation++; steps.Reset();
            AppWheelBridge.Cancel?.Invoke();
            if (!enabled && !applications) { Dispose(); return; }
            if (hook != IntPtr.Zero) return;
            hook = SetWindowsHookEx(14, callback, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero)
                log("Taskbar wheel volume hook failed: " + Marshal.GetLastWin32Error());
        }

        public void Dispose()
        {
            generation++;
            AppWheelBridge.Cancel?.Invoke();
            steps.Reset();
            if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
        }

        private IntPtr OnMouse(int code, IntPtr message, IntPtr data)
        {
            try
            {
                if (code >= 0 && message.ToInt64() == 0x020A && hook != IntPtr.Zero)
                {
                    var mouse = Marshal.PtrToStructure<MouseData>(data);
                    var window = TaskbarAt(mouse.Point.X, mouse.Point.Y);
                    if ((mouse.Flags & 1) == 0 && appEnabled && ShiftOnly() && window != IntPtr.Zero && AppWheelBridge.Adjust != null)
                    {
                        steps.Reset();
                        // Only enqueue coordinates/delta in the hook. UIA and audio COM run off-thread.
                        AppWheelBridge.Adjust(window, mouse.Point.X, mouse.Point.Y, unchecked((short)(mouse.Data >> 16)));
                        return new IntPtr(1);
                    }
                    if (masterEnabled && (mouse.Flags & 1) == 0 && !Modified() && window != IntPtr.Zero && !dispatcher.HasShutdownStarted)
                    {
                        int count = steps.Add(unchecked((short)(mouse.Data >> 16)), window, Environment.TickCount64);
                        int requestGeneration = generation;
                        if (count != 0)
                            dispatcher.BeginInvoke(new Action(() =>
                            {
                                if (requestGeneration != generation || hook == IntPtr.Zero) return;
                                var shell = GetShellWindow();
                                if (shell == IntPtr.Zero) return;
                                int command = count > 0 ? 10 : 9; // APPCOMMAND_VOLUME_UP / DOWN
                                for (int i = 0; i < Math.Abs(count); i++)
                                    if (!PostMessage(shell, 0x0319, window, new IntPtr((command | 0x8000) << 16)))
                                    { log("Taskbar wheel volume command failed: " + Marshal.GetLastWin32Error()); break; }
                            }));
                        // Consume only the wheel gesture claimed by this setting. Otherwise
                        // Windows may also scroll an app behind the taskbar. Clicks are untouched.
                        return new IntPtr(1);
                    }
                    steps.Reset();
                }
            }
            catch (Exception ex) { Debug.WriteLine("Taskbar wheel hook: " + ex.Message); }
            return CallNextHookEx(hook, code, message, data);
        }

        private static bool ShiftOnly()
        {
            if ((GetAsyncKeyState(0x10) & 0x8000) == 0) return false;
            foreach (int key in new[] { 1, 2, 4, 5, 6, 0x11, 0x12, 0x5B, 0x5C })
                if ((GetAsyncKeyState(key) & 0x8000) != 0) return false;
            return true;
        }

        private static bool Modified()
        {
            foreach (int key in new[] { 1, 2, 4, 5, 6, 0x10, 0x11, 0x12, 0x5B, 0x5C })
                if ((GetAsyncKeyState(key) & 0x8000) != 0) return true;
            return false;
        }

        // Also used by the read-only diagnostic; does not move the cursor or send input.
        internal static IntPtr TaskbarAt(int x, int y)
        {
            IntPtr hit = WindowFromPoint(new NativePoint { X = x, Y = y });
            IntPtr window = GetAncestor(hit, 2);
            var name = new StringBuilder(80);
            GetClassName(window, name, name.Capacity);
            GetWindowThreadProcessId(window, out uint shellProcess);
            GetWindowThreadProcessId(hit, out uint hitProcess);
            if (!WheelSteps.IsTaskbarSurface(name.ToString(), shellProcess, hitProcess) ||
                !IsWindowVisible(window) || !GetWindowRect(window, out var bounds) ||
                x < bounds.Left || x >= bounds.Right || y < bounds.Top || y >= bounds.Bottom)
                return IntPtr.Zero;
            // WindowFromPoint may still report the secondary tray HWND in its
            // clipped-out dynamic gap. Check the real GDI region explicitly.
            var region = CreateRectRgn(0, 0, 0, 0);
            if (region == IntPtr.Zero) return IntPtr.Zero;
            try
            {
                int kind = GetWindowRgn(window, region);
                return kind == 0 || PtInRegion(region, x - bounds.Left, y - bounds.Top) ? window : IntPtr.Zero;
            }
            finally { DeleteObject(region); }
        }

        [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out NativeRect bounds);
        [DllImport("user32.dll")] private static extern int GetWindowRgn(IntPtr window, IntPtr region);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
        [DllImport("gdi32.dll")] private static extern bool PtInRegion(IntPtr region, int x, int y);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr region);
        [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] private struct MouseData
        { public NativePoint Point; public uint Data, Flags, Time; public UIntPtr ExtraInfo; }
        private delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
        [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(NativePoint point);
        [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int count);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll", SetLastError = true)] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    }
}
