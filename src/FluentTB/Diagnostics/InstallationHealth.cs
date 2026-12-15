using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using Newtonsoft.Json;

namespace FluentTB
{
    public static class InstallationHealth
    {
        public sealed class Entry { public string Path { get; set; } public string SHA256 { get; set; } }
        // No settings, logs, user names, process titles or absolute paths enter the report.
        public static string Check(string directory)
        {
            var report = new StringBuilder();
            string root = System.IO.Path.GetFullPath(directory).TrimEnd(System.IO.Path.DirectorySeparatorChar) + System.IO.Path.DirectorySeparatorChar;
            string manifest = System.IO.Path.Combine(root, "installation-files.json");
            if (!File.Exists(manifest)) return "Installation manifest unavailable (older package or local build).";
            try
            {
                var entries = JsonConvert.DeserializeObject<Entry[]>(File.ReadAllText(manifest));
                if (entries == null || entries.Length == 0 || entries.Length > 4096) return "Invalid installation manifest.";
                int failures = 0;
                foreach (var item in entries)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.Path) || System.IO.Path.IsPathRooted(item.Path) || item.Path.Contains("..") || System.IO.Path.GetFileName(item.Path) != item.Path)
                        return "Invalid installation manifest path.";
                    string file = System.IO.Path.GetFullPath(System.IO.Path.Combine(root, item.Path));
                    if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return "Invalid installation manifest path.";
                    // Do not follow redirected files outside the installation when exporting diagnostics.
                    if (File.Exists(file) && (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                    { failures++; report.AppendLine("Redirected file: " + System.IO.Path.GetFileName(item.Path)); continue; }
                    if (!File.Exists(file)) { failures++; report.AppendLine("Missing: " + System.IO.Path.GetFileName(item.Path)); continue; }
                    using var stream = File.OpenRead(file);
                    string hash = Convert.ToHexString(SHA256.HashData(stream));
                    if (!string.Equals(hash, item.SHA256, StringComparison.OrdinalIgnoreCase))
                    { failures++; report.AppendLine("Changed: " + System.IO.Path.GetFileName(item.Path)); }
                }
                report.Insert(0, $"Installation files: {entries.Length}; missing/changed: {failures}\n");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is ArgumentException)
            { report.AppendLine("File check could not complete: " + ex.GetType().Name); }
            return report.ToString();
        }
    }
}
