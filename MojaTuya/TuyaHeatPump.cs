using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace MojaTuya
{
    public static class TuyaHeatPump
    {
        public static List<HeatPumpParameter> DecodeDps(string json)
        {
            var parameters = new List<HeatPumpParameter>();

            if (string.IsNullOrWhiteSpace(json))
                return parameters;

            JObject root = JObject.Parse(json);
            JObject dps = root["dps"] as JObject;

            if (dps == null)
                return parameters;

            foreach (JProperty property in dps.Properties())
            {
                if (!int.TryParse(property.Name, out int dpsId))
                    continue;

                if (dpsId != 106 && dpsId != 110)
                    continue;

                if (property.Value.Type != JTokenType.String)
                    continue;

                byte[] data;

                try
                {
                    data = Convert.FromBase64String(property.Value.ToString());
                }
                catch (FormatException)
                {
                    continue;
                }

                switch (dpsId)
                {
                    case 106:
                        DecodeZone1(data, parameters);
                        break;

                    case 110:
                        DecodeDhw(data, parameters);
                        break;
                }
            }

            return parameters;
        }

        private static void DecodeZone1(byte[] data, List<HeatPumpParameter> parameters)
        {
            const int dpsId = 106;

            AddBoolean(parameters, dpsId, data, 0x05, "Strefa 1 - włączenie", true);
            AddInt16(parameters, dpsId, data, 0x0E, "Temperatura zadana strefy 1", "°C", 1.0, true);
            AddInt16(parameters, dpsId, data, 0x10, "Dodatkowa temperatura zadana 1", "°C", 1.0, false);
            AddInt16(parameters, dpsId, data, 0x12, "Dodatkowa temperatura zadana 2", "°C", 1.0, false);
            AddInt16(parameters, dpsId, data, 0x1C, "Temperatura aktualna strefy 1", "°C", 0.1, false);
            AddBoolean(parameters, dpsId, data, 0x51, "Aktywność grzania strefy 1", false);
        }

        private static void DecodeDhw(byte[] data, List<HeatPumpParameter> parameters)
        {
            const int dpsId = 110;

            AddBoolean(parameters, dpsId, data, 0x05, "CWU - włączenie", true);
            AddInt16(parameters, dpsId, data, 0x0E, "Temperatura zadana CWU", "°C", 1.0, true);
            AddInt16(parameters, dpsId, data, 0x10, "Maksymalna temperatura zadana CWU", "°C", 1.0, true);
            AddInt16(parameters, dpsId, data, 0x12, "Minimalna temperatura zadana CWU", "°C", 1.0, true);
            AddInt16(parameters, dpsId, data, 0x1C, "Aktualna temperatura CWU", "°C", 0.1, true);
            AddBoolean(parameters, dpsId, data, 0x51, "Aktywność grzania CWU", false);
        }

        private static void AddBoolean(List<HeatPumpParameter> parameters, int dpsId, byte[] data, int offset, string name, bool confirmed)
        {
            if (offset >= data.Length)
                return;

            byte raw = data[offset];

            parameters.Add(new HeatPumpParameter
            {
                DpsId = dpsId,
                Offset = offset,
                Length = 1,
                Name = name,
                HexValue = raw.ToString("X2"),
                Value = raw == 0 ? "WYŁ." : raw == 1 ? "WŁ." : $"Nieznana ({raw})",
                Unit = "",
                IsConfirmed = confirmed
            });
        }

        private static void AddInt16(List<HeatPumpParameter> parameters, int dpsId, byte[] data, int offset, string name, string unit, double multiplier, bool confirmed)
        {
            if (offset + 2 > data.Length)
                return;

            short raw = (short)((data[offset] << 8) | data[offset + 1]);
            double value = raw * multiplier;

            parameters.Add(new HeatPumpParameter
            {
                DpsId = dpsId,
                Offset = offset,
                Length = 2,
                Name = name,
                HexValue = BitConverter.ToString(data, offset, 2).Replace("-", " "),
                Value = value.ToString(multiplier == 0.1 ? "F1" : "F0", CultureInfo.CurrentCulture),
                Unit = unit,
                IsConfirmed = confirmed
            });
        }
    }
}