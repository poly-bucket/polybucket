using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.Models.DownloadModel.Domain;
using PolyBucket.Api.Settings;

namespace PolyBucket.Api.Features.Models;

public static class ModelsDependencyInjectionMapping
{
    public static IServiceCollection AddModelsFeature(this IServiceCollection services)
    {
        services.AddTransient<
            GetModels.Repository.IGetModelsRepository,
            GetModels.Repository.GetModelsRepository>();
        services.AddTransient<
            GetModelById.Repository.IGetModelByIdRepository,
            GetModelById.Repository.GetModelByIdRepository>();
        services.AddTransient<
            GetModelById.Services.IGetModelByIdService,
            GetModelById.Services.GetModelByIdService>();

        services.AddTransient<
            GetModelVersions.Repository.IGetModelVersionsRepository,
            GetModelVersions.Repository.GetModelVersionsRepository>();
        services.AddTransient<
            GetModelVersions.Domain.IGetModelVersionsService,
            GetModelVersions.Domain.GetModelVersionsService>();

        services.AddScoped<UploadValidation.Domain.IModelUploadLimitsProvider, UploadValidation.Repository.ModelUploadLimitsProvider>();
        services.AddScoped<UploadValidation.Domain.IModelUploadValidator, UploadValidation.Domain.ModelUploadValidator>();
        services.AddSingleton<UploadValidation.Domain.IModelMetadataValidator, UploadValidation.Domain.ModelMetadataValidator>();

        services.AddScoped<Upload.IAnonymousUploadAuthorProvider, Upload.AnonymousUploadAuthorProvider>();
        services.AddScoped<CreateModel.Http.RequireModelUploadAuthorizationFilter>();
        services.AddScoped<Files.Http.RequireModelDownloadAuthorizationFilter>();
        services.AddScoped<Http.RequireModelVersioningEnabledFilter>();
        services.AddScoped<CreateModel.Domain.CreateModelService>();
        services.AddTransient<
            CreateModel.Repository.ICreateModelRepository,
            CreateModel.Repository.CreateModelRepository>();

        services.AddTransient<
            DeleteAllModels.Domain.IDeleteAllModelsService,
            DeleteAllModels.Domain.DeleteAllModelsService>();
        services.AddTransient<
            DeleteAllModels.Repository.IDeleteAllModelsRepository,
            DeleteAllModels.Repository.DeleteAllModelsRepository>();
        services.AddTransient<
            DeleteAllModels.Repository.IDeleteAllModelsUserRepository,
            DeleteAllModels.Repository.DeleteAllModelsUserRepository>();

        services.AddTransient<
            CreateModelVersion.Domain.ICreateModelVersionService,
            CreateModelVersion.Domain.CreateModelVersionService>();
        services.AddTransient<
            CreateModelVersion.Repository.ICreateModelVersionRepository,
            CreateModelVersion.Repository.CreateModelVersionRepository>();

        services.AddTransient<
            UpdateModel.Domain.IUpdateModelService,
            UpdateModel.Domain.UpdateModelService>();
        services.AddTransient<
            UpdateModel.Repository.IUpdateModelRepository,
            UpdateModel.Repository.UpdateModelRepository>();

        services.AddTransient<
            AddTagToModel.Domain.IAddTagToModelService,
            AddTagToModel.Domain.AddTagToModelService>();
        services.AddTransient<
            AddTagToModel.Repository.IAddTagToModelRepository,
            AddTagToModel.Repository.AddTagToModelRepository>();

        services.AddTransient<
            RemoveTagFromModel.Domain.IRemoveTagFromModelService,
            RemoveTagFromModel.Domain.RemoveTagFromModelService>();
        services.AddTransient<
            RemoveTagFromModel.Repository.IRemoveTagFromModelRepository,
            RemoveTagFromModel.Repository.RemoveTagFromModelRepository>();

        services.AddTransient<
            AddCategoryToModel.Domain.IAddCategoryToModelService,
            AddCategoryToModel.Domain.AddCategoryToModelService>();
        services.AddTransient<
            AddCategoryToModel.Repository.IAddCategoryToModelRepository,
            AddCategoryToModel.Repository.AddCategoryToModelRepository>();

        services.AddTransient<
            RemoveCategoryFromModel.Domain.IRemoveCategoryFromModelService,
            RemoveCategoryFromModel.Domain.RemoveCategoryFromModelService>();
        services.AddTransient<
            RemoveCategoryFromModel.Repository.IRemoveCategoryFromModelRepository,
            RemoveCategoryFromModel.Repository.RemoveCategoryFromModelRepository>();

        services.AddTransient<
            UpdateModelVersion.Domain.IUpdateModelVersionService,
            UpdateModelVersion.Domain.UpdateModelVersionService>();
        services.AddTransient<
            UpdateModelVersion.Repository.IUpdateModelVersionRepository,
            UpdateModelVersion.Repository.UpdateModelVersionRepository>();

        services.AddTransient<
            DeleteModel.Domain.IDeleteModelService,
            DeleteModel.Domain.DeleteModelService>();
        services.AddTransient<
            DeleteModel.Repository.IDeleteModelRepository,
            DeleteModel.Repository.DeleteModelRepository>();

        services.AddTransient<
            DeleteModelVersion.Domain.IDeleteModelVersionService,
            DeleteModelVersion.Domain.DeleteModelVersionService>();
        services.AddTransient<
            DeleteModelVersion.Repository.IDeleteModelVersionRepository,
            DeleteModelVersion.Repository.DeleteModelVersionRepository>();

        services.AddTransient<
            GetModelByUserId.Domain.IGetModelByUserIdService,
            GetModelByUserId.Domain.GetModelByUserIdService>();
        services.AddTransient<
            GetModelByUserId.Repository.IGetModelByUserIdRepository,
            GetModelByUserId.Repository.GetModelByUserIdRepository>();

        services.AddTransient<
            GetModelPreview.Repository.IModelPreviewRepository,
            GetModelPreview.Repository.ModelPreviewRepository>();
        services.AddOptions<GenerateModelPreview.Domain.ModelPreviewOptions>()
            .BindConfiguration(GenerateModelPreview.Domain.ModelPreviewOptions.SectionName);
        services.AddSingleton<
            GenerateModelPreview.Domain.IModelPreviewSignal,
            GenerateModelPreview.Domain.ModelPreviewSignal>();
        services.AddTransient<
            GenerateModelPreview.Repository.IModelPreviewQueueRepository,
            GenerateModelPreview.Repository.ModelPreviewQueueRepository>();
        services.AddScoped<
            GenerateModelPreview.Domain.IModelPreviewQueue,
            GenerateModelPreview.Domain.ModelPreviewQueue>();
        services.AddScoped<
            GenerateModelPreview.Domain.IModelPreviewProcessor,
            GenerateModelPreview.Domain.ModelPreviewProcessor>();
        services.AddScoped<
            GenerateModelPreview.Domain.IGenerateModelPreviewService,
            GenerateModelPreview.Domain.GenerateModelPreviewService>();
        services.AddSingleton<GenerateModelPreview.Services.ModelPreviewAssetLocator>();
        services.AddSingleton<GenerateModelPreview.Services.IModelPreviewBrowserResolver, GenerateModelPreview.Services.ModelPreviewBrowserResolver>();
        services.AddSingleton<GenerateModelPreview.Services.IModelPreviewRenderGate, GenerateModelPreview.Services.ModelPreviewRenderGate>();
        services.AddSingleton<GenerateModelPreview.Services.ModelPreviewPageRenderer>();
        services.AddTransient<
            GenerateModelPreview.Services.IModelPreviewGenerationService,
            GenerateModelPreview.Services.ModelPreviewGenerationService>();
        services.AddHostedService<GenerateModelPreview.Domain.ModelPreviewWorker>();

        services.AddOptions<ModelDownloadSettings>().BindConfiguration(ModelDownloadSettings.SectionName);
        services.AddSingleton<IModelDownloadZipBuildGate, ModelDownloadZipBuildGate>();
        services.AddSingleton<ModelDownloadZipWriter>();

        services.AddTransient<
            DownloadModel.Repository.IDownloadModelRepository,
            DownloadModel.Repository.DownloadModelRepository>();
        services.AddTransient<
            DownloadModel.Domain.IDownloadModelService,
            DownloadModel.Domain.DownloadModelService>();

        services.AddTransient<
            RecordModelView.Repository.IRecordModelViewRepository,
            RecordModelView.Repository.RecordModelViewRepository>();
        services.AddTransient<
            RecordModelView.Domain.IRecordModelViewService,
            RecordModelView.Domain.RecordModelViewService>();

        services.AddTransient<
            RecordModelDownload.Repository.IModelDownloadCounterRepository,
            RecordModelDownload.Repository.ModelDownloadCounterRepository>();
        services.AddTransient<
            RecordModelDownload.Domain.IModelDownloadCounter,
            RecordModelDownload.Domain.ModelDownloadCounter>();

        
        services.AddScoped<LikeModel.Domain.ILikeModelService, LikeModel.Domain.LikeModelService>();
        services.AddTransient<LikeModel.Repository.ILikeModelRepository, LikeModel.Repository.LikeModelRepository>();
        services.AddScoped<UnlikeModel.Domain.IUnlikeModelService, UnlikeModel.Domain.UnlikeModelService>();
        services.AddTransient<UnlikeModel.Repository.IUnlikeModelRepository, UnlikeModel.Repository.UnlikeModelRepository>();
        services.AddScoped<DislikeModel.Domain.IDislikeModelService, DislikeModel.Domain.DislikeModelService>();
        services.AddTransient<DislikeModel.Repository.IDislikeModelRepository, DislikeModel.Repository.DislikeModelRepository>();
        services.AddScoped<RemoveModelDislike.Domain.IRemoveModelDislikeService, RemoveModelDislike.Domain.RemoveModelDislikeService>();
        services.AddTransient<RemoveModelDislike.Repository.IRemoveModelDislikeRepository, RemoveModelDislike.Repository.RemoveModelDislikeRepository>();
        services.AddScoped<GenerateCustomThumbnail.Domain.IGenerateCustomThumbnailService, GenerateCustomThumbnail.Domain.GenerateCustomThumbnailService>();
        services.AddTransient<GenerateCustomThumbnail.Repository.IGenerateCustomThumbnailRepository, GenerateCustomThumbnail.Repository.GenerateCustomThumbnailRepository>();
        services.AddScoped<GetModelThumbnail.Domain.IThumbnailUrlResolver, GetModelThumbnail.Domain.ThumbnailUrlResolver>();
        services.AddScoped<GetModelThumbnail.Domain.IGetModelThumbnailService, GetModelThumbnail.Domain.GetModelThumbnailService>();
        services.AddTransient<GetModelThumbnail.Repository.IGetModelThumbnailRepository, GetModelThumbnail.Repository.GetModelThumbnailRepository>();

        return services;
    }
}
