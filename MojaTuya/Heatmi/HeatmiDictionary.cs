using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace MojaTuya.Heatmi
{
    public class HeatmiDictionary
    {
        public int SchemaVersion { get; set; } = 1;

        public string DeviceId { get; set; }

        public string ModelId { get; set; }

        public string FirmwareVersion { get; set; }

        public string Language { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;


        // Nazwy grup parametrów
        public Dictionary<int, HeatmiTextDefinition> GroupNames { get; set; } = new Dictionary<int, HeatmiTextDefinition>();


        // Słowniki ENUM parametrów konfiguracyjnych
        public Dictionary<byte, List<HeatmiTextDefinition>> EnumDictionaries { get; set; } = new Dictionary<byte, List<HeatmiTextDefinition>>();


        // Definicje parametrów poszczególnych grup
        public Dictionary<int, List<HeatmiTextDefinition>> ParameterGroups { get; set; } = new Dictionary<int, List<HeatmiTextDefinition>>();


        // Definicje statusu systemu
        public List<HeatmiSystemStatusDefinition> SystemStatusNames { get; set; } = new List<HeatmiSystemStatusDefinition>();


        // Słownik ENUM statusu systemu
        public Dictionary<ushort, string> SystemStatusEnums { get; set; } = new Dictionary<ushort, string>();


        // Definicje statusu modułu
        public Dictionary<ushort, string> ModuleStatusNames { get; set; } = new Dictionary<ushort, string>();


        // Definicje statystyk energii
        public Dictionary<ushort, string> EnergyStatisticsNames { get; set; } = new Dictionary<ushort, string>();


        // Opisy kodów błędów
        public Dictionary<ushort, string> ErrorDescriptions { get; set; } = new Dictionary<ushort, string>();


        // Informacje o kompletności słowników
        public HashSet<string> CompletedSections { get; set; } = new HashSet<string>();

        [JsonIgnore]
        public int EnumItemCount => EnumDictionaries.Sum(x => x.Value.Count);

        [JsonIgnore]
        public bool HasConfigurationDefinitions => IsSectionComplete("GroupNames") && IsSectionComplete("EnumDictionaries") && GroupNames.Count > 0 && EnumDictionaries.Count > 0;

        [JsonIgnore]
        public bool HasSystemStatusDefinitions => IsSectionComplete("SystemStatusNames") && IsSectionComplete("SystemStatusEnums") && SystemStatusNames.Count > 0;

        public bool IsSectionComplete(string section)
        {
            return CompletedSections.Contains(section);
        }

        public void MarkSectionComplete(string section)
        {
            CompletedSections.Add(section);
        }

        public void InvalidateSection(string section)
        {
            CompletedSections.Remove(section);
        }

        public bool HasParameterGroup(int groupIndex)
        {
            return IsSectionComplete($"ParameterGroup_{groupIndex}") && ParameterGroups.TryGetValue(groupIndex, out var parameters) && parameters.Count > 0;
        }

        [JsonIgnore]
        public int ParameterCount => ParameterGroups.Sum(x => x.Value.Count);

        public void UpdateConfigurationDefinitions(HeatPumpConfiguration configuration)
        {
            GroupNames = configuration.Groups.ToDictionary(x => x.Index, x => new HeatmiTextDefinition
            {
                Id = x.Id,
                Index = x.Index,
                Name = x.Name
            });

            EnumDictionaries = configuration.EnumDictionaries.ToDictionary(x => x.Key, x => x.Value.Select(item => new HeatmiTextDefinition
            {
                Id = item.Id,
                Index = item.Index,
                Name = item.Name
            }).ToList());

            MarkSectionComplete("GroupNames");
            MarkSectionComplete("EnumDictionaries");
        }

        public HeatPumpConfiguration CreateConfiguration()
        {
            if (!HasConfigurationDefinitions)
                throw new InvalidOperationException("Słownik definicji konfiguracji jest niekompletny.");

            return new HeatPumpConfiguration
            {
                Groups = GroupNames.Values.OrderBy(x => x.Index).Select(x => new HeatPumpParameterGroup
                {
                    Id = x.Id,
                    Index = x.Index,
                    Name = x.Name
                }).ToList(),

                EnumDictionaries = EnumDictionaries.ToDictionary(x => x.Key, x => x.Value.OrderBy(item => item.Index).Select(item => new HeatPumpEnumItem
                {
                    Id = item.Id,
                    DictionaryId = x.Key,
                    Index = item.Index,
                    Name = item.Name
                }).ToList()),

                ReadTime = UpdatedAt.ToLocalTime()
            };
        }
        public void UpdateParameterGroup(int groupIndex, List<HeatPumpConfigurationParameter> parameters)
        {
            ParameterGroups[groupIndex] = parameters.OrderBy(x => x.Index).Select(x => new HeatmiTextDefinition
            {
                Id = x.Id,
                Index = x.Index,
                Name = x.Name
            }).ToList();

            MarkSectionComplete($"ParameterGroup_{groupIndex}");
        }

        public List<HeatPumpConfigurationParameter> CreateParameterGroup(int groupIndex)
        {
            if (!HasParameterGroup(groupIndex))
                throw new InvalidOperationException($"Brak kompletnych definicji grupy {groupIndex + 1:D2}.");

            return ParameterGroups[groupIndex].OrderBy(x => x.Index).Select(x => new HeatPumpConfigurationParameter
            {
                GroupIndex = groupIndex,
                Index = x.Index,
                Id = x.Id,
                Name = x.Name
            }).ToList();
        }

        public void UpdateSystemStatusDefinitions(List<HeatPumpStatusParameter> parameters, Dictionary<ushort, string> enumDictionary)
        {
            SystemStatusNames = parameters.OrderBy(x => x.Index).Select(x => new HeatmiSystemStatusDefinition
            {
                Index = x.Index,
                Name = x.Name,
                Format = x.Format
            }).ToList();

            SystemStatusEnums = new Dictionary<ushort, string>(enumDictionary);

            MarkSectionComplete("SystemStatusNames");
            MarkSectionComplete("SystemStatusEnums");
        }

        public List<HeatPumpStatusParameter> CreateSystemStatusParameters()
        {
            if (!HasSystemStatusDefinitions)
                throw new InvalidOperationException("Brak kompletnych definicji statusu systemu.");

            return SystemStatusNames.OrderBy(x => x.Index).Select(x => new HeatPumpStatusParameter
            {
                Index = x.Index,
                Name = x.Name,
                Format = x.Format
            }).ToList();
        }

        [JsonIgnore]
        public bool HasModuleStatusDefinitions => IsSectionComplete("ModuleStatusNames") && ModuleStatusNames.Count > 0;

        public void UpdateModuleStatusDefinitions(Dictionary<ushort, string> definitions)
        {
            ModuleStatusNames = new Dictionary<ushort, string>(definitions);

            MarkSectionComplete("ModuleStatusNames");
        }

    }
}