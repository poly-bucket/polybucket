using System;
using System.Collections.Generic;

namespace PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Domain;

public class RejectedModelItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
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
