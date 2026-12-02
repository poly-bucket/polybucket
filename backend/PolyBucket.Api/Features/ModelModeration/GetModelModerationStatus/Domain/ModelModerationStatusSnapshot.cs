using System;

namespace PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;

public class ModelModerationStatusSnapshot
{
    public ModelModerationStatus Status { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedByUsername { get; set; }
}
