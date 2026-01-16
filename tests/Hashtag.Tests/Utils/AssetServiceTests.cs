using Hashtag.Utils;

namespace Hashtag.Tests.Utils;

public class AssetServiceTests
{
    [Fact]
    public void ImportAsset_ShouldThrowWhenFileDoesNotExist()
    {
        // Arrange
        var mockPathService = new Mock<IPathService>();
        var assetService = new AssetService(mockPathService.Object);

        // Act & Assert
        Assert.Throws<FileNotFoundException>(() =>
            assetService.ImportAsset("/nonexistent/file.png"));
    }

    [Fact]
    public async Task ImportAssetAsync_ShouldThrowWhenFileDoesNotExist()
    {
        // Arrange
        var mockPathService = new Mock<IPathService>();
        var assetService = new AssetService(mockPathService.Object);

        // Act & Assert
        await Assert.ThrowsAsync<FileNotFoundException>(async () =>
            await assetService.ImportAssetAsync("/nonexistent/file.png"));
    }

    [Fact]
    public void ImportAsset_ShouldCallPathServiceMethods()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        var tempDir = Path.GetTempPath();

        try
        {
            File.WriteAllText(tempFile, "test content");

            var mockPathService = new Mock<IPathService>();
            mockPathService.Setup(p => p.CreateAssetPath(tempFile))
                .Returns("asset_123.txt");
            mockPathService.Setup(p => p.ToAbsolute("asset_123.txt"))
                .Returns(Path.Combine(tempDir, "asset_123.txt"));

            var assetService = new AssetService(mockPathService.Object);

            // Act
            var result = assetService.ImportAsset(tempFile);

            // Assert
            result.Should().Be("asset_123.txt");
            mockPathService.Verify(p => p.CreateAssetPath(tempFile), Times.Once);
            mockPathService.Verify(p => p.ToAbsolute("asset_123.txt"), Times.Once);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);

            var destFile = Path.Combine(tempDir, "asset_123.txt");
            if (File.Exists(destFile))
                File.Delete(destFile);
        }
    }
}
