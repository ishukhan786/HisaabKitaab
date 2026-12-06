using HisaabKitaab.Core.Interfaces;
using HisaabKitaab.Data.Repositories;
using HisaabKitaab.Data.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HisaabKitaab.Data;

public static class DataServiceRegistration
{
    public static IServiceCollection AddHisaabKitaabData(this IServiceCollection services)
    {
        var dbPath = DatabaseInitializer.GetDatabasePath();
        services.AddSingleton<SqlitePragmaConnectionInterceptor>();
        services.AddDbContextPool<AppDbContext>((sp, options) =>
            options.UseSqlite($"Data Source={dbPath}")
                   .AddInterceptors(sp.GetRequiredService<SqlitePragmaConnectionInterceptor>()),
            poolSize: 32);

        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IRoznamchaRepository, RoznamchaRepository>();
        services.AddScoped<IHisaabRegisterRepository, HisaabRegisterRepository>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IBackupService, BackupService>();
        services.AddScoped<IGoogleDriveBackupService, GoogleDriveBackupService>();

        return services;
    }
}
