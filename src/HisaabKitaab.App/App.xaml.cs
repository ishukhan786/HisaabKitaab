using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using HisaabKitaab.App.Behaviors;
using HisaabKitaab.App.Services;
using HisaabKitaab.App.ViewModels;
using HisaabKitaab.App.Views;
using HisaabKitaab.Core.Interfaces;
using HisaabKitaab.Data;
using HisaabKitaab.Reports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace HisaabKitaab.App;

public partial class App : Application
{
    private IHost? _host;
    public IServiceProvider? Services => _host?.Services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        var appCulture = (CultureInfo)CultureInfo.GetCultureInfo("ur-PK").Clone();
        appCulture.DateTimeFormat.ShortDatePattern = "dd-MM-yyyy";
        appCulture.DateTimeFormat.LongDatePattern = "dd-MM-yyyy";
        appCulture.DateTimeFormat.DateSeparator = "-";
        CultureInfo.DefaultThreadCurrentCulture = appCulture;
        CultureInfo.DefaultThreadCurrentUICulture = appCulture;
        Thread.CurrentThread.CurrentCulture = appCulture;
        Thread.CurrentThread.CurrentUICulture = appCulture;

        base.OnStartup(e);

        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("ur-PK")));

        WesternDigitsBehavior.RegisterGlobalHandler();

        var logDir = Path.Combine(DatabaseInitializer.GetDatabaseDirectory(), "Logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logDir, "hisaabkitaab-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30)
            .CreateLogger();

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        try
        {
            _host = Host.CreateDefaultBuilder()
                .UseSerilog()
                .ConfigureServices((_, services) =>
                {
                    services.AddHisaabKitaabData();
                    services.AddHisaabKitaabReports();

                    services.AddSingleton<ILocalizationService, LocalizationService>();
                    services.AddSingleton<IThemeService, ThemeService>();
                    services.AddSingleton<INavigationService, NavigationService>();
                    services.AddSingleton<IToastService, ToastService>();
                    services.AddSingleton<IPdfLauncherService, PdfLauncherService>();
                    services.AddTransient<IExcelExportService, ExcelExportService>();

                    services.AddSingleton<DashboardViewModel>();
                    services.AddSingleton<CustomersKhataViewModel>();
                    services.AddSingleton<RoznamchaViewModel>();
                    services.AddSingleton<HisaabRegisterViewModel>();
                    services.AddTransient<PartiesViewModel>();
                    services.AddTransient<ReportsHubViewModel>();
                    services.AddTransient<SettingsViewModel>();
                    services.AddSingleton<MainWindowViewModel>();
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            await _host.StartAsync();
            await DatabaseInitializer.InitializeAsync(_host.Services);

            var mainVm = _host.Services.GetRequiredService<MainWindowViewModel>();
            await mainVm.InitializeAsync();

            var settingsSvc = _host.Services.GetRequiredService<ISettingsService>();
            var appSettings = await settingsSvc.GetSettingsAsync();
            if (appSettings.IsPasswordEnabled || string.IsNullOrEmpty(appSettings.PasswordHash))
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var loc = _host.Services.GetRequiredService<ILocalizationService>();
                var loginWindow = new LoginWindow(appSettings, settingsSvc, loc);
                if (loginWindow.ShowDialog() != true)
                {
                    Shutdown(0);
                    return;
                }
                ShutdownMode = ShutdownMode.OnMainWindowClose;
            }

            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application failed during startup");
            var loc = _host?.Services.GetService<ILocalizationService>();
            var title = loc?.GetString("AppTitle") ?? "حساب کتاب";
            var prefix = loc?.GetString("MsgStartupError") ?? "ایپ شروع کرنے میں خرابی:";
            MessageBox.Show(
                $"{prefix} {ex.Message}",
                title,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            try
            {
                await DatabaseInitializer.OptimizeAsync(_host.Services);

                using var scope = _host.Services.CreateScope();
                var backupService = scope.ServiceProvider.GetRequiredService<IBackupService>();
                await backupService.RunDailyExitBackupAsync();

                var googleDriveService = scope.ServiceProvider.GetRequiredService<IGoogleDriveBackupService>();
                await googleDriveService.TryAutoBackupOnExitAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Daily exit backup failed");
            }

            await _host.StopAsync();
            _host.Dispose();
        }

        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unhandled UI exception");
        e.Handled = true;

        var loc = _host?.Services.GetService<ILocalizationService>();
        var toast = _host?.Services.GetService<IToastService>();
        var msg = loc?.GetString("MsgUnexpectedError") ?? "ایک غیر متوقع خرابی پیش آگئی۔";
        var title = loc?.GetString("AppTitle") ?? "حساب کتاب";

        if (toast is not null)
        {
            toast.ShowError(msg);
        }
        else
        {
            MessageBox.Show(msg, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            Log.Fatal(ex, "Unhandled domain exception");
        }
    }
}
