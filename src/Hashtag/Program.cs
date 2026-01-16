using System;
using System.Windows.Forms;
using Hashtag.AppConfig;
using Hashtag.UI.Forms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hashtag;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Build configuration
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .Build();

        // Build DI container
        var services = new ServiceCollection();
        services.AddHashtagServices(configuration);
        var serviceProvider = services.BuildServiceProvider();

        // Initialize the service locator for Windows Forms components
        ServiceLocator.Initialize(serviceProvider, configuration);

        // Ensure cleanup on exit
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            if (serviceProvider is IDisposable disposable)
            {
                disposable.Dispose();
            }
        };

        ApplicationConfiguration.Initialize();
        Application.Run(new LibraryForm());
    }
}
