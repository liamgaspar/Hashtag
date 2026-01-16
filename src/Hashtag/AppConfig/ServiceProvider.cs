using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hashtag.AppConfig;

/// <summary>
/// Static service provider for accessing DI services throughout the application.
/// This provides a bridge between the DI container and Windows Forms components.
/// </summary>
public static class ServiceLocator
{
    private static IServiceProvider? _serviceProvider;
    private static IConfiguration? _configuration;

    /// <summary>
    /// Gets the service provider instance.
    /// </summary>
    public static IServiceProvider Services => _serviceProvider
        ?? throw new InvalidOperationException("ServiceProvider has not been initialized. Call Initialize() first.");

    /// <summary>
    /// Gets the configuration instance.
    /// </summary>
    public static IConfiguration Configuration => _configuration
        ?? throw new InvalidOperationException("Configuration has not been initialized. Call Initialize() first.");

    /// <summary>
    /// Initializes the service provider with the application's DI container.
    /// </summary>
    public static void Initialize(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Gets a required service of type T from the DI container.
    /// </summary>
    public static T GetRequiredService<T>() where T : notnull
    {
        return Services.GetRequiredService<T>();
    }

    /// <summary>
    /// Gets an optional service of type T from the DI container.
    /// </summary>
    public static T? GetService<T>() where T : class
    {
        return Services.GetService<T>();
    }
}
