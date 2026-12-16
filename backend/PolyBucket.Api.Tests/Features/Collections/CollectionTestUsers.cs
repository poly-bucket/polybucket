global using PolyBucket.Api.Tests.Features.Collections;

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;

namespace PolyBucket.Api.Tests.Features.Collections;

internal static class CollectionTestUsers
{
    public static IHttpContextAccessor Accessor(Guid? userId)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(Context(userId));
        return accessor.Object;
    }

    public static HttpContext Context(Guid? userId)
    {
        return new DefaultHttpContext
        {
            User = Principal(userId?.ToString())
        };
    }

    public static ClaimsPrincipal Principal(string? userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        return new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId)],
            "Test"));
    }
}
