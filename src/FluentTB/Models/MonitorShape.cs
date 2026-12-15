namespace FluentTB
{
    public sealed class MonitorShape
    {
        public int CornerRadius { get; set; }
        public int MarginBasic { get; set; }
        public int MarginTop { get; set; }
        public int MarginBottom { get; set; }
        public int MarginLeft { get; set; }
        public int MarginRight { get; set; }
        public bool IsDynamic { get; set; }
        public MonitorShape Clone() => (MonitorShape)MemberwiseClone();
        public static MonitorShape From(Types.Settings s) => new MonitorShape {
            CornerRadius = s.CornerRadius, MarginBasic = s.MarginBasic,
            MarginTop = s.MarginTop, MarginBottom = s.MarginBottom,
            MarginLeft = s.MarginLeft, MarginRight = s.MarginRight, IsDynamic = s.IsDynamic };
        public void Apply(Types.Settings s)
        {
            s.CornerRadius = System.Math.Clamp(CornerRadius, 0, 100);
            s.MarginBasic = MarginBasic == -384 ? -384 : System.Math.Clamp(MarginBasic, -100, 100);
            s.MarginTop = System.Math.Clamp(MarginTop, -100, 100);
            s.MarginBottom = System.Math.Clamp(MarginBottom, -100, 100);
            s.MarginLeft = System.Math.Clamp(MarginLeft, -100, 100);
            s.MarginRight = System.Math.Clamp(MarginRight, -100, 100);
            s.IsDynamic = IsDynamic;
        }
        public static Types.Settings Resolve(Types.Settings saved, string monitorKey)
        {
            var result = saved.Clone();
            if (!string.IsNullOrEmpty(monitorKey) && saved.MonitorShapes != null &&
                saved.MonitorShapes.TryGetValue(monitorKey, out var shape)) shape?.Apply(result);
            return result;
        }
    }
}
