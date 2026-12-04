namespace MojaTuya.Heatmi
{
    public class HeatPumpEnumValue
    {
        public byte DictionaryId { get; set; }
        public ushort Id { get; set; }
        public int Index { get; set; }
        public string Name { get; set; }

        public string DictionaryIdHex => DictionaryId.ToString("X2");
        public string IdHex => Id.ToString("X4");
    }
}