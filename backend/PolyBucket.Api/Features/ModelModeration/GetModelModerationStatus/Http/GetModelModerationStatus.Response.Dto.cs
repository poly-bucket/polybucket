using System;

namespace PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Http;

public class GetModelModerationStatusResponseDto
{
    public ModelModerationStatus? Status { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedByUsername { get; set; }
}
