using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.IO;
using System.Reflection;
using System.Windows;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Data;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Services;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.ViewModels;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM;

/// <summary>
/// MEDC HR Scheduled Evaluation System - Main Application Entry Point
/// </summary>
public partial class App : Application
{
    private static IServiceProvider? _serviceProvider;
    public static IServiceProvider ServiceProvider => _serviceProvider ?? throw new InvalidOperationException("Service provider not initialized");
    
    public static IConfiguration? Configuration { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Restore pre-Npgsql 10.0 behavior: map PostgreSQL 'date' to DateTime (not DateOnly)
        // and 'time' to TimeSpan (not TimeOnly). Required after upgrading from Npgsql 8.x to 10.x.
#pragma warning disable CS0618 // GlobalTypeMapper is obsolete but needed for Dapper (non-DataSource) usage
        NpgsqlConnection.GlobalTypeMapper.AddTypeInfoResolverFactory(new LegacyDateAndTimeResolverFactory());
#pragma warning restore CS0618
        
        // Build configuration - load from embedded resource (no external appsettings.json needed)
        var builder = new ConfigurationBuilder();
        
        // Load appsettings.json from embedded resource
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = "MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.appsettings.json";
        var resourceStream = assembly.GetManifestResourceStream(resourceName);
        if (resourceStream != null)
        {
            builder.AddJsonStream(resourceStream);
        }
        
        // Also check for external appsettings.json to allow overrides
        var exeDirectory = AppContext.BaseDirectory;
        var externalConfigPath = Path.Combine(exeDirectory, "appsettings.json");
        if (File.Exists(externalConfigPath))
        {
            builder.SetBasePath(exeDirectory)
                   .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
        }
        
        builder.AddUserSecrets<App>(optional: true); // Load user secrets (contains Supabase connection string)
        
        Configuration = builder.Build();
        
        // Configure services
        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection);
        _serviceProvider = serviceCollection.BuildServiceProvider();

        // Seed missing departments on startup (must complete before UI loads)
        try
        {
            var dbContext = _serviceProvider.GetRequiredService<IDatabaseContext>();
            using var conn = dbContext.CreateConnection();
            conn.Open();
            using var cmd = ((NpgsqlConnection)conn).CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Departments (DepartmentName)
                SELECT dept FROM (VALUES ('Operation Department')) AS v(dept)
                WHERE NOT EXISTS (
                    SELECT 1 FROM Departments WHERE DepartmentName = v.dept
                );";
            var rows = cmd.ExecuteNonQuery();
            System.Diagnostics.Debug.WriteLine($"Seeded {rows} new department(s).");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to seed departments: {ex.Message}");
        }

        // Refresh all scheduled toast notifications on startup
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var toastService = scope.ServiceProvider.GetRequiredService<IToastNotificationService>();
                var empService = scope.ServiceProvider.GetRequiredService<IEmployeeService>();
                await toastService.RefreshAllNotificationsAsync(empService);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to refresh notifications: {ex.Message}");
            }
        });
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Register Configuration
        services.AddSingleton(Configuration!);
        
        // Register Database Context
        services.AddSingleton<IDatabaseContext, DatabaseContext>();
        
        // Register Repositories
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        
        // Register Services
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddSingleton<IToastNotificationService, ToastNotificationService>();
        services.AddSingleton<IExcelService, ExcelService>();
        
        // Register ViewModels
        services.AddTransient<EvaluationTrackerViewModel>();
    }
}
