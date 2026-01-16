using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Hashtag.Domain;

namespace Hashtag.Utils;

public class ThumbnailService : IThumbnailService
{
    private readonly IPathService _pathService;

    public ThumbnailService(IPathService pathService)
    {
        _pathService = pathService;
    }

    public Task GenerateAsync(Page page, string relativePath, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Generate(page, relativePath), cancellationToken);
    }

    public void Generate(Page page, string relativePath)
    {
        ArgumentNullException.ThrowIfNull(page);

        using var bitmap = new Bitmap(320, 180);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.FromArgb(page.Document.Settings.BackgroundColorArgb));

        var vaultRelativePath = _pathService.ToRelative(relativePath);
        var destination = _pathService.ToAbsolute(vaultRelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

        foreach (var obj in page.Document.Objects)
        {
            var rect = new RectangleF(obj.X / 6, obj.Y / 6, Math.Max(1, obj.Width / 6), Math.Max(1, obj.Height / 6));
            switch (obj)
            {
                case TextCanvasObject text:
                    using (var brush = new SolidBrush(Color.FromArgb(text.ForeColorArgb)))
                    {
                        graphics.DrawString(text.Text, SystemFonts.DefaultFont, brush, rect);
                    }
                    graphics.DrawRectangle(Pens.DimGray, rect.X, rect.Y, rect.Width, rect.Height);
                    break;
                case ImageCanvasObject image:
                    var normalizedAsset = _pathService.ToRelative(image.AssetPath);
                    if (!string.Equals(normalizedAsset, image.AssetPath, StringComparison.Ordinal))
                    {
                        image.AssetPath = normalizedAsset;
                    }

                    var assetPath = _pathService.ToAbsolute(image.AssetPath);
                    if (File.Exists(assetPath))
                    {
                        using (var img = Image.FromFile(assetPath))
                        {
                            graphics.DrawImage(img, rect);
                        }
                    }
                    break;
                case ShapeCanvasObject shape:
                    using (var fill = new SolidBrush(Color.FromArgb(shape.FillColorArgb)))
                    using (var pen = new Pen(Color.FromArgb(shape.StrokeColorArgb), 1f))
                    {
                        graphics.FillRectangle(fill, rect);
                        graphics.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                    }
                    break;
                default:
                    graphics.FillRectangle(Brushes.LightGray, rect);
                    graphics.DrawRectangle(Pens.DimGray, rect.X, rect.Y, rect.Width, rect.Height);
                    break;
            }
        }

        bitmap.Save(destination, ImageFormat.Png);
    }
}
