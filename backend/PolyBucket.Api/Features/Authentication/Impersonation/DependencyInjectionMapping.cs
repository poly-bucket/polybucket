using Microsoft.Extensions.DependencyInjection;

namespace PolyBucket.Api.Features.Authentication;

public static class ImpersonationDependencyInjectionMapping
{
    public static IServiceCollection AddImpersonationFeature(this IServiceCollection services)
    {
        services.AddScoped<StartImpersonation.Domain.IStartImpersonationFacade, StartImpersonation.Domain.StartImpersonationFacade>();
        services.AddScoped<StartImpersonation.Domain.IStartImpersonationService, StartImpersonation.Domain.StartImpersonationService>();
        services.AddTransient<StartImpersonation.Repository.IStartImpersonationRepository, StartImpersonation.Repository.StartImpersonationRepository>();

        services.AddScoped<StopImpersonation.Domain.IStopImpersonationFacade, StopImpersonation.Domain.StopImpersonationFacade>();
        services.AddScoped<StopImpersonation.Domain.IStopImpersonationService, StopImpersonation.Domain.StopImpersonationService>();
        services.AddTransient<StopImpersonation.Repository.IStopImpersonationRepository, StopImpersonation.Repository.StopImpersonationRepository>();

        return services;
    }
}
