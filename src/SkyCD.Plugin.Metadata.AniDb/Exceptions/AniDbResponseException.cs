namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class AniDbResponseException(string sourceUrl, string details)
    : MetadataLookupException($"AniDB rejected the request or returned an unexpected response. {details}", sourceUrl);
