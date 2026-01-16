using Hashtag.Data;
using Hashtag.Domain;
using Hashtag.Utils;

namespace Hashtag.Tests.Data;

public class NotebookRepositoryTests : IDisposable
{
    private readonly string _testDir;
    private readonly LiteDbContext _context;
    private readonly Mock<IPathService> _mockPathService;
    private readonly NotebookRepository _repository;

    public NotebookRepositoryTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"hashtag_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testDir);

        _context = new LiteDbContext("test.db");
        _mockPathService = new Mock<IPathService>();
        _mockPathService.Setup(p => p.ToRelative(It.IsAny<string>()))
            .Returns<string>(s => s);

        _repository = new NotebookRepository(_context, _mockPathService.Object);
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
    public void Add_ShouldInsertNotebook()
    {
        // Arrange
        var notebook = new Notebook { Name = "Test Notebook" };

        // Act
        var result = _repository.Add(notebook);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(notebook.Id);
    }

    [Fact]
    public void Get_ShouldReturnNotebookById()
    {
        // Arrange
        var notebook = new Notebook { Name = "Test Notebook" };
        _repository.Add(notebook);

        // Act
        var result = _repository.Get(notebook.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Test Notebook");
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
    public void GetAll_ShouldReturnAllNotebooks()
    {
        // Arrange
        _repository.Add(new Notebook { Name = "Notebook 1" });
        _repository.Add(new Notebook { Name = "Notebook 2" });

        // Act
        var results = _repository.GetAll().ToList();

        // Assert
        results.Should().HaveCount(2);
    }

    [Fact]
    public void GetAll_ShouldOrderByUpdatedAtDescending()
    {
        // Arrange
        var notebook1 = new Notebook { Name = "Older" };
        Thread.Sleep(10);
        var notebook2 = new Notebook { Name = "Newer" };

        _repository.Add(notebook1);
        _repository.Add(notebook2);

        // Act
        var results = _repository.GetAll().ToList();

        // Assert
        results[0].Name.Should().Be("Newer");
        results[1].Name.Should().Be("Older");
    }

    [Fact]
    public void Update_ShouldModifyNotebook()
    {
        // Arrange
        var notebook = new Notebook { Name = "Original" };
        _repository.Add(notebook);

        // Act
        notebook.Name = "Updated";
        _repository.Update(notebook);

        // Assert
        var result = _repository.Get(notebook.Id);
        result!.Name.Should().Be("Updated");
    }

    [Fact]
    public void Delete_ShouldRemoveNotebook()
    {
        // Arrange
        var notebook = new Notebook { Name = "To Delete" };
        _repository.Add(notebook);

        // Act
        _repository.Delete(notebook.Id);

        // Assert
        var result = _repository.Get(notebook.Id);
        result.Should().BeNull();
    }
}
