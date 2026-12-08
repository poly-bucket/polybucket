using System;
using System.Text.Json.Serialization;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.ModelModeration.Domain;

public class ModelModerationQueueItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    [JsonIgnore]
    public PrivacySettings Privacy { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string FileFormat { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public ModelModerationStatus Status { get; set; }
}
