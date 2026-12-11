namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class MissingDetailFactsException(string sourceUrl)
    : MetadataLookupException("The detail page did not provide metadata facts.", sourceUrl);
