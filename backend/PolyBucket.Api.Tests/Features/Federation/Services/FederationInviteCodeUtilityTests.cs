using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationInviteCodeUtilityTests
{
    [Fact(DisplayName = "Generate returns a non-empty code.")]
    public void Generate_ReturnsCode()
    {
        // Act
        var code = FederationInviteCodeUtility.Generate();

        // Assert
        code.ShouldNotBeNullOrWhiteSpace();
        code.Length.ShouldBeGreaterThan(20);
    }

    [Fact(DisplayName = "EqualsConstantTime matches equal codes and rejects different codes.")]
    public void EqualsConstantTime_MatchesExpected()
    {
        // Arrange
        const string left = "same-invite-code-value";
        const string right = "same-invite-code-value";
        const string other = "different-invite-code";

        // Act & Assert
        FederationInviteCodeUtility.EqualsConstantTime(left, right).ShouldBeTrue();
        FederationInviteCodeUtility.EqualsConstantTime(left, other).ShouldBeFalse();
        FederationInviteCodeUtility.EqualsConstantTime(left, "").ShouldBeFalse();
    }
}