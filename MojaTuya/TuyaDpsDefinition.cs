using System;
using System.Globalization;

namespace MojaTuya
{
    public class TuyaDpsDefinition
    {
        public int Id { get; set; }

        public string Code { get; set; }

        public string Name { get; set; }

        public string Unit { get; set; }

        public int Scale { get; set; }

        public string DataType { get; set; }

        public TuyaDpsDefinition(
            int id,
            string code,
            string name,
            string unit = "",
            int scale = 0,
            string dataType = "value")
        {
            Id = id;
            Code = code;
            Name = name;
            Unit = unit;
            Scale = scale;
            DataType = dataType;
        }

        public string FormatValue(string rawValue)
        {
            if (DataType != "value")
                return rawValue;

            if (!decimal.TryParse(
                rawValue,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out decimal value))
            {
                return rawValue;
            }

            for (int i = 0; i < Scale; i++)
            {
                value /= 10m;
            }

            string formattedValue = value.ToString(
                $"F{Scale}",
                CultureInfo.CurrentCulture);

            return string.IsNullOrEmpty(Unit)
                ? formattedValue
                : $"{formattedValue} {Unit}";
        }
    }
}