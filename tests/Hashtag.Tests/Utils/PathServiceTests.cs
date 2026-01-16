using Hashtag.Data;
using Hashtag.Utils;

namespace Hashtag.Tests.Utils;

public class PathServiceTests : IDisposable
{
    private readonly string _testDir;
    private readonly LiteDbContext _context;
    private readonly PathService _pathService;

    public PathServiceTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"hashtag_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testDir);

        // Set up a test environment
        Environment.SetEnvironmentVariable("HASHTAG_TEST_DIR", _testDir);
        _context = new LiteDbContext("test.db");
        _pathService = new PathService(_context);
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
    public void CreateAssetPath_ShouldGenerateUniquePath()
    {
        // Arrange
        var sourceFile = "test.png";

        // Act
        var path1 = _pathService.CreateAssetPath(sourceFile);
        var path2 = _pathService.CreateAssetPath(sourceFile);

        // Assert
        path1.Should().NotBe(path2);
        path1.Should().EndWith(".png");
        path2.Should().EndWith(".png");
    }

    [Fact]
    public void CreateThumbnailPath_ShouldGenerateDeterministicPath()
    {
        // Arrange
        var pageId = Guid.NewGuid();

        // Act
        var path1 = _pathService.CreateThumbnailPath(pageId);
        var path2 = _pathService.CreateThumbnailPath(pageId);

        // Assert
        path1.Should().Be(path2);
        path1.Should().Contain(pageId.ToString("N"));
        path1.Should().EndWith(".png");
    }

    [Fact]
    public void CreateSnapshotPath_ShouldIncludePageIdAndName()
    {
        // Arrange
        var pageId = Guid.NewGuid();
        var snapshotName = "my-snapshot";

        // Act
        var path = _pathService.CreateSnapshotPath(pageId, snapshotName);

        // Assert
        path.Should().Contain(pageId.ToString("N"));
        path.Should().Contain(snapshotName);
        path.Should().EndWith(".json");
    }

    [Fact]
    public void ToRelative_ShouldConvertAbsoluteToRelative()
    {
        // Arrange
        var absolutePath = Path.Combine(_context.VaultDirectory, "test.png");

        // Act
        var relativePath = _pathService.ToRelative(absolutePath);

        // Assert
        relativePath.Should().Be("test.png");
    }

    [Fact]
    public void ToAbsolute_ShouldConvertRelativeToAbsolute()
    {
        // Arrange
        var relativePath = "test.png";

        // Act
        var absolutePath = _pathService.ToAbsolute(relativePath);

        // Assert
        absolutePath.Should().Contain(_context.VaultDirectory);
        absolutePath.Should().EndWith("test.png");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToRelative_ShouldReturnInputForEmptyOrNull(string? input)
    {
        // Act
        var result = _pathService.ToRelative(input!);

        // Assert
        result.Should().Be(input);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToAbsolute_ShouldReturnInputForEmptyOrNull(string? input)
    {
        // Act
        var result = _pathService.ToAbsolute(input!);

        // Assert
        result.Should().Be(input);
    }
}
