using System;
using System.Runtime.InteropServices;

namespace FluentTB
{
    /// <summary>Runtime capabilities, independent of persisted user preferences.</summary>
    public sealed class PlatformCapabilities
    {
        public static PlatformCapabilities Current { get; } = ForVersion(
            Environment.OSVersion.Version.Major, Environment.OSVersion.Version.Build, RuntimeInformation.OSArchitecture);

        public bool IsSupported { get; }
        public bool IsWindows11 { get; }
        public bool IsWindows10Preview => IsSupported && !IsWindows11;
        public bool DynamicTaskbar => IsSupported && IsWindows11;
        public bool MediaFeatures => IsSupported && IsWindows11;

        private PlatformCapabilities(bool supported, bool windows11)
        { IsSupported = supported; IsWindows11 = windows11; }

        public static PlatformCapabilities ForVersion(int major, int build, Architecture architecture)
        {
            bool windows11 = major >= 10 && build >= 22000;
            bool supported = windows11 && (architecture == Architecture.X64 || architecture == Architecture.Arm64) ||
                major == 10 && (build == 19044 || build == 19045) && architecture == Architecture.X64;
            return new PlatformCapabilities(supported, windows11);
        }

        public Types.Settings EffectiveSettings(Types.Settings saved)
        {
            var settings = saved.Clone();
            settings.IsWindows11 = IsWindows11;
            if (!DynamicTaskbar)
            {
                settings.IsDynamic = false;
                settings.IsCentred = false;
                settings.ShowTrayOnHover = false;
                settings.ShowSegmentsOnHover = false;
            }
            return settings;
        }
    }
}
