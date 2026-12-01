namespace PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Domain;

public class SetFileTypeUploadLimitsCommand
{
    public bool ApplyToAll { get; set; }

    public List<Guid> Ids { get; set; } = new();

    public int? MaxPerUpload { get; set; }
}

public class SetFileTypeUploadLimitsResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int UpdatedCount { get; set; }
    public int FailedCount { get; set; }
    public List<SetFileTypeUploadLimitsItemResult> Results { get; set; } = new();
}

public class SetFileTypeUploadLimitsItemResult
{
    public Guid Id { get; set; }
    public string FileExtension { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
