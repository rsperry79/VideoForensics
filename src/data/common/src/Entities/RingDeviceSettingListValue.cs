namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// One element of a settings array that has no other table: the stickup cam advanced motion recording types and PIR motion zones.
    /// Keyed by device, the Ring key name and the element position. Rows are replaced on each sync, so an empty array clears them.
    /// </summary>
    public class RingDeviceSettingListValue
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>The settings key the element came from, for example pir_motion_zones.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Zero-based position of the element in Ring's array.</summary>
        public int Position { get; set; }

        /// <summary>The element as text (a string value, or the JSON text of a number).</summary>
        public string? Value { get; set; }
    }
}
