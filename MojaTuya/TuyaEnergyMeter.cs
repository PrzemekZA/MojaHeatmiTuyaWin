using System.Collections.Generic;

namespace MojaTuya
{
    public static class TuyaEnergyMeter
    {
        public static IReadOnlyDictionary<int, TuyaDpsDefinition>
            Definitions
        { get; } =
            new Dictionary<int, TuyaDpsDefinition>
        {
            {
                1, new TuyaDpsDefinition(
                    1, "forward_energy_total",
                    "Energia pobrana", "kWh", 2)
            },
            {
                6, new TuyaDpsDefinition(
                    6, "phase_a",
                    "Dane fazy L1", "", 0, "raw")
            },
            {
                7, new TuyaDpsDefinition(
                    7, "phase_b",
                    "Dane fazy L2", "", 0, "raw")
            },
            {
                8, new TuyaDpsDefinition(
                    8, "phase_c",
                    "Dane fazy L3", "", 0, "raw")
            },
            {
                9, new TuyaDpsDefinition(
                    9, "fault",
                    "Alarmy", "", 0, "bitmap")
            },
            {
                12, new TuyaDpsDefinition(
                    12, "clear_energy",
                    "Zerowanie energii", "", 0, "bool")
            },
            {
                17, new TuyaDpsDefinition(
                    17, "alarm_set_1",
                    "Ustawienia alarmów 1", "", 0, "raw")
            },
            {
                18, new TuyaDpsDefinition(
                    18, "alarm_set_2",
                    "Ustawienia alarmów 2", "", 0, "raw")
            },
            {
                19, new TuyaDpsDefinition(
                    19, "breaker_id",
                    "Identyfikator licznika", "", 0, "string")
            },
            {
                23, new TuyaDpsDefinition(
                    23, "reverse_energy_total",
                    "Energia oddana", "kWh", 2)
            },
            {
                29, new TuyaDpsDefinition(
                    29, "active_power",
                    "Moc całkowita", "kW", 3)
            },
            {
                32, new TuyaDpsDefinition(
                    32, "supply_frequency",
                    "Częstotliwość", "Hz", 2)
            },
            {
                35, new TuyaDpsDefinition(
                    35, "online_state",
                    "Stan panelu", "", 0, "enum")
            },
            {
                50, new TuyaDpsDefinition(
                    50, "power_factor",
                    "Współczynnik mocy", "", 2)
            },
            {
                102, new TuyaDpsDefinition(
                    102, "cur_voltage_x",
                    "Napięcie L1", "V", 1)
            },
            {
                103, new TuyaDpsDefinition(
                    103, "cur_current_x",
                    "Prąd L1", "A", 3)
            },
            {
                104, new TuyaDpsDefinition(
                    104, "cur_power_x",
                    "Moc L1", "kW", 3)
            },
            {
                105, new TuyaDpsDefinition(
                    105, "cur_voltage_y",
                    "Napięcie L2", "V", 1)
            },
            {
                106, new TuyaDpsDefinition(
                    106, "cur_current_y",
                    "Prąd L2", "A", 3)
            },
            {
                107, new TuyaDpsDefinition(
                    107, "cur_power_y",
                    "Moc L2", "kW", 3)
            },
            {
                108, new TuyaDpsDefinition(
                    108, "cur_voltage_z",
                    "Napięcie L3", "V", 1)
            },
            {
                109, new TuyaDpsDefinition(
                    109, "cur_current_z",
                    "Prąd L3", "A", 3)
            },
            {
                110, new TuyaDpsDefinition(
                    110, "cur_power_z",
                    "Moc L3", "kW", 3)
            }
        };

        public static TuyaDpsDefinition GetDefinition(int id)
        {
            if (Definitions.TryGetValue(id, out var definition))
                return definition;

            return new TuyaDpsDefinition(
                id,
                $"unknown_{id}",
                $"Nieznany parametr {id}",
                "",
                0,
                "unknown");
        }
    }
}