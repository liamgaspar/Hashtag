using Hashtag.Domain;
using Hashtag.Utils;

namespace Hashtag.Tests.Utils;

public class SnapshotServiceTests
{
    [Fact]
    public void CreateSnapshot_ShouldThrowWhenPageIsNull()
    {
        // Arrange
        var mockPathService = new Mock<IPathService>();
        var snapshotService = new SnapshotService(mockPathService.Object);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            snapshotService.CreateSnapshot(null!, "test"));
    }

    [Fact]
    public async Task CreateSnapshotAsync_ShouldThrowWhenPageIsNull()
    {
        // Arrange
        var mockPathService = new Mock<IPathService>();
        var snapshotService = new SnapshotService(mockPathService.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await snapshotService.CreateSnapshotAsync(null!, "test"));
    }

    [Fact]
    public void RestoreSnapshot_ShouldThrowWhenAssetPathIsNull()
    {
        // Arrange
        var mockPathService = new Mock<IPathService>();
        var snapshotService = new SnapshotService(mockPathService.Object);
        var snapshot = new Snapshot { AssetPath = null };

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            snapshotService.RestoreSnapshot(snapshot));
    }

    [Fact]
    public async Task RestoreSnapshotAsync_ShouldThrowWhenAssetPathIsNull()
    {
        // Arrange
        var mockPathService = new Mock<IPathService>();
        var snapshotService = new SnapshotService(mockPathService.Object);
        var snapshot = new Snapshot { AssetPath = null };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await snapshotService.RestoreSnapshotAsync(snapshot));
    }

    [Fact]
    public void CreateSnapshot_ShouldReturnSnapshotWithCorrectPageId()
    {
        // Arrange
        var tempDir = Path.GetTempPath();
        var snapshotPath = Path.Combine(tempDir, $"snapshot_{Guid.NewGuid():N}.json");

        try
        {
            var mockPathService = new Mock<IPathService>();
            var page = new Page { Title = "Test Page" };

            mockPathService.Setup(p => p.CreateSnapshotPath(page.Id, "test"))
                .Returns(snapshotPath);
            mockPathService.Setup(p => p.ToRelative(snapshotPath))
                .Returns(Path.GetFileName(snapshotPath));
            mockPathService.Setup(p => p.ToAbsolute(It.IsAny<string>()))
                .Returns(snapshotPath);

            var snapshotService = new SnapshotService(mockPathService.Object);

            // Act
            var result = snapshotService.CreateSnapshot(page, "test");

            // Assert
            result.Should().NotBeNull();
            result.PageId.Should().Be(page.Id);
            result.Name.Should().Be("test");
        }
        finally
        {
            if (File.Exists(snapshotPath))
                File.Delete(snapshotPath);
        }
    }
}
