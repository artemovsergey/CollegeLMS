using CollegeLMS.API.Services;
using SkiaSharp;

namespace CollegeLMS.Tests.Unit.Services;

public class ImageProcessorTests
{
    [Fact]
    public void Load_прозрачный_png_накладывается_на_белый_фон()
    {
        var png = CreatePng(10, 10, SKColors.Transparent);
        using var stream = new MemoryStream(png);

        using var loaded = ImageProcessor.Load(stream);

        Assert.Equal(SKAlphaType.Opaque, loaded.AlphaType);
        Assert.Equal(SKColors.White, loaded.GetPixel(5, 5));
    }

    [Fact]
    public void Load_битые_данные_бросают_исключение()
    {
        using var stream = new MemoryStream([1, 2, 3, 4, 5]);

        Assert.Throws<InvalidOperationException>(() => ImageProcessor.Load(stream));
    }

    [Fact]
    public void ScaleToWidth_уменьшает_широкое_изображение_с_пропорциями()
    {
        using var source = CreateBitmap(2000, 1000, SKColors.Red);

        using var result = ImageProcessor.ScaleToWidth(source, 1200);

        Assert.Equal(1200, result.Width);
        Assert.Equal(600, result.Height);
    }

    [Fact]
    public void ScaleToWidth_не_увеличивает_узкое_изображение()
    {
        using var source = CreateBitmap(800, 400, SKColors.Red);

        using var result = ImageProcessor.ScaleToWidth(source, 1200);

        Assert.Equal(800, result.Width);
        Assert.Equal(400, result.Height);
    }

    [Fact]
    public void FitHeight_обрезает_высокое_изображение_по_центру()
    {
        using var source = CreateBitmap(800, 1000, SKColors.Red);

        using var result = ImageProcessor.FitHeight(source, 600);

        Assert.Equal(800, result.Width);
        Assert.Equal(600, result.Height);
    }

    [Fact]
    public void FitHeight_дополняет_низкое_изображение_белыми_полями()
    {
        using var source = CreateBitmap(400, 200, SKColors.Red);

        using var result = ImageProcessor.FitHeight(source, 600);

        Assert.Equal(400, result.Width);
        Assert.Equal(600, result.Height);
        Assert.Equal(SKColors.White, result.GetPixel(200, 5));
        Assert.Equal(SKColors.White, result.GetPixel(200, 595));
        Assert.Equal(SKColors.Red, result.GetPixel(200, 300));
    }

    [Fact]
    public void FitHeight_не_меняет_изображение_нужной_высоты()
    {
        using var source = CreateBitmap(640, 600, SKColors.Red);

        using var result = ImageProcessor.FitHeight(source, 600);

        Assert.Equal(640, result.Width);
        Assert.Equal(600, result.Height);
        Assert.Equal(SKColors.Red, result.GetPixel(320, 300));
    }

    [Fact]
    public void ResizeCover_приводит_к_точному_размеру_аватара()
    {
        using var source = CreateBitmap(500, 300, SKColors.Red);

        using var result = ImageProcessor.ResizeCover(source, 256, 256);

        Assert.Equal(256, result.Width);
        Assert.Equal(256, result.Height);
    }

    [Fact]
    public async Task SaveJpegAsync_пишет_читаемый_jpeg()
    {
        using var source = CreateBitmap(1200, 600, SKColors.Red);
        var path = Path.Combine(Path.GetTempPath(), $"image-{Guid.NewGuid():N}.jpg");

        try
        {
            await ImageProcessor.SaveJpegAsync(source, path, 85, CancellationToken.None);

            Assert.True(File.Exists(path));
            using var saved = SKBitmap.Decode(path);
            Assert.NotNull(saved);
            Assert.Equal(1200, saved!.Width);
            Assert.Equal(600, saved.Height);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private static SKBitmap CreateBitmap(int width, int height, SKColor color)
    {
        var bitmap = new SKBitmap(width, height);
        bitmap.Erase(color);
        return bitmap;
    }

    private static byte[] CreatePng(int width, int height, SKColor color)
    {
        using var bitmap = CreateBitmap(width, height, color);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
