using System.Net;
using Driftwall.Core;

namespace Driftwall.SelfTest;

internal static partial class Program
{
    private static async Task TestUpdateChannelAsync()
    {
        const string releases = "https://github.com/runchengxie/driftwall/releases";
        Check("release notes use the fork", UpdateService.ReleasesUrl == releases);
        using var handler = new ReleaseFixture();
        using var http = new HttpClient(handler);
        Task<UpdateInfo?> Fetch() => UpdateService.FetchLatestAsync(http, default);
        Check("empty fork release feed is normal", await Fetch() is null && handler.Requests == 1);

        const string asset = releases + "/download/v1.2.3/";
        const string valid = $$"""
            {"tag_name":"v1.2.3","draft":false,"prerelease":false,"assets":[
                {"name":"DriftwallSetup-1.2.3.exe","browser_download_url":"{{asset}}DriftwallSetup-1.2.3.exe"},
                {"name":"Driftwall.exe","browser_download_url":"{{asset}}Driftwall.exe"},
                {"name":"SHA256SUMS.txt","browser_download_url":"{{asset}}SHA256SUMS.txt"}]}
            """;
        handler.Body = valid;
        var info = await Fetch();
        Check("both Windows assets and checksums use the same fork tag",
            info?.Version == new Version(1, 2, 3) && info.ReleaseUrl == releases + "/tag/v1.2.3" &&
            info.PortableUrl == asset + "Driftwall.exe" && info.InstallerUrl == asset + "DriftwallSetup-1.2.3.exe" &&
            info.ChecksumsUrl == asset + "SHA256SUMS.txt");
        handler.Body = valid.Replace("runchengxie/", "projectmax-org/");
        Check("upstream assets ignored", await Fetch() is null);
        handler.Body = valid.Replace("false", "true");
        Check("unpublished or preview build ignored", await Fetch() is null);
        handler.Body = valid.Replace(asset + "SHA256SUMS.txt", asset + "wrong.txt");
        Check("no update without matching checksums file", await Fetch() is null);
    }

    private sealed class ReleaseFixture : HttpMessageHandler
    {
        public string? Body { get; set; }
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests++;
            if (request.RequestUri?.AbsoluteUri != "https://api.github.com/repos/runchengxie/driftwall/releases/latest")
                throw new InvalidOperationException("Unexpected release feed");
            return Task.FromResult(Body is null
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Body) });
        }
    }
}
