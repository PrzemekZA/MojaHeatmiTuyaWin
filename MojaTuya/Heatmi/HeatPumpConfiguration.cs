using System;
using System.Collections.Generic;
using System.Linq;

namespace MojaTuya.Heatmi
{
    public class HeatPumpConfiguration
    {
        public List<HeatPumpParameterGroup> Groups { get; set; } = new List<HeatPumpParameterGroup>();

        public Dictionary<byte, List<HeatPumpEnumItem>> EnumDictionaries { get; set; } = new Dictionary<byte, List<HeatPumpEnumItem>>();

        public DateTime ReadTime { get; set; }

        public bool IsLoaded => Groups.Count > 0 && EnumDictionaries.Count > 0;

        public int EnumItemCount => EnumDictionaries.Sum(x => x.Value.Count);

        public string GetEnumName(byte dictionaryId, int index)
        {
            if (EnumDictionaries.TryGetValue(dictionaryId, out List<HeatPumpEnumItem> items))
            {
                if (index >= 0 && index < items.Count)
                    return items[index].Name;
            }

            return null;
        }
    }
}