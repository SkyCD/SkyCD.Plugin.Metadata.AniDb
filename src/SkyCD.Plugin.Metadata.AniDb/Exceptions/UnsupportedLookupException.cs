namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class UnsupportedLookupException()
    : MetadataLookupException("The source cannot serve this request.", null);
