namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class AniDbClientRequiredException(string sourceUrl)
    : MetadataLookupException("Configure a registered AniDB HTTP API client in the AniDB Options page.", sourceUrl);
