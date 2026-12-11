namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class MissingDetailTitleException(string sourceUrl)
    : MetadataLookupException("The detail page did not provide a title.", sourceUrl);
