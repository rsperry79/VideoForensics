using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VideoForensics.Client.WebApp.Startup;
using Xunit;

namespace VideoForensics.Client.WebApp.Tests.Startup
{
    public class CircuitHubLimitsTests
    {
        // ComponentHub, the Blazor circuit hub, is internal to the framework, so it is resolved by its assembly-qualified name.
        private static readonly Type CircuitHubType = Type.GetType(
            "Microsoft.AspNetCore.Components.Server.ComponentHub, Microsoft.AspNetCore.Components.Server",
            throwOnError: true)!;

        [Fact]
        public void CircuitHub_AllowsTheLiveStillFrameSize()
        {
            // Arrange
            var services = new ServiceCollection();
            _ = services.AddRazorComponents().AddInteractiveServerComponents().ConfigureCircuitHubLimit();
            using ServiceProvider provider = services.BuildServiceProvider();
            Type optionsType = typeof(IOptions<>).MakeGenericType(typeof(HubOptions<>).MakeGenericType(CircuitHubType));

            // Act
            object wrapper = provider.GetRequiredService(optionsType);
            var options = (HubOptions)optionsType.GetProperty("Value")!.GetValue(wrapper)!;

            // Assert
            Assert.Equal(CircuitHubLimits.MaxReceiveBytes, options.MaximumReceiveMessageSize);
        }

        [Fact]
        public void LiveHubs_KeepTheDefaultReceiveLimit()
        {
            // Arrange: the live hubs use the global SignalR options, which must stay at the default.
            var services = new ServiceCollection();
            _ = services.AddRazorComponents().AddInteractiveServerComponents().ConfigureCircuitHubLimit();
            _ = services.AddSignalR();
            using ServiceProvider provider = services.BuildServiceProvider();

            // Act
            HubOptions global = provider.GetRequiredService<IOptions<HubOptions>>().Value;

            // Assert
            Assert.Equal(32 * 1024, global.MaximumReceiveMessageSize);
        }
    }
}
