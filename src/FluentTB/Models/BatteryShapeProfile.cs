namespace FluentTB
{
    public static class BatteryShapeProfile
    {
        public static bool OnBattery(bool available, byte ac, byte battery)
            => available && ac == 0 && battery != 255 && (battery & 128) == 0;

        public static Types.Settings Resolve(Types.Settings saved, bool onBattery)
        {
            var result = saved.Clone();
            if (onBattery && saved.BatteryProfileEnabled && saved.BatteryShape != null)
            {
                saved.BatteryShape.Apply(result);
                result.TaskbarShapeEnabled = saved.BatteryShapeEnabled;
                // One battery shape across displays. Normal monitor profiles are
                // retained in the saved settings and restored on AC power.
                result.MonitorShapes.Clear();
            }
            return result;
        }
    }
}
