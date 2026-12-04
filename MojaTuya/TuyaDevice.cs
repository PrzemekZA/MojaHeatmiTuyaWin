using Newtonsoft.Json;

namespace MojaTuya
{
    public class TuyaDevice
    {
        [JsonProperty("ip")]
        public string IpAddress { get; set; }

        [JsonProperty("gwId")]
        public string DeviceId { get; set; }

        [JsonProperty("version")]
        public string ProtocolVersion { get; set; }

        [JsonProperty("productKey")]
        public string ProductKey { get; set; }

        [JsonProperty("encrypt")]
        public bool Encrypt { get; set; }
    }
}