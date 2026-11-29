using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Logging;

using Moq;

using VideoForensics.Client.WebApp.Services;

using Xunit;

namespace VideoForensics.Client.WebApp.Tests.Services
{
    /// <summary>
    /// Circuit open, connection up and down, and close are logged, so a dropped live page shows in the logs.
    /// </summary>
    public class CircuitLifecycleLogHandlerTests
    {
        [Fact]
        public async Task OnConnectionDownAsync_LogsAWarning()
        {
            // Arrange
            var logger = new Mock<ILogger<CircuitLifecycleLogHandler>>();
            var handler = new CircuitLifecycleLogHandler(logger.Object);

            // Act
            await handler.OnConnectionDownAsync(null!, CancellationToken.None);

            // Assert
            logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
        }

        [Fact]
        public async Task OnCircuitClosedAsync_LogsAWarning()
        {
            // Arrange
            var logger = new Mock<ILogger<CircuitLifecycleLogHandler>>();
            var handler = new CircuitLifecycleLogHandler(logger.Object);

            // Act
            await handler.OnCircuitClosedAsync(null!, CancellationToken.None);

            // Assert
            logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
        }
    }
}
