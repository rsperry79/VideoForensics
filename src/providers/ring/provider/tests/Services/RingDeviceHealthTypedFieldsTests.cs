using System.Text.Json;

using VideoForensics.Providers.Ring.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Health scalars that doorbots, chimes and stickup cams report but the parser did not store (channel, tx rate, run mode,
    /// and similar). Each one lands in a typed column; numeric values Ring sends as strings are read as numbers.
    /// </summary>
    public class RingDeviceHealthTypedFieldsTests
    {
        private const string Health =
            "{\"channel\":\"6\",\"egress_tx_rate\":\"11.52\",\"egress_tx_rate_category\":\"poor\",\"fast_ping_hop1_score\":\"0.7\"," +
            "\"tx_rate\":6,\"current_bandwidth_category\":\"unknown\",\"pref_run_mode\":\"low_power\",\"run_mode\":\"low_power\"," +
            "\"ac_power\":1,\"battery_save\":false,\"encryption_group_error\":-1,\"iperf_tcp_throughput\":\"40398 Kbps\",\"night_light_state\":true}";

        [Fact]
        public void RingDeviceHealthParser_TypedHealthScalars_MapToTheirColumns()
        {
            RingReportedHealth parsed = RingDeviceHealthParser.Parse(JsonSerializer.Deserialize<DeviceHealth>(Health)!)!;

            Assert.Equal("6", parsed.Extras.Channel);
            Assert.Equal(11.52m, parsed.Extras.EgressTxRate);
            Assert.Equal("poor", parsed.Extras.EgressTxRateCategory);
            Assert.Equal(0.7m, parsed.Extras.FastPingHop1Score);
            Assert.Equal(6, parsed.Extras.TxRate);
            Assert.Equal("unknown", parsed.Extras.CurrentBandwidthCategory);
            Assert.Equal("low_power", parsed.Extras.PrefRunMode);
            Assert.Equal("low_power", parsed.Extras.RunMode);
            Assert.Equal(1, parsed.Extras.AcPower);
            Assert.False(parsed.Extras.BatterySave);
            Assert.Equal(-1, parsed.Extras.EncryptionGroupError);
            Assert.Equal("40398 Kbps", parsed.Extras.IperfTcpThroughput);
            Assert.True(parsed.Extras.NightLightState);
        }

        [Fact]
        public void RingDeviceHealthParser_TypedHealthScalars_AreNotReportedUnstored()
        {
            RingReportedHealth parsed = RingDeviceHealthParser.Parse(JsonSerializer.Deserialize<DeviceHealth>(Health)!)!;

            Assert.DoesNotContain(parsed.Unstored, n => n.Contains("channel", System.StringComparison.Ordinal)
                || n.Contains("egress_tx_rate", System.StringComparison.Ordinal)
                || n.Contains("tx_rate", System.StringComparison.Ordinal));
        }

        [Fact]
        public void RingDeviceHealthParser_NonNumericStringScore_IsNotStoredAndIsNoted()
        {
            const string bad = "{\"egress_tx_rate\":\"n/a\"}";

            RingReportedHealth parsed = RingDeviceHealthParser.Parse(JsonSerializer.Deserialize<DeviceHealth>(bad)!)!;

            Assert.Null(parsed.Extras.EgressTxRate);
            Assert.Contains(parsed.Unstored, n => n.StartsWith("health.egress_tx_rate", System.StringComparison.Ordinal));
        }
    }
}
