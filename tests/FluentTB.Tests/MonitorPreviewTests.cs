using System;
using Newtonsoft.Json;
namespace FluentTB.Tests
{
    internal static class MonitorPreviewTests
    {
        public static int Run()
        {
            int count = 0;
            void Check(bool value, string message) { count++; if (!value) throw new Exception(message); }
            var saved = new Types.Settings { MarginBasic = 3, CornerRadius = 7, IsDynamic = true };
            var secondary = new MonitorShape { MarginBasic = -384, MarginTop = 4, MarginBottom = 8, MarginLeft = 2, MarginRight = 9, CornerRadius = 20, IsDynamic = false };
            saved.MonitorShapes["monitor-A"] = secondary;
            var a = MonitorShape.Resolve(saved, "monitor-A");
            var b = MonitorShape.Resolve(saved, "monitor-B");
            Check(a.CornerRadius == 20 && !a.IsDynamic && a.MarginBasic == -384, "Per-display shape and mode");
            Check(b.CornerRadius == 7 && b.IsDynamic && b.MarginBasic == 3, "Unconfigured display inherits defaults");
            Check(a.MarginTop == 4 && a.MarginBottom == 8 && a.MarginLeft == 2 && a.MarginRight == 9, "Independent margins preserved");
            a.MonitorShapes["monitor-A"].CornerRadius = 99;
            Check(saved.MonitorShapes["monitor-A"].CornerRadius == 20, "Worker edits cannot mutate stored profiles");
            var roundtrip = JsonConvert.DeserializeObject<Types.Settings>(JsonConvert.SerializeObject(saved));
            Check(MonitorShape.Resolve(roundtrip, "monitor-A").CornerRadius == 20, "Profile survives save and reconnect");
            var old = JsonConvert.DeserializeObject<Types.Settings>("{\"CornerRadius\":7,\"MarginBasic\":3}");
            Check(MonitorShape.Resolve(old, "monitor-A").MarginBasic == 3 && !old.TaskbarAppWheelVolumeEnabled, "Legacy settings and disabled app-wheel default");
            saved.MonitorShapes["monitor-A"].IsDynamic = true;
            Check(!PlatformCapabilities.ForVersion(10, 19045, System.Runtime.InteropServices.Architecture.X64).EffectiveSettings(MonitorShape.Resolve(saved, "monitor-A")).IsDynamic, "Monitor override cannot bypass Windows 10 restriction");
            var preview = new SettingsPreview();
            preview.Begin(saved, 100);
            saved.MonitorShapes["monitor-A"].CornerRadius = 90;
            Check(preview.Baseline.MonitorShapes["monitor-A"].CornerRadius == 20, "Preview baseline is deeply isolated");
            preview.Begin(saved, 200);
            Check(preview.Baseline.MonitorShapes["monitor-A"].CornerRadius == 20, "Repeated edits retain original rollback state");
            Check(!preview.IsExpired(15199) && preview.IsExpired(15200), "Timeout is fifteen seconds since latest edit");
            var restored = preview.Cancel();
            Check(restored.MonitorShapes["monitor-A"].CornerRadius == 20 && !preview.IsActive, "Cancel restores original profiles");
            Check(preview.Cancel() == null, "Cancel is idempotent");
            preview.Begin(restored, 20000); preview.Confirm();
            Check(!preview.IsActive && preview.Previous.CornerRadius == 7, "Confirm preserves previous confirmed settings");
            Check(!preview.IsExpired(999999), "Confirmed state does not expire later");
            return count;
        }
    }
}
