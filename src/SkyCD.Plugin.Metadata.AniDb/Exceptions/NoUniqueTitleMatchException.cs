namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class NoUniqueTitleMatchException(string sourceUrl)
    : MetadataLookupException("The search found no unique exact title match.", sourceUrl);
