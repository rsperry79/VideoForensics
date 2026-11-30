namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only Sheila host settings, read from three places in the settings: keep_alive_settings.sheila, lite_24x7.mode_properties.sheila and
    /// sheila_settings.offline_module. 1:1 with the device, replaced on each sync. Every column is null when Ring did not send the key.
    /// </summary>
    public class RingDeviceSheilaSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring keep_alive_settings.sheila.host.</summary>
        public string? KeepAliveSheilaHost { get; set; }

        /// <summary>Ring keep_alive_settings.sheila.security_fqdn.</summary>
        public string? KeepAliveSheilaSecurityFqdn { get; set; }

        /// <summary>Ring lite_24x7.mode_properties.sheila.host.</summary>
        public string? LiteSheilaHost { get; set; }

        /// <summary>Ring lite_24x7.mode_properties.sheila.security_fqdn.</summary>
        public string? LiteSheilaSecurityFqdn { get; set; }

        /// <summary>Ring sheila_settings.offline_module.host.</summary>
        public string? OfflineModuleHost { get; set; }

        /// <summary>Ring sheila_settings.offline_module.security_fqdn.</summary>
        public string? OfflineModuleSecurityFqdn { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
