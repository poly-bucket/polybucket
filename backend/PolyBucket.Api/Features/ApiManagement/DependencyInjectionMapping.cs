using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Api.Features.ApiManagement.CreateApiKey.Domain;
using PolyBucket.Api.Features.ApiManagement.CreateApiKey.Repository;
using PolyBucket.Api.Features.ApiManagement.GetApiKeyOptions.Domain;
using PolyBucket.Api.Features.ApiManagement.ListApiKeys.Domain;
using PolyBucket.Api.Features.ApiManagement.ListApiKeys.Repository;
using PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Domain;
using PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Repository;

namespace PolyBucket.Api.Features.ApiManagement;

public static class DependencyInjectionMapping
{
    public static IServiceCollection AddApiManagementFeature(this IServiceCollection services)
    {
        services.AddScoped<IApiKeyPolicyService, ApiKeyPolicyService>();
        services.AddTransient<ICreateApiKeyRepository, CreateApiKeyRepository>();
        services.AddTransient<ICreateApiKeyService, CreateApiKeyService>();
        services.AddTransient<IListApiKeysRepository, ListApiKeysRepository>();
        services.AddTransient<IListApiKeysService, ListApiKeysService>();
        services.AddTransient<IRevokeApiKeyRepository, RevokeApiKeyRepository>();
        services.AddTransient<IRevokeApiKeyService, RevokeApiKeyService>();
        services.AddTransient<IGetApiKeyOptionsService, GetApiKeyOptionsService>();
        return services;
    }
}