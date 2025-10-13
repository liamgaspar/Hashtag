using System;
using LiteDB;
using System.Text.Json.Serialization;

namespace Hashtag.Domain;

[BsonDiscriminator(RootClass = true)]
[BsonKnownTypes(typeof(TextCanvasObject), typeof(ImageCanvasObject), typeof(ShapeCanvasObject))]
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(TextCanvasObject), "text")]
[JsonDerivedType(typeof(ImageCanvasObject), "image")]
[JsonDerivedType(typeof(ShapeCanvasObject), "shape")]
public abstract class CanvasObject
{
    protected CanvasObject()
    {
        Id = Guid.NewGuid();
    }

    [BsonId]
    public Guid Id { get; set; }

    public float X { get; set; }

    public float Y { get; set; }

    public float Width { get; set; } = 200f;

    public float Height { get; set; } = 200f;

    public float Rotation { get; set; }

    public int ZIndex { get; set; }

    public bool Locked { get; set; }

    public abstract string Kind { get; }

    public abstract CanvasObject Clone();
}

public class TextCanvasObject : CanvasObject
{
    public string Text { get; set; } = string.Empty;

    public string FontFamily { get; set; } = "Segoe UI";

    public float FontSize { get; set; } = 14f;

    public string FontStyle { get; set; } = "Regular";

    public int ForeColorArgb { get; set; } = unchecked((int)0xFF000000);

    public string HorizontalAlignment { get; set; } = "Near";

    public override string Kind => "text";

    public override CanvasObject Clone()
    {
        return new TextCanvasObject
        {
            Id = Id,
            X = X,
            Y = Y,
            Width = Width,
            Height = Height,
            Rotation = Rotation,
            ZIndex = ZIndex,
            Locked = Locked,
            Text = Text,
            FontFamily = FontFamily,
            FontSize = FontSize,
            FontStyle = FontStyle,
            ForeColorArgb = ForeColorArgb,
            HorizontalAlignment = HorizontalAlignment
        };
    }
}

public class ImageCanvasObject : CanvasObject
{
    public string AssetPath { get; set; } = string.Empty;

    public float Opacity { get; set; } = 1f;

    public override string Kind => "image";

    public override CanvasObject Clone()
    {
        return new ImageCanvasObject
        {
            Id = Id,
            X = X,
            Y = Y,
            Width = Width,
            Height = Height,
            Rotation = Rotation,
            ZIndex = ZIndex,
            Locked = Locked,
            AssetPath = AssetPath,
            Opacity = Opacity
        };
    }
}

public enum ShapeKind
{
    Rectangle,
    Ellipse,
    Triangle,
    Line
}

public class ShapeCanvasObject : CanvasObject
{
    public ShapeKind Shape { get; set; } = ShapeKind.Rectangle;

    public int FillColorArgb { get; set; } = unchecked((int)0xFFD3D3D3);

    public int StrokeColorArgb { get; set; } = unchecked((int)0xFF000000);

    public float StrokeWidth { get; set; } = 2f;

    public override string Kind => "shape";

    public override CanvasObject Clone()
    {
        return new ShapeCanvasObject
        {
            Id = Id,
            X = X,
            Y = Y,
            Width = Width,
            Height = Height,
            Rotation = Rotation,
            ZIndex = ZIndex,
            Locked = Locked,
            Shape = Shape,
            FillColorArgb = FillColorArgb,
            StrokeColorArgb = StrokeColorArgb,
            StrokeWidth = StrokeWidth
        };
    }
}
