using System;

namespace FluentTB
{
    internal sealed class WheelSteps
    {
        private int remainder;
        private IntPtr previousWindow;
        private long previousTime;
        internal static bool IsTaskbarSurface(string rootClass, uint shellProcess, uint hitProcess) =>
            shellProcess != 0 && hitProcess == shellProcess &&
            (rootClass == "Shell_TrayWnd" || rootClass == "Shell_SecondaryTrayWnd");

        internal void Reset() { remainder = 0; previousWindow = IntPtr.Zero; }
        internal int Add(int delta, IntPtr window, long time)
        {
            if (window != previousWindow || time - previousTime > 750) remainder = 0;
            previousWindow = window;
            previousTime = time;
            int total = remainder + Math.Clamp(delta, -1200, 1200);
            remainder = total % 120;
            return total / 120;
        }
    }
}
