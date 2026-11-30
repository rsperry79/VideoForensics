using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Moq;

using VideoForensics.Client.Common.Contracts;
using VideoForensics.Client.Core.Tools;
using VideoForensics.Core.Api.Contracts;
using VideoForensics.Core.Forensics.Interfaces;
using VideoForensics.Core.Providers.Common.Contracts;
using VideoForensics.Data.Common.Contracts;
using VideoForensics.Data.Common.Entities;

using Xunit;

using Device = VideoForensics.Data.Common.Entities.Device;

namespace VideoForensics.Client.Core.Tests.Tools
{
    public class LiveViewSessionOrchestratorTests
    {
        private readonly Mock<ILogger<LiveViewSessionOrchestrator>> _loggerMock;
        private readonly Mock<ILiveViewSessionRepository> _sessionRepositoryMock;
        private readonly Mock<ILiveViewInterferenceScorer> _scorerMock;
        private readonly Mock<IDeviceWriteRepository> _deviceRepositoryMock;
        private readonly Mock<IForensicsConfiguration> _configMock;
        private readonly Mock<IProviderApiBudgetGuard> _budgetGuardMock;
        private readonly Mock<INotificationDispatcher> _notificationDispatcherMock;

        public LiveViewSessionOrchestratorTests()
        {
            _loggerMock = new Mock<ILogger<LiveViewSessionOrchestrator>>();
            _sessionRepositoryMock = new Mock<ILiveViewSessionRepository>();
            _scorerMock = new Mock<ILiveViewInterferenceScorer>();
            _deviceRepositoryMock = new Mock<IDeviceWriteRepository>();
            _configMock = new Mock<IForensicsConfiguration>();
            _budgetGuardMock = new Mock<IProviderApiBudgetGuard>();
            _notificationDispatcherMock = new Mock<INotificationDispatcher>();

            // Default config: live view enabled
            _ = _configMock.Setup(c => c.EnableLiveView).Returns(true);
            _ = _configMock.Setup(c => c.LiveViewIdleTimeoutMinutes).Returns(5);
            _ = _configMock.Setup(c => c.LiveViewTelemetrySampleIntervalSeconds).Returns(2);
            _ = _configMock.Setup(c => c.SustainedModeMaxDurationMinutes).Returns(240);
        }

        private static async Task<bool> TryStartAsync(LiveViewSessionOrchestrator orchestrator, Guid deviceId)
        {
            try
            {
                _ = await orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, null, CancellationToken.None);
                return true;
            }
            catch (LiveViewCapReachedException)
            {
                return false;
            }
        }

        [Fact]
        public async Task StartAsync_AtConfiguredCap_RefusesANewDevice()
        {
            // Arrange: cap of 2 with two devices already live
            _ = _configMock.Setup(c => c.LiveViewMaxConcurrentSessions).Returns(2);
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            var third = Guid.NewGuid();
            ArrangeIdleDevice(first);
            ArrangeIdleDevice(second);
            ArrangeIdleDevice(third);
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(ProvidersFor("Ring", ProviderNamed("Ring").Object));
            _ = await orchestrator.StartAsync(first, LiveViewTriggerReason.Manual, null, CancellationToken.None);
            _ = await orchestrator.StartAsync(second, LiveViewTriggerReason.Manual, null, CancellationToken.None);

            // Act & Assert
            _ = await Assert.ThrowsAsync<LiveViewCapReachedException>(
                () => orchestrator.StartAsync(third, LiveViewTriggerReason.Manual, null, CancellationToken.None));
        }

        [Fact]
        public async Task StartAsync_DeviceAlreadyLiveAtCap_ReturnsItsSessionWithoutRefusing()
        {
            // Arrange: cap of 2 with both slots used; the first device's session is in the database
            _ = _configMock.Setup(c => c.LiveViewMaxConcurrentSessions).Returns(2);
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            ArrangeIdleDevice(first);
            ArrangeIdleDevice(second);
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(ProvidersFor("Ring", ProviderNamed("Ring").Object));
            LiveViewSession firstSession = await orchestrator.StartAsync(first, LiveViewTriggerReason.Manual, null, CancellationToken.None);
            _ = await orchestrator.StartAsync(second, LiveViewTriggerReason.Manual, null, CancellationToken.None);
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(first, It.IsAny<CancellationToken>()))
                .ReturnsAsync(firstSession);

            // Act
            LiveViewSession again = await orchestrator.StartAsync(first, LiveViewTriggerReason.Manual, null, CancellationToken.None);

            // Assert
            Assert.Equal(firstSession.Id, again.Id);
        }

        [Fact]
        public async Task StartAsync_ConfigUnset_AllowsFourStreamsAndRefusesTheFifth()
        {
            // Arrange: the config mock returns 0 for the unset key, which must mean the default of 4
            var devices = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
            foreach (Guid device in devices)
            {
                ArrangeIdleDevice(device);
            }
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(ProvidersFor("Ring", ProviderNamed("Ring").Object));

            // Act: the first four starts must succeed
            for (int i = 0; i < 4; i++)
            {
                _ = await orchestrator.StartAsync(devices[i], LiveViewTriggerReason.Manual, null, CancellationToken.None);
            }

            // Assert: the fifth distinct device is refused
            _ = await Assert.ThrowsAsync<LiveViewCapReachedException>(
                () => orchestrator.StartAsync(devices[4], LiveViewTriggerReason.Manual, null, CancellationToken.None));
        }

        [Fact]
        public async Task StartAsync_ConcurrentStartsWithOneSlotLeft_ExactlyOneSucceeds()
        {
            // Arrange: cap of 2 with one device live, so one slot is left
            _ = _configMock.Setup(c => c.LiveViewMaxConcurrentSessions).Returns(2);
            var live = Guid.NewGuid();
            var contenderA = Guid.NewGuid();
            var contenderB = Guid.NewGuid();
            ArrangeIdleDevice(live);
            ArrangeIdleDevice(contenderA);
            ArrangeIdleDevice(contenderB);

            // The provider yields, so the second start runs while the first is still connecting
            var provider = new Mock<ILiveViewCapableProvider>();
            _ = provider.SetupGet(p => p.ProviderName).Returns("Ring");
            _ = provider.Setup(p => p.StartLiveViewAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Returns(async () =>
                {
                    await Task.Delay(50);
                    return new Mock<ILiveViewConnection>().Object;
                });
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(ProvidersFor("Ring", provider.Object));
            _ = await orchestrator.StartAsync(live, LiveViewTriggerReason.Manual, null, CancellationToken.None);

            // Act
            bool[] results = await Task.WhenAll(
                TryStartAsync(orchestrator, contenderA),
                TryStartAsync(orchestrator, contenderB));

            // Assert
            Assert.Equal(1, results.Count(succeeded => succeeded));
        }

        private LiveViewSessionOrchestrator CreateOrchestrator(Mock<IServiceProvider>? serviceProviderMock = null)
        {
            // The orchestrator opens a DI scope per operation. Wire the scope factory to a scope whose
            // provider resolves the repository and service mocks, mirroring the production registration.
            Mock<IServiceProvider> sp = serviceProviderMock ?? new Mock<IServiceProvider>();
            _ = sp.Setup(s => s.GetService(typeof(ILiveViewSessionRepository))).Returns(_sessionRepositoryMock.Object);
            _ = sp.Setup(s => s.GetService(typeof(IDeviceWriteRepository))).Returns(_deviceRepositoryMock.Object);
            _ = sp.Setup(s => s.GetService(typeof(IProviderApiBudgetGuard))).Returns(_budgetGuardMock.Object);
            _ = sp.Setup(s => s.GetService(typeof(INotificationDispatcher))).Returns(_notificationDispatcherMock.Object);

            var scopeMock = new Mock<IServiceScope>();
            _ = scopeMock.Setup(s => s.ServiceProvider).Returns(sp.Object);

            var scopeFactoryMock = new Mock<IServiceScopeFactory>();
            _ = scopeFactoryMock.Setup(f => f.CreateScope()).Returns(scopeMock.Object);

            return new LiveViewSessionOrchestrator(
                _loggerMock.Object,
                scopeFactoryMock.Object,
                _scorerMock.Object,
                _configMock.Object,
                new NullLiveViewTelemetryPublisher());
        }

        private static readonly Guid RingAccountId = Guid.Parse("0f0f0f0f-0000-4000-8000-0000000000aa");

        private static Mock<ILiveViewCapableProvider> ProviderNamed(string name)
        {
            var provider = new Mock<ILiveViewCapableProvider>();
            _ = provider.SetupGet(p => p.ProviderName).Returns(name);
            _ = provider.Setup(p => p.StartLiveViewAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Mock<ILiveViewConnection>().Object);
            return provider;
        }

        private Mock<IServiceProvider> ProvidersFor(string accountProvider, params ILiveViewCapableProvider[] registered)
        {
            var locationRepository = new Mock<ILocationWriteRepository>();
            _ = locationRepository
                .Setup(r => r.ListProviderAccountsForLocationAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new ProviderAccount { Id = RingAccountId, ProviderName = accountProvider }]);

            var sp = new Mock<IServiceProvider>();
            _ = sp.Setup(s => s.GetService(typeof(ILocationWriteRepository))).Returns(locationRepository.Object);
            _ = sp.Setup(s => s.GetService(typeof(IEnumerable<ILiveViewCapableProvider>))).Returns(registered);
            return sp;
        }

        private void ArrangeIdleDevice(Guid deviceId)
        {
            var device = new Device { Id = deviceId, ProviderDeviceId = "doorbot:1", LocationId = Guid.NewGuid(), Name = "Door", Type = "camera" };
            _ = _deviceRepositoryMock.Setup(r => r.GetAsync(deviceId, It.IsAny<CancellationToken>())).ReturnsAsync(device);
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession?)null);
            _ = _budgetGuardMock.Setup(b => b.TryConsumeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);
        }

        [Fact]
        public async Task StartAsync_RingDeviceWithSeveralProvidersRegistered_UsesTheRingProvider()
        {
            // Arrange: Uniview is registered last, as in production, and is what a plain GetService returns.
            var deviceId = Guid.NewGuid();
            ArrangeIdleDevice(deviceId);
            Mock<ILiveViewCapableProvider> ring = ProviderNamed("Ring");
            Mock<ILiveViewCapableProvider> uniview = ProviderNamed("Uniview");
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(
                ProvidersFor("Ring", ring.Object, uniview.Object));

            // Act
            _ = await orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, Guid.NewGuid(), CancellationToken.None);

            // Assert
            ring.Verify(p => p.StartLiveViewAsync("doorbot:1", RingAccountId, It.IsAny<CancellationToken>()), Times.Once);
            uniview.Verify(p => p.StartLiveViewAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            _budgetGuardMock.Verify(b => b.TryConsumeAsync("Ring", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task StartAsync_DeviceWhoseProviderHasNoLiveView_ThrowsNotSupportedNamingThatProvider()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            ArrangeIdleDevice(deviceId);
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(
                ProvidersFor("Blink", ProviderNamed("Ring").Object));

            // Act
            NotSupportedException ex = await Assert.ThrowsAsync<NotSupportedException>(
                () => orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, Guid.NewGuid(), CancellationToken.None));

            // Assert
            Assert.Contains("Blink", ex.Message);
        }

        [Fact]
        public async Task StartAsync_NoActiveSession_CreatesAndPersistsStartingSession()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            var operatorId = Guid.NewGuid();
            var device = new Device
            {
                Id = deviceId,
                ProviderDeviceId = "ring-device-123",
                LocationId = Guid.NewGuid(),
                Name = "Test Camera",
                Type = "camera"
            };

            var mockConnection = new Mock<ILiveViewConnection>();
            var mockProvider = new Mock<ILiveViewCapableProvider>();
            _ = mockProvider.Setup(p => p.StartLiveViewAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockConnection.Object);

            _ = _deviceRepositoryMock.Setup(r => r.GetAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(device);
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession?)null);
            _ = _budgetGuardMock.Setup(b => b.TryConsumeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);

            var spMock = new Mock<IServiceProvider>();
            LiveViewProviderWiring.Register(spMock, mockProvider);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(spMock);

            // Act
            LiveViewSession result = await orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, operatorId, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(deviceId, result.DeviceId);
            Assert.Equal(LiveViewTriggerReason.Manual, result.TriggerReason);
            Assert.Equal(operatorId, result.OperatorId);
            Assert.True(result.State is LiveViewSessionState.Starting or LiveViewSessionState.Active);
            _sessionRepositoryMock.Verify(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task StartAsync_ConnectedDuringPersist_TransitionsSessionToActive()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            var device = new Device
            {
                Id = deviceId,
                ProviderDeviceId = "ring-device-123",
                LocationId = Guid.NewGuid(),
                Name = "Test Camera",
                Type = "camera"
            };

            var mockConnection = new Mock<ILiveViewConnection>();
            var mockProvider = new Mock<ILiveViewCapableProvider>();
            _ = mockProvider.Setup(p => p.StartLiveViewAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockConnection.Object);

            _ = _deviceRepositoryMock.Setup(r => r.GetAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(device);
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession?)null);
            _ = _budgetGuardMock.Setup(b => b.TryConsumeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // The peer connects while the Starting row is still being written. The state event has no replay,
            // so a handler attached only after the write would miss it. Raise once; the handler's own upsert must not re-raise.
            int upserts = 0;
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .Returns((LiveViewSession s, CancellationToken _) =>
                {
                    upserts++;
                    if (upserts == 1)
                    {
                        mockConnection.Raise(c => c.OnConnectionStateChange += null, LiveViewConnectionStateDto.Connected);
                    }

                    return Task.FromResult(s);
                });

            var spMock = new Mock<IServiceProvider>();
            LiveViewProviderWiring.Register(spMock, mockProvider);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(spMock);

            // Act
            _ = await orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, Guid.NewGuid(), CancellationToken.None);

            // Assert
            _sessionRepositoryMock.Verify(
                r => r.UpsertSessionAsync(It.Is<LiveViewSession>(s => s.State == LiveViewSessionState.Active), It.IsAny<CancellationToken>()),
                Times.AtLeastOnce);
        }

        [Fact]
        public async Task StartAsync_FailedDuringPersist_ReleasesTheSlot()
        {
            // Arrange: one stream allowed, so a handle left behind by the failed start would refuse the next start.
            var deviceId = Guid.NewGuid();
            var device = new Device
            {
                Id = deviceId,
                ProviderDeviceId = "ring-device-456",
                LocationId = Guid.NewGuid(),
                Name = "Test Camera",
                Type = "camera"
            };

            _ = _configMock.Setup(c => c.LiveViewMaxConcurrentSessions).Returns(1);
            var mockConnection = new Mock<ILiveViewConnection>();
            var mockProvider = new Mock<ILiveViewCapableProvider>();
            _ = mockProvider.Setup(p => p.StartLiveViewAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockConnection.Object);

            _ = _deviceRepositoryMock.Setup(r => r.GetAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(device);
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession?)null);
            _ = _budgetGuardMock.Setup(b => b.TryConsumeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // The peer fails while the Starting row is being written, before the handle is committed.
            int upserts = 0;
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .Returns((LiveViewSession s, CancellationToken _) =>
                {
                    upserts++;
                    if (upserts == 1)
                    {
                        mockConnection.Raise(c => c.OnConnectionStateChange += null, LiveViewConnectionStateDto.Failed);
                    }

                    return Task.FromResult(s);
                });

            var spMock = new Mock<IServiceProvider>();
            LiveViewProviderWiring.Register(spMock, mockProvider);
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(spMock);

            // Act: the failed start returns, then a second start must not see a full cap.
            _ = await orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, Guid.NewGuid(), CancellationToken.None);
            Exception? secondStartError = await Record.ExceptionAsync(() =>
                orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, Guid.NewGuid(), CancellationToken.None));

            // Assert
            Assert.IsNotType<LiveViewCapReachedException>(secondStartError);
        }

        [Fact]
        public async Task StartAsync_ExistingActiveSession_ReturnsExistingWithoutStartingSecondConnection()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            var existingSessionId = Guid.NewGuid();
            var existingSession = new LiveViewSession
            {
                Id = existingSessionId,
                DeviceId = deviceId,
                State = LiveViewSessionState.Active,
                TriggerReason = LiveViewTriggerReason.Manual
            };

            var device = new Device
            {
                Id = deviceId,
                ProviderDeviceId = "ring-device-123",
                LocationId = Guid.NewGuid(),
                Name = "Test",
                Type = "camera"
            };
            var mockProvider = new Mock<ILiveViewCapableProvider>();

            _ = _deviceRepositoryMock.Setup(r => r.GetAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(device);
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingSession);

            var spMock = new Mock<IServiceProvider>();
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(spMock);

            // Act
            LiveViewSession result = await orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, null, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(existingSessionId, result.Id);
            mockProvider.Verify(p => p.StartLiveViewAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task StartAsync_LiveViewDisabled_ThrowsInvalidOperationException()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            _ = _configMock.Setup(c => c.EnableLiveView).Returns(false);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act & Assert
            InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, null, CancellationToken.None));
            Assert.Contains("disabled", ex.Message);
        }

        [Fact]
        public async Task StartAsync_BudgetExceeded_DoesNotCallProvider()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            var device = new Device
            {
                Id = deviceId,
                ProviderDeviceId = "ring-device-123",
                LocationId = Guid.NewGuid(),
                Name = "Test",
                Type = "camera"
            };
            var mockProvider = new Mock<ILiveViewCapableProvider>();

            _ = _deviceRepositoryMock.Setup(r => r.GetAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(device);
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession?)null);
            _ = _budgetGuardMock.Setup(b => b.TryConsumeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var spMock = new Mock<IServiceProvider>();
            LiveViewProviderWiring.Register(spMock, mockProvider);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(spMock);

            // Act & Assert
            VideoForensics.Core.Api.Contracts.ProviderBudgetExceededException ex = await Assert.ThrowsAsync<VideoForensics.Core.Api.Contracts.ProviderBudgetExceededException>(
                () => orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, null, CancellationToken.None));
            mockProvider.Verify(p => p.StartLiveViewAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task StartAsync_NoProviderRegisteredForDevice_ThrowsNotSupported()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            var device = new Device
            {
                Id = deviceId,
                ProviderDeviceId = "device-123",
                LocationId = Guid.NewGuid(),
                Name = "Test",
                Type = "camera"
            };

            _ = _deviceRepositoryMock.Setup(r => r.GetAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(device);
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession?)null);
            _ = _budgetGuardMock.Setup(b => b.TryConsumeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            Mock<IServiceProvider> spMock = ProvidersFor("Ring");

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator(spMock);

            // Act & Assert
            NotSupportedException ex = await Assert.ThrowsAsync<NotSupportedException>(
                () => orchestrator.StartAsync(deviceId, LiveViewTriggerReason.Manual, null, CancellationToken.None));
        }

        [Fact]
        public async Task ExtendAsync_ActiveSession_UpdatesLastExtendedAtUtc()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession { Id = sessionId, State = LiveViewSessionState.Active };

            LiveViewSession? capturedSession = null;
            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .Callback<LiveViewSession, CancellationToken>((s, _) => capturedSession = s)
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();
            DateTime beforeExtend = DateTime.UtcNow;

            // Act
            await orchestrator.ExtendAsync(sessionId, CancellationToken.None);

            // Assert
            Assert.NotNull(capturedSession);
            Assert.True(capturedSession.LastExtendedAtUtc >= beforeExtend);
            _sessionRepositoryMock.Verify(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ExtendAsync_UnknownSessionId_ThrowsKeyNotFoundException()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession?)null);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act & Assert
            _ = await Assert.ThrowsAsync<KeyNotFoundException>(
                () => orchestrator.ExtendAsync(sessionId, CancellationToken.None));
        }

        [Fact]
        public async Task PromoteToSustainedAsync_ActiveSession_SetsIsSustainedAndDispatchesNotification()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            var deviceId = Guid.NewGuid();
            var operatorId = Guid.NewGuid();
            var session = new LiveViewSession
            {
                Id = sessionId,
                DeviceId = deviceId,
                State = LiveViewSessionState.Active,
                IsSustained = false,
                OperatorId = operatorId
            };

            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);
            _ = _notificationDispatcherMock.Setup(n => n.DispatchAsync(It.IsAny<NotificationEvent>(), It.IsAny<CancellationToken>()))
                .Callback<NotificationEvent, CancellationToken>((ne, ct) => { })
                .Returns(Task.CompletedTask);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            LiveViewSession result = await orchestrator.PromoteToSustainedAsync(sessionId, "Test promotion reason", CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.IsSustained);
            Assert.Equal(LiveViewSessionState.Sustained, result.State);
            _ = Assert.NotNull(result.SustainedSinceUtc);
            Assert.Equal("Test promotion reason", result.PromotionReason);
            _notificationDispatcherMock.Verify(
                n => n.DispatchAsync(It.Is<NotificationEvent>(ne => ne.EventType == "LiveViewSustainedModeEntered"), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task PromoteToSustainedAsync_WithBackgroundDuration_SetsSustainedUntilFromRequest()
        {
            // Arrange: 5-minute background run, well under the 240-minute cap.
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession { Id = sessionId, DeviceId = Guid.NewGuid(), State = LiveViewSessionState.Active };
            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            LiveViewSession result = await orchestrator.PromoteToSustainedAsync(sessionId, "Background", TimeSpan.FromMinutes(5), CancellationToken.None);

            // Assert
            Assert.NotNull(result.SustainedSinceUtc);
            Assert.Equal(result.SustainedSinceUtc!.Value.AddMinutes(5), result.SustainedUntilUtc);
        }

        [Fact]
        public async Task PromoteToSustainedAsync_BackgroundDurationAboveCap_ClampsToCap()
        {
            // Arrange: 10 hours requested against the 240-minute cap.
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession { Id = sessionId, DeviceId = Guid.NewGuid(), State = LiveViewSessionState.Active };
            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            LiveViewSession result = await orchestrator.PromoteToSustainedAsync(sessionId, "Background", TimeSpan.FromHours(10), CancellationToken.None);

            // Assert
            Assert.NotNull(result.SustainedSinceUtc);
            Assert.Equal(result.SustainedSinceUtc!.Value.AddMinutes(240), result.SustainedUntilUtc);
        }

        [Fact]
        public async Task PromoteToSustainedAsync_NoBackgroundDuration_LeavesSustainedUntilNull()
        {
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession { Id = sessionId, DeviceId = Guid.NewGuid(), State = LiveViewSessionState.Active };
            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);
            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            LiveViewSession result = await orchestrator.PromoteToSustainedAsync(sessionId, "Background", CancellationToken.None);

            Assert.Null(result.SustainedUntilUtc);
        }

        [Fact]
        public async Task PromoteToSustainedAsync_AlreadySustained_IsIdempotent()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession
            {
                Id = sessionId,
                State = LiveViewSessionState.Sustained,
                IsSustained = true,
                SustainedSinceUtc = DateTime.UtcNow.AddMinutes(-10)
            };

            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            LiveViewSession result = await orchestrator.PromoteToSustainedAsync(sessionId, "Another reason", CancellationToken.None);

            // Assert
            Assert.True(result.IsSustained);
            Assert.Equal(session.SustainedSinceUtc, result.SustainedSinceUtc);
        }

        [Fact]
        public async Task PromoteToSustainedAsync_NotificationDispatchThrows_StillPromotes()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession
            {
                Id = sessionId,
                State = LiveViewSessionState.Active,
                IsSustained = false,
                OperatorId = Guid.NewGuid()
            };

            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);
            _ = _notificationDispatcherMock.Setup(n => n.DispatchAsync(It.IsAny<NotificationEvent>(), It.IsAny<CancellationToken>()))
                .Callback<NotificationEvent, CancellationToken>((ne, ct) => { throw new Exception("Dispatch failed"); })
                .Returns(Task.CompletedTask);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            LiveViewSession result = await orchestrator.PromoteToSustainedAsync(sessionId, "Test", CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.IsSustained);
            _notificationDispatcherMock.Verify(n => n.DispatchAsync(It.IsAny<NotificationEvent>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DemoteFromSustainedAsync_SustainedSession_ClearsSustainedState()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession
            {
                Id = sessionId,
                State = LiveViewSessionState.Sustained,
                IsSustained = true,
                SustainedSinceUtc = DateTime.UtcNow.AddMinutes(-10)
            };

            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            LiveViewSession result = await orchestrator.DemoteFromSustainedAsync(sessionId, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.IsSustained);
            Assert.Null(result.SustainedSinceUtc);
            Assert.Equal(LiveViewSessionState.Active, result.State);
            _sessionRepositoryMock.Verify(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task StopAsync_ActiveSession_ClosesConnectionAndPersistsStoppedState()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession
            {
                Id = sessionId,
                State = LiveViewSessionState.Active
            };

            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);
            _ = _sessionRepositoryMock.Setup(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession s, CancellationToken _) => s);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            await orchestrator.StopAsync(sessionId, "ManualStop", CancellationToken.None);

            // Assert
            _sessionRepositoryMock.Verify(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task StopAsync_AlreadyStopped_IsIdempotent()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            var session = new LiveViewSession
            {
                Id = sessionId,
                State = LiveViewSessionState.Stopped,
                EndedAtUtc = DateTime.UtcNow.AddMinutes(-5)
            };

            _ = _sessionRepositoryMock.Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            await orchestrator.StopAsync(sessionId, "ManualStop", CancellationToken.None);

            // Assert
            _sessionRepositoryMock.Verify(r => r.UpsertSessionAsync(It.IsAny<LiveViewSession>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetActiveSessionAsync_DeviceWithNoSession_ReturnsNull()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LiveViewSession?)null);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            LiveViewSession? result = await orchestrator.GetActiveSessionAsync(deviceId, CancellationToken.None);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetActiveSessionAsync_DelegatesToRepository()
        {
            // Arrange
            var deviceId = Guid.NewGuid();
            var session = new LiveViewSession { Id = Guid.NewGuid(), DeviceId = deviceId, State = LiveViewSessionState.Active };
            _ = _sessionRepositoryMock.Setup(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);

            LiveViewSessionOrchestrator orchestrator = CreateOrchestrator();

            // Act
            LiveViewSession? result = await orchestrator.GetActiveSessionAsync(deviceId, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(session.Id, result.Id);
            Assert.Equal(session.State, result.State);
            _sessionRepositoryMock.Verify(r => r.GetActiveForDeviceAsync(deviceId, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
