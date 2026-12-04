namespace MojaTuya.Heatmi
{
    public class HeatPumpParameterGroup
    {
        public int Index { get; set; }
        public ushort Id { get; set; }
        public string Name { get; set; }
        public ushort Flags { get; set; }

        public int Number => Index + 1;
        public string IdHex => Id.ToString("X4");
        public string FlagsHex => Flags.ToString("X4");
    }
}