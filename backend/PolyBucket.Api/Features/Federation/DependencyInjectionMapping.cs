using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace PolyBucket.Api.Features.Federation;

public static class FederationDependencyInjectionMapping
{
    public static IServiceCollection AddFederationFeature(this IServiceCollection services)
    {
        services.AddTransient<Repository.IFederationRepository, Repository.FederationRepository>();
        services.AddTransient<Services.IFederationImportService, Services.FederationImportService>();
        services.AddSingleton<Services.IFederationTokenService, Services.FederationTokenService>();
        services.AddScoped<Services.IFederationPeerTokenValidator, Services.FederationPeerTokenValidator>();
        services.AddScoped<Services.IFederationInstanceIdentity, Services.FederationInstanceIdentityService>();
        services.AddTransient<Services.IFederationWellKnownClient, Services.FederationWellKnownClient>();
        services.AddHostedService<Services.FederationSyncWorker>();
        services.AddHostedService<Services.FederationPrivatePeerUrlsStartupWarning>();
        services.AddScoped<Services.IFederationTokenRenewalService, Services.FederationTokenRenewalService>();
        services.AddScoped<Domain.IFederatedProvenanceLookup, Domain.FederatedProvenanceLookup>();
        services.AddScoped<Domain.IFederatedProvenanceLookup, Domain.FederatedProvenanceLookup>();
        services.AddSingleton(provider => new Services.FederationRemoteUrlPolicy(
            provider.GetRequiredService<IConfiguration>().GetValue(Services.FederationRemoteUrlPolicy.AllowPrivatePeerUrlsConfigKey, false)));
        services.AddSingleton<Services.FederationOutboundConnector>();
        services.AddTransient<Services.FederationOutboundUrlValidationHandler>();
        services.AddHttpClient(Services.FederationWellKnownClient.HttpClientName)
            .ConfigureHttpClient(client => client.Timeout = TimeSpan.FromMinutes(5))
            .ConfigurePrimaryHttpMessageHandler(provider => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectCallback = provider.GetRequiredService<Services.FederationOutboundConnector>().ConnectAsync
            })
            .AddHttpMessageHandler<Services.FederationOutboundUrlValidationHandler>();

        Register<CreateFederatedInstance.Domain.ICreateFederatedInstanceService, CreateFederatedInstance.Domain.CreateFederatedInstanceService,
            CreateFederatedInstance.Repository.ICreateFederatedInstanceRepository, CreateFederatedInstance.Repository.CreateFederatedInstanceRepository>(services);
        Register<DeleteFederatedInstance.Domain.IDeleteFederatedInstanceService, DeleteFederatedInstance.Domain.DeleteFederatedInstanceService,
            DeleteFederatedInstance.Repository.IDeleteFederatedInstanceRepository, DeleteFederatedInstance.Repository.DeleteFederatedInstanceRepository>(services);
        Register<GetFederatedInstance.Domain.IGetFederatedInstanceService, GetFederatedInstance.Domain.GetFederatedInstanceService,
            GetFederatedInstance.Repository.IGetFederatedInstanceRepository, GetFederatedInstance.Repository.GetFederatedInstanceRepository>(services);
        Register<GetFederatedInstances.Domain.IGetFederatedInstancesService, GetFederatedInstances.Domain.GetFederatedInstancesService,
            GetFederatedInstances.Repository.IGetFederatedInstancesRepository, GetFederatedInstances.Repository.GetFederatedInstancesRepository>(services);
        Register<GetHandshakeHistory.Domain.IGetHandshakeHistoryService, GetHandshakeHistory.Domain.GetHandshakeHistoryService,
            GetHandshakeHistory.Repository.IGetHandshakeHistoryRepository, GetHandshakeHistory.Repository.GetHandshakeHistoryRepository>(services);
        Register<UpdateFederatedInstance.Domain.IUpdateFederatedInstanceService, UpdateFederatedInstance.Domain.UpdateFederatedInstanceService,
            UpdateFederatedInstance.Repository.IUpdateFederatedInstanceRepository, UpdateFederatedInstance.Repository.UpdateFederatedInstanceRepository>(services);
        Register<GetFederationHealth.Domain.IGetFederationHealthService, GetFederationHealth.Domain.GetFederationHealthService,
            GetFederationHealth.Repository.IGetFederationHealthRepository, GetFederationHealth.Repository.GetFederationHealthRepository>(services);
        Register<ImportFederatedModel.Domain.IImportFederatedModelService, ImportFederatedModel.Domain.ImportFederatedModelService,
            ImportFederatedModel.Repository.IImportFederatedModelRepository, ImportFederatedModel.Repository.ImportFederatedModelRepository>(services);
        Register<GetFederatedModels.Domain.IGetFederatedModelsService, GetFederatedModels.Domain.GetFederatedModelsService,
            GetFederatedModels.Repository.IGetFederatedModelsRepository, GetFederatedModels.Repository.GetFederatedModelsRepository>(services);
        Register<GetCatalog.Domain.IGetCatalogService, GetCatalog.Domain.GetCatalogService,
            GetCatalog.Repository.IGetCatalogRepository, GetCatalog.Repository.GetCatalogRepository>(services);
        Register<GetCatalogChanges.Domain.IGetCatalogChangesService, GetCatalogChanges.Domain.GetCatalogChangesService,
            GetCatalogChanges.Repository.IGetCatalogChangesRepository, GetCatalogChanges.Repository.GetCatalogChangesRepository>(services);
        Register<InitiateHandshake.Domain.IInitiateHandshakeService, InitiateHandshake.Domain.InitiateHandshakeService,
            InitiateHandshake.Repository.IInitiateHandshakeRepository, InitiateHandshake.Repository.InitiateHandshakeRepository>(services);
        Register<ExchangeToken.Domain.IExchangeTokenService, ExchangeToken.Domain.ExchangeTokenService,
            ExchangeToken.Repository.IExchangeTokenRepository, ExchangeToken.Repository.ExchangeTokenRepository>(services);
        services.AddScoped<RenewPeerToken.Domain.IRenewPeerTokenService, RenewPeerToken.Domain.RenewPeerTokenService>();
        Register<GetFederationIdentity.Domain.IGetFederationIdentityService, GetFederationIdentity.Domain.GetFederationIdentityService,
            GetFederationIdentity.Repository.IGetFederationIdentityRepository, GetFederationIdentity.Repository.GetFederationIdentityRepository>(services);
        Register<RegenerateFederationInviteCode.Domain.IRegenerateFederationInviteCodeService, RegenerateFederationInviteCode.Domain.RegenerateFederationInviteCodeService,
            RegenerateFederationInviteCode.Repository.IRegenerateFederationInviteCodeRepository, RegenerateFederationInviteCode.Repository.RegenerateFederationInviteCodeRepository>(services);
        Register<StartHandshake.Domain.IStartHandshakeService, StartHandshake.Domain.StartHandshakeService,
            StartHandshake.Repository.IStartHandshakeRepository, StartHandshake.Repository.StartHandshakeRepository>(services);
        services.AddScoped<PreviewFederationPeer.Domain.IPreviewFederationPeerService, PreviewFederationPeer.Domain.PreviewFederationPeerService>();
        Register<GetCatalogModel.Domain.IGetCatalogModelService, GetCatalogModel.Domain.GetCatalogModelService,
            GetCatalogModel.Repository.IGetCatalogModelRepository, GetCatalogModel.Repository.GetCatalogModelRepository>(services);
        Register<GetCatalogModelFile.Domain.IGetCatalogModelFileService, GetCatalogModelFile.Domain.GetCatalogModelFileService,
            GetCatalogModelFile.Repository.IGetCatalogModelFileRepository, GetCatalogModelFile.Repository.GetCatalogModelFileRepository>(services);
        Register<SyncFederatedInstance.Domain.IFederationCatalogSyncService, SyncFederatedInstance.Domain.FederationCatalogSyncService,
            SyncFederatedInstance.Repository.ISyncFederatedInstanceRepository, SyncFederatedInstance.Repository.SyncFederatedInstanceRepository>(services);
        Register<GetStagedFederatedModels.Domain.IGetStagedFederatedModelsService, GetStagedFederatedModels.Domain.GetStagedFederatedModelsService,
            GetStagedFederatedModels.Repository.IGetStagedFederatedModelsRepository, GetStagedFederatedModels.Repository.GetStagedFederatedModelsRepository>(services);

        return services;
    }

    private static void Register<TService, TServiceImpl, TRepository, TRepositoryImpl>(IServiceCollection services)
        where TService : class
        where TServiceImpl : class, TService
        where TRepository : class
        where TRepositoryImpl : class, TRepository
    {
        services.AddScoped<TService, TServiceImpl>();
        services.AddTransient<TRepository, TRepositoryImpl>();
    }
}
