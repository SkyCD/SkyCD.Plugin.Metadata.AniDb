namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class AniDbClientRequiredException(string sourceUrl)
    : MetadataLookupException("Configure a registered AniDB HTTP API client using SKYCD_ANIDB_CLIENT and SKYCD_ANIDB_CLIENT_VERSION.", sourceUrl);
