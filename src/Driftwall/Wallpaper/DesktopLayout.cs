using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Driftwall.Core;

namespace Driftwall.Wallpaper;

// X and Y are fractions of the available travel, not pixels in a particular preview.
internal sealed record Framing(double X, double Y, double Zoom = 1)
{
    public static readonly Framing Center = new(.5, .5);

    public Framing Pan(Vector delta, double travelX, double travelY)
    {
        static double Move(double position, double distance, double travel) =>
            travel < 1 ? position : Math.Clamp(position - distance / travel, 0, 1);

        return this with { X = Move(X, delta.X, travelX), Y = Move(Y, delta.Y, travelY) };
    }
}

internal sealed class DesktopLayout
{
    public Rect[] Panels { get; }
    public int Width { get; }
    public int Height { get; }

    public DesktopLayout(IReadOnlyList<MonitorInfo> monitors)
    {
        int left = monitors.Min(m => m.X), top = monitors.Min(m => m.Y);
        Panels = monitors.Select(m => new Rect(m.X - left, m.Y - top, m.Width, m.Height))
            .OrderBy(r => r.X).ThenBy(r => r.Y).ThenBy(r => r.Width).ThenBy(r => r.Height).ToArray();
        Width = (int)Panels.Max(r => r.Right);
        Height = (int)Panels.Max(r => r.Bottom);
    }

    public double MaxZoom(int w, int h) => Math.Clamp(Math.Min((double)w / Width, (double)h / Height), 1, 4);

    public Rect Crop(int w, int h, Framing pose)
    {
        double scale = Math.Min((double)w / Width, (double)h / Height) / pose.Zoom;
        double cw = Width * scale, ch = Height * scale;
        return new Rect((w - cw) * pose.X, (h - ch) * pose.Y, cw, ch);
    }

    internal string Key(string photoKey)
    {
        string geometry = string.Join(";", Panels.Select(r => FormattableString.Invariant($"{r.X},{r.Y},{r.Width},{r.Height}")));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(photoKey + "|" + geometry)));
    }

    private string FileFor(string key, string? root) => Path.Combine(root ?? Paths.DataDirectory, "framing", Key(key) + ".json");

    public Framing? Load(string key, string? root = null)
    {
        var file = FileFor(key, root);
        try
        {
            if (!File.Exists(file)) return null;
            var pose = JsonSerializer.Deserialize<Framing>(File.ReadAllText(file));
            return pose is { X: >= 0 and <= 1, Y: >= 0 and <= 1, Zoom: >= 1 and <= 4 } ? pose : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Warn("Cannot read saved framing.", ex);
            return null;
        }
    }

    public void Save(string key, Framing? pose, string? root = null)
    {
        var file = FileFor(key, root);
        if (pose is null)
        {
            if (File.Exists(file)) File.Delete(file);
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        DriftwallJson.WriteDurably(file + ".tmp", JsonSerializer.Serialize(pose));
        File.Move(file + ".tmp", file, true);
    }

    // A bright, detailed patch scores highest inside a display. Gaps and cut-off areas
    // contribute nothing. Near a bezel the score tapers over 12% of the shorter edge.
    public Framing Suggest(BitmapSource image, int width, int height)
    {
        const int n = 48;
        var light = Sample(image, n);
        var points = new List<(double X, double Y, double Weight)>();
        for (int y = 1; y < n - 1; y++)
        for (int x = 1; x < n - 1; x++)
        {
            int i = y * n + x;
            double contrast = Math.Abs(light[i - 1] - light[i + 1]) + Math.Abs(light[i - n] - light[i + n]);
            double value = light[i] + contrast;
            points.Add(((x + .5) * width / n, (y + .5) * height / n, value * value));
        }

        double total = points.Sum(p => p.Weight);
        if (total < 1 || light.Max() - light.Min() < 8) return Framing.Center;
        var best = Framing.Center;
        double bestScore = double.NegativeInfinity;
        double max = MaxZoom(width, height);
        foreach (double zoom in new[] { 1, Math.Min(1.06, max), Math.Min(1.12, max) }.Distinct())
        {
            var area = Crop(width, height, new Framing(.5, .5, zoom));
            int stepsX = width - area.Width < 1 ? 0 : 12;
            int stepsY = height - area.Height < 1 ? 0 : 12;
            for (int i = 0; i <= stepsX; i++)
            for (int j = 0; j <= stepsY; j++)
            {
                var pose = new Framing(stepsX == 0 ? .5 : i / 12d, stepsY == 0 ? .5 : j / 12d, zoom);
                var crop = Crop(width, height, pose);
                double score = 0;
                foreach (var p in points)
                {
                    double x = (p.X - crop.X) * Width / crop.Width;
                    double y = (p.Y - crop.Y) * Height / crop.Height;
                    foreach (var panel in Panels)
                    {
                        if (!panel.Contains(x, y)) continue;
                        double distance = Math.Min(Math.Min(x - panel.Left, panel.Right - x),
                            Math.Min(y - panel.Top, panel.Bottom - y));
                        score += p.Weight * (.25 + .75 * Math.Min(1, distance / (.12 * Math.Min(panel.Width, panel.Height))));
                        break;
                    }
                }
                score = score / total - .35 * (zoom - 1) - .04 * (Math.Abs(pose.X - .5) + Math.Abs(pose.Y - .5));
                if (score > bestScore) (best, bestScore) = (pose, score);
            }
        }
        return best;
    }

    internal static byte[] Sample(BitmapSource image, int n)
    {
        var small = new TransformedBitmap(image, new ScaleTransform((double)n / image.PixelWidth, (double)n / image.PixelHeight));
        var gray = new FormatConvertedBitmap(small, PixelFormats.Gray8, null, 0);
        var data = new byte[n * n];
        gray.CopyPixels(new Int32Rect(0, 0, n, n), data, n, 0);
        return data;
    }
}
