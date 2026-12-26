using System.Collections.Concurrent;
using System.Drawing.Drawing2D;

namespace Desktop.Services;

internal static class ProductThumbnailCache
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(12) };
    private static readonly SemaphoreSlim Slots = new(8);
    private static readonly ConcurrentDictionary<string, Lazy<Task<Bitmap?>>> Cache = new();
    public static Bitmap Placeholder { get; } = CreatePlaceholder();

    public static Task<Bitmap?> LoadAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.Contains("no-image.png", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult<Bitmap?>(null);
        string source = ImageHelper.FindBundledProductImage(url) ?? url;
        if (source.StartsWith("/") && !File.Exists(source))
            source = AppTheme.ApiBaseUrl.TrimEnd('/') + source;
        return Cache.GetOrAdd(source, key => new Lazy<Task<Bitmap?>>(() => LoadCoreAsync(key))).Value;
    }

    private static async Task<Bitmap?> LoadCoreAsync(string url)
    {
        await Slots.WaitAsync();
        try
        {
            byte[] bytes = File.Exists(url) ? await File.ReadAllBytesAsync(url) :
                await Client.GetByteArrayAsync(url);
            return await Task.Run(() =>
            {
                using var stream = new MemoryStream(bytes);
                using var original = Image.FromStream(stream);
                var thumb = new Bitmap(48, 48);
                using var g = Graphics.FromImage(thumb);
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float scale = Math.Min(44f / original.Width, 44f / original.Height);
                int w = Math.Max(1, (int)(original.Width * scale));
                int h = Math.Max(1, (int)(original.Height * scale));
                g.DrawImage(original, (48 - w) / 2, (48 - h) / 2, w, h);
                return thumb;
            });
        }
        catch { return null; }
        finally { Slots.Release(); }
    }

    private static Bitmap CreatePlaceholder()
    {
        var image = new Bitmap(48, 48);
        using var g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(235, 243, 253));
        using var pen = new Pen(AppTheme.Primary, 2);
        g.DrawRectangle(pen, 12, 17, 24, 19);
        g.DrawLine(pen, 12, 17, 24, 10);
        g.DrawLine(pen, 24, 10, 36, 17);
        g.DrawLine(pen, 24, 18, 24, 36);
        return image;
    }
}
