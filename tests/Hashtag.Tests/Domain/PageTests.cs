using Hashtag.Domain;

namespace Hashtag.Tests.Domain;

public class PageTests
{
    [Fact]
    public void Constructor_ShouldInitializeWithDefaults()
    {
        // Act
        var page = new Page();

        // Assert
        page.Id.Should().NotBeEmpty();
        page.NotebookId.Should().BeEmpty();
        page.Title.Should().BeEmpty();
        page.Index.Should().Be(0);
        page.Layout.Should().Be(PageLayout.Single);
        page.ThumbnailPath.Should().BeNull();
        page.BackgroundAssetPath.Should().BeNull();
        page.Document.Should().NotBeNull();
        page.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        page.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Rename_ShouldUpdateTitle()
    {
        // Arrange
        var page = new Page();
        var newTitle = "New Page Title";

        // Act
        page.Rename(newTitle);

        // Assert
        page.Title.Should().Be(newTitle);
    }

    [Fact]
    public void Reorder_ShouldUpdateIndex()
    {
        // Arrange
        var page = new Page();

        // Act
        page.Reorder(5);

        // Assert
        page.Index.Should().Be(5);
    }

    [Fact]
    public void Touch_ShouldUpdateUpdatedAt()
    {
        // Arrange
        var page = new Page();
        var originalUpdatedAt = page.UpdatedAt;
        Thread.Sleep(10);

        // Act
        page.Touch();

        // Assert
        page.UpdatedAt.Should().BeAfter(originalUpdatedAt);
    }
}
