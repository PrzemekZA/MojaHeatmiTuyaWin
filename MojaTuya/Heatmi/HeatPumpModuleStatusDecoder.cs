using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace MojaTuya.Heatmi
{
    public static class HeatPumpModuleStatusDecoder
    {
        private static ushort ReadUInt16(byte[] data, int offset)
        {
            return (ushort)((data[offset] << 8) | data[offset + 1]);
        }

        public static Dictionary<ushort, string> DecodeDefinitions(IEnumerable<byte[]> pages)
        {
            var result = new Dictionary<ushort, string>();

            foreach (byte[] data in pages.Where(x => x != null && x.Length >= 9 && x[6] == 0x06).OrderBy(x => x[5]))
            {
                int offset = 9;

                while (offset + 4 <= data.Length)
                {
                    ushort id = ReadUInt16(data, offset);
                    ushort nameLength = ReadUInt16(data, offset + 2);

                    if (id == 0x0000 || id == 0xFFFF)
                        break;

                    offset += 4;

                    if (nameLength == 0 || nameLength % 2 != 0 || offset + nameLength > data.Length)
                        throw new FormatException($"Invalid module parameter definition: {id:X4}");

                    string name = Encoding.BigEndianUnicode.GetString(data, offset, nameLength);

                    result[id] = name;

                    offset += nameLength;
                }
            }

            return result;
        }

        private static string GetUnit(byte unitCode)
        {
            switch (unitCode)
            {
                case 0x00: return "";
                case 0x01: return "°C";
                case 0x03: return "A";
                case 0x05: return "bar";
                case 0x06: return "%";
                case 0x08: return "rps";
                case 0x09: return "rpm";
                case 0x10: return "step";
                case 0x11: return "V";
                case 0x16: return "l/h";
                default: return $"0x{unitCode:X2}";
            }
        }

        private static decimal DecodeNumericValue(ushort rawValue, byte precision, byte unitCode)
        {
            decimal value = unitCode == 0x01 ? (decimal)unchecked((short)rawValue) : rawValue;

            for (int i = 0; i < precision; i++)
                value /= 10m;

            return value;
        }

        public static List<HeatPumpModuleStatusParameter> DecodeValues(IEnumerable<byte[]> pages, Dictionary<ushort, string> definitions)
        {
            var result = new List<HeatPumpModuleStatusParameter>();

            foreach (byte[] data in pages.Where(x => x != null && x.Length >= 9 && x[6] == 0x07).OrderBy(x => x[5]))
            {
                int offset = 9;

                while (offset + 8 <= data.Length)
                {
                    ushort id = ReadUInt16(data, offset);

                    if (id == 0x0000 || id == 0xFFFF)
                        break;

                    ushort flags = ReadUInt16(data, offset + 2);
                    byte precision = data[offset + 4];
                    byte unitCode = data[offset + 5];
                    ushort rawValue = ReadUInt16(data, offset + 6);

                    if (precision > 6)
                        throw new FormatException($"Invalid precision for module parameter {id:X4}: {precision}");

                    if (!definitions.TryGetValue(id, out string name))
                        name = $"Unknown parameter 0x{id:X4}";

                    decimal numericValue = DecodeNumericValue(rawValue, precision, unitCode);

                    result.Add(new HeatPumpModuleStatusParameter
                    {
                        Id = id,
                        Name = name,
                        Flags = flags,
                        Precision = precision,
                        UnitCode = unitCode,
                        RawValue = rawValue,
                        NumericValue = numericValue,
                        Value = numericValue.ToString($"F{precision}", CultureInfo.CurrentCulture),
                        Unit = GetUnit(unitCode)
                    });

                    offset += 8;
                }
            }

            return result;
        }

        public static List<HeatPumpModuleStatusParameter> Decode(HeatPumpResponseCollector collector, uint transactionId)
        {
            if (!collector.AreResponsesComplete(transactionId, new byte[] { 0x06, 0x07 }))
                throw new InvalidOperationException($"Incomplete module status response: {transactionId:X8}");

            var definitionPages = collector.GetPages(transactionId, 0x06).Select(x => x.Data);
            var valuePages = collector.GetPages(transactionId, 0x07).Select(x => x.Data);

            var definitions = DecodeDefinitions(definitionPages);
            var parameters = DecodeValues(valuePages, definitions);

            return parameters;
        }

        public static Dictionary<ushort, string> DecodeModuleStatusDefinitions(HeatPumpResponseCollector collector, uint transactionId)
        {
            if (!collector.IsResponseComplete(transactionId, 0x06))
                throw new InvalidOperationException("Niekompletna odpowiedź definicji statusu modułu.");

            var pages = collector.GetPages(transactionId, 0x06);

            return DecodeDefinitions(pages.Select(x => x.Data));
        }

        public static List<HeatPumpModuleStatusParameter> DecodeValuesOnly(HeatPumpResponseCollector collector, uint transactionId, HeatmiDictionary dictionary)
        {
            if (!collector.IsResponseComplete(transactionId, 0x07))
                throw new InvalidOperationException("Niekompletna odpowiedź wartości statusu modułu.");

            if (!dictionary.HasModuleStatusDefinitions)
                throw new InvalidOperationException("Brak definicji statusu modułu w słowniku.");

            var valuePages = collector.GetPages(transactionId, 0x07);

            var parameters = DecodeValues(valuePages.Select(x => x.Data), dictionary.ModuleStatusNames);

            foreach (var parameter in parameters)
            {
                if (!dictionary.ModuleStatusNames.ContainsKey(parameter.Id))
                    throw new InvalidOperationException($"Brak definicji parametru 0x{parameter.Id:X4} w słowniku.");
            }

            return parameters;
        }
    }


}