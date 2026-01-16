namespace Hashtag.AppConfig;

/// <summary>
/// Application configuration settings.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Default canvas width in pixels.
    /// </summary>
    public int CanvasWidth { get; set; } = 1920;

    /// <summary>
    /// Default canvas height in pixels.
    /// </summary>
    public int CanvasHeight { get; set; } = 1080;

    /// <summary>
    /// Grid size for snap-to-grid feature.
    /// </summary>
    public int GridSize { get; set; } = 20;

    /// <summary>
    /// Thumbnail width in pixels.
    /// </summary>
    public int ThumbnailWidth { get; set; } = 320;

    /// <summary>
    /// Thumbnail height in pixels.
    /// </summary>
    public int ThumbnailHeight { get; set; } = 180;

    /// <summary>
    /// Database file name.
    /// </summary>
    public string DatabaseName { get; set; } = "hashtag.db";
}
