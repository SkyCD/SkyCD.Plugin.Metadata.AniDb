using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using SkyCD.SDK.Capabilities.Networking;

namespace SkyCD.Plugin.Metadata.AniDb.Sources;

internal sealed class AniDbApi(IHttpClient http)
{
    internal const string TitleDumpUrl = "https://anidb.net/api/anime-titles.xml.gz";
    private static readonly TimeSpan RequestInterval = TimeSpan.FromSeconds(4);

    public Task<XElement> ReadTitlesAsync(CancellationToken cancellationToken) =>
        ReadAsync(TitleDumpUrl, RequestInterval, cancellationToken);

    public Task<XElement> ReadAnimeAsync(string client, int version, string id, CancellationToken cancellationToken) =>
        ReadAsync($"http://api.anidb.net:9001/httpapi?request=anime&client={Uri.EscapeDataString(client)}&clientver={version}&protover=1&aid={id}",
            RequestInterval, cancellationToken);

    private async Task<XElement> ReadAsync(string url, TimeSpan interval, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.AcceptEncoding.ParseAdd("gzip");
        using var response = await http.SendAsync(request, cancellationToken, interval).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var data = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        using var body = new MemoryStream(data, writable: false);
        using var gzip = data is [0x1f, 0x8b, ..] ? new GZipStream(body, CompressionMode.Decompress) : null;
        using var reader = XmlReader.Create(gzip as Stream ?? body, new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Ignore,
            MaxCharactersInDocument = 32 * 1024 * 1024
        });
        var document = await XDocument.LoadAsync(reader, LoadOptions.None, cancellationToken).ConfigureAwait(false);
        return document.Root!;
    }
}
