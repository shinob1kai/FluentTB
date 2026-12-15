using System;
namespace FluentTB
{
    public sealed class SettingsPreview
    {
        public Types.Settings Baseline { get; private set; }
        public Types.Settings Previous { get; private set; }
        public bool IsActive => Baseline != null;
        public long Deadline { get; private set; }
        public void Begin(Types.Settings current, long now)
        {
            if (!IsActive) Baseline = current.Clone();
            Deadline = now + 15000;
        }
        public bool IsExpired(long now) => IsActive && now >= Deadline;
        public void Confirm() { if (IsActive) Previous = Baseline.Clone(); Baseline = null; }
        public Types.Settings Cancel()
        {
            var result = Baseline?.Clone(); Baseline = null; return result;
        }
    }
}
