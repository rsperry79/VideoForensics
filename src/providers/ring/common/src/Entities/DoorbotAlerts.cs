using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VideoForensics.Providers.Ring.Entities
{
    public class StickupCamAlerts
    {
        [JsonPropertyName("connection")]
        public string Connection { get; set; }

        /// <summary>alerts.ota_status (firmware update status text). Absent on some devices, so null is normal.</summary>
        [JsonPropertyName("ota_status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? OtaStatus { get; set; }

        /// <summary>Alert keys this object does not name (battery, privacy_cover_enabled, sidewalk_connection), kept for the health parser.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalFields { get; set; }
    }
}
