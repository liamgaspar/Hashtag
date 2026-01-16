using Hashtag.Domain;
using Hashtag.Utils;

namespace Hashtag.Tests.Utils;

public class ThumbnailServiceTests
{
    [Fact]
    public void Generate_ShouldThrowWhenPageIsNull()
    {
        // Arrange
        var mockPathService = new Mock<IPathService>();
        var thumbnailService = new ThumbnailService(mockPathService.Object);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            thumbnailService.Generate(null!, "test.png"));
    }

    [Fact]
    public async Task GenerateAsync_ShouldThrowWhenPageIsNull()
    {
        // Arrange
        var mockPathService = new Mock<IPathService>();
        var thumbnailService = new ThumbnailService(mockPathService.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await thumbnailService.GenerateAsync(null!, "test.png"));
    }

    [Fact]
    public void Generate_ShouldCreateThumbnailFile()
    {
        // Arrange
        var tempDir = Path.GetTempPath();
        var thumbnailPath = Path.Combine(tempDir, $"thumb_{Guid.NewGuid():N}.png");

        try
        {
            var mockPathService = new Mock<IPathService>();
            mockPathService.Setup(p => p.ToRelative(It.IsAny<string>()))
                .Returns<string>(s => Path.GetFileName(s));
            mockPathService.Setup(p => p.ToAbsolute(It.IsAny<string>()))
                .Returns(thumbnailPath);

            var page = new Page
            {
                Title = "Test Page",
                Document = new CanvasDocument()
            };
            page.Document.Settings = new CanvasSettings();

            var thumbnailService = new ThumbnailService(mockPathService.Object);

            // Act
            thumbnailService.Generate(page, thumbnailPath);

            // Assert
            File.Exists(thumbnailPath).Should().BeTrue();
        }
        finally
        {
            if (File.Exists(thumbnailPath))
                File.Delete(thumbnailPath);
        }
    }
}
