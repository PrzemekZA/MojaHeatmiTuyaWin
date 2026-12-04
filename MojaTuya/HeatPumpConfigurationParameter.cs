namespace MojaTuya.Heatmi
{
    public class HeatPumpConfigurationParameterOLD
    {
        public int GroupIndex { get; set; }
        public int Index { get; set; }
        public ushort Id { get; set; }
        public string Name { get; set; }

        public byte DataType { get; set; }
        public byte Flags { get; set; }

        public ushort RawValue { get; set; }
        public ushort RawMinValue { get; set; }
        public ushort RawMaxValue { get; set; }

        public string Value { get; set; }
        public string MinValue { get; set; }
        public string MaxValue { get; set; }
        public string Unit { get; set; }

        public bool? IsReadOnly { get; set; }
        public bool? IsVisible { get; set; }

        public int GroupNumber => GroupIndex + 1;
        public int Number => Index + 1;

        public string IdHex => Id.ToString("X4");
        public string DataTypeHex => DataType.ToString("X2");
        public string FlagsHex => Flags.ToString("X2");
        public string RawValueHex => RawValue.ToString("X4");
        public string RawMinValueHex => RawMinValue.ToString("X4");
        public string RawMaxValueHex => RawMaxValue.ToString("X4");
    }
}