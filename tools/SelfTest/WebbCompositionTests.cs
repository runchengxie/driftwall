using System.Net;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Driftwall.Core;
using Driftwall.Wallpaper;

namespace Driftwall.SelfTest;

internal static partial class Program
{
    private static async Task TestCompositionFeaturesAsync()
    {
        var dir = Directory.CreateTempSubdirectory("driftwall-webb-");
        try
        {
            var panel = new MonitorInfo { Name = "test", Id = "a", X = -96, Width = 96, Height = 96 };
            var monitors = new[] { panel, panel with { X = 0, Id = "b" } };
            var layout = new DesktopLayout(monitors);
            layout.Save("webb:test", null, dir.FullName);
            Check("reset before first save", !Directory.Exists(Path.Combine(dir.FullName, "framing")));
            Check("drag clamps to image edges", Framing.Center.Pan(new Vector(120, -120), 100, 100) == new Framing(0, 1));
            Check("no travel along exact-fit axis", Framing.Center.Pan(new Vector(12, 10), 0, 40) == new Framing(.5, .25));
            var manual = new Framing(.2, .8, 1.1);
            layout.Save("webb:test", manual, dir.FullName);
            Check("relative layout and photo persistence", new DesktopLayout(monitors.Reverse().ToArray())
                .Load("webb:test", dir.FullName) == manual && layout.Load("webb:other", dir.FullName) is null);
            Check("different layout isolated", new DesktopLayout([panel]).Load("webb:test", dir.FullName) is null);
            layout.Save("webb:test", null, dir.FullName);
            Check("automatic reset", layout.Load("webb:test", dir.FullName) is null);
            Check("native zoom cap", layout.MaxZoom(192, 180) == 1 && layout.MaxZoom(384, 192) == 2);

            var stars = Pattern(384, 192, true);
            var pose = layout.Suggest(stars, 384, 192);
            var crop = layout.Crop(384, 192, pose);
            Check("bright subject moves off seam", Math.Abs((192 - crop.X) * 192 / crop.Width - 96) > 6);
            var photo = Pattern(384, 384, false);
            var stamp = VisualMatch.Fingerprint(photo);
            var small = Resampler.Resize(photo, new Rect(0, 0, 384, 384), 192, 192);
            var detail = new CroppedBitmap(photo, new Int32Rect(48, 48, 288, 288));
            Check("resized duplicate", VisualMatch.Similar(stamp, VisualMatch.Fingerprint(small)));
            Check("cropped duplicate", VisualMatch.Similar(stamp, VisualMatch.Fingerprint(detail)));
            Check("different photo retained", !VisualMatch.Similar(stamp, VisualMatch.Fingerprint(stars)));

            using var handler = new OriginalFixture(EncodeTest(photo, new TiffBitmapEncoder()), EncodeTest(photo, new JpegBitmapEncoder()));
            using var http = new HttpClient(handler);
            var daily = dir.CreateSubdirectory("daily").FullName;
            var partial = Path.Combine(daily, "active.jpg.part");
            File.WriteAllBytes(partial, new byte[200]);
            for (int day = 0; day < 21; day++)
            {
                var fresh = new ImageCache(http) { MaxBytes = 100 };
                File.WriteAllBytes(Path.Combine(daily, $"{day}.jpg"), new byte[5]);
                bool changed = await OneShot.ChangeAndSweepAsync(
                    () => Task.FromResult(day != 20), () => fresh.Sweep(daily));
                if (day == 19) Check("retain daily photos at budget", Directory.GetFiles(daily, "*.jpg").Length == 20);
                if (day == 20) Check("failed rotation also sweeps before returning",
                    !changed && Directory.GetFiles(daily, "*.jpg").Length == 16 && File.Exists(partial));
            }
            var cache = new ImageCache(http);
            bool swept = false;
            try
            {
                await OneShot.ChangeAndSweepAsync(() => Task.FromCanceled<bool>(new CancellationToken(true)),
                    () => swept = true);
                Fail("scheduled rotation swallowed cancellation");
            }
            catch (OperationCanceledException)
            {
                Check("scheduled cleanup completes before cancellation propagates", swept);
            }
            Check("cleanup failure preserves successful rotation", await OneShot.ChangeAndSweepAsync(
                () => Task.FromResult(true), () => throw new IOException("synthetic cache failure")));
            var item = new PhotoItem { Id = "photo", ProviderId = "webb", ProviderName = "Webb",
                Width = 384, Height = 384, FullUrl = "https://example.test/large.jpg", OriginalTiffUrl = "https://example.test/image.tif" };
            var path = await cache.GetFullInAsync(item, dir.FullName, default);
            Check("original TIFF preferred", path?.EndsWith(".tif") == true && handler.Jpegs == 0);
            var fallback = await cache.GetFullInAsync(item with { OriginalTiffUrl = "https://example.test/absent.tif" }, dir.FullName, default);
            Check("large JPEG after missing TIFF", fallback?.EndsWith(".jpg") == true && handler.Jpegs == 1);
            await cache.GetFullInAsync(item with { OriginalTiffUrl = "https://example.test/absent.tif" }, dir.FullName, default);
            Check("missing TIFF not immediately retried", handler.Missing == 1);
            var efficient = new ImageCache(http) { PreferWebbJpeg = true };
            var preferred = await efficient.GetFullInAsync(item, dir.FullName, default);
            Check("full-sized JPEG preferred when configured", preferred == fallback);
            var reduced = item with { OriginalTiffUrl = "https://example.test/reduced.tif", Width = 1900 };
            await efficient.GetFullInAsync(reduced, dir.FullName, default);
            Check("try TIFF when JPEG is smaller than listed", handler.Tiffs == 2);
            Check("only explicit one-shot invocation", OneShot.Requested(["--rotate-once"]) &&
                !OneShot.Requested([]) && !OneShot.Requested(["--minimized"]) && !OneShot.Requested(["--rotate-once", "other"]));
            var tooSmall = await cache.GetFullInAsync(item with { Width = 900, OriginalTiffUrl = "https://example.test/small.tif" }, dir.FullName, default);
            Check("unexpected TIFF dimensions rejected", tooSmall == fallback && fallback is not null);
        }
        finally { dir.Delete(recursive: true); }
    }

    private static BitmapSource Pattern(int width, int height, bool brightSpot)
    {
        var pixels = new byte[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            pixels[y * width + x] = brightSpot
                ? (byte)(Math.Abs(x - width / 2) < 10 && Math.Abs(y - height / 2) < 10 ? 255 : 0)
                : (byte)(120 + 55 * Math.Sin(.051 * x + .022 * y) + 55 * Math.Cos(.034 * y - .02 * x));
        var image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Gray8, null, pixels, width);
        image.Freeze();
        return image;
    }

    private static byte[] EncodeTest(BitmapSource image, BitmapEncoder encoder)
    {
        using var stream = new MemoryStream();
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(stream);
        return stream.ToArray();
    }

    private sealed class OriginalFixture(byte[] tiff, byte[] jpeg) : HttpMessageHandler
    {
        public int Tiffs { get; private set; }
        public int Missing { get; private set; }
        public int Jpegs { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            string path = request.RequestUri!.AbsolutePath;
            if (path == "/absent.tif") Missing++;
            if (path == "/absent.tif") return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            if (path == "/large.jpg") Jpegs++;
            else Tiffs++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new ByteArrayContent(path.EndsWith(".tif") ? tiff : jpeg) });
        }
    }
}
