namespace MojaTuya.Heatmi
{
    public class HeatPumpStatusParameter
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public ushort Format { get; set; }
        public ushort RawValue { get; set; }
        public string Value { get; set; }
        public string Unit { get; set; }

        public string FormatHex => $"{Format:X4}";
        public string RawValueHex => $"{RawValue:X4}";
    }
}