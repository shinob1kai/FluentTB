using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FluentTB
{
    public sealed class MonitorChoice
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public override string ToString() => Label;
    }

    public static class MonitorCatalog
    {
        public static MonitorChoice[] GetMonitors() => Screen.AllScreens.Select(s => new MonitorChoice {
            Key = KeyForDevice(s.DeviceName), Label = $"{s.DeviceName} · {s.Bounds.Width} × {s.Bounds.Height}" }).ToArray();
        public static string KeyForWindow(IntPtr window) => KeyForDevice(Screen.FromHandle(window).DeviceName);
        private static string KeyForDevice(string name)
        {
            var device = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
            // Interface name identifies the display instead of its changing DISPLAY1/2 ordinal.
            if (EnumDisplayDevices(name, 0, ref device, 1) && !string.IsNullOrWhiteSpace(device.Id))
                return device.Id;
            // Unknown/remote displays inherit global settings rather than store an unstable ordinal.
            return "";
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DisplayDevice
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
            public int Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplayDevices(string device, uint number, ref DisplayDevice info, uint flags);
    }
}
