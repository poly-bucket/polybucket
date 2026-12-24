using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Security;

public class AuthorizationCoverageGuardTests
{
    private static readonly HashSet<string> PublicControllerSuffixes = new(StringComparer.Ordinal)
    {
        "ForgotPassword.Controller.cs",
        "Login.Controller.cs",
        "Logout.Controller.cs",
        "OAuthAuthorizeController.cs",
        "OAuthCallbackController.cs",
        "RecoveryCodeResetPasswordController.cs",
        "RefreshToken.Controller.cs",
        "Register.Controller.cs",
        "ResetPassword.Controller.cs",
        "VerifyEmail.Controller.cs",
        "AccessCollection.Controller.cs",
        "GetCollectionById.Controller.cs",
        "GetModelById.Controller.cs",
        "GetModelPreviewController.cs",
        "GetModels.Controller.cs",
        "GetModelVersions.Controller.cs",
        "RecordModelView.Controller.cs",
        "Search.Controller.cs",
        "SearchModels.Controller.cs",
        "GetActiveTheme.Controller.cs",
        "GetPublicUserCollections.Controller.cs",
        "GetUserComments.Controller.cs",
        "GetUserFollowers.Controller.cs",
        "GetUserFollowing.Controller.cs",
        "GetUserLikedModels.Controller.cs",
        "GetUserModels.Controller.cs",
        "GetUserPrinters.Controller.cs",
        "GetUserProfile.Controller.cs",
        "CheckFirstTimeSetup.Controller.cs",
    };

    private static readonly HashSet<string> Batch2RequirePermissionDebt = new(StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> PluginWriteOAuthMetadataExclusions = new(StringComparer.OrdinalIgnoreCase)
    {
        "RefreshOAuthToken.Controller.cs",
        "ValidateOAuthToken.Controller.cs",
        "HandleOAuthCallback.Controller.cs",
        "GetOAuthAuthorizationUrl.Controller.cs",
        "GetOAuthProviders.Controller.cs",
        "GetOAuthUserInfo.Controller.cs",
        "GetDefaultMetadata.Controller.cs",
        "GetMetadataEntityFields.Controller.cs",
        "GetMetadataPlugins.Controller.cs",
        "GetMetadataSchema.Controller.cs",
        "TransformMetadata.Controller.cs",
        "ValidateMetadata.Controller.cs",
    };

    private static readonly string[] FederationCatalogControllerNames =
    [
        "GetCatalogController",
        "GetCatalogChangesController",
        "GetCatalogModelController",
        "GetCatalogModelFileController",
    ];

    [Fact(DisplayName = "Every API controller action declares explicit authorization unless on the public allowlist.")]
    public void AllControllerActions_HaveExplicitAuthorization_OrArePublicAllowlisted()
    {
        // Arrange
        var violations = new List<string>();

        // Act
        foreach (var controller in GetControllerTypes())
        {
            if (IsPublicAllowlisted(controller))
            {
                continue;
            }

            if (HasClassLevelAuth(controller))
            {
                continue;
            }

            foreach (var method in controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (!method.GetCustomAttributes<HttpMethodAttribute>().Any())
                {
                    continue;
                }

                if (!HasAuthAttribute(method))
                {
                    violations.Add($"{controller.FullName}.{method.Name}");
                }
            }
        }

        // Assert
        violations.ShouldBeEmpty($"Missing authorization on: {string.Join(", ", violations)}");
    }

    [Fact(DisplayName = "Protected admin routes and privileged writes require RequirePermission unless on the Batch 2 debt list.")]
    public void ProtectedRoutes_RequirePermission_OrAreDocumentedDebt()
    {
        // Arrange
        var violations = new List<string>();

        // Act
        foreach (var controller in GetControllerTypes())
        {
            var fileNames = GetSourceFileNameCandidates(controller);
            if (fileNames.Any(Batch2RequirePermissionDebt.Contains) || fileNames.Any(PluginWriteOAuthMetadataExclusions.Contains))
            {
                continue;
            }

            var routePrefix = controller.GetCustomAttribute<RouteAttribute>()?.Template ?? string.Empty;
            var isAdminRoute = routePrefix.StartsWith("api/admin", StringComparison.OrdinalIgnoreCase)
                && !routePrefix.Contains("user-permissions/me", StringComparison.OrdinalIgnoreCase);
            var isPrivilegedPrefix = routePrefix.StartsWith("api/system-settings", StringComparison.OrdinalIgnoreCase)
                || routePrefix.StartsWith("api/SystemSetup", StringComparison.OrdinalIgnoreCase)
                || routePrefix.StartsWith("api/plugins", StringComparison.OrdinalIgnoreCase)
                || routePrefix.StartsWith("api/theme-management", StringComparison.OrdinalIgnoreCase);

            foreach (var method in controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                var httpMethods = method.GetCustomAttributes<HttpMethodAttribute>().ToList();
                if (httpMethods.Count == 0)
                {
                    continue;
                }

                var isWrite = httpMethods.Any(attribute =>
                    attribute is HttpPostAttribute
                    || attribute is HttpPutAttribute
                    || attribute is HttpDeleteAttribute
                    || attribute is HttpPatchAttribute);

                if (IsSelfPermissionsEndpoint(method))
                {
                    continue;
                }

                if (!isAdminRoute && !(isPrivilegedPrefix && isWrite))
                {
                    continue;
                }

                if (!HasRequirePermission(controller, method))
                {
                    violations.Add($"{controller.Name}.{method.Name} ({routePrefix})");
                }
            }
        }

        // Assert
        violations.ShouldBeEmpty($"Missing RequirePermission on: {string.Join(", ", violations)}");
    }

    [Fact(DisplayName = "No API controller uses Authorize(Roles).")]
    public void Controllers_DoNotUseAuthorizeRoles()
    {
        var violations = GetControllerTypes()
            .Where(controller => controller.GetCustomAttributes<AuthorizeAttribute>()
                .Any(attribute => !string.IsNullOrWhiteSpace(attribute.Roles)))
            .Select(controller => controller.FullName!)
            .ToList();

        violations.ShouldBeEmpty($"Authorize(Roles) remains on: {string.Join(", ", violations)}");
    }

    [Fact(DisplayName = "Feature Http controllers do not call IsInRole for Admin or Moderator.")]
    public void FeatureHttpControllers_DoNotUseIsInRoleForPrivilegedRoleNames()
    {
        var violations = ScanFeatureSourceFiles(content =>
            content.Contains("IsInRole(\"Admin\"", StringComparison.Ordinal)
            || content.Contains("IsInRole(\"Moderator\"", StringComparison.Ordinal));

        violations.ShouldBeEmpty($"IsInRole privilege checks remain in: {string.Join(", ", violations)}");
    }

    [Fact(DisplayName = "Feature source does not compare role names to Moderator for access control.")]
    public void FeatureSource_DoesNotCompareModeratorRoleNameForAccess()
    {
        var pattern = new Regex(@"\.Name\.Equals\(\s*""Moderator""", RegexOptions.CultureInvariant);
        var violations = ScanFeatureSourceFiles(content => pattern.IsMatch(content));

        violations.ShouldBeEmpty($"Moderator role-name access checks remain in: {string.Join(", ", violations)}");
    }

    [Fact(DisplayName = "Feature Http controllers do not use IsAdminRequest role-claim helpers.")]
    public void FeatureHttpControllers_DoNotUseIsAdminRequest()
    {
        var violations = ScanFeatureSourceFiles(content =>
            content.Contains("IsAdminRequest(", StringComparison.Ordinal)
            && content.Contains("Controller", StringComparison.Ordinal));

        violations.ShouldBeEmpty($"IsAdminRequest remains in: {string.Join(", ", violations)}");
    }

    [Fact(DisplayName = "Anonymous federation catalog controllers depend on IFederationPeerTokenValidator in their services.")]
    public void FederationCatalogControllers_UsePeerTokenValidator()
    {
        // Arrange
        var apiAssembly = typeof(Program).Assembly;

        // Act
        foreach (var controllerName in FederationCatalogControllerNames)
        {
            var controller = apiAssembly.GetTypes().FirstOrDefault(type => type.Name == controllerName);
            controller.ShouldNotBeNull(controllerName);

            var allowAnonymous = controller!.GetCustomAttributes<AllowAnonymousAttribute>().Any()
                || controller.GetMethods().Any(method => method.GetCustomAttribute<AllowAnonymousAttribute>() != null);
            allowAnonymous.ShouldBeTrue($"{controllerName} should remain AllowAnonymous with internal peer-token validation");

            var serviceInterface = ResolvePrimaryServiceType(controller);
            serviceInterface.ShouldNotBeNull($"{controllerName} should inject a domain service");

            var serviceType = apiAssembly.GetTypes().FirstOrDefault(type =>
                type.IsClass && !type.IsAbstract && serviceInterface!.IsAssignableFrom(type));
            serviceType.ShouldNotBeNull($"{serviceInterface!.Name} should have a concrete implementation");

            var constructor = serviceType!.GetConstructors().FirstOrDefault();
            constructor.ShouldNotBeNull();
            var dependsOnPeerValidator = constructor!
                .GetParameters()
                .Any(parameter => parameter.ParameterType == typeof(IFederationPeerTokenValidator)
                    || DependsOnPeerTokenValidator(parameter.ParameterType, apiAssembly));
            dependsOnPeerValidator.ShouldBeTrue($"{serviceType.Name} should validate federation peer tokens");
        }
    }

    private static bool DependsOnPeerTokenValidator(Type type, Assembly assembly)
    {
        var concreteType = type.IsInterface
            ? assembly.GetTypes().FirstOrDefault(t => t.IsClass && !t.IsAbstract && type.IsAssignableFrom(t))
            : type;
        if (concreteType == null)
        {
            return false;
        }

        return concreteType.GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Any(parameter => parameter.ParameterType == typeof(IFederationPeerTokenValidator)
                || (parameter.ParameterType != type && parameter.ParameterType != concreteType
                    && DependsOnPeerTokenValidator(parameter.ParameterType, assembly)));
    }

    private static Type? ResolvePrimaryServiceType(Type controller)
    {
        var constructor = controller.GetConstructors().FirstOrDefault();
        if (constructor == null)
        {
            return null;
        }

        return constructor.GetParameters()
            .Select(parameter => parameter.ParameterType)
            .FirstOrDefault(parameterType => parameterType.IsInterface && parameterType.Name.StartsWith('I'));
    }

    private static IEnumerable<Type> GetControllerTypes() =>
        typeof(Program).Assembly
            .GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type));

    private static bool IsPublicAllowlisted(Type controller) =>
        GetSourceFileNameCandidates(controller).Any(PublicControllerSuffixes.Contains);

    private static IEnumerable<string> GetSourceFileNameCandidates(Type controller)
    {
        yield return $"{controller.Name}.cs";
        if (controller.Name.EndsWith("Controller", StringComparison.Ordinal))
        {
            var prefix = controller.Name[..^"Controller".Length];
            yield return $"{prefix}.Controller.cs";
        }
    }

    private static bool HasClassLevelAuth(Type controller) =>
        HasAuthAttribute(controller) || HasRequirePermission(controller, null);

    private static bool HasAuthAttribute(MemberInfo member) =>
        member.GetCustomAttributes<AuthorizeAttribute>().Any()
        || member.GetCustomAttributes<AllowAnonymousAttribute>().Any()
        || member.GetCustomAttributes<RequirePermissionAttribute>().Any();

    private static bool IsSelfPermissionsEndpoint(MethodInfo method)
    {
        var getAttribute = method.GetCustomAttribute<HttpGetAttribute>();
        return getAttribute?.Template?.Equals("me/permissions", StringComparison.OrdinalIgnoreCase) == true;
    }

    private static IEnumerable<string> ScanFeatureSourceFiles(Func<string, bool> predicate)
    {
        var apiProjectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "PolyBucket.Api"));
        var featuresRoot = Path.Combine(apiProjectRoot, "Features");
        if (!Directory.Exists(featuresRoot))
        {
            return ["Features root not found for source scan"];
        }

        return Directory
            .EnumerateFiles(featuresRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => path.Contains($"{Path.DirectorySeparatorChar}Http{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || path.Contains("Domain", StringComparison.Ordinal)
                || path.Contains("Services", StringComparison.Ordinal))
            .Where(path =>
            {
                var content = File.ReadAllText(path);
                return predicate(content);
            })
            .Select(path => Path.GetRelativePath(apiProjectRoot, path));
    }

    private static bool HasRequirePermission(Type controller, MethodInfo? method)
    {
        if (controller.GetCustomAttributes<RequirePermissionAttribute>().Any())
        {
            return true;
        }

        if (method != null && method.GetCustomAttributes<RequirePermissionAttribute>().Any())
        {
            return true;
        }

        return false;
    }
}