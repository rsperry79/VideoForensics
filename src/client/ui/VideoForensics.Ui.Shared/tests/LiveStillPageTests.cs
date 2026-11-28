using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Moq;

using VideoForensics.Client.Common.Contracts;

using Xunit;

namespace VideoForensics.Client.Ui.Shared.Tests
{
    public class LiveStillPageTests : BunitContext
    {
        [Fact]
        public void LiveStill_ShowsTheTicketedUrlForTheStill()
        {
            // Arrange
            var stillId = Guid.NewGuid();
            var ticketUrl = "/api/v1/media/" + stillId + "/content?ticket=abc";
            var urls = new Mock<IMediaContentUrlProvider>();
            _ = urls
                .Setup(u => u.GetContentUrlsAsync(It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(stillId)), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, string> { [stillId] = ticketUrl });
            Services.AddLocalization();
            Services.AddSingleton(urls.Object);

            // Act
            IRenderedComponent<VideoForensics.Client.Ui.Shared.Pages.LiveStill> cut =
                Render<VideoForensics.Client.Ui.Shared.Pages.LiveStill>(p => p.Add(c => c.StillId, stillId));

            // Assert: the image uses the ticket URL, which the browser can load without a bearer token
            cut.WaitForAssertion(() => Assert.Equal(ticketUrl, cut.Find("[data-testid='live-still-image']").GetAttribute("src")));
        }

        [Fact]
        public void LiveStill_UnknownStill_ShowsTheMissingMessage()
        {
            // Arrange
            var urls = new Mock<IMediaContentUrlProvider>();
            _ = urls
                .Setup(u => u.GetContentUrlsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, string>());
            Services.AddLocalization();
            Services.AddSingleton(urls.Object);

            // Act
            IRenderedComponent<VideoForensics.Client.Ui.Shared.Pages.LiveStill> cut =
                Render<VideoForensics.Client.Ui.Shared.Pages.LiveStill>(p => p.Add(c => c.StillId, Guid.NewGuid()));

            // Assert
            cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid='live-still-missing']")));
        }
    }
}
