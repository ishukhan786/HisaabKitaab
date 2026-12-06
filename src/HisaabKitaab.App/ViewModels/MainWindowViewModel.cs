using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HisaabKitaab.App.Services;
using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Enums;
using HisaabKitaab.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace HisaabKitaab.App.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;
    private readonly ISettingsService _settingsService;
    private readonly IServiceProvider _serviceProvider;

    public LocalizationService Loc { get; }

    [ObservableProperty]
    private NavigationPage _activePage = NavigationPage.Dashboard;

    [ObservableProperty]
    private ViewModelBase _currentViewModel;

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private bool _isNavOpen = true;

    [ObservableProperty]
    private string _businessName = "حساب کتاب";

    [ObservableProperty]
    private string _todayFormatted = string.Empty;

    public IReadOnlyList<string> CurrencyOptions { get; } = ["PKR", "افغانی", "درہم", "ڈالر"];

    [ObservableProperty]
    private string _newPartyName = string.Empty;

    [ObservableProperty]
    private string _newPartyCurrency = "PKR";

    public MainWindowViewModel(
        INavigationService navigationService,
        ILocalizationService localizationService,
        IThemeService themeService,
        ISettingsService settingsService,
        IServiceProvider serviceProvider)
    {
        _navigationService = navigationService;
        Loc = (LocalizationService)localizationService;
        _themeService = themeService;
        _settingsService = settingsService;
        _serviceProvider = serviceProvider;

        _currentViewModel = CreatePageViewModel(NavigationPage.Dashboard);

        _navigationService.PageChanged += (_, page) =>
        {
            ActivePage = page;
            CurrentViewModel = CreatePageViewModel(page);
        };

        Loc.FormattingChanged += (_, _) =>
        {
            TodayFormatted = Loc.FormatDate(DateTime.Today);
            CurrentViewModel = CreatePageViewModel(ActivePage);
        };
    }

    public async Task InitializeAsync()
    {
        var settings = await _settingsService.GetSettingsAsync();
        BusinessName = settings.BusinessName;
        Loc.UseUrduNumerals = settings.UseUrduNumerals;

        var font = string.Equals(settings.FontPreference, "Naskh", StringComparison.OrdinalIgnoreCase)
            ? AppFont.Naskh
            : AppFont.Nastaliq;
        Loc.SetFont(font);
        TodayFormatted = Loc.FormatDate(DateTime.Today);

        var theme = string.Equals(settings.ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase)
            ? AppTheme.Dark
            : AppTheme.Light;
        IsDarkTheme = theme == AppTheme.Dark;
        _themeService.ApplyTheme(theme);
    }

    [RelayCommand]
    private void Navigate(NavigationPage page)
    {
        _navigationService.NavigateTo(page);
    }

    [RelayCommand]
    private void ToggleNav()
    {
        IsNavOpen = !IsNavOpen;
    }

    [RelayCommand]
    private async Task AddPartyAsync()
    {
        var toast = _serviceProvider.GetRequiredService<IToastService>();
        if (string.IsNullOrWhiteSpace(NewPartyName))
        {
            toast.ShowWarning(Loc.GetString("MsgPartyNameRequired"));
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IHisaabRegisterRepository>();
        var party = new HisaabParty
        {
            Name = NewPartyName.Trim(),
            Currency = string.IsNullOrWhiteSpace(NewPartyCurrency) ? "PKR" : NewPartyCurrency.Trim()
        };

        await repo.AddPartyAsync(party);
        NewPartyName = string.Empty;

        if (CurrentViewModel is HisaabRegisterViewModel regVm)
        {
            await regVm.RefreshPartiesAndSelectAsync(party.Id);
        }

        toast.ShowSuccess(Loc.GetString("MsgPartyCreated"));
    }

    [RelayCommand]
    private async Task ToggleThemeAsync()
    {
        var next = _themeService.CurrentTheme == AppTheme.Light ? AppTheme.Dark : AppTheme.Light;
        IsDarkTheme = next == AppTheme.Dark;
        _themeService.ApplyTheme(next);

        var settings = await _settingsService.GetSettingsAsync();
        settings.ThemeMode = next == AppTheme.Dark ? "Dark" : "Light";
        await _settingsService.SaveSettingsAsync(settings);
    }

    private ViewModelBase CreatePageViewModel(NavigationPage page)
    {
        return page switch
        {
            NavigationPage.Dashboard => _serviceProvider.GetRequiredService<DashboardViewModel>(),
            NavigationPage.HisaabRegister => _serviceProvider.GetRequiredService<HisaabRegisterViewModel>(),
            NavigationPage.Parties => _serviceProvider.GetRequiredService<PartiesViewModel>(),
            NavigationPage.Roznamcha => _serviceProvider.GetRequiredService<RoznamchaViewModel>(),
            NavigationPage.CustomersKhata => _serviceProvider.GetRequiredService<CustomersKhataViewModel>(),
            NavigationPage.Reports => _serviceProvider.GetRequiredService<ReportsHubViewModel>(),
            NavigationPage.Settings => _serviceProvider.GetRequiredService<SettingsViewModel>(),
            _ => _serviceProvider.GetRequiredService<DashboardViewModel>()
        };
    }
}
