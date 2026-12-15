using System;
using System.Runtime.InteropServices;
using Newtonsoft.Json;

namespace FluentTB.Tests
{
    internal static class PlatformTests
    {
        public static int Run()
        {
            int checks = 0;
            void Check(bool condition) { checks++; if (!condition) throw new Exception("Platform policy check " + checks); }
            foreach (int build in new[] { 17763, 19041, 19043, 19044, 19045, 22000, 22631, 26200 })
            foreach (Architecture arch in new[] { Architecture.X86, Architecture.X64, Architecture.Arm, Architecture.Arm64 })
            {
                var platform = PlatformCapabilities.ForVersion(10, build, arch);
                bool win11 = build >= 22000;
                bool supported = win11 ? arch == Architecture.X64 || arch == Architecture.Arm64 :
                    arch == Architecture.X64 && (build == 19044 || build == 19045);
                Check(platform.IsSupported == supported);
                Check(platform.IsWindows10Preview == (supported && !win11));
                Check(platform.DynamicTaskbar == (supported && win11));
                Check(platform.MediaFeatures == (supported && win11));
                var saved = new Types.Settings { IsDynamic = true, IsCentred = true,
                    ShowTrayOnHover = true, ShowSegmentsOnHover = true, MarginBasic = 8, CornerRadius = 11 };
                string before = JsonConvert.SerializeObject(saved);
                var effective = platform.EffectiveSettings(saved);
                Check(!ReferenceEquals(saved, effective));
                Check(effective.IsDynamic == (supported && win11));
                Check(effective.IsCentred == (supported && win11));
                Check(effective.ShowTrayOnHover == (supported && win11));
                Check(effective.ShowSegmentsOnHover == (supported && win11));
                Check(effective.MarginBasic == 8 && effective.CornerRadius == 11);
                Check(JsonConvert.SerializeObject(saved) == before);
            }
            Check(!PlatformCapabilities.ForVersion(6, 19045, Architecture.X64).IsSupported);
            return checks;
        }
    }
}
