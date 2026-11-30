using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

using VideoForensics.Data.Common.Contracts;
using VideoForensics.Data.Common.Entities;

namespace VideoForensics.Providers.Ring.Services
{
    /// <summary>
    /// The two rows read from one device's settings: the Ring-only scalars (null when the device has no settings object) and the
    /// provider-agnostic general settings. Unstored holds a note for every value read but not stored, with the key and JSON type only, never the value.
    /// </summary>
    public sealed record RingSettingsGroups(RingDeviceSettings? Ring, DeviceGeneralSettings? General, IReadOnlyList<string> Unstored, RingDeviceSettingGroupRows? Groups = null);

    /// <summary>
    /// Parses the scalar settings keys (and the small groups they sit in) into <see cref="RingDeviceSettings"/> and <see cref="DeviceGeneralSettings"/>
    /// rows, and removes the keys it types from the settings remainder JSON. A key with a wrong JSON type is noted and not stored; a typed null is
    /// stored as null without a note. Keys Ring sends that are not typed here stay in the remainder, so no value is dropped.
    /// </summary>
    public static class RingDeviceSettingsParser
    {
        private const string MotionSettingsKey = "motion_settings";
        private const string SnoozeKey = "motion_snooze_preset_profile";

        /// <summary>
        /// Builds the rows for one device. hasSettings is false when Ring sent no settings object: both rows are then null and stored rows stay untouched.
        /// An empty settings object writes rows of nulls. createdAt is the top-level created_at text (may be null).
        /// </summary>
        public static RingSettingsGroups Parse(bool hasSettings, IReadOnlyDictionary<string, JsonElement>? fields, string? createdAt)
        {
            var notes = new List<string>();
            if (!hasSettings)
            {
                return new RingSettingsGroups(null, null, notes);
            }

            IReadOnlyDictionary<string, JsonElement> f = fields ?? new Dictionary<string, JsonElement>();
            var ring = new RingDeviceSettings { RingCreatedAt = ParseCreatedAt(createdAt, notes) };
            ApplyRing(f, ring, notes);
            var general = new DeviceGeneralSettings();
            ApplyGeneral(f, general, notes);
            return new RingSettingsGroups(ring, general, notes, RingDeviceSettingGroupRowsParser.Parse(f, notes));
        }

        /// <summary>
        /// Removes the keys this parser types from the settings remainder. Keys inside a typed group are removed one by one, and a group left empty is
        /// removed too. A typed group that is not an object is removed whole, since its value is noted and not stored.
        /// </summary>
        internal static void RemoveTypedKeys(JsonObject root)
        {
            foreach (string[] path in TypedPaths)
            {
                RemovePath(root, path, 0);
            }
        }

        private static readonly string[][] TypedPaths =
        [
            ["stark_enabled"],
            ["stark_enrolled"],
            ["enable_rich_notifications"],
            ["rich_notifications_billing_eligible"],
            ["rich_notifications_face_crop_enabled"],
            ["rich_notifications_scene_source"],
            ["people_detection_eligible"],
            ["terms_of_service_accepted"],
            ["motion_sensitivity_profile"],
            ["lite_24x7_footage_ttl"],
            ["lite_24x7", "enabled"],
            ["lite_24x7", "frequency_secs"],
            ["lite_24x7", "resolution_p"],
            ["lite_24x7", "subscribed"],
            ["server_settings", "ring_media_server_enabled"],
            ["server_settings", "ring_media_server_host"],
            ["sheila_settings", "cv_processing_enabled"],
            ["sheila_settings", "local_storage_enabled"],
            ["video_settings", "encryption_enabled"],
            ["video_settings", "encryption_method"],
            ["video_settings", "encryption_eligibility_mode"],
            ["profiles", "full_power", "light_snooze_settings", "duration"],
            ["profiles", "full_power", "motion_settings", "advanced_motion_detection_enabled"],
            ["profiles", "full_power", "motion_settings", "advanced_motion_detection_human_only_mode"],
            ["profiles", "full_power", "motion_settings", "advanced_motion_detection_loitering_mode"],
            ["profiles", "full_power", "motion_settings", "advanced_motion_glance_enabled"],
            ["profiles", "full_power", "motion_settings", "advanced_motion_recording_human_mode"],
            ["profiles", "full_power", "pir_settings", "sensitivity_1"],
            ["profiles", "full_power", "pir_settings", "sensitivity_2"],
            ["profiles", "full_power", "pir_settings", "sensitivity_3"],
            ["profiles", "full_power", "pir_settings", "zone_enable"],
            ["profiles", "full_power", "pir_settings", "zone_mask"],
            ["profiles", "full_power", "server_settings", "ring_media_server_enabled"],
            ["profiles", "full_power", "stream_settings", "active_streaming_profile"],
            ["profiles", "full_power", "video_settings", "aspect_ratio"],
            ["profiles", "low_power", "light_snooze_settings", "duration"],
            ["profiles", "low_power", "motion_settings", "advanced_motion_detection_enabled"],
            ["profiles", "low_power", "motion_settings", "advanced_motion_detection_human_only_mode"],
            ["profiles", "low_power", "motion_settings", "advanced_motion_detection_loitering_mode"],
            ["profiles", "low_power", "motion_settings", "advanced_motion_glance_enabled"],
            ["profiles", "low_power", "motion_settings", "advanced_motion_recording_human_mode"],
            ["profiles", "low_power", "pir_settings", "sensitivity_1"],
            ["profiles", "low_power", "pir_settings", "sensitivity_2"],
            ["profiles", "low_power", "pir_settings", "sensitivity_3"],
            ["profiles", "low_power", "pir_settings", "zone_enable"],
            ["profiles", "low_power", "pir_settings", "zone_mask"],
            ["profiles", "low_power", "server_settings", "ring_media_server_enabled"],
            ["profiles", "low_power", "stream_settings", "active_streaming_profile"],
            ["profiles", "low_power", "video_settings", "aspect_ratio"],
            ["video_settings", "recording_24x7_mode"],
            ["cv_settings", "search_types", "natural_language_search", "enabled"],
            ["cv_settings", "search_types", "natural_language_search", "mode"],
            ["concierge_settings", "mode"],
            ["concierge_settings", "alexa_settings", "delay_ms"],
            ["concierge_settings", "autoreply_settings", "delay_ms"],
            ["advanced_pir_motion_zones", "zone1_sensitivity"],
            ["advanced_pir_motion_zones", "zone2_sensitivity"],
            ["advanced_pir_motion_zones", "zone3_sensitivity"],
            ["advanced_pir_motion_zones", "zone4_sensitivity"],
            ["advanced_pir_motion_zones", "zone5_sensitivity"],
            ["advanced_pir_motion_zones", "zone6_sensitivity"],
            ["audio_settings", "enable_live_view_audio_override"],
            ["active_streaming_event_led_enabled"],
            ["flick_elim_recommended_mode"],
            // The nine keys below are stored on Devices (DeviceDetailFields), not on RingDeviceSettings. They stay listed so they never reappear in the remainder.
            ["enable_vod"],
            ["exposure_control"],
            ["vod_suspended"],
            ["pir_sensitivity_1"],
            ["enable_audio_recording"],
            ["advanced_motion_detection_enabled"],
            ["advanced_motion_detection_human_only_mode"],
            ["live_view_preset_profile"],
            ["motion_snooze_preset_profile"],
            [MotionSettingsKey, SnoozeKey],
            ["voice_volume"],
            ["live_view_disabled"],
            ["motion_announcement"],
            ["loitering_threshold"],
            ["user_specified_recording_ttl"],
            ["extended_live_view"],
            ["floodlight_settings", "brightness"],
            ["status_led_enable"],
            ["advanced_motion_settings", "zone_1", "name"],
            ["advanced_motion_settings", "zone_1", "state"],
            ["advanced_motion_settings", "zone_1", "vertex1", "x"],
            ["advanced_motion_settings", "zone_1", "vertex1", "y"],
            ["advanced_motion_settings", "zone_1", "vertex2", "x"],
            ["advanced_motion_settings", "zone_1", "vertex2", "y"],
            ["advanced_motion_settings", "zone_1", "vertex3", "x"],
            ["advanced_motion_settings", "zone_1", "vertex3", "y"],
            ["advanced_motion_settings", "zone_1", "vertex4", "x"],
            ["advanced_motion_settings", "zone_1", "vertex4", "y"],
            ["advanced_motion_settings", "zone_1", "vertex5", "x"],
            ["advanced_motion_settings", "zone_1", "vertex5", "y"],
            ["advanced_motion_settings", "zone_1", "vertex6", "x"],
            ["advanced_motion_settings", "zone_1", "vertex6", "y"],
            ["advanced_motion_settings", "zone_1", "vertex7", "x"],
            ["advanced_motion_settings", "zone_1", "vertex7", "y"],
            ["advanced_motion_settings", "zone_1", "vertex8", "x"],
            ["advanced_motion_settings", "zone_1", "vertex8", "y"],
            ["advanced_motion_settings", "zone_2", "name"],
            ["advanced_motion_settings", "zone_2", "state"],
            ["advanced_motion_settings", "zone_2", "vertex1", "x"],
            ["advanced_motion_settings", "zone_2", "vertex1", "y"],
            ["advanced_motion_settings", "zone_2", "vertex2", "x"],
            ["advanced_motion_settings", "zone_2", "vertex2", "y"],
            ["advanced_motion_settings", "zone_2", "vertex3", "x"],
            ["advanced_motion_settings", "zone_2", "vertex3", "y"],
            ["advanced_motion_settings", "zone_2", "vertex4", "x"],
            ["advanced_motion_settings", "zone_2", "vertex4", "y"],
            ["advanced_motion_settings", "zone_2", "vertex5", "x"],
            ["advanced_motion_settings", "zone_2", "vertex5", "y"],
            ["advanced_motion_settings", "zone_2", "vertex6", "x"],
            ["advanced_motion_settings", "zone_2", "vertex6", "y"],
            ["advanced_motion_settings", "zone_2", "vertex7", "x"],
            ["advanced_motion_settings", "zone_2", "vertex7", "y"],
            ["advanced_motion_settings", "zone_2", "vertex8", "x"],
            ["advanced_motion_settings", "zone_2", "vertex8", "y"],
            ["advanced_motion_settings", "zone_3", "name"],
            ["advanced_motion_settings", "zone_3", "state"],
            ["advanced_motion_settings", "zone_3", "vertex1", "x"],
            ["advanced_motion_settings", "zone_3", "vertex1", "y"],
            ["advanced_motion_settings", "zone_3", "vertex2", "x"],
            ["advanced_motion_settings", "zone_3", "vertex2", "y"],
            ["advanced_motion_settings", "zone_3", "vertex3", "x"],
            ["advanced_motion_settings", "zone_3", "vertex3", "y"],
            ["advanced_motion_settings", "zone_3", "vertex4", "x"],
            ["advanced_motion_settings", "zone_3", "vertex4", "y"],
            ["advanced_motion_settings", "zone_3", "vertex5", "x"],
            ["advanced_motion_settings", "zone_3", "vertex5", "y"],
            ["advanced_motion_settings", "zone_3", "vertex6", "x"],
            ["advanced_motion_settings", "zone_3", "vertex6", "y"],
            ["advanced_motion_settings", "zone_3", "vertex7", "x"],
            ["advanced_motion_settings", "zone_3", "vertex7", "y"],
            ["advanced_motion_settings", "zone_3", "vertex8", "x"],
            ["advanced_motion_settings", "zone_3", "vertex8", "y"],
            ["attestation_settings", "rda_enabled"],
            ["auth_settings", "fallback_enabled"],
            ["auth_settings", "protocol"],
            ["auth_settings", "retry_interval"],
            ["backend_settings", "flick_elim_recommended_mode"],
            ["backend_settings", "package_warning_enabled"],
            ["backend_settings", "smart_media_descriptions_long_enabled"],
            ["backend_settings", "user_specified_recording_24x7_ttl"],
            ["client_device_settings", "animal_detection_eligible"],
            ["client_device_settings", "live_view_pip_mode"],
            ["client_device_settings", "max_resolution_mode_eligible"],
            ["client_device_settings", "motion_stop_edge_eligible"],
            ["client_device_settings", "person_identity_eligible"],
            ["client_device_settings", "recording_24x7_eligible"],
            ["motion_settings", "enable_indoor_mode"],
            ["motion_settings", "enable_ir_led"],
            ["motion_settings", "enable_pir_validation"],
            ["motion_settings", "enable_rlmd"],
            ["motion_settings", "ir_led_settings"],
            ["motion_settings", "motion_snooze_privacy_timeout"],
            ["motion_settings", "pir_mask_adapt_enabled"],
            ["motion_settings", "rlmd_distance"],
            ["general_settings", "active_streaming_event_led_enabled"],
            ["general_settings", "auto_power_enabled"],
            ["general_settings", "ifp_monitor_enabled"],
            ["general_settings", "log_selected_sink"],
            ["general_settings", "luma_light_threshold"],
            ["general_settings", "luma_night_threshold"],
            ["general_settings", "night_mode"],
            ["general_settings", "power_mode"],
            ["general_settings", "reboot_period_days"],
            ["snapshot_settings", "enable_limited_network_rich_notifications"],
            ["snapshot_settings", "frequency_secs_powered"],
            ["stream_settings", "setting"],
            ["vod_settings", "prepare_timeout_ms"],
            ["backend_settings", "enable_rich_notifications"],
            ["backend_settings", "live_view_disabled"],
            ["backend_settings", "live_view_preset_profile"],
            ["backend_settings", "motion_snooze_preset_profile"],
            ["backend_settings", "motion_warning_enabled"],
            ["backend_settings", "paid_features", "ai_alexa_plus_greetings"],
            ["backend_settings", "paid_features", "ai_automated_warnings"],
            ["backend_settings", "paid_features", "ai_labs_daily_clips"],
            ["backend_settings", "paid_features", "ai_labs_memorable_moments"],
            ["backend_settings", "paid_features", "alarm_triggered_recording"],
            ["backend_settings", "paid_features", "alexa_concierge"],
            ["backend_settings", "paid_features", "animal"],
            ["backend_settings", "paid_features", "appstore"],
            ["backend_settings", "paid_features", "baby_cry"],
            ["backend_settings", "paid_features", "car_alarm"],
            ["backend_settings", "paid_features", "closed_caption"],
            ["backend_settings", "paid_features", "co2_smoke_alarm"],
            ["backend_settings", "paid_features", "critical_alerts"],
            ["backend_settings", "paid_features", "cv_triggers"],
            ["backend_settings", "paid_features", "daily_digest"],
            ["backend_settings", "paid_features", "ding_call"],
            ["backend_settings", "paid_features", "dog_bark"],
            ["backend_settings", "paid_features", "extended_live_view"],
            ["backend_settings", "paid_features", "general_sound"],
            ["backend_settings", "paid_features", "glass_break"],
            ["backend_settings", "paid_features", "human"],
            ["backend_settings", "paid_features", "live_speak"],
            ["backend_settings", "paid_features", "loitering"],
            ["backend_settings", "paid_features", "motion"],
            ["backend_settings", "paid_features", "motion_awareness"],
            ["backend_settings", "paid_features", "motion_stop"],
            ["backend_settings", "paid_features", "multicam_live_view"],
            ["backend_settings", "paid_features", "natural_language_search"],
            ["backend_settings", "paid_features", "other_motion"],
            ["backend_settings", "paid_features", "package_delivery"],
            ["backend_settings", "paid_features", "package_pickup"],
            ["backend_settings", "paid_features", "package_protection"],
            ["backend_settings", "paid_features", "person_identification"],
            ["backend_settings", "paid_features", "recording_24x7"],
            ["backend_settings", "paid_features", "retinal_tuning"],
            ["backend_settings", "paid_features", "rogers_vqa"],
            ["backend_settings", "paid_features", "sheila_cv"],
            ["backend_settings", "paid_features", "sheila_recording"],
            ["backend_settings", "paid_features", "smart_media_descriptions"],
            ["backend_settings", "paid_features", "snapshot_capture_plus"],
            ["backend_settings", "paid_features", "system_level_pip"],
            ["backend_settings", "paid_features", "unverified_motion"],
            ["backend_settings", "paid_features", "vehicle"],
            ["backend_settings", "terms_of_service_accepted", "autoreply"],
            ["backend_settings", "terms_of_service_accepted", "concierge"],
            ["backend_settings", "user_specified_footage_hours_ttl"],
            ["backend_settings", "user_specified_recording_ttl"],
            ["client_device_settings", "advanced_motion_enabled"],
            ["client_device_settings", "cfes_eligible"],
            ["client_device_settings", "dynamic_network_switching_eligible"],
            ["client_device_settings", "light_schedule_enabled"],
            ["client_device_settings", "local_playback_enabled"],
            ["client_device_settings", "motion_message_enabled"],
            ["client_device_settings", "motion_zone_recommendation"],
            ["client_device_settings", "night_vision_enabled"],
            ["client_device_settings", "people_only_enabled"],
            ["client_device_settings", "ptz_setup_complete"],
            ["client_device_settings", "rich_notifications_eligible"],
            ["client_device_settings", "ringtones_enabled"],
            ["client_device_settings", "shadow_correction_enabled"],
            ["client_device_settings", "sheila_camera_eligible"],
            ["client_device_settings", "sheila_camera_processing_eligible"],
            ["client_device_settings", "show_24x7_lite"],
            ["client_device_settings", "show_offline_motion_events"],
            ["client_device_settings", "show_radar_data"],
            ["client_device_settings", "vehicle_detection_eligible"],
            ["advanced_motion_settings", "active_motion_filter"],
            ["advanced_motion_settings", "sensitivity"],
            ["advanced_motion_settings", "advanced_object_settings", "human_detection_confidence", "day"],
            ["advanced_motion_settings", "advanced_object_settings", "human_detection_confidence", "night"],
            ["advanced_motion_settings", "advanced_object_settings", "motion_zone_overlap", "day"],
            ["advanced_motion_settings", "advanced_object_settings", "motion_zone_overlap", "night"],
            ["advanced_motion_settings", "advanced_object_settings", "object_size_maximum", "day"],
            ["advanced_motion_settings", "advanced_object_settings", "object_size_maximum", "night"],
            ["advanced_motion_settings", "advanced_object_settings", "object_size_minimum", "day"],
            ["advanced_motion_settings", "advanced_object_settings", "object_size_minimum", "night"],
            ["advanced_motion_settings", "advanced_object_settings", "object_time_overlap", "day"],
            ["advanced_motion_settings", "advanced_object_settings", "object_time_overlap", "night"],
            ["audio_settings", "enable_live_view_audio_override_24x7"],
            ["features", "advanced_motion_enabled"],
            ["features", "live_view_pip_mode"],
            ["features", "motion_stop_edge_eligible"],
            ["features", "night_vision_enabled"],
            ["features", "people_only_enabled"],
            ["features", "ptz_setup_complete"],
            ["features", "shadow_correction_enabled"],
            ["features", "show_radar_data"],
            ["features", "unusual_alert", "learning", "state"],
            ["features", "chime_auto_detect_capable"],
            ["features", "chime_settings", "auto_detect"],
            ["features", "package_warning", "activation_eligible"],
            ["features", "package_warning", "activation_ineligibility_reasons"],
            ["features", "package_warning", "active"],
            ["features", "package_warning", "automation_eligible"],
            ["features", "package_warning", "enabled"],
            ["features", "package_warning", "expires_at"],            ["pir_settings", "sensitivity1"],
            ["pir_settings", "sensitivity2"],
            ["pir_settings", "sensitivity3"],
            ["motion_zones", "pir_settings", "sensitivity1"],
            ["motion_zones", "pir_settings", "sensitivity2"],
            ["motion_zones", "pir_settings", "sensitivity3"],
            ["motion_zones", "pir_settings", "zone_mask"],            ["active_motion_filter"],
            ["data_collection_enabled"],
            ["device_placement_info"],
            ["enable_audio"],
            ["enable_ir"],
            ["enable_ir_led"],
            ["enable_pir_validation"],
            ["enable_rlmd"],
            ["ir_led_brightness"],
            ["luma_light_threshold"],
            ["luma_night_threshold"],
            ["max_resolution_mode"],
            ["max_resolution_mode_eligible"],
            ["mic_volume"],
            ["motion_snooze_privacy_timeout"],
            ["night_mode"],
            ["power_mode"],
            ["preroll_enabled"],
            ["rlmd_distance"],
            ["sensitivity"],
            ["stream_profile"],
            ["stream_setting"],
            ["voice_volume_powered"],
            ["lite_24x7", "frequency_secs_powered"],
            ["floodlight_settings", "always_on_duration_secs"],
            ["advanced_motion_recording_types"],
            ["pir_motion_zones"],            ["light_settings", "always_on_duration"],
            ["light_settings", "always_on_duration_secs"],
            ["light_settings", "duration"],
            ["light_schedule_settings", "start_hour"],
            ["light_schedule_settings", "start_minute"],
            ["light_schedule_settings", "end_hour"],
            ["light_schedule_settings", "end_minute"],
            ["video_settings", "abr_nack_disabled"],
            ["video_settings", "birton"],
            ["video_settings", "continuous_recording_enabled"],
            ["video_settings", "encryption_policy_update_timestamp"],
            ["video_settings", "incompatible_client_attempted"],
            ["video_settings", "pcu_pausing_disabled"],
            ["video_settings", "red_led_indicator"],
            ["video_settings", "rotate_180_deg"],
            ["video_settings", "twenty_four_seven_lite_enabled"],
            ["night_light_settings", "duration"],
            ["night_light_settings", "flashing"],
            ["night_light_settings", "light_level"],
            ["night_light_settings", "light_sensor_enabled"],
            ["night_light_settings", "luma_light_threshold"],
            ["night_light_settings", "schedule_enabled"],
            ["night_light_settings", "start_time"],
            ["night_light_settings", "stop_time"],
            ["network_settings", "multi_net_pref"],
            ["order_audio_id"],
            ["order_audio_user_id"],
            ["tip_audio_id"],
            ["tip_audio_user_id"],            ["hybrid_motion_zones", "active_motion_filter"],
            ["hybrid_motion_zones", "advanced_motion_zones_enabled"],
            ["hybrid_motion_zones", "advanced_motion_zones_type"],
            ["hybrid_motion_zones", "advanced_object_settings", "human_detection_confidence", "day"],
            ["hybrid_motion_zones", "advanced_object_settings", "human_detection_confidence", "night"],
            ["hybrid_motion_zones", "advanced_object_settings", "motion_zone_overlap", "day"],
            ["hybrid_motion_zones", "advanced_object_settings", "motion_zone_overlap", "night"],
            ["hybrid_motion_zones", "advanced_object_settings", "object_size_maximum", "day"],
            ["hybrid_motion_zones", "advanced_object_settings", "object_size_maximum", "night"],
            ["hybrid_motion_zones", "advanced_object_settings", "object_size_minimum", "day"],
            ["hybrid_motion_zones", "advanced_object_settings", "object_size_minimum", "night"],
            ["hybrid_motion_zones", "advanced_object_settings", "object_time_overlap", "day"],
            ["hybrid_motion_zones", "advanced_object_settings", "object_time_overlap", "night"],
            ["hybrid_motion_zones", "advanced_pir_motion_zones", "zone1_sensitivity"],
            ["hybrid_motion_zones", "advanced_pir_motion_zones", "zone2_sensitivity"],
            ["hybrid_motion_zones", "advanced_pir_motion_zones", "zone3_sensitivity"],
            ["hybrid_motion_zones", "advanced_pir_motion_zones", "zone4_sensitivity"],
            ["hybrid_motion_zones", "advanced_pir_motion_zones", "zone5_sensitivity"],
            ["hybrid_motion_zones", "advanced_pir_motion_zones", "zone6_sensitivity"],
            ["hybrid_motion_zones", "enable_audio"],
            ["hybrid_motion_zones", "enable_ir"],
            ["hybrid_motion_zones", "enable_pir_validation"],
            ["hybrid_motion_zones", "enable_rlmd"],
            ["hybrid_motion_zones", "motion_snooze_privacy_timeout"],
            ["hybrid_motion_zones", "rlmd_distance"],
            ["hybrid_motion_zones", "sensitivity"],
            ["cv_settings", "detection_types", "animal", "action"],
            ["cv_settings", "motion_awareness", "enabled"],
            ["cv_settings", "protocol_types", "hybrid", "enabled"],
            ["cv_settings", "protocol_types", "hybrid", "observation_period_ms"],
            ["keep_alive_settings", "keep_alive"],
            ["keep_alive_settings", "sheila", "host"],
            ["keep_alive_settings", "sheila", "security_fqdn"],
            ["light_snooze_settings", "always_on"],
            ["lite_24x7", "mode_properties", "sheila", "host"],
            ["lite_24x7", "mode_properties", "sheila", "security_fqdn"],
            ["network_settings", "max_dtim_count"],
            ["network_settings", "target_wifi_sleep_time"],
            ["network_settings", "wifi_debug_flag"],
            ["ptz_settings", "mode"],
            ["ptz_settings", "auto_scan", "pause_ms"],
            ["ptz_settings", "auto_scan", "step_size"],
            ["ptz_settings", "pan_settings", "movement", "max_acceleration"],
            ["ptz_settings", "pan_settings", "movement", "max_speed"],
            ["ptz_settings", "pan_settings", "movement", "step_size"],
            ["ptz_settings", "pan_settings", "positions", "default"],
            ["ptz_settings", "pan_settings", "positions", "max"],
            ["ptz_settings", "pan_settings", "positions", "min"],
            ["ptz_settings", "tilt_settings", "movement", "max_acceleration"],
            ["ptz_settings", "tilt_settings", "movement", "max_speed"],
            ["ptz_settings", "tilt_settings", "movement", "step_size"],
            ["ptz_settings", "tilt_settings", "positions", "default"],
            ["ptz_settings", "tilt_settings", "positions", "max"],
            ["ptz_settings", "tilt_settings", "positions", "min"],
            ["radar_settings", "auto_motion_sensitivity_enabled"],
            ["radar_settings", "bev_rtp_enabled"],
            ["radar_settings", "bez_feature_enabled"],
            ["radar_settings", "bez_filtering_enabled"],
            ["radar_settings", "birds_eye_view_enabled"],
            ["radar_settings", "installation_height"],
            ["roaming_settings", "beacon_miss_threshold"],
            ["roaming_settings", "max_daily_multi_channel_roam_count"],
            ["roaming_settings", "rssi_delta"],
            ["roaming_settings", "rssi_threshold"],
            ["sheila_settings", "offline_module", "host"],
            ["sheila_settings", "offline_module", "security_fqdn"],
            ["volume_settings", "voice_volume_powered"],
            ["cv_settings", "detection_types", "vehicle", "action"],
            ["cv_settings", "threshold_overrides", "package_delivery", "versions"],
            ["event_settings", "alarm", "battery_powered_duration_s"],
            ["event_settings", "alarm", "line_powered_duration_s"],
            ["event_settings", "ding", "battery_powered_duration_s"],
            ["event_settings", "ding", "line_powered_duration_s"],
            ["event_settings", "key_access", "max_duration_s"],
            ["event_settings", "motion", "battery_powered_max_duration_s"],
            ["event_settings", "motion", "line_powered_max_duration_s"],
            ["event_settings", "motion", "min_duration_s"],
            ["event_settings", "on_demand", "max_duration_s"],
            ["event_settings", "on_demand_linked", "battery_powered_duration_s"],
            ["event_settings", "on_demand_linked", "line_powered_duration_s"],
            ["floodlight_settings", "adaptive_lights_brightness_enabled"],
            ["floodlight_settings", "always_on"],
            ["floodlight_settings", "always_on_duration"],
            ["floodlight_settings", "duration"],
            ["floodlight_settings", "enable_relay"],
            ["floodlight_settings", "priority"],
            ["floodlight_settings", "scheduled_end_time"],
            ["floodlight_settings", "scheduled_start_time"],
            ["general_settings", "country_code"],
            ["general_settings", "country_code_enabled"],
            ["general_settings", "data_collection_enabled"],
            ["general_settings", "enable_audio_recording"],
            ["general_settings", "events_via_rss"],
            ["general_settings", "firmwares_locked"],
            ["general_settings", "lite_24x7_enabled"],
            ["general_settings", "lite_24x7_subscribed"],
            ["general_settings", "offline_motion_event_enabled"],
            ["general_settings", "offline_motion_event_subscribed"],
            ["general_settings", "theft_alarm_enable"],
            ["general_settings", "use_wrapup_domain"],
            ["general_settings", "utc_offset"],
            ["general_settings", "wrapup_domain"],
            ["keep_alive_settings", "keep_alive_auto"],
            ["light_snooze_settings", "duration"],
            ["lite_24x7", "mode"],
            ["motion_settings", "advanced_motion_detection_enabled"],
            ["motion_settings", "advanced_motion_detection_human_only_mode"],
            ["motion_settings", "advanced_motion_detection_loitering_mode"],
            ["motion_settings", "advanced_motion_detection_mode"],
            ["motion_settings", "advanced_motion_glance_enabled"],
            ["motion_settings", "advanced_motion_recording_human_mode"],
            ["motion_settings", "advanced_motion_zones_enabled"],
            ["motion_settings", "advanced_motion_zones_type"],
            ["motion_settings", "advanced_pir_motion_zones", "zone1_sensitivity"],
            ["motion_settings", "advanced_pir_motion_zones", "zone2_sensitivity"],
            ["motion_settings", "advanced_pir_motion_zones", "zone3_sensitivity"],
            ["motion_settings", "advanced_pir_motion_zones", "zone4_sensitivity"],
            ["motion_settings", "advanced_pir_motion_zones", "zone5_sensitivity"],
            ["motion_settings", "advanced_pir_motion_zones", "zone6_sensitivity"],
            ["motion_settings", "enable_audio"],
            ["motion_settings", "enable_ir"],
            ["motion_settings", "enable_recording"],
            ["motion_settings", "end_detection"],
            ["motion_settings", "loitering_threshold"],
            ["motion_settings", "motion_sensitivity_profile"],
            ["motion_settings", "motion_snooze_device_enabled"],
            ["motion_settings", "motion_snooze_profile"],
            ["motion_settings", "motion_snooze_threshold_mins"],
            ["motion_settings", "zone_settings_v2_enabled"],
            ["sheila_settings", "session_registration_api"],
            ["snapshot_settings", "close_container"],
            ["snapshot_settings", "frequency_after_secs"],
            ["snapshot_settings", "frequency_secs"],
            ["snapshot_settings", "lite_24x7_resolution_p"],
            ["snapshot_settings", "max_upload_kb"],
            ["snapshot_settings", "ome_resolution_p"],
            ["snapshot_settings", "period_after_secs"],
            ["stream_settings", "active_streaming_profile"],
            ["stream_settings", "profile"],
            ["stream_settings", "streaming_profiles", "rms", "host"],
            ["stream_settings", "streaming_profiles", "rms", "port"],
            ["type"],
            ["video_settings", "ae_mask"],
            ["video_settings", "aibe_streaming"],
            ["video_settings", "brightness_powered"],
            ["video_settings", "clip_length_24x7_max"],
            ["video_settings", "clip_length_24x7_min"],
            ["video_settings", "clip_length_max_powered"],
            ["video_settings", "congestion_control"],
            ["video_settings", "dstr_optimiser"],
            ["video_settings", "early_stream_start_enabled"],
            ["video_settings", "enable_high_fps"],
            ["video_settings", "flick_elim_mode"],
            ["video_settings", "hevc_enabled"],
            ["video_settings", "ir_led_brightness"],
            ["video_settings", "ltrf_enabled"],
            ["video_settings", "max_resolution_mode"],
            ["video_settings", "preroll_enabled"],
            ["video_settings", "qos_policies"],
            ["video_settings", "rtp_payload_format"],
            ["video_settings", "tsvc_enabled"],
            ["video_settings", "video_quality_mode"],
            ["video_settings", "video_rotation_angle"],
            ["video_settings", "abc_enabled"],
            ["video_settings", "ae_level"],
            ["video_settings", "ae_mode"],
            ["video_settings", "aspect_ratio"],
            ["video_settings", "auto_clip_length_enabled"],
            ["video_settings", "brightness"],
            ["video_settings", "clip_length_max"],
            ["video_settings", "clip_length_min"],
            ["video_settings", "contrast"],
            ["video_settings", "dynamic_resolution_enabled"],
            ["video_settings", "exposure_control"],
            ["video_settings", "hdr_enable"],
            ["video_settings", "ignore_zones", "zone1", "name"],
            ["video_settings", "ignore_zones", "zone1", "state"],
            ["video_settings", "ignore_zones", "zone1", "vertex1", "x"],
            ["video_settings", "ignore_zones", "zone1", "vertex1", "y"],
            ["video_settings", "ignore_zones", "zone1", "vertex2", "x"],
            ["video_settings", "ignore_zones", "zone1", "vertex2", "y"],
            ["video_settings", "ignore_zones", "zone2", "name"],
            ["video_settings", "ignore_zones", "zone2", "state"],
            ["video_settings", "ignore_zones", "zone2", "vertex1", "x"],
            ["video_settings", "ignore_zones", "zone2", "vertex1", "y"],
            ["video_settings", "ignore_zones", "zone2", "vertex2", "x"],
            ["video_settings", "ignore_zones", "zone2", "vertex2", "y"],
            ["video_settings", "ignore_zones", "zone3", "name"],
            ["video_settings", "ignore_zones", "zone3", "state"],
            ["video_settings", "ignore_zones", "zone3", "vertex1", "x"],
            ["video_settings", "ignore_zones", "zone3", "vertex1", "y"],
            ["video_settings", "ignore_zones", "zone3", "vertex2", "x"],
            ["video_settings", "ignore_zones", "zone3", "vertex2", "y"],
            ["video_settings", "ignore_zones", "zone4", "name"],
            ["video_settings", "ignore_zones", "zone4", "state"],
            ["video_settings", "ignore_zones", "zone4", "vertex1", "x"],
            ["video_settings", "ignore_zones", "zone4", "vertex1", "y"],
            ["video_settings", "ignore_zones", "zone4", "vertex2", "x"],
            ["video_settings", "ignore_zones", "zone4", "vertex2", "y"],
            ["video_settings", "night_color_enable"],
            ["video_settings", "retinal_tuning", "enabled"],
            ["video_settings", "retinal_tuning", "user_specified_enabled"],
            ["video_settings", "saturation"],
            ["vod_settings", "cached_vod_domain"],
            ["vod_settings", "enable"],
            ["vod_settings", "forced_enable_vod"],
            ["vod_settings", "toggled_at"],
            ["vod_settings", "use_cached_vod_domain"],
            ["volume_settings", "mic_volume"],
            ["volume_settings", "voice_volume"],
            ["advanced_motion_zones_enabled"],
            ["advanced_motion_zones_type"],
            // Keys the device mappers read into Devices columns straight from this object (RingDeviceDetailsMapper). A doorbot has no typed model
            // for pir_settings, volume_settings or motion_settings; a stickup cam has none for chime_settings or the flat motion_detection_enabled.
            ["motion_detection_enabled"],
            ["motion_settings", "motion_detection_enabled"],
            ["volume_settings", "doorbell_volume"],
            ["pir_settings", "sensitivity_1"],
            ["pir_settings", "sensitivity_2"],
            ["pir_settings", "sensitivity_3"],
            ["pir_settings", "zone_enable"],
            ["pir_settings", "zone_mask"],
            ["chime_settings", "type"],
            ["chime_settings", "enable"],
            ["chime_settings", "duration"],
        ];

        private static void ApplyRing(IReadOnlyDictionary<string, JsonElement> f, RingDeviceSettings r, List<string> notes)
        {
            r.AdvancedMotionZonesEnabled = Bool(f, notes, "advanced_motion_zones_enabled");
            r.AdvancedMotionZonesType = Text(f, notes, "advanced_motion_zones_type");
            r.StarkEnabled = Bool(f, notes, "stark_enabled");
            r.StarkEnrolled = Bool(f, notes, "stark_enrolled");
            r.EnableRichNotifications = Bool(f, notes, "enable_rich_notifications");
            r.RichNotificationsBillingEligible = Bool(f, notes, "rich_notifications_billing_eligible");
            r.RichNotificationsFaceCropEnabled = Bool(f, notes, "rich_notifications_face_crop_enabled");
            r.RichNotificationsSceneSource = Text(f, notes, "rich_notifications_scene_source");
            r.PeopleDetectionEligible = Bool(f, notes, "people_detection_eligible");
            r.TermsOfServiceAccepted = Text(f, notes, "terms_of_service_accepted");
            r.MotionSensitivityProfile = Int(f, notes, "motion_sensitivity_profile");
            r.Lite24x7FootageTtl = Int(f, notes, "lite_24x7_footage_ttl");
            r.Lite24x7Enabled = Bool(f, notes, "lite_24x7", "enabled");
            r.Lite24x7FrequencySecs = Int(f, notes, "lite_24x7", "frequency_secs");
            r.Lite24x7ResolutionP = Int(f, notes, "lite_24x7", "resolution_p");
            r.Lite24x7Subscribed = Bool(f, notes, "lite_24x7", "subscribed");
            r.RingMediaServerEnabled = Bool(f, notes, "server_settings", "ring_media_server_enabled");
            r.RingMediaServerHost = Text(f, notes, "server_settings", "ring_media_server_host");
            r.SheilaCvProcessingEnabled = Bool(f, notes, "sheila_settings", "cv_processing_enabled");
            r.SheilaLocalStorageEnabled = Bool(f, notes, "sheila_settings", "local_storage_enabled");
            r.EncryptionEnabled = Bool(f, notes, "video_settings", "encryption_enabled");
            r.EncryptionMethod = Int(f, notes, "video_settings", "encryption_method");
            r.EncryptionEligibilityMode = Int(f, notes, "video_settings", "encryption_eligibility_mode");
            r.Recording24x7Mode = Int(f, notes, "video_settings", "recording_24x7_mode");
            ApplyProfile(f, notes, r, "full_power", fullPower: true);
            ApplyProfile(f, notes, r, "low_power", fullPower: false);
            r.NaturalLanguageSearchEnabled = Bool(f, notes, "cv_settings", "search_types", "natural_language_search", "enabled");
            r.NaturalLanguageSearchMode = Text(f, notes, "cv_settings", "search_types", "natural_language_search", "mode");
            r.ConciergeMode = Text(f, notes, "concierge_settings", "mode");
            r.ConciergeAlexaDelayMs = Int(f, notes, "concierge_settings", "alexa_settings", "delay_ms");
            r.ConciergeAutoreplyDelayMs = Int(f, notes, "concierge_settings", "autoreply_settings", "delay_ms");
            r.PirZone1Sensitivity = Int(f, notes, "advanced_pir_motion_zones", "zone1_sensitivity");
            r.PirZone2Sensitivity = Int(f, notes, "advanced_pir_motion_zones", "zone2_sensitivity");
            r.PirZone3Sensitivity = Int(f, notes, "advanced_pir_motion_zones", "zone3_sensitivity");
            r.PirZone4Sensitivity = Int(f, notes, "advanced_pir_motion_zones", "zone4_sensitivity");
            r.PirZone5Sensitivity = Int(f, notes, "advanced_pir_motion_zones", "zone5_sensitivity");
            r.PirZone6Sensitivity = Int(f, notes, "advanced_pir_motion_zones", "zone6_sensitivity");
            r.EnableLiveViewAudioOverride = Bool(f, notes, "audio_settings", "enable_live_view_audio_override");
            r.ActiveStreamingEventLedEnabled = Bool(f, notes, "active_streaming_event_led_enabled");
            r.FlickElimRecommendedMode = Text(f, notes, "flick_elim_recommended_mode");
        }

        private static void ApplyGeneral(IReadOnlyDictionary<string, JsonElement> f, DeviceGeneralSettings g, List<string> notes)
        {
            g.VoiceVolume = Int(f, notes, "voice_volume");
            g.LiveViewDisabled = Bool(f, notes, "live_view_disabled");
            g.MotionAnnouncement = Bool(f, notes, "motion_announcement");
            g.LoiteringThreshold = Int(f, notes, "loitering_threshold");
            g.UserSpecifiedRecordingTtl = Int(f, notes, "user_specified_recording_ttl");
            g.ExtendedLiveView = Int(f, notes, "extended_live_view");
            g.StatusLedEnabled = Bool(f, notes, "status_led_enable");
            g.FloodlightBrightness = Int(f, notes, "floodlight_settings", "brightness");
        }

        /// <summary>created_at as UTC. Null when absent; text that is not an ISO-8601 date-time is noted (without the text) and not stored.</summary>
        private static DateTime? ParseCreatedAt(string? text, List<string> notes)
        {
            if (text == null)
            {
                return null;
            }

            if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
            {
                return parsed.UtcDateTime;
            }

            notes.Add("created_at not stored: not an ISO-8601 date-time (String)");
            return null;
        }

        /// <summary>Reads one power-mode profile (full_power or low_power) into its own columns.</summary>
        private static void ApplyProfile(IReadOnlyDictionary<string, JsonElement> f, List<string> notes, RingDeviceSettings r, string mode, bool fullPower)
        {
            if (fullPower)
            {
                r.FullPowerLightSnoozeDuration = Int(f, notes, "profiles", mode, "light_snooze_settings", "duration");
                r.FullPowerAdvancedMotionDetectionEnabled = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_detection_enabled");
                r.FullPowerAdvancedMotionDetectionHumanOnlyMode = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_detection_human_only_mode");
                r.FullPowerAdvancedMotionDetectionLoiteringMode = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_detection_loitering_mode");
                r.FullPowerAdvancedMotionGlanceEnabled = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_glance_enabled");
                r.FullPowerAdvancedMotionRecordingHumanMode = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_recording_human_mode");
                r.FullPowerPirSensitivity1 = Int(f, notes, "profiles", mode, "pir_settings", "sensitivity_1");
                r.FullPowerPirSensitivity2 = Int(f, notes, "profiles", mode, "pir_settings", "sensitivity_2");
                r.FullPowerPirSensitivity3 = Int(f, notes, "profiles", mode, "pir_settings", "sensitivity_3");
                r.FullPowerPirZoneEnable = Int(f, notes, "profiles", mode, "pir_settings", "zone_enable");
                r.FullPowerPirZoneMask = Int(f, notes, "profiles", mode, "pir_settings", "zone_mask");
                r.FullPowerRingMediaServerEnabled = Bool(f, notes, "profiles", mode, "server_settings", "ring_media_server_enabled");
                r.FullPowerActiveStreamingProfile = Text(f, notes, "profiles", mode, "stream_settings", "active_streaming_profile");
                r.FullPowerAspectRatio = Text(f, notes, "profiles", mode, "video_settings", "aspect_ratio");
            }
            else
            {
                r.LowPowerLightSnoozeDuration = Int(f, notes, "profiles", mode, "light_snooze_settings", "duration");
                r.LowPowerAdvancedMotionDetectionEnabled = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_detection_enabled");
                r.LowPowerAdvancedMotionDetectionHumanOnlyMode = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_detection_human_only_mode");
                r.LowPowerAdvancedMotionDetectionLoiteringMode = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_detection_loitering_mode");
                r.LowPowerAdvancedMotionGlanceEnabled = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_glance_enabled");
                r.LowPowerAdvancedMotionRecordingHumanMode = Bool(f, notes, "profiles", mode, "motion_settings", "advanced_motion_recording_human_mode");
                r.LowPowerPirSensitivity1 = Int(f, notes, "profiles", mode, "pir_settings", "sensitivity_1");
                r.LowPowerPirSensitivity2 = Int(f, notes, "profiles", mode, "pir_settings", "sensitivity_2");
                r.LowPowerPirSensitivity3 = Int(f, notes, "profiles", mode, "pir_settings", "sensitivity_3");
                r.LowPowerPirZoneEnable = Int(f, notes, "profiles", mode, "pir_settings", "zone_enable");
                r.LowPowerPirZoneMask = Int(f, notes, "profiles", mode, "pir_settings", "zone_mask");
                r.LowPowerRingMediaServerEnabled = Bool(f, notes, "profiles", mode, "server_settings", "ring_media_server_enabled");
                r.LowPowerActiveStreamingProfile = Text(f, notes, "profiles", mode, "stream_settings", "active_streaming_profile");
                r.LowPowerAspectRatio = Text(f, notes, "profiles", mode, "video_settings", "aspect_ratio");
            }
        }

        internal static bool? Bool(IReadOnlyDictionary<string, JsonElement> f, List<string> notes, params string[] path)
        {
            JsonElement? v = Find(f, notes, path);
            if (v is not { } e)
            {
                return null;
            }

            bool ok = RingJsonValue.TryBool(e, out bool? r);
            return Stored(ok, r, path, e, notes);
        }

        internal static double? Dbl(IReadOnlyDictionary<string, JsonElement> f, List<string> notes, params string[] path)
        {
            JsonElement? v = Find(f, notes, path);
            if (v is not { } e)
            {
                return null;
            }

            bool ok = RingJsonValue.TryDouble(e, out double? r);
            return Stored(ok, r, path, e, notes);
        }

        internal static int? Int(IReadOnlyDictionary<string, JsonElement> f, List<string> notes, params string[] path)
        {
            JsonElement? v = Find(f, notes, path);
            if (v is not { } e)
            {
                return null;
            }

            bool ok = RingJsonValue.TryInt(e, out int? r);
            return Stored(ok, r, path, e, notes);
        }

        internal static string? Text(IReadOnlyDictionary<string, JsonElement> f, List<string> notes, params string[] path)
        {
            JsonElement? v = Find(f, notes, path);
            if (v is not { } e)
            {
                return null;
            }

            bool ok = RingJsonValue.TryText(e, out string? r);
            return Stored(ok, r, path, e, notes);
        }

        /// <summary>Returns the stored value, or null with a note when the JSON shape did not fit. A typed null is ok and needs no note.</summary>
        private static T? Stored<T>(bool ok, T? value, string[] path, JsonElement e, List<string> notes) where T : struct
        {
            if (!ok)
            {
                notes.Add($"{string.Join('.', path)} not stored: unexpected shape ({e.ValueKind})");
                return null;
            }

            return value;
        }

        private static string? Stored(bool ok, string? value, string[] path, JsonElement e, List<string> notes)
        {
            if (!ok)
            {
                notes.Add($"{string.Join('.', path)} not stored: unexpected shape ({e.ValueKind})");
                return null;
            }

            return value;
        }

        /// <summary>
        /// Walks a key path through objects. Absent or null yields null with no note. A group on the way that is not an object is noted once (its
        /// name and JSON type only) and yields null.
        /// </summary>
        internal static JsonElement? Find(IReadOnlyDictionary<string, JsonElement> f, List<string> notes, string[] path)
        {
            if (!f.TryGetValue(path[0], out JsonElement node))
            {
                return null;
            }

            for (int i = 1; i < path.Length; i++)
            {
                if (node.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                {
                    return null;
                }

                if (node.ValueKind != JsonValueKind.Object)
                {
                    string note = $"{string.Join('.', path, 0, i)} not stored: expected an object ({node.ValueKind})";
                    if (!notes.Contains(note))
                    {
                        notes.Add(note);
                    }

                    return null;
                }

                if (!node.TryGetProperty(path[i], out node))
                {
                    return null;
                }
            }

            return node;
        }

        /// <summary>Removes the key at path[i] from the object, and the parents on the path that the removal leaves empty.</summary>
        private static void RemovePath(JsonObject parent, string[] path, int i)
        {
            string key = path[i];
            if (i == path.Length - 1 || parent[key] is not JsonObject child)
            {
                _ = parent.Remove(key);
                return;
            }

            RemovePath(child, path, i + 1);
            if (child.Count == 0)
            {
                _ = parent.Remove(key);
            }
        }
    }
}
