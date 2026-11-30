using Microsoft.Extensions.DependencyInjection;

namespace VideoForensics.Client.WebApp.Startup
{
    /// <summary>
    /// Receive limit for the Blazor circuit hub only. The live still grab sends a JPEG of a full frame (about 1 MB as base64)
    /// back over the circuit, and the 32 KB default closes the circuit on it. The live hubs keep the default limit.
    /// </summary>
    public static class CircuitHubLimits
    {
        /// <summary>Covers a 4K JPEG frame encoded as base64.</summary>
        public const int MaxReceiveBytes = 4 * 1024 * 1024;

        public static IServerSideBlazorBuilder ConfigureCircuitHubLimit(this IServerSideBlazorBuilder builder) =>
            builder.AddHubOptions(options => options.MaximumReceiveMessageSize = MaxReceiveBytes);
    }
}
