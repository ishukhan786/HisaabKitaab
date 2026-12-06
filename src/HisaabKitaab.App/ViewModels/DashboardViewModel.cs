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
    private IReadOnlyList<HisaabRegisterEntry> _allRegisterEntries = Array.Empty<HisaabRegisterEntry>();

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

        var customers = await _customerRepo.GetAllAsync();
        TotalCustomers = customers.Count;

        var todayReg = await _registerRepo.SearchAsync(null, today, today);
        TodayEntriesCount = todayRoz.Count + todayReg.Count;

        _allParties = await _registerRepo.GetPartiesAsync();
        _allRegisterEntries = await _registerRepo.SearchAsync(null);
        RecalculatePartySummary();
    }

    [RelayCommand]
    private void SetPartySummaryPeriod(string period)
    {
        if (period != "CustomDate")
        {
            SelectedSummaryDate = null;
        }
        PartySummaryPeriod = period;
        RecalculatePartySummary();
    }

    partial void OnSelectedSummaryDateChanged(DateTime? value)
    {
        if (value.HasValue)
        {
            PartySummaryPeriod = "CustomDate";
            RecalculatePartySummary();
        }
    }

    private void RecalculatePartySummary()
    {
        var today = DateTime.Today;
        IEnumerable<HisaabRegisterEntry> filtered = PartySummaryPeriod switch
        {
            "Today" => _allRegisterEntries.Where(e => e.Date.Date == today),
            "7Days" => _allRegisterEntries.Where(e => e.Date.Date >= today.AddDays(-6) && e.Date.Date <= today),
            "Monthly" => _allRegisterEntries.Where(e => e.Date.Year == today.Year && e.Date.Month == today.Month),
            "CustomDate" when SelectedSummaryDate.HasValue => _allRegisterEntries.Where(e => e.Date.Date == SelectedSummaryDate.Value.Date),
            _ => _allRegisterEntries
        };

        var grouped = filtered
            .Where(e => e.PartyId.HasValue)
            .GroupBy(e => e.PartyId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (
                    Count: g.Count(),
                    Baqaya: g.Sum(x => x.Baqaya),
                    Dirham: g.Sum(x => x.Dirham),
                    Pkr: g.Sum(x => x.Pkr)));

        var items = _allParties.Select(p =>
        {
            grouped.TryGetValue(p.Id, out var stats);
            return new PartySummaryItem(
                p.Id,
                p.Name,
                p.Currency,
                p.StartingSerialNo,
                stats.Count,
                stats.Baqaya,
                stats.Dirham,
                stats.Pkr);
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
