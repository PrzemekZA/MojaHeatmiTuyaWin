using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Globalization;

namespace MojaTuya.Heatmi
{
    public static class HeatPumpSystemStatusDecoder
    {
        private static ushort ReadUInt16(byte[] data, int offset)
        {
            return (ushort)((data[offset] << 8) | data[offset + 1]);
        }

        public static Dictionary<ushort, string> DecodeDictionary(IEnumerable<byte[]> pages)
        {
            var result = new Dictionary<ushort, string>();

            foreach (byte[] data in pages)
            {
                if (data == null || data.Length < 9 || data[6] != 0x0D)
                    continue;

                int offset = 9;

                while (offset + 4 <= data.Length)
                {
                    ushort id = ReadUInt16(data, offset);
                    ushort length = ReadUInt16(data, offset + 2);

                    if (id == 0 || id == 0xFFFF || length == 0)
                        break;

                    offset += 4;

                    if (length % 2 != 0 || offset + length > data.Length)
                        break;

                    string name = Encoding.BigEndianUnicode.GetString(data, offset, length);

                    result[id] = name;

                    offset += length;
                }
            }

            return result;
        }


        public static List<HeatPumpStatusParameter> DecodeDefinitions(IEnumerable<byte[]> pages)
        {
            var result = new List<HeatPumpStatusParameter>();

            foreach (byte[] data in pages.OrderBy(x => x[5]))
            {
                if (data == null || data.Length < 9 || data[6] != 0x0B)
                    continue;

                int offset = 9;

                while (offset + 2 <= data.Length)
                {
                    ushort format = ReadUInt16(data, offset);

                    if (format == 0xFFFF || format == 0)
                        break;

                    if (offset + 6 > data.Length)
                        break;

                    ushort rawValue = ReadUInt16(data, offset + 2);
                    ushort nameLength = ReadUInt16(data, offset + 4);

                    offset += 6;

                    if (nameLength == 0 || nameLength % 2 != 0 || offset + nameLength > data.Length)
                        break;

                    string name = Encoding.BigEndianUnicode.GetString(data, offset, nameLength);

                    result.Add(new HeatPumpStatusParameter
                    {
                        Index = result.Count + 1,
                        Name = name,
                        Format = format,
                        RawValue = rawValue,
                        Value = string.Empty,
                        Unit = string.Empty
                    });

                    offset += nameLength;
                }
            }

            return result;
        }

        public static void DecodeValues(IEnumerable<byte[]> pages, List<HeatPumpStatusParameter> parameters)
        {
            int parameterIndex = 0;

            foreach (byte[] data in pages.OrderBy(x => x[5]))
            {
                if (data == null || data.Length < 9 || data[6] != 0x0C)
                    continue;

                int offset = 9;

                while (offset + 2 <= data.Length)
                {
                    ushort format = ReadUInt16(data, offset);

                    if (format == 0xFFFF || format == 0)
                        break;

                    if (offset + 4 > data.Length)
                        throw new FormatException("Niekompletna wartość statusu systemu.");

                    if (parameterIndex >= parameters.Count)
                        throw new FormatException("Liczba wartości przekracza liczbę definicji.");

                    ushort rawValue = ReadUInt16(data, offset + 2);

                    HeatPumpStatusParameter parameter = parameters[parameterIndex];

                    if (parameter.Format != format)
                        throw new FormatException($"Niezgodny format parametru {parameter.Name}.");

                    parameter.RawValue = rawValue;

                    parameterIndex++;
                    offset += 4;
                }
            }

            if (parameterIndex != parameters.Count)
                throw new FormatException($"Odebrano {parameterIndex} wartości dla {parameters.Count} parametrów.");
        }

        private static void FormatParameter(HeatPumpStatusParameter parameter, Dictionary<ushort, string> dictionary)
        {
            parameter.Unit = string.Empty;

            switch (parameter.Format)
            {
                case 0x0101:
                    short signedValue = unchecked((short)parameter.RawValue);
                    parameter.Value = (signedValue / 10.0).ToString("F1", CultureInfo.CurrentCulture);
                    parameter.Unit = "°C";
                    break;

                case 0xFFFE:
                    if (dictionary.TryGetValue(parameter.RawValue, out string text))
                        parameter.Value = text;
                    else
                        parameter.Value = $"0x{parameter.RawValue:X4}";
                    break;

                default:
                    parameter.Value = parameter.RawValue.ToString();
                    break;
            }
        }

        public static List<HeatPumpStatusParameter> Decode(HeatPumpResponseCollector collector, uint transactionId)
        {
            if (!collector.AreResponsesComplete(transactionId, new byte[] { 0x0B, 0x0C, 0x0D }))
                throw new InvalidOperationException("Niekompletna odpowiedź statusu systemu.");

            var dictionaryPages = collector.GetPages(transactionId, 0x0D).Select(x => x.Data);
            var definitionPages = collector.GetPages(transactionId, 0x0B).Select(x => x.Data);
            var valuePages = collector.GetPages(transactionId, 0x0C).Select(x => x.Data);

            Dictionary<ushort, string> dictionary = DecodeDictionary(dictionaryPages);

            List<HeatPumpStatusParameter> parameters = DecodeDefinitions(definitionPages);

            DecodeValues(valuePages, parameters);

            foreach (HeatPumpStatusParameter parameter in parameters)
            {
                FormatParameter(parameter, dictionary);
            }

            return parameters;
        }

        public static Dictionary<ushort, string> DecodeSystemStatusEnums(HeatPumpResponseCollector collector, uint transactionId)
        {
            if (!collector.IsResponseComplete(transactionId, 0x0D))
                throw new InvalidOperationException("Niekompletna odpowiedź słownika ENUM statusu systemu.");

            var pages = collector.GetPages(transactionId, 0x0D);

            return DecodeDictionary(pages.Select(x => x.Data));
        }

        public static List<HeatPumpStatusParameter> DecodeValuesOnly(HeatPumpResponseCollector collector, uint transactionId, HeatmiDictionary dictionary)
        {
            if (!collector.IsResponseComplete(transactionId, 0x0C))
                throw new InvalidOperationException("Niekompletna odpowiedź wartości statusu systemu.");

            var parameters = dictionary.CreateSystemStatusParameters();
            var valuePages = collector.GetPages(transactionId, 0x0C);

            DecodeValues(valuePages.Select(x => x.Data), parameters);

            foreach (var parameter in parameters)
            {
                if (parameter.Format == 0xFFFE && !dictionary.SystemStatusEnums.ContainsKey(parameter.RawValue))
                    throw new InvalidOperationException($"Brak definicji ENUM 0x{parameter.RawValue:X4} w słowniku.");

                FormatParameter(parameter, dictionary.SystemStatusEnums);
            }

            return parameters;
        }

    }
}