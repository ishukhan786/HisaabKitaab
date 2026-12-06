using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HisaabKitaab.App.Services;
using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Enums;
using HisaabKitaab.Core.Interfaces;

namespace HisaabKitaab.App.ViewModels;

public partial class DashboardViewModel : ViewModelBase
{
    private readonly IRoznamchaRepository _roznamchaRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IHisaabRegisterRepository _registerRepo;
    private readonly INavigationService _navigationService;
    private readonly IBackupService _backupService;
    private readonly IToastService _toast;
    private IReadOnlyList<HisaabParty> _allParties = Array.Empty<HisaabParty>();

    public LocalizationService Loc { get; }

    [ObservableProperty]
    private decimal _todayCashBalance;

    [ObservableProperty]
    private int _totalCustomers;

    [ObservableProperty]
    private int _todayEntriesCount;

    [ObservableProperty]
    private string _partySummaryPeriod = "All";

    [ObservableProperty]
    private DateTime? _selectedSummaryDate;

    [ObservableProperty]
    private ObservableCollection<PartySummaryItem> _partySummaries = new();

    [ObservableProperty]
    private int _partyTotalEntries;

    [ObservableProperty]
    private decimal _partyTotalBaqaya;

    [ObservableProperty]
    private decimal _partyTotalDirham;

    [ObservableProperty]
    private decimal _partyTotalPkr;

    public DashboardViewModel(
        IRoznamchaRepository roznamchaRepo,
        ICustomerRepository customerRepo,
        IHisaabRegisterRepository registerRepo,
        INavigationService navigationService,
        IBackupService backupService,
        ILocalizationService localizationService,
        IToastService toast)
    {
        _roznamchaRepo = roznamchaRepo;
        _customerRepo = customerRepo;
        _registerRepo = registerRepo;
        _navigationService = navigationService;
        _backupService = backupService;
        Loc = (LocalizationService)localizationService;
        _toast = toast;
    }

    public async Task LoadAsync()
    {
        var today = DateTime.Today;
        var opening = await _roznamchaRepo.GetOpeningBalanceAsync(today);
        var todayRoz = await _roznamchaRepo.GetByDateAsync(today);
        TodayCashBalance = todayRoz.Count > 0 ? todayRoz[^1].Baqaya : opening;

        TotalCustomers = await _customerRepo.GetCountAsync();

        var todayRegCount = await _registerRepo.GetEntryCountByDateAsync(today);
        TodayEntriesCount = todayRoz.Count + todayRegCount;

        _allParties = await _registerRepo.GetPartiesAsync();
        await RecalculatePartySummaryAsync();
    }

    [RelayCommand]
    private async Task SetPartySummaryPeriodAsync(string period)
    {
        if (period != "CustomDate")
        {
            SelectedSummaryDate = null;
        }
        PartySummaryPeriod = period;
        await RecalculatePartySummaryAsync();
    }

    partial void OnSelectedSummaryDateChanged(DateTime? value)
    {
        if (value.HasValue)
        {
            PartySummaryPeriod = "CustomDate";
            _ = RecalculatePartySummaryAsync();
        }
    }

    private async Task RecalculatePartySummaryAsync()
    {
        var today = DateTime.Today;
        (DateTime? from, DateTime? to) = PartySummaryPeriod switch
        {
            "Today" => (today, today),
            "7Days" => (today.AddDays(-6), today),
            "Monthly" => (new DateTime(today.Year, today.Month, 1), new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month))),
            "CustomDate" when SelectedSummaryDate.HasValue => (SelectedSummaryDate.Value.Date, SelectedSummaryDate.Value.Date),
            _ => ((DateTime?)null, (DateTime?)null)
        };

        var statsList = await _registerRepo.GetPartySummaryStatsAsync(from, to);
        var grouped = statsList.ToDictionary(s => s.PartyId);

        var items = _allParties.Select(p =>
        {
            grouped.TryGetValue(p.Id, out var stats);
            return new PartySummaryItem(
                p.Id,
                p.Name,
                p.Currency,
                p.StartingSerialNo,
                stats?.TotalEntries ?? 0,
                stats?.TotalBaqaya ?? 0m,
                stats?.TotalDirham ?? 0m,
                stats?.TotalPkr ?? 0m);
        }).ToList();

        PartySummaries = new ObservableCollection<PartySummaryItem>(items);
        PartyTotalEntries = items.Sum(i => i.TotalEntries);
        PartyTotalBaqaya = items.Sum(i => i.TotalBaqaya);
        PartyTotalDirham = items.Sum(i => i.TotalDirham);
        PartyTotalPkr = items.Sum(i => i.TotalPkr);
    }

    [RelayCommand]
    private void GoToHisaabRegister() => _navigationService.NavigateTo(NavigationPage.HisaabRegister);

    [RelayCommand]
    private void GoToParties() => _navigationService.NavigateTo(NavigationPage.Parties);

    [RelayCommand]
    private void GoToRoznamcha() => _navigationService.NavigateTo(NavigationPage.Roznamcha);

    [RelayCommand]
    private void GoToCustomersKhata() => _navigationService.NavigateTo(NavigationPage.CustomersKhata);

    [RelayCommand]
    private async Task BackupNowAsync()
    {
        await _backupService.RunDailyExitBackupAsync();
        _toast.ShowSuccess(Loc.GetString("MsgBackupSuccess"));
    }
}
