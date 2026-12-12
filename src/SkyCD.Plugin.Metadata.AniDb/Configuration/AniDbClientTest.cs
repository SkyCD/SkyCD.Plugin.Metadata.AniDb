using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using SkyCD.Plugin.Metadata.AniDb.Sources;

namespace SkyCD.Plugin.Metadata.AniDb.Configuration;

internal sealed class AniDbClientTest(AniDbApi api)
{
    internal async Task<string> RunAsync(AniDbClientSettings? client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (client is null)
            return "message.test.missing_client";

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            var response = await api.ReadAnimeAsync(client.Name, client.Version, "1", timeout.Token).ConfigureAwait(false);
            if (response.Name == "error")
                return "message.test.rejected";
            return response.Name == "anime" && (string?)response.Attribute("id") == "1" &&
                !string.IsNullOrWhiteSpace((string?)response.Element("titles")?.Element("title"))
                ? "message.test.succeeded"
                : "message.test.failed";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "message.test.timeout";
        }
        catch (HttpRequestException exception)
        {
            return exception.StatusCode switch
            {
                HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "message.test.rejected",
                HttpStatusCode.TooManyRequests => "message.test.rate_limit",
                null => "message.test.network",
                _ => "message.test.failed"
            };
        }
        catch (Exception exception) when (exception is IOException or XmlException)
        {
            return "message.test.failed";
        }
    }
}
