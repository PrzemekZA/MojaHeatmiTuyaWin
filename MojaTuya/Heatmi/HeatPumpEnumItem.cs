namespace MojaTuya.Heatmi
{
    public class HeatPumpEnumItem
    {
        public ushort Id { get; set; }
        public byte DictionaryId { get; set; }
        public int Index { get; set; }
        public string Name { get; set; }

        public string IdHex => Id.ToString("X4");
        public string DictionaryIdHex => DictionaryId.ToString("X2");
    }
}