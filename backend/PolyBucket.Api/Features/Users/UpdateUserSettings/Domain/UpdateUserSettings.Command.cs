using System;
using System.Collections.Generic;

namespace PolyBucket.Api.Features.Users.UpdateUserSettings.Domain;

public class UpdateUserSettingsCommand
{
    public Guid UserId { get; set; }
    public string? Language { get; set; }
    public string? Theme { get; set; }
    public bool? EmailNotifications { get; set; }
    public Guid? DefaultPrinterId { get; set; }
    public bool ApplyDefaultPrinterId { get; set; }
    public string? MeasurementSystem { get; set; }
    public string? TimeZone { get; set; }
    public bool? AutoRotateModels { get; set; }
    public bool? NotifyOnMentions { get; set; }
    public bool? NotifyOnFollows { get; set; }
    public bool? NotifyOnLikes { get; set; }
    public bool? NotifyOnComments { get; set; }
    public string? DashboardViewType { get; set; }
    public string? CardSize { get; set; }
    public string? CardSpacing { get; set; }
    public int? GridColumns { get; set; }
    public bool? HideCollectionsSidebarOnMobile { get; set; }
    public Dictionary<string, string>? CustomSettings { get; set; }
}
