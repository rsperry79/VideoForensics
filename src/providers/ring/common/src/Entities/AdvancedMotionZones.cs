using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VideoForensics.Providers.Ring.Entities
{
    public class AdvancedMotionZones
    {
        [JsonPropertyName("zone1")]
        public Zone Zone1 { get; set; }

        [JsonPropertyName("zone2")]
        public Zone Zone2 { get; set; }

        [JsonPropertyName("zone3")]
        public Zone Zone3 { get; set; }

        /// <summary>Keys this object does not model (for example hybrid_motion_zones object settings), kept so the settings parser can read them.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalFields { get; set; }
    }
}
