using Microsoft.AspNetCore.Components.Server.Circuits;

namespace VideoForensics.Client.WebApp.Services
{
    /// <summary>
    /// Logs each Blazor circuit's lifecycle: opened, connection up and down, and closed. A live page that drops
    /// without an error otherwise leaves no trace of when or which circuit ended.
    /// </summary>
    public sealed class CircuitLifecycleLogHandler(ILogger<CircuitLifecycleLogHandler> logger) : CircuitHandler
    {
        public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            logger.LogInformation("Blazor circuit {CircuitId} opened", IdOf(circuit));
            return Task.CompletedTask;
        }

        public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            logger.LogInformation("Blazor circuit {CircuitId} connection up", IdOf(circuit));
            return Task.CompletedTask;
        }

        public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            logger.LogWarning("Blazor circuit {CircuitId} connection down", IdOf(circuit));
            return Task.CompletedTask;
        }

        public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            logger.LogWarning("Blazor circuit {CircuitId} closed", IdOf(circuit));
            return Task.CompletedTask;
        }

        private static string IdOf(Circuit? circuit) => circuit?.Id ?? "unknown";
    }
}
