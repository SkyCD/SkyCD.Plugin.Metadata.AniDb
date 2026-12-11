namespace SkyCD.Plugin.Metadata.AniDb.Exceptions;

public sealed class VideoMimeTypeRequiredException()
    : MetadataLookupException("The source requires a video file with a resolved MIME type.", null);
