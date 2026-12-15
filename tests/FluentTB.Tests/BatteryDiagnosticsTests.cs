using System;
using System.IO;
using System.Security.Cryptography;
using Newtonsoft.Json;
namespace FluentTB.Tests
{
    internal static class BatteryDiagnosticsTests
    {
        public static int Run()
        {
            int checks = 0;
            void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
            Check(BatteryShapeProfile.OnBattery(true, 0, 1), "Known battery power");
            Check(!BatteryShapeProfile.OnBattery(false, 0, 1), "Unavailable power reading must not activate profile");
            Check(!BatteryShapeProfile.OnBattery(true, 0, 128), "Desktop has no battery");
            Check(!BatteryShapeProfile.OnBattery(true, 0, 255), "Unknown battery status");
            Check(!BatteryShapeProfile.OnBattery(true, 255, 1), "Unknown AC status");
            Check(!BatteryShapeProfile.OnBattery(true, 1, 1), "Connected power restores defaults");
            var saved = new Types.Settings { MarginBasic = 3, CornerRadius = 7, IsDynamic = true, BatteryProfileEnabled = true,
                BatteryShapeEnabled = false, BatteryShape = new MonitorShape { MarginBasic = 6, CornerRadius = 12, IsDynamic = false } };
            saved.MonitorShapes["display"] = new MonitorShape { MarginBasic = 5, CornerRadius = 8 };
            string original = JsonConvert.SerializeObject(saved);
            var battery = BatteryShapeProfile.Resolve(saved, true);
            Check(!battery.TaskbarShapeEnabled && battery.MarginBasic == 6 && !battery.IsDynamic && battery.MonitorShapes.Count == 0, "Battery shape overrides monitors without disabling other features");
            var ac = BatteryShapeProfile.Resolve(saved, false);
            Check(ac.TaskbarShapeEnabled && ac.MarginBasic == 3 && ac.MonitorShapes.Count == 1 && ac.IsDynamic, "AC restores saved monitor defaults");
            Check(original == JsonConvert.SerializeObject(saved), "Switching power never mutates saved profiles");
            battery.BatteryShape.CornerRadius = 99;
            Check(saved.BatteryShape.CornerRadius == 12, "Battery settings are deeply cloned");
            var old = JsonConvert.DeserializeObject<Types.Settings>("{}");
            Check(!old.BatteryProfileEnabled && BatteryShapeProfile.Resolve(old, true).TaskbarShapeEnabled, "Legacy settings opt out");
            var roundtrip = JsonConvert.DeserializeObject<Types.Settings>(original);
            Check(BatteryShapeProfile.Resolve(roundtrip, true).MarginBasic == 6, "Battery profile JSON round trip");
            saved.BatteryProfileEnabled = false;
            Check(BatteryShapeProfile.Resolve(saved, true).MarginBasic == 3, "Disabled profile has no effect");
            saved.BatteryProfileEnabled = true;
            var preview = new SettingsPreview(); preview.Begin(saved, 0); saved.BatteryShape.CornerRadius = 42;
            Check(preview.Cancel().BatteryShape.CornerRadius == 12, "Preview rollback includes battery profile");
            var folder = Path.Combine(Path.GetTempPath(), "FluentTB-health-" + Guid.NewGuid()); Directory.CreateDirectory(folder);
            try {
                Check(InstallationHealth.Check(folder).Contains("unavailable"), "Old build without manifest");
                string file = Path.Combine(folder, "sample.dll"); File.WriteAllText(file, "expected");
                var inventory = new[] { new InstallationHealth.Entry { Path = "sample.dll", SHA256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))) } };
                string manifest = Path.Combine(folder, "installation-files.json"); File.WriteAllText(manifest, JsonConvert.SerializeObject(inventory));
                Check(InstallationHealth.Check(folder).Contains("missing/changed: 0"), "Healthy payload");
                File.WriteAllText(file, "changed");
                Check(InstallationHealth.Check(folder).Contains("Changed: sample.dll"), "Changed runtime is identified");
                File.Delete(file);
                Check(InstallationHealth.Check(folder).Contains("Missing: sample.dll"), "Missing runtime is identified");
                Check(!InstallationHealth.Check(folder).Contains(folder), "Export excludes absolute installation path");
                inventory[0].Path = "../private.txt"; File.WriteAllText(manifest, JsonConvert.SerializeObject(inventory));
                Check(InstallationHealth.Check(folder).Contains("Invalid"), "Manifest path traversal is rejected");
                File.WriteAllText(manifest, "not JSON");
                Check(InstallationHealth.Check(folder).Contains("could not complete"), "Malformed manifest does not crash diagnostics");
                File.Delete(manifest);
            } finally { Directory.Delete(folder); }
            return checks;
        }
    }
}
