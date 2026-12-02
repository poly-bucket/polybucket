using System;

namespace PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;

public enum GetModelModerationStatusAccess
{
    Success,
    Forbidden,
    NotFound
}

public class GetModelModerationStatusResult
{
    public GetModelModerationStatusAccess Access { get; init; }
    public ModelModerationStatus? Status { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public DateTime? ReviewedAt { get; init; }
    public string? ReviewedByUsername { get; init; }

    public static GetModelModerationStatusResult NotFound() =>
        new() { Access = GetModelModerationStatusAccess.NotFound };

    public static GetModelModerationStatusResult Forbidden() =>
        new() { Access = GetModelModerationStatusAccess.Forbidden };

    public static GetModelModerationStatusResult Success(ModelModerationStatusSnapshot? snapshot) =>
        new()
        {
            Access = GetModelModerationStatusAccess.Success,
            Status = snapshot?.Status,
            SubmittedAt = snapshot?.SubmittedAt,
            ReviewedAt = snapshot?.ReviewedAt,
            ReviewedByUsername = snapshot?.ReviewedByUsername
        };
}
