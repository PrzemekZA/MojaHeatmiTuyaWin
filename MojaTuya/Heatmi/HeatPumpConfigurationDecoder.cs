using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MojaTuya.Heatmi
{
    public static class HeatPumpConfigurationDecoder
    {
        private static ushort ReadUInt16(byte[] data, int offset)
        {
            return (ushort)((data[offset] << 8) | data[offset + 1]);
        }

        public static List<HeatPumpParameterGroup> DecodeGroupNames(IEnumerable<byte[]> pages)
        {
            var result = new List<HeatPumpParameterGroup>();

            foreach (byte[] data in pages.Where(x => x != null && x.Length >= 8 && x[6] == 0x01).OrderBy(x => x[5]))
            {
                int offset = 8;

                while (offset + 4 <= data.Length)
                {
                    ushort id = ReadUInt16(data, offset);
                    ushort nameLength = ReadUInt16(data, offset + 2);

                    if (id == 0 || id == 0xFFFF)
                        break;

                    offset += 4;

                    if (nameLength == 0 || nameLength % 2 != 0 || offset + nameLength > data.Length)
                        throw new FormatException($"Nieprawidłowa długość nazwy grupy 0x{id:X4}.");

                    string name = Encoding.BigEndianUnicode.GetString(data, offset, nameLength);

                    result.Add(new HeatPumpParameterGroup
                    {
                        Index = result.Count,
                        Id = id,
                        Name = name
                    });

                    offset += nameLength;
                }
            }

            return result;
        }

        public static void DecodeGroupFlags(IEnumerable<byte[]> pages, List<HeatPumpParameterGroup> groups)
        {
            var groupsById = groups.ToDictionary(x => x.Id);

            foreach (byte[] data in pages.Where(x => x != null && x.Length >= 8 && x[6] == 0x02).OrderBy(x => x[5]))
            {
                int offset = 8;

                while (offset + 4 <= data.Length)
                {
                    ushort id = ReadUInt16(data, offset);
                    ushort flags = ReadUInt16(data, offset + 2);

                    if (id == 0 || id == 0xFFFF)
                        break;

                    if (!groupsById.TryGetValue(id, out HeatPumpParameterGroup group))
                        throw new FormatException($"Nieznany identyfikator grupy 0x{id:X4}.");

                    group.Flags = flags;

                    offset += 4;
                }
            }
        }

        public static List<HeatPumpParameterGroup> DecodeGroups(HeatPumpResponseCollector collector, uint transactionId)
        {
            if (!collector.AreResponsesComplete(transactionId, new byte[] { 0x01, 0x02 }))
                throw new InvalidOperationException("Niekompletne definicje grup parametrów.");

            var namePages = collector.GetPages(transactionId, 0x01);
            var flagPages = collector.GetPages(transactionId, 0x02);

            var groups = DecodeGroupNames(namePages.Select(x => x.Data));

            DecodeGroupFlags(flagPages.Select(x => x.Data), groups);

            return groups;
        }

        public static Dictionary<byte, List<HeatPumpEnumItem>> DecodeEnumDictionary(IEnumerable<byte[]> pages)
        {
            var result = new Dictionary<byte, List<HeatPumpEnumItem>>();

            foreach (byte[] data in pages.Where(x => x != null && x.Length >= 9 && x[6] == 0x03).OrderBy(x => x[5]))
            {
                int offset = 9;

                while (offset + 4 <= data.Length)
                {
                    ushort id = ReadUInt16(data, offset);
                    byte nameLength = data[offset + 2];
                    byte dictionaryId = data[offset + 3];

                    if (id == 0 || id == 0xFFFF)
                        break;

                    offset += 4;

                    if (nameLength == 0 || nameLength % 2 != 0 || offset + nameLength > data.Length)
                        throw new FormatException($"Nieprawidłowa długość pozycji ENUM 0x{id:X4}.");

                    string name = Encoding.BigEndianUnicode.GetString(data, offset, nameLength);

                    if (!result.TryGetValue(dictionaryId, out List<HeatPumpEnumItem> items))
                    {
                        items = new List<HeatPumpEnumItem>();
                        result.Add(dictionaryId, items);
                    }

                    items.Add(new HeatPumpEnumItem
                    {
                        Id = id,
                        DictionaryId = dictionaryId,
                        Index = items.Count,
                        Name = name
                    });

                    offset += nameLength;
                }
            }

            return result;
        }

        public static HeatPumpConfiguration Decode(HeatPumpResponseCollector collector, uint transactionId)
        {
            if (!collector.AreResponsesComplete(transactionId, new byte[] { 0x01, 0x02, 0x03 }))
                throw new InvalidOperationException("Niekompletne definicje konfiguracji.");

            var enumPages = collector.GetPages(transactionId, 0x03);

            return new HeatPumpConfiguration
            {
                Groups = DecodeGroups(collector, transactionId),
                EnumDictionaries = DecodeEnumDictionary(enumPages.Select(x => x.Data)),
                ReadTime = DateTime.Now
            };
        }

        public static List<HeatPumpConfigurationParameter> DecodeParameterNames(IEnumerable<byte[]> pages, int groupIndex)
        {
            var result = new List<HeatPumpConfigurationParameter>();

            foreach (byte[] data in pages.Where(x => x != null && x.Length >= 9 && x[6] == 0x04).OrderBy(x => x[5]))
            {
                if (data[7] != groupIndex)
                    throw new FormatException("Nieprawidłowy indeks grupy parametrów.");

                int offset = 9;

                while (offset + 4 <= data.Length)
                {
                    ushort id = ReadUInt16(data, offset);
                    ushort nameLength = ReadUInt16(data, offset + 2);

                    if (id == 0 || id == 0xFFFF)
                        break;

                    offset += 4;

                    if (nameLength == 0 || nameLength % 2 != 0 || offset + nameLength > data.Length)
                        throw new FormatException($"Nieprawidłowa długość nazwy parametru 0x{id:X4}.");

                    string name = Encoding.BigEndianUnicode.GetString(data, offset, nameLength);

                    result.Add(new HeatPumpConfigurationParameter
                    {
                        GroupIndex = groupIndex,
                        Index = result.Count,
                        Id = id,
                        Name = name
                    });

                    offset += nameLength;
                }
            }

            return result;
        }

        public static void DecodeParameterValues(IEnumerable<byte[]> pages, int groupIndex, List<HeatPumpConfigurationParameter> parameters)
        {
            var parametersById = parameters.ToDictionary(x => x.Id);
            var receivedIds = new HashSet<ushort>();

            foreach (byte[] data in pages.Where(x => x != null && x.Length >= 9 && x[6] == 0x05).OrderBy(x => x[5]))
            {
                if (data[7] != groupIndex)
                    throw new FormatException("Nieprawidłowy indeks grupy parametrów.");

                int offset = 9;

                while (offset + 10 <= data.Length)
                {
                    ushort id = ReadUInt16(data, offset);

                    if (id == 0 || id == 0xFFFF)
                        break;

                    if (!parametersById.TryGetValue(id, out HeatPumpConfigurationParameter parameter))
                        throw new FormatException($"Nieznany parametr 0x{id:X4}.");

                    if (!receivedIds.Add(id))
                        throw new FormatException($"Powtórzony parametr 0x{id:X4}.");

                    parameter.Format = ReadUInt16(data, offset + 2);
                    parameter.RawValue = ReadUInt16(data, offset + 4);
                    parameter.RawMaxValue = ReadUInt16(data, offset + 6);
                    parameter.RawMinValue = ReadUInt16(data, offset + 8);

                    offset += 10;
                }
            }

            if (receivedIds.Count != parameters.Count)
                throw new FormatException($"Niekompletne wartości parametrów. Odebrano {receivedIds.Count} z {parameters.Count}.");
        }

        public static List<HeatPumpConfigurationParameter> DecodeParameterGroup(HeatPumpResponseCollector collector, uint transactionId, int groupIndex)
        {
            if (!collector.AreResponsesComplete(transactionId, new byte[] { 0x04, 0x05 }))
                throw new InvalidOperationException("Niekompletne dane grupy parametrów.");

            var namePages = collector.GetPages(transactionId, 0x04);
            var valuePages = collector.GetPages(transactionId, 0x05);

            var parameters = DecodeParameterNames(namePages.Select(x => x.Data), groupIndex);

            DecodeParameterValues(valuePages.Select(x => x.Data), groupIndex, parameters);

            int expectedCount = namePages[0].Data[8];

            if (parameters.Count != expectedCount)
                throw new FormatException($"Nieprawidłowa liczba parametrów. Oczekiwano {expectedCount}, odebrano {parameters.Count}.");

            return parameters;
        }

        public static void FormatNumericParameter(HeatPumpConfigurationParameter parameter)
        {
            parameter.Unit = string.Empty;

            switch (parameter.DataType)
            {
                case 0x01:
                    parameter.Unit = "°C";
                    parameter.Value = parameter.ScaledValue.ToString($"F{parameter.Precision}");
                    parameter.MinValue = parameter.ScaledMinValue.ToString($"F{parameter.Precision}");
                    parameter.MaxValue = parameter.ScaledMaxValue.ToString($"F{parameter.Precision}");
                    break;

                case 0x0D:
                    parameter.Value = parameter.RawValue.ToString();
                    parameter.MinValue = parameter.RawMinValue.ToString();
                    parameter.MaxValue = parameter.RawMaxValue.ToString();
                    parameter.Unit = "h";
                    break;

                case 0x0E:
                    parameter.Value = parameter.RawValue.ToString();
                    parameter.MinValue = parameter.RawMinValue.ToString();
                    parameter.MaxValue = parameter.RawMaxValue.ToString();
                    parameter.Unit = "min";
                    break;

                case 0x0F:
                    parameter.Value = parameter.SignedValue.ToString();
                    parameter.MinValue = parameter.SignedMinValue.ToString();
                    parameter.MaxValue = parameter.SignedMaxValue.ToString();
                    break;

                default:
                    parameter.Value = parameter.RawValue.ToString();
                    parameter.MinValue = parameter.RawMinValue.ToString();
                    parameter.MaxValue = parameter.RawMaxValue.ToString();
                    break;
            }
        }

        public static void FormatEnumParameter(HeatPumpConfigurationParameter parameter, HeatPumpConfiguration configuration)
        {
            byte dictionaryId = (byte)parameter.EnumDictionaryId;

            parameter.Unit = string.Empty;
            parameter.Value = configuration.GetEnumName(dictionaryId, parameter.RawValue) ?? parameter.RawValue.ToString();
            parameter.MinValue = configuration.GetEnumName(dictionaryId, parameter.RawMinValue) ?? parameter.RawMinValue.ToString();
            parameter.MaxValue = configuration.GetEnumName(dictionaryId, parameter.RawMaxValue) ?? parameter.RawMaxValue.ToString();
        }

        public static void FormatParameter(HeatPumpConfigurationParameter parameter, HeatPumpConfiguration configuration)
        {
            if (parameter.IsEnum && configuration != null)
                FormatEnumParameter(parameter, configuration);
            else
                FormatNumericParameter(parameter);
        }

        public static List<HeatPumpConfigurationParameter> DecodeParameterGroupValues(HeatPumpResponseCollector collector, uint transactionId, int groupIndex, HeatmiDictionary dictionary)
        {
            if (!collector.IsResponseComplete(transactionId, 0x05))
                throw new InvalidOperationException("Niekompletna odpowiedź z wartościami parametrów.");

            var parameters = dictionary.CreateParameterGroup(groupIndex);

            var valuePages = collector.GetPages(transactionId, 0x05);

            int expectedCount = valuePages[0].Data[8];

            if (parameters.Count != expectedCount)
                throw new InvalidOperationException($"Niezgodność liczby parametrów. Słownik: {parameters.Count}, pompa: {expectedCount}.");

            DecodeParameterValues(valuePages.Select(x => x.Data), groupIndex, parameters);

            return parameters;
        }
    }
}