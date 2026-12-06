using HisaabKitaab.Reports.Interfaces;
using HisaabKitaab.Reports.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HisaabKitaab.Reports;

public static class ReportsServiceRegistration
{
    public static IServiceCollection AddHisaabKitaabReports(this IServiceCollection services)
    {
        services.AddSingleton<ICustomerReportService, CustomerReportService>();
        services.AddSingleton<IRoznamchaReportService, RoznamchaReportService>();
        services.AddSingleton<IHisaabRegisterReportService, HisaabRegisterReportService>();
        return services;
    }
}
