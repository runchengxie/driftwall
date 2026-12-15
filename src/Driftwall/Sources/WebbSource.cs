using System.Net;
using System.Text.RegularExpressions;
using Driftwall.Core;

namespace Driftwall.Sources;

/// <summary>The gallery offers large JPEGs, while the RSS attachments are screen previews.</summary>
public sealed partial class WebbSource : PhotoSourceBase
{
    public override string Id => "webb";
    public override string DisplayName => "ESA/Webb HD";
    public override string Description => "High-resolution James Webb photos from the ESA/Webb gallery.";
    public override string LicenseUrl => "https://esawebb.org/copyright/";
    public override bool SupportsSearch => false;

    private const string Gallery = "https://esawebb.org/images/";
    private const string Images = "https://cdn.esawebb.org/archives/images/";

    // Parse only the gallery's data records. Never follow a URL supplied by the page.
    [GeneratedRegex("""\bid:\s*'([a-zA-Z0-9_-]{1,64})',\s*title:\s*'([^\r\n]{1,512}?)',\s*width:\s*(\d{1,6}),\s*height:\s*(\d{1,6})\b""", RegexOptions.None, 500)]
    private static partial Regex Entry();

    [GeneratedRegex(@"annotat|compass|spectrum|spectra\b|diagram|infographic|artist|illustration|comparison|side.by.side|collage|chart|scale bar|location of|labelled|labeled|simulation|inset|overlay|orientation map", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 200)]
    private static partial Regex Excluded();

    [GeneratedRegex("""<div\s+class=["']credit["']\s*>(.*?)</div>""", RegexOptions.Singleline, 500)]
    private static partial Regex CreditBlock();

    internal IEnumerable<PhotoItem> Candidates(string html, SourceQuery query)
    {
        foreach (Match m in Entry().Matches(html))
        {
            string id = m.Groups[1].Value;
            string title = WebUtility.HtmlDecode(m.Groups[2].Value.Replace(@"\'", "'"));
            int width = int.Parse(m.Groups[3].Value), height = int.Parse(m.Groups[4].Value);
            if (width < Math.Max(1, query.MinWidth) || height < Math.Max(1, query.MinHeight)
                || (long)width * height > 125_000_000 || Excluded().IsMatch(title)) continue;

            var photo = new PhotoItem
            {
                Id = id, ProviderId = Id, ProviderName = DisplayName, Title = title,
                Width = width, Height = height,
                SourcePageUrl = $"{Gallery}{id}/",
                ThumbnailUrl = $"{Images}thumb300y/{id}.jpg",
                PreviewUrl = $"{Images}screen/{id}.jpg",
                FullUrl = $"{Images}large/{id}.jpg",
            };
            if (query.Orientation == PhotoOrientation.Any || photo.Orientation == query.Orientation)
                yield return photo;
        }
    }

    private async Task<PhotoItem?> WithCreditAsync(PhotoItem photo, HttpClient http, CancellationToken ct)
    {
        string html = await Net.GetStringAsync(http, photo.SourcePageUrl!, ct, providerName: DisplayName).ConfigureAwait(false);
        // A missing large rendition must not silently downgrade the wallpaper to the preview.
        string path = $"/media/archives/images/original/{photo.Id}.tif";
        bool hasOriginal = html.Contains(path, StringComparison.Ordinal);
        bool hasJpeg = html.Contains(photo.FullUrl!, StringComparison.Ordinal);
        if (!hasOriginal && !hasJpeg) return null;
        string? original = hasOriginal ? "https://esawebb.org" + path : null;
        photo = photo with { OriginalTiffUrl = original, FullUrl = hasJpeg ? photo.FullUrl : original };
        string block = CreditBlock().Match(html).Groups[1].Value;
        string text = Regex.Replace(block, @"<[^>]+>", " ", RegexOptions.None, TimeSpan.FromMilliseconds(200));
        string credit = Regex.Replace(WebUtility.HtmlDecode(text), @"\s+", " ").Trim();
        return credit.Length == 0 ? null : photo with { AuthorName = credit };
    }

    public override async Task<PhotoPage> FetchAsync(SourceQuery query, SourceContext context, CancellationToken ct)
    {
        // A small page bounds the number of detail requests even on very large displays.
        int take = Math.Clamp(query.PageSize, 1, 6);
        if (query.Page < 1 || query.Page > 100) return PhotoPage.Empty;
        // Never let the generic enlargement allowance lower the native Webb floor.
        if (context.Settings.MultiMonitor != MultiMonitorMode.DifferentPerMonitor || query.Orientation != PhotoOrientation.Any)
        {
            query = query with
            {
                MinWidth = Math.Max(query.MinWidth, context.TargetWidth),
                MinHeight = Math.Max(query.MinHeight, context.TargetHeight),
            };
        }
        var candidates = new List<PhotoItem>();
        for (int page = 1; page <= 2; page++)
        {
            var html = await Net.GetStringAsync(context.Http, $"{Gallery}page/{page}/", ct,
                providerName: DisplayName).ConfigureAwait(false);
            candidates.AddRange(Candidates(html, query));
        }

        var batch = candidates.DistinctBy(p => p.Id).Skip((query.Page - 1) * take).Take(take + 1).ToList();
        var photos = new List<PhotoItem>();
        // Fetch at most two details at a time and preserve gallery order.
        foreach (var pair in batch.Take(take).Chunk(2))
        {
            var results = await Task.WhenAll(pair.Select(LoadAsync)).ConfigureAwait(false);
            photos.AddRange(results.OfType<PhotoItem>());
        }

        if (query.Mode == QueryMode.Random) photos = photos.Shuffle().ToList();
        return new PhotoPage(photos, batch.Count > take, photos.Count == 0
            ? "No matching Webb photos with an original TIFF or large JPEG and credit. Check the display filters or try again later."
            : null);

        async Task<PhotoItem?> LoadAsync(PhotoItem photo)
        {
            try { return await WithCreditAsync(photo, context.Http, ct).ConfigureAwait(false); }
            catch (SourceException ex) when (!ex.IsRateLimit && !ex.IsAuth) { return null; }
            catch (HttpRequestException) { return null; }
        }
    }
}
