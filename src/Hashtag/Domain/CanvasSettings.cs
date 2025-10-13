namespace Hashtag.Domain;

public record CanvasSettings
{
    public int CanvasWidth { get; init; } = 1920;

    public int CanvasHeight { get; init; } = 1080;

    public bool SnapToGrid { get; init; } = true;

    public int GridSize { get; init; } = 20;

    public bool ShowAlignmentGuides { get; init; } = true;

    public int BackgroundColorArgb { get; init; } = unchecked((int)0xFFFFFFFF);
}
