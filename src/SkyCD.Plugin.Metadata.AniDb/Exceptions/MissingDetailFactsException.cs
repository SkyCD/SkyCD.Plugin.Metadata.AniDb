namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class MissingDetailFactsException(string sourceUrl)
    : MetadataLookupException("The AniDB record did not provide metadata facts.", sourceUrl);
