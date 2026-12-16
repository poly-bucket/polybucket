using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PolyBucket.Api.Features.Files.StreamModelFile.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.StreamModelFile.Domain;

public class StreamModelFileViewerKeyTests
{
    [Fact(DisplayName = "When the caller has no user id, the viewer key is an anonymous hash.")]
    public void Build_WhenUserIdIsMissing_UsesAnonymousHash()
    {
        // Arrange
        var context = Context("10.0.0.8", "agent-a");
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var key = StreamModelFileViewerKey.Build(context, user);

        // Assert
        key.ShouldStartWith("a:");
        StreamModelFileViewerKey.TryResolveUserId(user, out _).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the user id is not a GUID, the viewer key is an anonymous hash.")]
    public void Build_WhenUserIdIsNotAGuid_UsesAnonymousHash()
    {
        // Arrange
        var context = Context("10.0.0.8", "agent-a");
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
            "Test"));

        // Act
        var key = StreamModelFileViewerKey.Build(context, user);

        // Assert
        key.ShouldStartWith("a:");
        StreamModelFileViewerKey.TryResolveUserId(user, out _).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the user id is a GUID, the viewer key uses the u: prefix.")]
    public void Build_WhenUserIdIsValid_UsesUserPrefix()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "Test"));

        // Act
        var key = StreamModelFileViewerKey.Build(new DefaultHttpContext(), user);

        // Assert
        key.ShouldBe($"u:{userId}");
        StreamModelFileViewerKey.TryResolveUserId(user, out var resolved).ShouldBeTrue();
        resolved.ShouldBe(userId);
    }

    [Fact(DisplayName = "When the IP address or user agent changes, the anonymous viewer key changes.")]
    public void Build_WhenClientChanges_AnonymousKeyChanges()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var first = StreamModelFileViewerKey.Build(Context("10.0.0.1", "alpha"), user);
        var otherIp = StreamModelFileViewerKey.Build(Context("10.0.0.2", "alpha"), user);
        var otherAgent = StreamModelFileViewerKey.Build(Context("10.0.0.1", "beta"), user);

        // Assert
        first.ShouldStartWith("a:");
        otherIp.ShouldNotBe(first);
        otherAgent.ShouldNotBe(first);
    }

    private static DefaultHttpContext Context(string ip, string userAgent)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        context.Request.Headers.UserAgent = userAgent;
        return context;
    }
}
