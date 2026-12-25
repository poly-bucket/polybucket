using Microsoft.Extensions.FileProviders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Settings;
using PolyBucket.Database.Settings;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Seeders;
using PolyBucket.Database.Entities.Themes;
using PolyBucket.Database.Infrastructure;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Features.Mcp.Middleware;
using PolyBucket.Api.Features.Mcp.RateLimiting;

namespace PolyBucket.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    public static async Task<WebApplication> ConfigurePolyBucketApplicationAsync(this WebApplication app)
    {
        ServiceCollectionExtensions.ValidateJwtConfiguration(app.Configuration, app.Environment);
        await InitializeDatabaseAsync(app);
        ConfigureMiddleware(app);

        return app;
    }

    private static async Task InitializeDatabaseAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        if (services.GetRequiredService<IOptions<DatabaseSettings>>().Value.SkipHostDatabaseInitialization)
        {
            app.Logger.LogInformation(
                "Skipping host database initialization (Database:SkipHostDatabaseInitialization). The test pipeline owns ensure, migrate, and seed.");
            return;
        }

        var cancellationToken = app.Lifetime.ApplicationStopping;
        
        try
        {
            var db = services.GetRequiredService<PolyBucketDbContext>();
            if (!app.Environment.IsEnvironment("Test"))
            {
                var ensurer = new PostgresAppDatabaseEnsurer(
                    services.GetRequiredService<IOptions<DatabaseSettings>>());
                await ensurer.EnsureAppDatabaseExistsOrValidateForMigrationAsync(app.Logger, cancellationToken);
                await db.Database.MigrateAsync(cancellationToken);
                app.Logger.LogInformation("Database migrations applied successfully");
            }
            
            // Initialize default permissions and roles first
            var permissionService = services.GetRequiredService<IPermissionService>();
            await permissionService.InitializeDefaultPermissionsAsync();
            await permissionService.InitializeDefaultRolesAsync();
            
            var adminSeeder = services.GetRequiredService<AdminSeeder>();
            await adminSeeder.SeedAsync();
            
            // Seed categories
            var categorySeeder = services.GetRequiredService<CategorySeeder>();
            await categorySeeder.SeedAsync();
            
            // Seed themes
            await ThemeSeeder.SeedThemesAsync(db);
            
            // Seed file type settings
            var fileTypeSettingsSeeder = services.GetRequiredService<FileTypeSettingsSeeder>();
            await fileTypeSettingsSeeder.SeedAsync();
            
            // Seed model settings
            var modelSettingsSeeder = services.GetRequiredService<ModelSettingsSeeder>();
            await modelSettingsSeeder.SeedAsync();

            var anonymousUploadAuthorSeeder = services.GetRequiredService<AnonymousUploadAuthorSeeder>();
            await anonymousUploadAuthorSeeder.SeedAsync();
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "An error occurred while applying migrations or seeding data. Startup is aborted.");
            throw;
        }
    }

    private static void ConfigureMiddleware(WebApplication app)
    {
        if (app.Configuration.GetValue("ForwardedHeaders:Enabled", true))
        {
            app.UseForwardedHeaders();
        }

        app.UseGlobalExceptionHandler();
        
        app.UseRequestLogging();
        
        app.UseSecurityHeaders();
        
        if (app.Environment.IsDevelopment())
        {
            app.UseOpenApi();
            app.UseSwaggerUi();
        }
        else if (!app.Configuration.GetValue<bool>("Database:SkipHostDatabaseInitialization"))
        {
            app.UseHttpsRedirection();
        }

        var filesPath = Path.Combine(Directory.GetCurrentDirectory(), "files");
        if (!Directory.Exists(filesPath))
        {
            Directory.CreateDirectory(filesPath);
        }
        
        app.UseStaticFiles();

        app.UseRouting();

        app.UseCors();

        app.UseRateLimiter();

        app.UseAuthentication();
        app.UseMiddleware<McpAvailabilityMiddleware>();
        app.UseMiddleware<McpHostValidationMiddleware>();
        app.UseMiddleware<McpApiKeyRateLimitMiddleware>();
        app.UsePrivateSiteAccess();
        app.UsePrivateSiteFilesAccess();
        app.UseAuthorization();
        app.UseImpersonationGuard();

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(filesPath),
            RequestPath = "/files"
        });
        
        app.MapHealthChecks("/health");
        
        app.MapControllers();
        app.MapPolyBucketMcp();
    }
} 