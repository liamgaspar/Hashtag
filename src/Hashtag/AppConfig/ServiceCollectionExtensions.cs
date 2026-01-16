using Hashtag.Data;
using Hashtag.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Hashtag.AppConfig;

/// <summary>
/// Extension methods for configuring dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds all Hashtag application services to the service collection.
    /// </summary>
    public static IServiceCollection AddHashtagServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure Serilog
        var logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .WriteTo.File(
                Path.Combine(AppContext.BaseDirectory, "logs", "hashtag-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();

        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog(logger, dispose: true);
        });

        // Bind configuration
        services.Configure<AppSettings>(configuration.GetSection("AppSettings"));

        // Register data layer
        services.AddSingleton<LiteDbContext>();

        // Register services
        services.AddSingleton<IPathService, PathService>();
        services.AddSingleton<INotebookRepository, NotebookRepository>();
        services.AddSingleton<IPageRepository, PageRepository>();
        services.AddSingleton<IThumbnailService, ThumbnailService>();
        services.AddSingleton<IAssetService, AssetService>();
        services.AddSingleton<ISnapshotService, SnapshotService>();
        services.AddSingleton<IZipService, ZipService>();

        return services;
    }
}
