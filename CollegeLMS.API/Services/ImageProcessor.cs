using SkiaSharp;

namespace CollegeLMS.API.Services;

/// <summary>
/// Работа с изображениями на SkiaSharp: декодирование JPEG/PNG, масштабирование,
/// обрезка и сохранение в JPEG. Заменяет SixLabors.ImageSharp, у которой ветка 4.x
/// требует коммерческой лицензии, а 3.x содержит незакрытые advisories.
/// Прозрачные области всегда накладываются на белый фон — иначе JPEG с чёрным
/// фоном вместо прозрачности.
/// </summary>
public static class ImageProcessor
{
    private static readonly SKImageInfo OutputInfo = new(
        width: 1,
        height: 1,
        colorType: SKColorType.Bgra8888,
        alphaType: SKAlphaType.Opaque
    );

    /// <summary>Декодирует изображение и накладывает его на белый фон.</summary>
    public static SKBitmap Load(Stream input)
    {
        using var decoded = SKBitmap.Decode(input);
        if (decoded is null)
            throw new InvalidOperationException("Не удалось прочитать изображение");

        return FlattenOnWhite(decoded);
    }

    /// <summary>
    /// Приводит высоту к <paramref name="height"/>: обрезает по центру, если
    /// изображение выше, и дополняет белыми полями, если ниже. Ширина не меняется.
    /// </summary>
    public static SKBitmap FitHeight(SKBitmap source, int height)
    {
        if (source.Height == height)
            return FlattenOnWhite(source);

        if (source.Height > height)
        {
            var top = (source.Height - height) / 2;
            var crop = new SKRectI(0, top, source.Width, top + height);
            var result = CreateOpaque(source.Width, height);
            using var canvas = new SKCanvas(result);
            canvas.DrawBitmap(source, crop, new SKRect(0, 0, source.Width, height));
            canvas.Flush();
            return result;
        }

        var padded = CreateOpaque(source.Width, height);
        using (var canvas = new SKCanvas(padded))
        {
            var offsetY = (height - source.Height) / 2;
            canvas.DrawBitmap(source, 0, offsetY);
            canvas.Flush();
        }

        return padded;
    }

    /// <summary>Пропорционально уменьшает ширину до <paramref name="maxWidth"/>.</summary>
    public static SKBitmap ScaleToWidth(SKBitmap source, int maxWidth)
    {
        if (source.Width <= maxWidth)
            return FlattenOnWhite(source);

        var height = (int)Math.Round((double)source.Height * maxWidth / source.Width);
        return Resize(source, maxWidth, Math.Max(height, 1));
    }

    /// <summary>
    /// Масштабирует с сохранением пропорций и обрезает по центру до точного
    /// размера — режим «cover», как ResizeMode.Crop в ImageSharp.
    /// </summary>
    public static SKBitmap ResizeCover(SKBitmap source, int width, int height)
    {
        var scale = Math.Max((double)width / source.Width, (double)height / source.Height);
        var scaledWidth = Math.Max((int)Math.Round(source.Width * scale), width);
        var scaledHeight = Math.Max((int)Math.Round(source.Height * scale), height);

        using var scaled = Resize(source, scaledWidth, scaledHeight);
        var left = (scaledWidth - width) / 2;
        var top = (scaledHeight - height) / 2;

        var result = CreateOpaque(width, height);
        using var canvas = new SKCanvas(result);
        canvas.DrawBitmap(
            scaled,
            new SKRectI(left, top, left + width, top + height),
            new SKRect(0, 0, width, height)
        );
        canvas.Flush();
        return result;
    }

    public static SKBitmap Resize(SKBitmap source, int width, int height)
    {
        var info = OutputInfo.WithSize(width, height);
        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        return source.Resize(info, sampling)
            ?? throw new InvalidOperationException("Не удалось масштабировать изображение");
    }

    public static async Task SaveJpegAsync(
        SKBitmap bitmap,
        string path,
        int quality,
        CancellationToken ct = default
    )
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, quality)
            ?? throw new InvalidOperationException("Не удалось закодировать изображение в JPEG");

        await using var stream = new FileStream(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true
        );
        await data.AsStream().CopyToAsync(stream, ct);
    }

    private static SKBitmap FlattenOnWhite(SKBitmap source)
    {
        var result = CreateOpaque(source.Width, source.Height);
        using var canvas = new SKCanvas(result);
        canvas.DrawBitmap(source, 0, 0);
        canvas.Flush();
        return result;
    }

    private static SKBitmap CreateOpaque(int width, int height)
    {
        var bitmap = new SKBitmap(OutputInfo.WithSize(width, height));
        bitmap.Erase(SKColors.White);
        return bitmap;
    }
}
