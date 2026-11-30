using System;
using System.Collections.Generic;

namespace PolyBucket.Api.Features.Users.GetLikeHistory.Domain;

public class GetLikeHistoryQuery
{
    public Guid UserId { get; set; }
    public int Days { get; set; } = 30;
    public Guid RequestingUserId { get; set; }
}

public class LikeHistoryPointDto
{
    public DateTime Date { get; set; }
    public int LikeCount { get; set; }
}

public class GetLikeHistoryResult
{
    public int Days { get; set; }
    public IReadOnlyList<LikeHistoryPointDto> Points { get; set; } = Array.Empty<LikeHistoryPointDto>();
}

public enum GetLikeHistoryOutcome
{
    Success,
    InvalidDays,
    UserNotFound,
    Forbidden
}
