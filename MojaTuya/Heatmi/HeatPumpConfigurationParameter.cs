namespace MojaTuya.Heatmi
{
    public class HeatPumpConfigurationParameter
    {
        public int GroupIndex { get; set; }
        public int Index { get; set; }

        public ushort Id { get; set; }
        public string Name { get; set; }

        public ushort Format { get; set; }

        public ushort RawValue { get; set; }
        public ushort RawMinValue { get; set; }
        public ushort RawMaxValue { get; set; }

        public byte DataType => (byte)(Format & 0xFF);
        public ushort Flags => (ushort)(Format & 0xFF00);

        public int Number => Index + 1;
        public int GroupNumber => GroupIndex + 1;

        public string IdHex => Id.ToString("X4");
        public string FormatHex => Format.ToString("X4");
        public string FlagsHex => Flags.ToString("X4");
        public string DataTypeHex => DataType.ToString("X2");
        public string RawValueHex => RawValue.ToString("X4");

        public string Value { get; set; }
        public string MinValue { get; set; }
        public string MaxValue { get; set; }
        public string Unit { get; set; }

        public bool IsEnum => DataType >= 0x20;

        public int EnumDictionaryId => IsEnum ? DataType - 0x20 : -1;

        public short SignedValue => unchecked((short)RawValue);
        public short SignedMinValue => unchecked((short)RawMinValue);
        public short SignedMaxValue => unchecked((short)RawMaxValue);


        public int Precision => (Flags & 0x0100) != 0 ? 1 : 0;

        public decimal Scale => Precision == 1 ? 10m : 1m;

        public decimal ScaledValue => SignedValue / Scale;

        public decimal ScaledMinValue => SignedMinValue / Scale;

        public decimal ScaledMaxValue => SignedMaxValue / Scale;

        public bool IsReadOnly => (Flags & 0x0800) != 0;

        public bool IsVisible => (Flags & 0x0400) == 0;
    }
}