using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParkEase.App.ViewModels;
using ParkEase.App.Views;
using ParkEase.Core.Interfaces;
using ParkEase.Data;
using ParkEase.Services;

namespace ParkEase.App;

public partial class App : Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        ServiceProvider = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainViewModel = ServiceProvider.GetRequiredService<MainViewModel>();
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainViewModel
            };

            // Background database initialization
            Task.Run(async () =>
            {
                try
                {
                    using var scope = ServiceProvider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<ParkEaseDbContext>();
                    await DbInitializer.SeedAsync(context);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"DB Init info: {ex.Message}");
                }
            });
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        string appSettingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        string workspaceSettingsPath = Path.Combine(Directory.GetCurrentDirectory(), "src", "ParkEase.App", "appsettings.json");
        var configurationBuilder = new ConfigurationBuilder();

        if (File.Exists(appSettingsPath))
        {
            configurationBuilder.SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true);
        }
        else if (File.Exists(workspaceSettingsPath))
        {
            configurationBuilder.SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile(Path.Combine("src", "ParkEase.App", "appsettings.json"), optional: true);
        }

        var configuration = configurationBuilder.AddEnvironmentVariables().Build();
        string connectionString = Environment.GetEnvironmentVariable("STUDIOFLOW_DB_CONNECTION")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? "server=localhost;database=studioflow_db;user=root;password=";

        services.AddDbContext<ParkEaseDbContext>(options =>
        {
            try
            {
                var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));
                options.UseMySql(connectionString, serverVersion);
            }
            catch
            {
                options.UseInMemoryDatabase("ParkEase_Fallback_Db");
            }
        });

        // Services
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IStudioRoomAllocationService, StudioRoomAllocationService>();
        services.AddScoped<IStudioSessionService, StudioSessionService>();
        services.AddScoped<IReportingService, ReportingService>();

        // ViewModels
        services.AddSingleton<MainViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<LiveOperationsViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<TransactionsViewModel>();
        services.AddTransient<CreatorHistoryViewModel>();
        services.AddTransient<AdminManagementViewModel>();
        services.AddTransient<AnalyticsViewModel>();

        // Factories for ViewModels resolved from ServiceProvider
        services.AddSingleton<Func<LoginViewModel>>(sp => sp.GetRequiredService<LoginViewModel>);
        services.AddSingleton<Func<LiveOperationsViewModel>>(sp => sp.GetRequiredService<LiveOperationsViewModel>);
        services.AddSingleton<Func<DashboardViewModel>>(sp => sp.GetRequiredService<DashboardViewModel>);
        services.AddSingleton<Func<TransactionsViewModel>>(sp => sp.GetRequiredService<TransactionsViewModel>);
        services.AddSingleton<Func<CreatorHistoryViewModel>>(sp => sp.GetRequiredService<CreatorHistoryViewModel>);
        services.AddSingleton<Func<AdminManagementViewModel>>(sp => sp.GetRequiredService<AdminManagementViewModel>);
        services.AddSingleton<Func<AnalyticsViewModel>>(sp => sp.GetRequiredService<AnalyticsViewModel>);
    }
}
