namespace MojaTuya.Heatmi
{
    public class HeatPumpModuleStatusParameter
    {
        public ushort Id { get; set; }

        public string Name { get; set; }

        public ushort Flags { get; set; }

        public byte Precision { get; set; }

        public byte UnitCode { get; set; }

        public ushort RawValue { get; set; }

        public decimal NumericValue { get; set; }

        public string Value { get; set; }

        public string Unit { get; set; }

        public string IdHex => $"{Id:X4}";

        public string FlagsHex => $"{Flags:X4}";

        public string UnitCodeHex => $"{UnitCode:X2}";

        public string RawValueHex => $"{RawValue:X4}";
    }
}