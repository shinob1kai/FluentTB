using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace FluentTB
{
    internal sealed class PowerSource : IDisposable
    {
        private readonly Dispatcher dispatcher;
        private bool disposed;
        public bool OnBattery { get; private set; }
        public event Action Changed;
        public PowerSource(Dispatcher dispatcher)
        {
            this.dispatcher = dispatcher;
            Refresh();
            SystemEvents.PowerModeChanged += PowerChanged;
        }
        private void PowerChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (!disposed && !dispatcher.HasShutdownStarted)
                dispatcher.BeginInvoke(new Action(() => { if (!disposed) Refresh(); }));
        }
        private void Refresh()
        {
            bool available = GetSystemPowerStatus(out var status);
            bool next = BatteryShapeProfile.OnBattery(available, status.Ac, status.Battery);
            if (next == OnBattery) return;
            OnBattery = next; Changed?.Invoke();
        }
        public void Dispose() { disposed = true; SystemEvents.PowerModeChanged -= PowerChanged; }
        [StructLayout(LayoutKind.Sequential)] private struct Status
        { public byte Ac, Battery, Percent, Flags; public uint Remaining, Full; }
        [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out Status status);
    }
}
