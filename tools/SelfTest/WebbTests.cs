using System.Net;
using Driftwall.Core;
using Driftwall.Sources;

namespace Driftwall.SelfTest;

internal static partial class Program
{
    // Synthetic HTTP responses and temporary cache files. No live desktop or account required.
    private static async Task<int> TestWebbAsync()
    {
        await TestUpdateChannelAsync();
        using var handler = new WebbFixture();
        using var http = new HttpClient(handler);
        var source = new WebbSource();
        var selection = new SourceSelection { ProviderId = source.Id };
        var settings = new AppSettings { MinResolutionRatio = 1 };
        var context = new SourceContext
        {
            Http = http, Settings = settings, Selection = selection, GetApiKey = _ => null,
            TargetWidth = 4680, TargetHeight = 2560,
        };
        var query = SourceRegistry.BuildQuery(selection, settings, 1, 1, 4680, 2560);
        var first = await source.FetchAsync(query, context, default);
        var photo = first.Items.Single();
        Check("gallery order, orientation and size filters", first.HasMore && photo.Id == "wide"
            && photo.Width == 6500 && photo.Height == 3200 && photo.Title == "Stars & dust");
        Check("official original attached", photo.OriginalTiffUrl == "https://esawebb.org/media/archives/images/original/wide.tif");
        Check("full credit and source", photo.AuthorName == "A & B" &&
            photo.SourcePageUrl == "https://esawebb.org/images/wide/");
        Check("large JPEG, separate previews", photo.FullUrl == "https://cdn.esawebb.org/archives/images/large/wide.jpg"
            && photo.ThumbnailUrl!.Contains("/thumb300y/") && photo.PreviewUrl!.Contains("/screen/"));
        var native = await source.FetchAsync(query with { MinWidth = 0, MinHeight = 0 }, context, default);
        Check("native size even with relaxed generic settings", native.Items.Single().Id == "wide");
        var second = await source.FetchAsync(query with { Page = 2 }, context, default);
        Check("deduplicated across gallery pages", second.Items.Single().Id == "next");
        var all = await source.FetchAsync(query with { PageSize = 30 }, context, default);
        Check("missing credit and missing JPEG skipped", !all.HasMore && all.Items.Count == 2);
        var empty = await source.FetchAsync(query with { MinWidth = 9000 }, context, default);
        Check("no match", empty.Items.Count == 0 && !empty.HasMore);
        handler.Limited = true;
        try
        {
            await source.FetchAsync(query, context, default);
            Fail("expected rate limit");
        }
        catch (SourceException ex) { Check("rate limit surfaced", ex.IsRateLimit); }
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        try
        {
            await source.FetchAsync(query, context, cancel.Token);
            Fail("expected cancellation");
        }
        catch (OperationCanceledException) { Check("cancellation propagated", true); }
        await TestCompositionFeaturesAsync();
        return _failures == 0 ? 0 : 1;
    }

    private sealed class WebbFixture : HttpMessageHandler
    {
        public bool Limited { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (Limited) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            var uri = request.RequestUri!;
            if (uri.Host != "esawebb.org") throw new InvalidOperationException(uri.Host);
            string body = uri.AbsolutePath switch
            {
                "/images/page/1/" => """
                    id: 'tiny', title: 'Dust', width: 1280, height: 720,
                    id: 'huge', title: 'Stars', width: 90000, height: 60000,
                    id: 'labels', title: 'Annotated stars', width: 6500, height: 3200,
                    id: 'portrait', title: 'Stars', width: 4800, height: 6800,
                    id: '../invalid', title: 'Stars', width: 6500, height: 3200,
                    id: 'wide', title: 'Stars &amp; dust', width: 6500, height: 3200,
                    """,
                "/images/page/2/" => """
                    id: 'wide', title: 'Duplicate', width: 6500, height: 3200,
                    id: 'next', title: 'Cloud', width: 6500, height: 3200,
                    id: 'missing', title: 'No credits', width: 6500, height: 3200,
                    id: 'preview', title: 'Preview only', width: 6500, height: 3200,
                    """,
                "/images/wide/" or "/images/next/" or "/images/missing/" or "/images/preview/" =>
                    (uri.AbsolutePath == "/images/missing/" ? "" : """<div class="credit"><p>A &amp; B</p></div>""")
                    + (uri.AbsolutePath == "/images/wide/" ? "/media/archives/images/original/wide.tif" : "")
                    + (uri.AbsolutePath == "/images/preview/" ? "" :
                        $"https://cdn.esawebb.org/archives/images/large/{uri.Segments.Last().Trim('/')}.jpg"),
                _ => throw new InvalidOperationException(uri.AbsolutePath),
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }
}
