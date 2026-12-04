using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MojaTuya.Heatmi
{
    public class HeatPumpResponsePage
    {
        public int DpsId { get; set; }
        public uint TransactionId { get; set; }
        public byte TotalPages { get; set; }
        public byte PageIndex { get; set; }
        public byte ResponseType { get; set; }
        public DateTime ReadTime { get; set; }
        public byte[] Data { get; set; }

        public string TransactionIdHex => TransactionId.ToString("X8");
        public string ResponseTypeHex => ResponseType.ToString("X2");
    }
}
