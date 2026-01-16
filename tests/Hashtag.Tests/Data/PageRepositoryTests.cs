using Hashtag.Data;
using Hashtag.Domain;
using Hashtag.Utils;

namespace Hashtag.Tests.Data;

public class PageRepositoryTests : IDisposable
{
    private readonly string _testDir;
    private readonly LiteDbContext _context;
    private readonly Mock<IPathService> _mockPathService;
    private readonly PageRepository _repository;

    public PageRepositoryTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"hashtag_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testDir);

        _context = new LiteDbContext("test.db");
        _mockPathService = new Mock<IPathService>();
        _mockPathService.Setup(p => p.ToRelative(It.IsAny<string>()))
            .Returns<string>(s => s);

        _repository = new PageRepository(_context, _mockPathService.Object);
    }

    public void Dispose()
    {
        _context.Dispose();

        try
        {
            if (Directory.Exists(_testDir))
            {
                Directory.Delete(_testDir, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    [Fact]
    public void Add_ShouldInsertPage()
    {
        // Arrange
        var notebookId = Guid.NewGuid();
        var page = new Page { Title = "Test Page", NotebookId = notebookId };

        // Act
        var result = _repository.Add(page);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(page.Id);
    }

    [Fact]
    public void Get_ShouldReturnPageById()
    {
        // Arrange
        var page = new Page { Title = "Test Page" };
        _repository.Add(page);

        // Act
        var result = _repository.Get(page.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Test Page");
    }

    [Fact]
    public void Get_ShouldReturnNullWhenNotFound()
    {
        // Act
        var result = _repository.Get(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetByNotebook_ShouldReturnPagesForNotebook()
    {
        // Arrange
        var notebookId = Guid.NewGuid();
        _repository.Add(new Page { Title = "Page 1", NotebookId = notebookId, Index = 0 });
        _repository.Add(new Page { Title = "Page 2", NotebookId = notebookId, Index = 1 });
        _repository.Add(new Page { Title = "Other", NotebookId = Guid.NewGuid() });

        // Act
        var results = _repository.GetByNotebook(notebookId).ToList();

        // Assert
        results.Should().HaveCount(2);
        results.Should().AllSatisfy(p => p.NotebookId.Should().Be(notebookId));
    }

    [Fact]
    public void GetByNotebook_ShouldOrderByIndex()
    {
        // Arrange
        var notebookId = Guid.NewGuid();
        _repository.Add(new Page { Title = "Page 2", NotebookId = notebookId, Index = 2 });
        _repository.Add(new Page { Title = "Page 1", NotebookId = notebookId, Index = 1 });

        // Act
        var results = _repository.GetByNotebook(notebookId).ToList();

        // Assert
        results[0].Title.Should().Be("Page 1");
        results[1].Title.Should().Be("Page 2");
    }

    [Fact]
    public void Update_ShouldModifyPage()
    {
        // Arrange
        var page = new Page { Title = "Original" };
        _repository.Add(page);

        // Act
        page.Title = "Updated";
        _repository.Update(page);

        // Assert
        var result = _repository.Get(page.Id);
        result!.Title.Should().Be("Updated");
    }

    [Fact]
    public void Delete_ShouldRemovePage()
    {
        // Arrange
        var page = new Page { Title = "To Delete" };
        _repository.Add(page);

        // Act
        _repository.Delete(page.Id);

        // Assert
        var result = _repository.Get(page.Id);
        result.Should().BeNull();
    }

    [Fact]
    public void Add_ShouldEnsureDocumentIsNotNull()
    {
        // Arrange
        var page = new Page { Title = "Test" };
        page.Document = null!;

        // Act
        var result = _repository.Add(page);

        // Assert
        result.Document.Should().NotBeNull();
    }

    [Fact]
    public void Add_ShouldEnsureSettingsIsNotNull()
    {
        // Arrange
        var page = new Page { Title = "Test" };
        page.Document = new CanvasDocument { Settings = null! };

        // Act
        var result = _repository.Add(page);

        // Assert
        result.Document.Settings.Should().NotBeNull();
    }
}
