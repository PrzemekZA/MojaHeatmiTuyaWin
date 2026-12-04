namespace MojaTuya
{
    public class HeatPumpParameter
    {
        public int DpsId { get; set; }
        public int Offset { get; set; }
        public int Length { get; set; }
        public string Name { get; set; }
        public string HexValue { get; set; }
        public string Value { get; set; }
        public string Unit { get; set; }
        public bool IsConfirmed { get; set; }

        public string Status => IsConfirmed ? "Potwierdzony" : "Hipoteza";

        public string OffsetHex => $"0x{Offset:X2}";
    }
}