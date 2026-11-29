namespace VideoForensics.Data.Common.Entities
{
    /// <summary>One advanced motion zone (zone1..zone3) of a stickup cam.</summary>
    public class DeviceAdvancedMotionZone
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }
        /// <summary>Ring's key for the zone: zone1, zone2 or zone3.</summary>
        public string ZoneKey { get; set; } = string.Empty;

        /// <summary>Where the zone came from: "advanced" (advanced_motion_zones) or "hybrid" (hybrid_motion_zones, stickup cams).</summary>
        public string Source { get; set; } = "advanced";
        public string? Name { get; set; }
        public int? State { get; set; }
        public List<DeviceAdvancedMotionZoneVertex> Vertices { get; set; } = [];
    }
}
