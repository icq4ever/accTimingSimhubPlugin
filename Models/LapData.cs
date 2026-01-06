using Newtonsoft.Json;

namespace AccTimingPlugin.Models
{
    public class LapData
    {
        [JsonProperty("track_name")]
        public string TrackName { get; set; }

        [JsonProperty("car_model")]
        public string CarModel { get; set; }

        [JsonProperty("session_type")]
        public string SessionType { get; set; }

        [JsonProperty("driver_name")]
        public string DriverName { get; set; }

        [JsonProperty("lap")]
        public LapInfo Lap { get; set; } = new LapInfo();

        [JsonProperty("conditions")]
        public ConditionsData Conditions { get; set; } = new ConditionsData();

        [JsonProperty("timestamp")]
        public string Timestamp { get; set; }
    }

    public class LapInfo
    {
        [JsonProperty("lap_number")]
        public int LapNumber { get; set; }

        [JsonProperty("laptime_ms")]
        public int LaptimeMs { get; set; }

        [JsonProperty("sector1_ms")]
        public int? Sector1Ms { get; set; }

        [JsonProperty("sector2_ms")]
        public int? Sector2Ms { get; set; }

        [JsonProperty("sector3_ms")]
        public int? Sector3Ms { get; set; }

        [JsonProperty("is_valid")]
        public bool IsValid { get; set; }
    }

    public class ConditionsData
    {
        [JsonProperty("air_temp")]
        public double AirTemp { get; set; }

        [JsonProperty("track_temp")]
        public double TrackTemp { get; set; }

        [JsonProperty("is_wet")]
        public bool IsWet { get; set; }
    }
}
