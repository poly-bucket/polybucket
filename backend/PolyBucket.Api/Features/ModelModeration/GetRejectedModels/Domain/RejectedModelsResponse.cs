using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Domain;

public class RejectedModelItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    [JsonIgnore]
    public PrivacySettings Privacy { get; set; }
    public string FileFormat { get; set; } = string.Empty;
    public string AuthorUsername { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string ReviewedByUsername { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
}

public class RejectedModelsResponse
{
    public List<RejectedModelItem> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}
