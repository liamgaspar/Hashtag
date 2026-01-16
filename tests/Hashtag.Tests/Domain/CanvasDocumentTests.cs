using Hashtag.Domain;

namespace Hashtag.Tests.Domain;

public class CanvasDocumentTests
{
    [Fact]
    public void Constructor_ShouldInitializeWithDefaults()
    {
        // Act
        var doc = new CanvasDocument();

        // Assert
        doc.Objects.Should().BeEmpty();
        doc.Settings.Should().NotBeNull();
    }

    [Fact]
    public void Add_ShouldAddCanvasObject()
    {
        // Arrange
        var doc = new CanvasDocument();
        var textObj = new TextCanvasObject { Text = "Hello" };

        // Act
        doc.Add(textObj);

        // Assert
        doc.Objects.Should().ContainSingle().Which.Should().Be(textObj);
    }

    [Fact]
    public void Add_ShouldThrowWhenObjectIsNull()
    {
        // Arrange
        var doc = new CanvasDocument();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => doc.Add(null!));
    }

    [Fact]
    public void Remove_ShouldRemoveObjectById()
    {
        // Arrange
        var doc = new CanvasDocument();
        var textObj = new TextCanvasObject { Text = "Hello" };
        doc.Add(textObj);

        // Act
        doc.Remove(textObj.Id);

        // Assert
        doc.Objects.Should().BeEmpty();
    }

    [Fact]
    public void Find_ShouldReturnObjectById()
    {
        // Arrange
        var doc = new CanvasDocument();
        var textObj = new TextCanvasObject { Text = "Hello" };
        doc.Add(textObj);

        // Act
        var found = doc.Find(textObj.Id);

        // Assert
        found.Should().Be(textObj);
    }

    [Fact]
    public void Find_ShouldReturnNullWhenNotFound()
    {
        // Arrange
        var doc = new CanvasDocument();

        // Act
        var found = doc.Find(Guid.NewGuid());

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public void Clone_ShouldCreateDeepCopy()
    {
        // Arrange
        var doc = new CanvasDocument();
        var textObj = new TextCanvasObject { Text = "Original" };
        doc.Add(textObj);

        // Act
        var cloned = doc.Clone();

        // Assert
        cloned.Should().NotBeSameAs(doc);
        cloned.Objects.Should().HaveCount(1);
        cloned.Objects[0].Should().NotBeSameAs(textObj);
        ((TextCanvasObject)cloned.Objects[0]).Text.Should().Be("Original");
    }

    [Fact]
    public void Clear_ShouldRemoveAllObjects()
    {
        // Arrange
        var doc = new CanvasDocument();
        doc.Add(new TextCanvasObject { Text = "One" });
        doc.Add(new TextCanvasObject { Text = "Two" });

        // Act
        doc.Clear();

        // Assert
        doc.Objects.Should().BeEmpty();
    }

    [Fact]
    public void SortByZIndex_ShouldOrderObjectsByZIndex()
    {
        // Arrange
        var doc = new CanvasDocument();
        var obj1 = new TextCanvasObject { ZIndex = 3 };
        var obj2 = new TextCanvasObject { ZIndex = 1 };
        var obj3 = new TextCanvasObject { ZIndex = 2 };
        doc.Add(obj1);
        doc.Add(obj2);
        doc.Add(obj3);

        // Assert (Add calls SortByZIndex)
        doc.Objects[0].ZIndex.Should().Be(1);
        doc.Objects[1].ZIndex.Should().Be(2);
        doc.Objects[2].ZIndex.Should().Be(3);
    }
}
