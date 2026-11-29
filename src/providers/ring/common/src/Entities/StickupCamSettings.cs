using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

using VideoForensics.Core.Helpers.Json.Converters;

namespace VideoForensics.Providers.Ring.Entities
{
    public class StickupCamSettings
    {
        [JsonPropertyName("enable_vod")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonConverter(typeof(FlexibleBooleanConverter))]
        public bool? EnableVod { get; set; }

        [JsonPropertyName("exposure_control")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? ExposureControl { get; set; }

        [JsonPropertyName("motion_snooze_preset_profile")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string MotionSnoozePresetProfile { get; set; }

        [JsonPropertyName("motion_snooze_presets")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[] MotionSnoozePresets { get; set; }

        [JsonPropertyName("live_view_preset_profile")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string LiveViewPresetProfile { get; set; }

        [JsonPropertyName("live_view_presets")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[] LiveViewPresets { get; set; }

        [JsonPropertyName("pir_sensitivity_1")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? PirSensitivity1 { get; set; }

        [JsonPropertyName("vod_suspended")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? VodSuspended { get; set; }

        [JsonPropertyName("doorbell_volume")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? DoorbellVolume { get; set; }

        [JsonPropertyName("vod_status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string VodStatus { get; set; }

        [JsonPropertyName("advanced_motion_detection_enabled")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? AdvancedMotionDetectionEnabled { get; set; }

        [JsonPropertyName("hybrid_motion_zones")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AdvancedMotionZones HybridMotionZones { get; set; }

        [JsonPropertyName("advanced_motion_zones")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AdvancedMotionZones AdvancedMotionZones { get; set; }

        [JsonPropertyName("advanced_motion_detection_human_only_mode")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? AdvancedMotionDetectionHumanOnlyMode { get; set; }

        [JsonPropertyName("enable_audio_recording")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? EnableAudioRecording { get; set; }

        [JsonPropertyName("light_settings")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public LightSettings LightSettings { get; set; }

        [JsonPropertyName("pir_settings")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public StickupCamPirSettings PirSettings { get; set; }

        [JsonPropertyName("advanced_object_settings")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AdvancedObjectSettings AdvancedObjectSettings { get; set; }

        [JsonPropertyName("ignore_zones")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IgnoreZones IgnoreZones { get; set; }

        // Ring's motion_zones shape changed; the value is not read until it is mapped.

        [JsonIgnore]
        public long?[] MotionZones { get; set; }

        [JsonPropertyName("advanced_motion_detection_types")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[] AdvancedMotionDetectionTypes { get; set; }

        /// <summary>settings.zone_settings: the same motion and package zones the top-level zone_settings key carries.</summary>
        [JsonPropertyName("zone_settings")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ZoneSettings ZoneSettings { get; set; }

        /// <summary>Settings keys this model does not name. Stored as settings metadata JSON so no Ring value is dropped.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalFields { get; set; }

        [JsonPropertyName("enable_white_leds")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? EnableWhiteLeds { get; set; }
    }
}
