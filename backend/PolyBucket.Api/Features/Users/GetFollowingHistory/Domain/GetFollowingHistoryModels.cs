using System;
using System.Collections.Generic;

namespace PolyBucket.Api.Features.Users.GetFollowingHistory.Domain;

public class GetFollowingHistoryQuery
{
    public Guid UserId { get; set; }
    public int Days { get; set; } = 30;
    public Guid RequestingUserId { get; set; }
}

public class FollowingHistoryPointDto
{
    public DateTime Date { get; set; }
    public int FollowingCount { get; set; }
}

public class GetFollowingHistoryResult
{
    public int Days { get; set; }
    public IReadOnlyList<FollowingHistoryPointDto> Points { get; set; } = Array.Empty<FollowingHistoryPointDto>();
}

public enum GetFollowingHistoryOutcome
{
    Success,
    InvalidDays,
    UserNotFound,
    Forbidden
}
