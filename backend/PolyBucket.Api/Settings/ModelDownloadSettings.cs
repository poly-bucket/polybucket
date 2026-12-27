namespace PolyBucket.Api.Settings;

public class ModelDownloadSettings
{
    public const string SectionName = "ModelDownload";

    public int MaxConcurrentZipBuilds { get; set; } = 3;

    public int ZipBuildAcquireTimeoutSeconds { get; set; } = 120;
}