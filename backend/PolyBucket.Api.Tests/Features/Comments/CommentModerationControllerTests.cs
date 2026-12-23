using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Comments.GetModeratedComments.Http;
using PolyBucket.Api.Features.Comments.ModerateAllUserComments.Http;
using PolyBucket.Api.Features.Comments.ModerateComment.Http;
using PolyBucket.Api.Features.Comments.UnmoderateComment.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments;

public class CommentModerationControllerTests
{
    public static IEnumerable<object[]> ControllerTypes()
    {
        return new List<object[]>
        {
            new object[] { typeof(ModerateCommentController) },
            new object[] { typeof(UnmoderateCommentController) },
            new object[] { typeof(ModerateAllUserCommentsController) },
            new object[] { typeof(GetModeratedCommentsController) }
        };
    }

    [Theory]
    [MemberData(nameof(ControllerTypes))]
    public void Controller_ShouldRequireCommentModerationPermission(Type controllerType)
    {
        // Arrange
        // Act
        var permissionAttr = controllerType.GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        permissionAttr.ShouldNotBeNull();
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.MODERATION_MODERATE_COMMENTS);
    }
}