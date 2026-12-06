using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HisaabKitaab.App.Services;
using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Helpers;
using HisaabKitaab.Core.Interfaces;
using HisaabKitaab.Reports.Interfaces;
using HisaabKitaab.Reports.Models;

namespace HisaabKitaab.App.ViewModels;

public partial class HisaabRegisterViewModel : ViewModelBase
{
    private readonly IHisaabRegisterRepository _registerRepo;
    private readonly ISettingsService _settingsService;
    private readonly IHisaabRegisterReportService _reportService;
    private readonly IPdfLauncherService _pdfLauncher;
    private readonly IToastService _toast;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public LocalizationService Loc { get; }

    private Func<Task>? _undoAction;

    public IReadOnlyList<string> CurrencyOptions { get; } = ["PKR", "افغانی", "درہم", "ڈالر"];

    [ObservableProperty]
    private ObservableCollection<HisaabParty> _parties = new();

    [ObservableProperty]
    private HisaabParty? _selectedParty;

    [ObservableProperty]
    private string _newPartyName = string.Empty;

    [ObservableProperty]
    private string _newPartyCurrency = "PKR";

    [ObservableProperty]
    private string _activeCurrencyLabel = "PKR";

    [ObservableProperty]
    private ObservableCollection<HisaabRegisterRowViewModel> _rows = new();

    [ObservableProperty]
    private HisaabRegisterRowViewModel? _selectedRow;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private DateTime? _filterFrom = DateTime.Today;

    [ObservableProperty]
    private DateTime? _filterTo = DateTime.Today;

    [ObservableProperty]
    private DateTime _rangeFrom = DateTime.Today.AddDays(-6);

    [ObservableProperty]
    private DateTime _rangeTo = DateTime.Today;

    [ObservableProperty]
    private decimal _exchangeRate = 75.00m;

    [ObservableProperty]
    private string _baqayaFormula = BaqayaFormulaEvaluator.DefaultFormula;

    [ObservableProperty]
    private decimal _totalBaqaya;

    [ObservableProperty]
    private decimal _totalDirham;

    [ObservableProperty]
    private decimal _totalPkr;

    // Janch Partal (Audit Check)
    [ObservableProperty] private decimal _perEntryCharge = 10m;
    [ObservableProperty] private int _auditEntryCount;
    [ObservableProperty] private decimal _auditTotalCharges;
    [ObservableProperty] private decimal _auditNetDirham;
    [ObservableProperty] private decimal _auditExpectedPkr;
    [ObservableProperty] private decimal _auditDifference;
    [ObservableProperty] private bool _hasAuditDifference;
    [ObservableProperty] private string _auditStatusText = "کوئی فرق نہیں ✓";

    [ObservableProperty]
    private bool _canUndo;

    // Inline Quick-Entry Fields
    [ObservableProperty] private DateTime _draftDate = DateTime.Today;
    [ObservableProperty] private string _draftSender = string.Empty;
    [ObservableProperty] private string _draftReceiver = string.Empty;
    [ObservableProperty] private string _draftAddress = string.Empty;
    [ObservableProperty] private ObservableCollection<string> _addressSuggestions = new();
    [ObservableProperty] private bool _isAddressSuggestionsOpen;
    private readonly List<string> _knownAddresses = new();
    private readonly HashSet<string> _knownAddressSet = new(StringComparer.OrdinalIgnoreCase);
    private bool _suppressAddressSuggest;
    private bool _hasLoadedAddresses;
    [ObservableProperty] private decimal _draftDirham;
    [ObservableProperty] private decimal _draftPkr;
    [ObservableProperty] private decimal _draftBaqaya;
    [ObservableProperty] private string _draftBaqayaNote = string.Empty;

    [ObservableProperty] private double _printFontSize = 11.0;

    [ObservableProperty] private int _partyStartingSerial = 1;

    [RelayCommand]
    private async Task UpdateStartingSerialAsync()
    {
        if (SelectedParty is null) return;
        var val = Math.Max(1, PartyStartingSerial);
        await _registerRepo.UpdatePartyStartingSerialAsync(SelectedParty.Id, val);
        SelectedParty.StartingSerialNo = val;
        await ReloadRowsAsync();
        _toast.ShowSuccess(Loc.GetString("MsgSettingsSaved"));
    }

    [RelayCommand]
    private async Task DecreasePrintFontAsync()
    {
        if (PrintFontSize > 6.0)
        {
            PrintFontSize = Math.Round(PrintFontSize - 0.5, 1);
            await SavePrintFontSizeAsync();
        }
    }

    [RelayCommand]
    private async Task IncreasePrintFontAsync()
    {
        if (PrintFontSize < 16.0)
        {
            PrintFontSize = Math.Round(PrintFontSize + 0.5, 1);
            await SavePrintFontSizeAsync();
        }
    }

    private async Task SavePrintFontSizeAsync()
    {
        var settings = await _settingsService.GetSettingsAsync();
        settings.PrintFontSize = PrintFontSize;
        await _settingsService.SaveSettingsAsync(settings);
    }

    partial void OnDraftDirhamChanged(decimal value) { }
    partial void OnDraftPkrChanged(decimal value) { }
    partial void OnDraftAddressChanged(string value)
    {
        if (_suppressAddressSuggest) return;
        UpdateAddressSuggestions(value);
    }

    private void UpdateAddressSuggestions(string? input)
    {
        var term = input?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(term) || _knownAddresses.Count == 0)
        {
            if (AddressSuggestions.Count > 0)
                AddressSuggestions.Clear();
            IsAddressSuggestionsOpen = false;
            return;
        }

        var normalizedTerm = UrduTextHelper.NormalizeForSearch(term);
        var startsWith = new List<string>();
        var contains = new List<string>();

        foreach (var addr in _knownAddresses)
        {
            if (string.Equals(addr, term, StringComparison.OrdinalIgnoreCase))
                continue;

            var normAddr = UrduTextHelper.NormalizeForSearch(addr);
            if (normAddr.StartsWith(normalizedTerm, StringComparison.Ordinal))
                startsWith.Add(addr);
            else if (normAddr.Contains(normalizedTerm, StringComparison.Ordinal))
                contains.Add(addr);
        }

        var matches = startsWith.Concat(contains).Take(8).ToList();
        AddressSuggestions = new ObservableCollection<string>(matches);
        IsAddressSuggestionsOpen = matches.Count > 0;
    }

    public void AcceptAddressSuggestion(string suggestion)
    {
        if (string.IsNullOrWhiteSpace(suggestion)) return;
        _suppressAddressSuggest = true;
        try
        {
            DraftAddress = suggestion;
            IsAddressSuggestionsOpen = false;
        }
        finally
        {
            _suppressAddressSuggest = false;
        }
    }

    public void CloseAddressSuggestions() => IsAddressSuggestionsOpen = false;

    private void RememberAddress(string? address)
    {
        var trimmed = address?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return;
        if (_knownAddressSet.Add(trimmed))
        {
            _knownAddresses.Add(trimmed);
            _knownAddresses.Sort(UrduTextHelper.UrduComparer);
        }
    }
    partial void OnExchangeRateChanged(decimal value) => RecalculateAudit();
    partial void OnPerEntryChargeChanged(decimal value) => RecalculateAudit();
    partial void OnTotalDirhamChanged(decimal value) => RecalculateAudit();
    partial void OnTotalPkrChanged(decimal value) => RecalculateAudit();

    private void RecalculateAudit()
    {
        var count = Rows.Count(r => r.Dirham > 0);
        var chargePerEntry = Math.Max(0m, PerEntryCharge);
        var charges = count * chargePerEntry;
        var netDirham = TotalDirham - charges;
        var expectedPkr = Math.Round(netDirham * ExchangeRate, 2);
        var diff = Math.Round(TotalPkr - expectedPkr, 2);

        AuditEntryCount = count;
        AuditTotalCharges = charges;
        AuditNetDirham = netDirham;
        AuditExpectedPkr = expectedPkr;
        AuditDifference = diff;
        HasAuditDifference = Math.Abs(diff) >= 0.01m;
        AuditStatusText = HasAuditDifference
            ? $"فرق: {diff:N2}"
            : "کوئی فرق نہیں ✓";
    }

    private bool _suppressPartyReload;

    partial void OnSelectedPartyChanged(HisaabParty? value)
    {
        ActiveCurrencyLabel = value?.Currency ?? Loc.GetString("ColPkr");
        PartyStartingSerial = value?.StartingSerialNo ?? 1;
        if (!_suppressPartyReload)
            _ = ReloadRowsAsync();
    }

    public bool SelectPartyByIndex(int zeroBasedIndex)
    {
        if (zeroBasedIndex < 0 || zeroBasedIndex >= Parties.Count)
            return false;

        var target = Parties[zeroBasedIndex];
        if (!ReferenceEquals(SelectedParty, target))
            SelectedParty = target;

        return true;
    }

    public HisaabRegisterViewModel(
        IHisaabRegisterRepository registerRepo,
        ISettingsService settingsService,
        IHisaabRegisterReportService reportService,
        IPdfLauncherService pdfLauncher,
        ILocalizationService localizationService,
        IToastService toast)
    {
        _registerRepo = registerRepo;
        _settingsService = settingsService;
        _reportService = reportService;
        _pdfLauncher = pdfLauncher;
        Loc = (LocalizationService)localizationService;
        _toast = toast;
    }

    private bool _hasInitializedDate;

    public async Task LoadAsync()
    {
        if (!_hasInitializedDate)
        {
            _hasInitializedDate = true;
            SyncSelectedDate(DateTime.Today);
        }

        var settings = await _settingsService.GetSettingsAsync();
        ExchangeRate = settings.DefaultExchangeRate;
        BaqayaFormula = settings.BaqayaFormula;
        PrintFontSize = settings.PrintFontSize is >= 6.0 and <= 16.0 ? settings.PrintFontSize : 11.0;

        _suppressPartyReload = true;
        try
        {
            await LoadPartiesAsync();
        }
        finally
        {
            _suppressPartyReload = false;
        }
        await ReloadRowsAsync();
        if (!_hasLoadedAddresses)
        {
            _hasLoadedAddresses = true;
            var savedAddresses = await _registerRepo.GetDistinctAddressesAsync();
            foreach (var addr in savedAddresses)
                RememberAddress(addr);
        }
    }

    public async Task RefreshPartiesAndSelectAsync(int partyId)
    {
        _suppressPartyReload = true;
        try
        {
            await LoadPartiesAsync();
            SelectedParty = Parties.FirstOrDefault(p => p.Id == partyId);
        }
        finally
        {
            _suppressPartyReload = false;
        }
        await ReloadRowsAsync();
    }

    private async Task LoadPartiesAsync()
    {
        var list = await _registerRepo.GetPartiesAsync();
        var prevId = SelectedParty?.Id;
        Parties = new ObservableCollection<HisaabParty>(list);

        if (prevId.HasValue)
            SelectedParty = Parties.FirstOrDefault(p => p.Id == prevId.Value);
        else if (SelectedParty is null && Parties.Count > 0)
            SelectedParty = Parties[0];

        ActiveCurrencyLabel = SelectedParty?.Currency ?? Loc.GetString("ColPkr");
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
            Currency = string.IsNullOrWhiteSpace(NewPartyCurrency) ? "PKR" : NewPartyCurrency.Trim()
        };

        await _registerRepo.AddPartyAsync(party);
        NewPartyName = string.Empty;

        await LoadPartiesAsync();
        SelectedParty = Parties.FirstOrDefault(p => p.Id == party.Id);
        _toast.ShowSuccess(Loc.GetString("MsgPartyCreated"));
    }

    [RelayCommand]
    private async Task DeletePartyAsync(HisaabParty? party)
    {
        party ??= SelectedParty;
        if (party is null) return;

        var confirm = MessageBox.Show(
            Loc.GetString("MsgConfirmDeleteParty"),
            Loc.GetString("ConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        await _registerRepo.DeletePartyAsync(party.Id);
        if (SelectedParty?.Id == party.Id)
            SelectedParty = null;

        await LoadPartiesAsync();
        await ReloadRowsAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntryDeleted"));
    }

    [RelayCommand]
    private async Task AddQuickEntryAsync()
    {
        if (string.IsNullOrWhiteSpace(DraftSender)
            && string.IsNullOrWhiteSpace(DraftReceiver)
            && DraftBaqaya == 0m
            && string.IsNullOrWhiteSpace(DraftBaqayaNote)
            && DraftDirham == 0m
            && DraftPkr == 0m)
        {
            return;
        }

        var nextSerial = await _registerRepo.GetNextSerialNoAsync(SelectedParty?.Id);

        var entity = new HisaabRegisterEntry
        {
            PartyId = SelectedParty?.Id,
            SerialNo = nextSerial,
            Date = DraftDate.Date,
            Sender = string.IsNullOrWhiteSpace(DraftSender) ? "-" : DraftSender.Trim(),
            Receiver = string.IsNullOrWhiteSpace(DraftReceiver) ? "-" : DraftReceiver.Trim(),
            Address = DraftAddress?.Trim() ?? string.Empty,
            Dirham = DraftDirham,
            Pkr = DraftPkr,
            Baqaya = DraftBaqaya,
            BaqayaNote = string.IsNullOrWhiteSpace(DraftBaqayaNote) ? null : DraftBaqayaNote.Trim()
        };

        await _registerRepo.AddAsync(entity);
        RememberAddress(entity.Address);

        DraftSender = string.Empty;
        DraftReceiver = string.Empty;
        _suppressAddressSuggest = true;
        DraftAddress = string.Empty;
        _suppressAddressSuggest = false;
        IsAddressSuggestionsOpen = false;
        DraftDirham = 0m;
        DraftPkr = 0m;
        DraftBaqaya = 0m;
        DraftBaqayaNote = string.Empty;

        SetUndo(async () =>
        {
            await _registerRepo.SoftDeleteAsync(entity.Id, "Undo Hisaab Register add");
            await ReloadRowsAsync();
        });

        await ReloadRowsAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntrySaved"));
    }

    private readonly HashSet<int?> _resequencedParties = new();
    private CancellationTokenSource? _searchDebounceCts;

    private async Task ReloadRowsAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            var partyId = SelectedParty?.Id;
            if (_resequencedParties.Add(partyId))
                await _registerRepo.ResequencePartySerialsAsync(partyId);

            var selectedDate = DraftDate.Date;
            var entries = await _registerRepo.SearchAsync(SearchQuery, selectedDate, selectedDate, partyId);

            var list = entries.Select(e => new HisaabRegisterRowViewModel
            {
                Id = e.Id,
                SerialNo = e.SerialNo,
                Date = e.Date,
                Sender = e.Sender,
                Receiver = e.Receiver,
                Address = e.Address,
                Dirham = e.Dirham,
                Pkr = e.Pkr,
                Baqaya = e.Baqaya,
                BaqayaNote = e.BaqayaNote,
                IsNewDraft = false
            }).ToList();

            TotalBaqaya = list.Sum(r => r.Baqaya);
            TotalDirham = list.Sum(r => r.Dirham);
            TotalPkr = list.Sum(r => r.Pkr);

            Rows = new ObservableCollection<HisaabRegisterRowViewModel>(list);
            RecalculateAudit();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private bool _isSyncingDate;

    private void SyncSelectedDate(DateTime date)
    {
        var d = date.Date;
        if (_isSyncingDate) return;
        _isSyncingDate = true;
        try
        {
            DraftDate = d;
        }
        finally
        {
            _isSyncingDate = false;
        }
    }

    partial void OnFilterFromChanged(DateTime? value)
    {
        // Legacy filter state is retained for compatibility; entry date is independent.
    }

    partial void OnDraftDateChanged(DateTime value)
    {
        if (_isSyncingDate) return;
        var normalized = value.Date;
        if (normalized != value)
            SyncSelectedDate(normalized);

        _ = ReloadRowsAsync();
    }

    partial void OnSearchQueryChanged(string value)
    {
        _searchDebounceCts?.Cancel();
        _searchDebounceCts?.Dispose();
        var cts = new CancellationTokenSource();
        _searchDebounceCts = cts;
        _ = DebouncedReloadAsync(cts.Token);
    }

    private async Task DebouncedReloadAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(180, token);
            if (!token.IsCancellationRequested)
                await ReloadRowsAsync();
        }
        catch (TaskCanceledException) { }
    }

    [RelayCommand]
    private async Task ApplyFilterAsync() => await ReloadRowsAsync();

    [RelayCommand]
    private async Task PreviousDayAsync()
    {
        var target = DraftDate.Date.AddDays(-1);
        SyncSelectedDate(target);
        await ReloadRowsAsync();
    }

    [RelayCommand]
    private async Task NextDayAsync()
    {
        var target = DraftDate.Date.AddDays(1);
        SyncSelectedDate(target);
        await ReloadRowsAsync();
    }

    [RelayCommand]
    private async Task GoToTodayAsync()
    {
        SyncSelectedDate(DateTime.Today);
        await ReloadRowsAsync();
    }

    [RelayCommand]
    private async Task ClearFilterAsync()
    {
        SearchQuery = string.Empty;
        DraftDate = DateTime.Today;
        await ReloadRowsAsync();
    }

    public async Task CommitRowAsync(HisaabRegisterRowViewModel row)
    {
        if (row.IsNewDraft)
        {
            if (string.IsNullOrWhiteSpace(row.Sender)
                && string.IsNullOrWhiteSpace(row.Receiver)
                && row.Baqaya == 0m
                && row.Dirham == 0m
                && row.Pkr == 0m)
            {
                return;
            }

            var entity = new HisaabRegisterEntry
            {
                PartyId = SelectedParty?.Id,
                SerialNo = row.SerialNo,
                Date = row.Date.Date,
                Sender = string.IsNullOrWhiteSpace(row.Sender) ? "-" : row.Sender.Trim(),
                Receiver = string.IsNullOrWhiteSpace(row.Receiver) ? "-" : row.Receiver.Trim(),
                Address = row.Address?.Trim() ?? string.Empty,
                Dirham = row.Dirham,
                Pkr = row.Pkr,
                Baqaya = row.Baqaya
            };

            await _registerRepo.AddAsync(entity);

            SetUndo(async () =>
            {
                await _registerRepo.SoftDeleteAsync(entity.Id, "Undo Hisaab Register add");
                await ReloadRowsAsync();
            });
        }
        else
        {
            var existing = new HisaabRegisterEntry
            {
                Id = row.Id,
                PartyId = SelectedParty?.Id,
                SerialNo = row.SerialNo,
                Date = row.Date.Date,
                Sender = string.IsNullOrWhiteSpace(row.Sender) ? "-" : row.Sender.Trim(),
                Receiver = string.IsNullOrWhiteSpace(row.Receiver) ? "-" : row.Receiver.Trim(),
                Address = row.Address?.Trim() ?? string.Empty,
                Dirham = row.Dirham,
                Pkr = row.Pkr,
                Baqaya = row.Baqaya,
                BaqayaNote = row.BaqayaNote
            };

            await _registerRepo.UpdateAsync(existing);
            RememberAddress(existing.Address);
        }

        await ReloadRowsAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntrySaved"));
    }

    [RelayCommand]
    private async Task DeleteRowAsync(HisaabRegisterRowViewModel? row)
    {
        row ??= SelectedRow;
        if (row is null || row.IsNewDraft) return;

        var confirm = MessageBox.Show(
            Loc.GetString("MsgConfirmDeleteRegister"),
            Loc.GetString("ConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        var id = row.Id;
        await _registerRepo.SoftDeleteAsync(id, $"Deleted Hisaab Register #{row.SerialNo}");

        SetUndo(async () =>
        {
            await _registerRepo.RestoreAsync(id);
            await ReloadRowsAsync();
        });

        await ReloadRowsAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntryDeleted"));
    }

    public async Task TransferRowToPartyAsync(HisaabRegisterRowViewModel? row, HisaabParty? targetParty)
    {
        if (row is null || row.IsNewDraft || targetParty is null) return;
        if (SelectedParty?.Id == targetParty.Id) return;

        var id = row.Id;
        var result = await _registerRepo.TransferEntryToPartyAsync(id, targetParty.Id);
        if (result is null) return;

        var (prevPartyId, prevSerialNo, _) = result.Value;
        SetUndo(async () =>
        {
            await _registerRepo.RestoreEntryPartyAsync(id, prevPartyId, prevSerialNo);
            await ReloadRowsAsync();
        });

        await ReloadRowsAsync();
        _toast.ShowSuccess($"انٹری '{targetParty.Name}' میں منتقل ہو گئی۔");
    }

    public void ShowNoOtherPartyWarning()
    {
        _toast.ShowWarning("منتقل کرنے کے لیے کم از کم ایک اور پارٹی موجود ہونی چاہیے۔");
    }

    [RelayCommand]
    private async Task UndoAsync()
    {
        if (_undoAction is null) return;
        var action = _undoAction;
        _undoAction = null;
        CanUndo = false;
        await action();
        _toast.ShowInfo(Loc.GetString("MsgUndoSuccess"));
    }

    [RelayCommand]
    private async Task PrintPreviewAsync()
    {
        var selectedDate = DraftDate.Date;
        await ShowPreviewForRangeAsync(selectedDate, selectedDate);
    }

    [RelayCommand]
    private async Task PrintRangeAsync()
    {
        var from = RangeFrom.Date <= RangeTo.Date ? RangeFrom.Date : RangeTo.Date;
        var to = RangeFrom.Date <= RangeTo.Date ? RangeTo.Date : RangeFrom.Date;
        await ShowPreviewForRangeAsync(from, to);
    }

    private async Task ShowPreviewForRangeAsync(DateTime? from, DateTime? to)
    {
        var entries = await _registerRepo.SearchAsync(SearchQuery, from, to, SelectedParty?.Id);
        var options = await BuildReportOptionsAsync();

        var baseName = BuildPdfBaseName(options.PartyName);

        var preview = new Views.PrintPreviewWindow(
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateRegisterPreviewImages(entries, from, to, options);
            },
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateRegisterLandscapePdf(entries, from, to, options);
            },
            Loc,
            _pdfLauncher,
            _toast,
            baseName)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        preview.ShowDialog();
    }

    [RelayCommand]
    private async Task ExportPdfAsync()
    {
        var selectedDate = DraftDate.Date;
        var entries = await _registerRepo.SearchAsync(SearchQuery, selectedDate, selectedDate, SelectedParty?.Id);
        var options = await BuildReportOptionsAsync();
        var pdf = _reportService.GenerateRegisterLandscapePdf(entries, selectedDate, selectedDate, options);
        var baseName = BuildPdfBaseName(options.PartyName);
        var saved = _pdfLauncher.SavePdf(pdf, $"{baseName}_{selectedDate:dd-MM-yyyy}.pdf");
        if (!string.IsNullOrEmpty(saved))
        {
            _toast.ShowSuccess(Loc.GetString("MsgPdfSaved"));
        }
    }

    private static string BuildPdfBaseName(string? partyName)
    {
        if (string.IsNullOrWhiteSpace(partyName))
            return "HisaabRegister";

        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var cleaned = string.Join("_", partyName.Trim().Split(invalid, StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(cleaned) ? "HisaabRegister" : cleaned;
    }

    private async Task<ReportOptions> BuildReportOptionsAsync()
    {
        var s = await _settingsService.GetSettingsAsync();
        var partyLabel = SelectedParty is not null
            ? SelectedParty.Name
            : (string.IsNullOrWhiteSpace(SearchQuery) ? null : SearchQuery.Trim());

        return new ReportOptions
        {
            BusinessName = s.BusinessName,
            PartyName = partyLabel,
            LogoPath = s.LogoPath,
            IsUrdu = true,
            UseUrduNumerals = Loc.UseUrduNumerals,
            FontPreference = s.FontPreference,
            TableFontSize = (float)PrintFontSize,
            PrimaryCurrencyLabel = s.PrimaryCurrencyLabel,
            SecondaryCurrencyLabel = SelectedParty?.Currency ?? s.SecondaryCurrencyLabel,
            PrintFooterNote = s.PrintFooterNote
        };
    }

    private void SetUndo(Func<Task> action)
    {
        _undoAction = action;
        CanUndo = true;
    }
}
