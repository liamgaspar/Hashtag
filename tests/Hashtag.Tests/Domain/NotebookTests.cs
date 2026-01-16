using Hashtag.Domain;

namespace Hashtag.Tests.Domain;

public class NotebookTests
{
    [Fact]
    public void Constructor_ShouldInitializeWithDefaults()
    {
        // Act
        var notebook = new Notebook();

        // Assert
        notebook.Id.Should().NotBeEmpty();
        notebook.Name.Should().BeEmpty();
        notebook.Description.Should().BeNull();
        notebook.CoverImagePath.Should().BeNull();
        notebook.PageIds.Should().BeEmpty();
        notebook.Tags.Should().BeEmpty();
        notebook.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        notebook.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void AddPage_ShouldAddPageId()
    {
        // Arrange
        var notebook = new Notebook();
        var page = new Page { NotebookId = notebook.Id };

        // Act
        notebook.AddPage(page);

        // Assert
        notebook.PageIds.Should().ContainSingle().Which.Should().Be(page.Id);
    }

    [Fact]
    public void AddPage_ShouldNotAddDuplicatePageId()
    {
        // Arrange
        var notebook = new Notebook();
        var page = new Page { NotebookId = notebook.Id };

        // Act
        notebook.AddPage(page);
        notebook.AddPage(page);

        // Assert
        notebook.PageIds.Should().ContainSingle();
    }

    [Fact]
    public void AddPage_ShouldThrowWhenPageIsNull()
    {
        // Arrange
        var notebook = new Notebook();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => notebook.AddPage(null!));
    }

    [Fact]
    public void RemovePage_ShouldRemovePageId()
    {
        // Arrange
        var notebook = new Notebook();
        var page = new Page { NotebookId = notebook.Id };
        notebook.AddPage(page);

        // Act
        notebook.RemovePage(page.Id);

        // Assert
        notebook.PageIds.Should().BeEmpty();
    }

    [Fact]
    public void Rename_ShouldUpdateName()
    {
        // Arrange
        var notebook = new Notebook();
        var newName = "New Notebook Name";

        // Act
        notebook.Rename(newName);

        // Assert
        notebook.Name.Should().Be(newName);
    }

    [Fact]
    public void Rename_ShouldTrimWhitespace()
    {
        // Arrange
        var notebook = new Notebook();

        // Act
        notebook.Rename("  Trimmed Name  ");

        // Assert
        notebook.Name.Should().Be("Trimmed Name");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_ShouldThrowWhenNameIsInvalid(string? invalidName)
    {
        // Arrange
        var notebook = new Notebook();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => notebook.Rename(invalidName!));
    }

    [Fact]
    public void Touch_ShouldUpdateUpdatedAt()
    {
        // Arrange
        var notebook = new Notebook();
        var originalUpdatedAt = notebook.UpdatedAt;
        Thread.Sleep(10);

        // Act
        notebook.Touch();

        // Assert
        notebook.UpdatedAt.Should().BeAfter(originalUpdatedAt);
    }

    [Fact]
    public void UpdateCover_ShouldSetCoverImagePath()
    {
        // Arrange
        var notebook = new Notebook();
        var coverPath = "covers/cover1.png";

        // Act
        notebook.UpdateCover(coverPath);

        // Assert
        notebook.CoverImagePath.Should().Be(coverPath);
    }
}
