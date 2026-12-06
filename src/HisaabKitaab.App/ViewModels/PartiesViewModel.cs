using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HisaabKitaab.App.Services;
using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Enums;
using HisaabKitaab.Core.Interfaces;
using HisaabKitaab.Reports.Interfaces;
using HisaabKitaab.Reports.Models;

namespace HisaabKitaab.App.ViewModels;

public sealed record PartySummaryItem(
    int Id,
    string Name,
    string Currency,
    int StartingSerialNo,
    int TotalEntries,
    decimal TotalBaqaya,
    decimal TotalDirham,
    decimal TotalPkr);

public partial class PartiesViewModel : ViewModelBase
{
    private readonly IHisaabRegisterRepository _registerRepo;
    private readonly ISettingsService _settingsService;
    private readonly IHisaabRegisterReportService _reportService;
    private readonly IPdfLauncherService _pdfLauncher;
    private readonly INavigationService _navigationService;
    private readonly IToastService _toast;
    private IReadOnlyList<HisaabParty> _allParties = Array.Empty<HisaabParty>();
    private IReadOnlyList<HisaabRegisterEntry> _allEntries = Array.Empty<HisaabRegisterEntry>();

    public LocalizationService Loc { get; }

    public IReadOnlyList<string> CurrencyOptions { get; } = ["PKR", "افغانی", "درہم", "ڈالر"];

    [ObservableProperty]
    private ObservableCollection<PartySummaryItem> _parties = new();

    [ObservableProperty]
    private string _selectedPeriod = "All";

    [ObservableProperty]
    private DateTime? _selectedSummaryDate;

    [ObservableProperty]
    private int _grandTotalEntries;

    [ObservableProperty]
    private decimal _grandTotalBaqaya;

    [ObservableProperty]
    private decimal _grandTotalDirham;

    [ObservableProperty]
    private decimal _grandTotalPkr;

    [ObservableProperty]
    private string _newPartyName = string.Empty;

    [ObservableProperty]
    private string _newPartyCurrency = "PKR";

    [ObservableProperty]
    private int _newPartyStartingSerial = 1;

    public PartiesViewModel(
        IHisaabRegisterRepository registerRepo,
        ISettingsService settingsService,
        IHisaabRegisterReportService reportService,
        IPdfLauncherService pdfLauncher,
        INavigationService navigationService,
        ILocalizationService localizationService,
        IToastService toast)
    {
        _registerRepo = registerRepo;
        _settingsService = settingsService;
        _reportService = reportService;
        _pdfLauncher = pdfLauncher;
        _navigationService = navigationService;
        Loc = (LocalizationService)localizationService;
        _toast = toast;
    }

    public async Task LoadAsync()
    {
        _allParties = await _registerRepo.GetPartiesAsync();
        _allEntries = await _registerRepo.SearchAsync(null);
        RecalculateSummary();
    }

    [RelayCommand]
    private void SetPeriod(string period)
    {
        if (period != "CustomDate")
        {
            SelectedSummaryDate = null;
        }
        SelectedPeriod = period;
        RecalculateSummary();
    }

    partial void OnSelectedSummaryDateChanged(DateTime? value)
    {
        if (value.HasValue)
        {
            SelectedPeriod = "CustomDate";
            RecalculateSummary();
        }
    }

    private void RecalculateSummary()
    {
        var today = DateTime.Today;
        IEnumerable<HisaabRegisterEntry> filtered = SelectedPeriod switch
        {
            "Today" => _allEntries.Where(e => e.Date.Date == today),
            "7Days" => _allEntries.Where(e => e.Date.Date >= today.AddDays(-6) && e.Date.Date <= today),
            "Monthly" => _allEntries.Where(e => e.Date.Year == today.Year && e.Date.Month == today.Month),
            "CustomDate" when SelectedSummaryDate.HasValue => _allEntries.Where(e => e.Date.Date == SelectedSummaryDate.Value.Date),
            _ => _allEntries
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

        Parties = new ObservableCollection<PartySummaryItem>(items);
        GrandTotalEntries = items.Sum(i => i.TotalEntries);
        GrandTotalBaqaya = items.Sum(i => i.TotalBaqaya);
        GrandTotalDirham = items.Sum(i => i.TotalDirham);
        GrandTotalPkr = items.Sum(i => i.TotalPkr);
    }

    [RelayCommand]
    private async Task AddPartyAsync()
    {
        if (string.IsNullOrWhiteSpace(NewPartyName))
        {
            _toast.ShowWarning(Loc.GetString("MsgPartyNameRequired"));
            return;
        }

        var party = new HisaabParty
        {
            Name = NewPartyName.Trim(),
            Currency = string.IsNullOrWhiteSpace(NewPartyCurrency) ? "PKR" : NewPartyCurrency.Trim(),
            StartingSerialNo = Math.Max(1, NewPartyStartingSerial)
        };

        await _registerRepo.AddPartyAsync(party);
        NewPartyName = string.Empty;
        NewPartyStartingSerial = 1;

        await LoadAsync();
        _toast.ShowSuccess(Loc.GetString("MsgPartyCreated"));
    }

    [RelayCommand]
    private async Task EditPartyAsync(PartySummaryItem? party)
    {
        if (party is null) return;

        var dialog = new Views.EditPartyWindow(Loc, CurrencyOptions, party.Name, party.Currency, party.StartingSerialNo)
        {
            Owner = Application.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await _registerRepo.UpdatePartyAsync(new HisaabParty
            {
                Id = party.Id,
                Name = dialog.EditName.Trim(),
                Currency = dialog.EditCurrency,
                StartingSerialNo = Math.Max(1, dialog.EditStartingSerial)
            });

            await LoadAsync();
            _toast.ShowSuccess(Loc.GetString("MsgSettingsSaved"));
        }
    }

    [RelayCommand]
    private async Task DeletePartyAsync(PartySummaryItem? party)
    {
        if (party is null) return;

        var confirm = MessageBox.Show(
            Loc.GetString("MsgConfirmDeleteParty"),
            Loc.GetString("ConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        await _registerRepo.DeletePartyAsync(party.Id);
        await LoadAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntryDeleted"));
    }

    [RelayCommand]
    private void OpenInRegister()
    {
        _navigationService.NavigateTo(NavigationPage.HisaabRegister);
    }

    [RelayCommand]
    private async Task PrintSummaryAsync()
    {
        var s = await _settingsService.GetSettingsAsync();
        var options = new ReportOptions
        {
            BusinessName = s.BusinessName,
            LogoPath = s.LogoPath,
            IsUrdu = true,
            UseUrduNumerals = Loc.UseUrduNumerals,
            FontPreference = s.FontPreference,
            PrimaryCurrencyLabel = s.PrimaryCurrencyLabel,
            SecondaryCurrencyLabel = s.SecondaryCurrencyLabel,
            PrintFooterNote = s.PrintFooterNote
        };

        var periodLabel = SelectedPeriod switch
        {
            "Today" => $"{Loc.GetString("PeriodToday")} ({DateTime.Today:dd-MM-yyyy})",
            "7Days" => Loc.GetString("Period7Days"),
            "Monthly" => Loc.GetString("PeriodMonthly"),
            "CustomDate" when SelectedSummaryDate.HasValue => SelectedSummaryDate.Value.ToString("dd-MM-yyyy"),
            _ => Loc.GetString("PeriodAll")
        };

        var reportItems = Parties
            .Select(p => new PartySummaryReportItem(p.Name, p.Currency, p.TotalEntries, p.TotalBaqaya, p.TotalDirham, p.TotalPkr))
            .ToList();

        var preview = new Views.PrintPreviewWindow(
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GeneratePartiesSummaryPreviewImages(reportItems, periodLabel, options);
            },
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GeneratePartiesSummaryPdf(reportItems, periodLabel, options);
            },
            Loc,
            _pdfLauncher,
            _toast,
            $"PartiesSummary_{DateTime.Today:dd-MM-yyyy}",
            Loc.GetString("DashPartySummary"),
            defaultIsLandscape: false)
        {
            Owner = Application.Current.MainWindow
        };

        preview.ShowDialog();
    }
}
