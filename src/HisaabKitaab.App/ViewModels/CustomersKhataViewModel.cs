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

public partial class CustomersKhataViewModel : ViewModelBase
{
    private readonly ICustomerRepository _customerRepo;
    private readonly ISettingsService _settingsService;
    private readonly ICustomerReportService _reportService;
    private readonly IPdfLauncherService _pdfLauncher;
    private readonly IToastService _toast;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public LocalizationService Loc { get; }

    private Func<Task>? _undoAction;

    [ObservableProperty]
    private ObservableCollection<Customer> _customers = new();

    [ObservableProperty]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    private ObservableCollection<CustomerLedgerRowViewModel> _ledgerRows = new();

    [ObservableProperty]
    private CustomerLedgerRowViewModel? _selectedLedgerRow;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private string _newCustomerName = string.Empty;

    [ObservableProperty]
    private string _newCustomerPhone = string.Empty;

    [ObservableProperty]
    private string _newCustomerAddress = string.Empty;

    [ObservableProperty]
    private DateTime? _filterFrom;

    [ObservableProperty]
    private DateTime? _filterTo;

    [ObservableProperty]
    private decimal _totalReceivable;

    [ObservableProperty]
    private decimal _totalPayable;

    [ObservableProperty]
    private decimal _netBalance;

    [ObservableProperty]
    private decimal _ledgerTotalBanam;

    [ObservableProperty]
    private decimal _ledgerTotalJama;

    [ObservableProperty]
    private decimal _ledgerClosingBaqaya;

    [ObservableProperty]
    private bool _canUndo;

    // Inline Quick-Entry Fields
    [ObservableProperty] private DateTime _draftDate = DateTime.Today;
    [ObservableProperty] private string _draftDetails = string.Empty;
    [ObservableProperty] private decimal _draftBanam;
    [ObservableProperty] private decimal _draftJama;

    [RelayCommand]
    private async Task AddQuickEntryAsync()
    {
        if (SelectedCustomer is null) return;
        if (string.IsNullOrWhiteSpace(DraftDetails) && DraftBanam == 0m && DraftJama == 0m)
            return;

        var customerId = SelectedCustomer.Id;
        var nextSort = LedgerRows.Count(r => !r.IsNewDraft) + 1;

        var entity = new CustomerLedgerEntry
        {
            CustomerId = customerId,
            Date = DraftDate.Date,
            Details = string.IsNullOrWhiteSpace(DraftDetails) ? "-" : DraftDetails.Trim(),
            Banam = DraftBanam,
            Jama = DraftJama,
            SortOrder = nextSort
        };

        await _customerRepo.AddLedgerEntryAsync(entity);

        DraftDetails = string.Empty;
        DraftBanam = 0m;
        DraftJama = 0m;

        SetUndo(async () =>
        {
            await _customerRepo.DeleteLedgerEntryAsync(entity.Id);
            await LoadCustomersAsync();
            await LoadLedgerAsync();
        });

        await LoadCustomersAsync();
        await LoadLedgerAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntrySaved"));
    }

    public CustomersKhataViewModel(
        ICustomerRepository customerRepo,
        ISettingsService settingsService,
        ICustomerReportService reportService,
        IPdfLauncherService pdfLauncher,
        ILocalizationService localizationService,
        IToastService toast)
    {
        _customerRepo = customerRepo;
        _settingsService = settingsService;
        _reportService = reportService;
        _pdfLauncher = pdfLauncher;
        Loc = (LocalizationService)localizationService;
        _toast = toast;
    }

    public async Task LoadCustomersAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            var list = await _customerRepo.SearchAsync(SearchQuery);
            var prevId = SelectedCustomer?.Id;

            Customers = new ObservableCollection<Customer>(list);
            TotalReceivable = list.Where(c => c.CurrentBalance > 0).Sum(c => c.CurrentBalance);
            TotalPayable = list.Where(c => c.CurrentBalance < 0).Sum(c => Math.Abs(c.CurrentBalance));
            NetBalance = list.Sum(c => c.CurrentBalance);

            if (prevId.HasValue)
            {
                SelectedCustomer = Customers.FirstOrDefault(c => c.Id == prevId.Value);
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private CancellationTokenSource? _searchDebounceCts;

    partial void OnSearchQueryChanged(string value)
    {
        _searchDebounceCts?.Cancel();
        _searchDebounceCts?.Dispose();
        var cts = new CancellationTokenSource();
        _searchDebounceCts = cts;
        _ = DebouncedSearchCustomersAsync(cts.Token);
    }

    private async Task DebouncedSearchCustomersAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(180, token);
            if (!token.IsCancellationRequested)
                await LoadCustomersAsync();
        }
        catch (TaskCanceledException) { }
    }

    partial void OnSelectedCustomerChanged(Customer? value)
    {
        _ = LoadLedgerAsync();
    }

    public async Task LoadLedgerAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            if (SelectedCustomer is null)
            {
                LedgerRows = new ObservableCollection<CustomerLedgerRowViewModel>();
                LedgerTotalBanam = 0;
                LedgerTotalJama = 0;
                LedgerClosingBaqaya = 0;
                return;
            }

            var entries = await _customerRepo.GetLedgerEntriesAsync(SelectedCustomer.Id, FilterFrom, FilterTo);
            var rows = entries.Select(e => new CustomerLedgerRowViewModel
            {
                Id = e.Id,
                CustomerId = e.CustomerId,
                Date = e.Date,
                Details = e.Details,
                Banam = e.Banam,
                Jama = e.Jama,
                Baqaya = e.Baqaya,
                SortOrder = e.SortOrder,
                IsNewDraft = false
            }).ToList();

            LedgerTotalBanam = rows.Sum(r => r.Banam);
            LedgerTotalJama = rows.Sum(r => r.Jama);
            LedgerClosingBaqaya = rows.Count > 0 ? rows[^1].Baqaya : SelectedCustomer.CurrentBalance;

            LedgerRows = new ObservableCollection<CustomerLedgerRowViewModel>(rows);
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private static CustomerLedgerRowViewModel CreateDraftRow(int customerId, int nextSortOrder) => new()
    {
        CustomerId = customerId,
        Date = DateTime.Today,
        Details = string.Empty,
        Banam = 0m,
        Jama = 0m,
        Baqaya = 0m,
        SortOrder = nextSortOrder,
        IsNewDraft = true
    };

    [RelayCommand]
    private async Task OpenAddCustomerDialogAsync()
    {
        NewCustomerName = string.Empty;
        NewCustomerPhone = string.Empty;
        NewCustomerAddress = string.Empty;

        var dialog = new Views.AddCustomerWindow(this)
        {
            Owner = Application.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await AddCustomerAsync();
        }
    }

    [RelayCommand]
    private async Task EditCustomerAsync()
    {
        if (SelectedCustomer is null) return;

        NewCustomerName = SelectedCustomer.Name;
        NewCustomerPhone = SelectedCustomer.Phone ?? string.Empty;
        NewCustomerAddress = SelectedCustomer.Address ?? string.Empty;

        var dialog = new Views.AddCustomerWindow(this, isEdit: true)
        {
            Owner = Application.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            SelectedCustomer.Name = NewCustomerName.Trim();
            SelectedCustomer.Phone = string.IsNullOrWhiteSpace(NewCustomerPhone) ? null : NewCustomerPhone.Trim();
            SelectedCustomer.Address = string.IsNullOrWhiteSpace(NewCustomerAddress) ? null : NewCustomerAddress.Trim();

            await _customerRepo.UpdateAsync(SelectedCustomer);

            NewCustomerName = string.Empty;
            NewCustomerPhone = string.Empty;
            NewCustomerAddress = string.Empty;

            await LoadCustomersAsync();
            _toast.ShowSuccess(Loc.GetString("MsgSettingsSaved"));
        }
    }

    [RelayCommand]
    private async Task AddCustomerAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCustomerName))
        {
            _toast.ShowWarning(Loc.GetString("MsgCustomerNameRequired"));
            return;
        }

        var accountNo = await _customerRepo.GenerateNextAccountNumberAsync();
        var customer = new Customer
        {
            AccountNumber = accountNo,
            Name = NewCustomerName.Trim(),
            Phone = string.IsNullOrWhiteSpace(NewCustomerPhone) ? null : NewCustomerPhone.Trim(),
            Address = string.IsNullOrWhiteSpace(NewCustomerAddress) ? null : NewCustomerAddress.Trim(),
            CurrentBalance = 0m
        };

        await _customerRepo.AddAsync(customer);

        NewCustomerName = string.Empty;
        NewCustomerPhone = string.Empty;
        NewCustomerAddress = string.Empty;

        SetUndo(async () =>
        {
            await _customerRepo.SoftDeleteAsync(customer.Id, "Undo create customer");
            await LoadCustomersAsync();
        });

        await LoadCustomersAsync();
        _toast.ShowSuccess($"{Loc.GetString("MsgCustomerCreated")} ({accountNo})");
    }

    [RelayCommand]
    private void OpenCustomer(Customer? customer)
    {
        if (customer is null) return;
        SelectedCustomer = customer;
    }

    [RelayCommand]
    private void BackToCustomers()
    {
        SelectedCustomer = null;
    }

    [RelayCommand]
    private async Task DeleteCustomerAsync(Customer? customer)
    {
        customer ??= SelectedCustomer;
        if (customer is null) return;

        var confirm = MessageBox.Show(
            Loc.GetString("MsgConfirmDeleteCustomer"),
            Loc.GetString("ConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        var id = customer.Id;
        await _customerRepo.SoftDeleteAsync(id, $"Deleted customer {customer.AccountNumber} - {customer.Name}");

        SetUndo(async () =>
        {
            await _customerRepo.RestoreAsync(id);
            await LoadCustomersAsync();
        });

        SelectedCustomer = null;
        await LoadCustomersAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntryDeleted"));
    }

    public async Task CommitLedgerRowAsync(CustomerLedgerRowViewModel row)
    {
        if (SelectedCustomer is null) return;

        if (row.IsNewDraft)
        {
            // Ignore completely empty draft row
            if (string.IsNullOrWhiteSpace(row.Details) && row.Banam == 0m && row.Jama == 0m)
                return;

            var entity = new CustomerLedgerEntry
            {
                CustomerId = SelectedCustomer.Id,
                Date = row.Date.Date,
                Details = string.IsNullOrWhiteSpace(row.Details) ? "-" : row.Details.Trim(),
                Banam = row.Banam,
                Jama = row.Jama,
                SortOrder = row.SortOrder
            };

            await _customerRepo.AddLedgerEntryAsync(entity);

            SetUndo(async () =>
            {
                await _customerRepo.DeleteLedgerEntryAsync(entity.Id);
                await LoadCustomersAsync();
                await LoadLedgerAsync();
            });
        }
        else
        {
            var existing = new CustomerLedgerEntry
            {
                Id = row.Id,
                CustomerId = SelectedCustomer.Id,
                Date = row.Date.Date,
                Details = string.IsNullOrWhiteSpace(row.Details) ? "-" : row.Details.Trim(),
                Banam = row.Banam,
                Jama = row.Jama,
                SortOrder = row.SortOrder
            };

            await _customerRepo.UpdateLedgerEntryAsync(existing);
        }

        await LoadCustomersAsync();
        await LoadLedgerAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntrySaved"));
    }

    [RelayCommand]
    private async Task DeleteLedgerRowAsync(CustomerLedgerRowViewModel? row)
    {
        row ??= SelectedLedgerRow;
        if (row is null || row.IsNewDraft || SelectedCustomer is null) return;

        var confirm = MessageBox.Show(
            Loc.GetString("MsgConfirmDeleteEntry"),
            Loc.GetString("ConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        var entryId = row.Id;
        var customerId = SelectedCustomer.Id;
        await _customerRepo.DeleteLedgerEntryAsync(entryId);

        SetUndo(async () =>
        {
            await _customerRepo.RestoreAsync(entryId);
            await _customerRepo.RecalculateCustomerBalancesAsync(customerId);
            await LoadCustomersAsync();
            await LoadLedgerAsync();
        });

        await LoadCustomersAsync();
        await LoadLedgerAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntryDeleted"));
    }

    [RelayCommand]
    private async Task ApplyFilterAsync() => await LoadLedgerAsync();

    [RelayCommand]
    private async Task ClearFilterAsync()
    {
        FilterFrom = null;
        FilterTo = null;
        await LoadLedgerAsync();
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
    private async Task PrintStatementAsync()
    {
        if (SelectedCustomer is null)
        {
            _toast.ShowWarning(Loc.GetString("MsgSelectCustomerFirst"));
            return;
        }

        var customer = SelectedCustomer;
        var allUpToTo = await _customerRepo.GetLedgerEntriesAsync(customer.Id, null, FilterTo);
        var openingBalance = FilterFrom.HasValue
            ? allUpToTo.Where(e => e.Date.Date < FilterFrom.Value.Date).Sum(e => e.Banam - e.Jama)
            : 0m;
        var entries = FilterFrom.HasValue
            ? allUpToTo.Where(e => e.Date.Date >= FilterFrom.Value.Date).ToList()
            : allUpToTo.ToList();

        var options = await BuildReportOptionsAsync();

        var preview = new Views.PrintPreviewWindow(
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateCustomerStatementPreviewImages(customer, entries, FilterFrom, FilterTo, options, openingBalance);
            },
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateCustomerStatementPdf(customer, entries, FilterFrom, FilterTo, options, openingBalance);
            },
            Loc,
            _pdfLauncher,
            _toast,
            $"{customer.Name}_{customer.AccountNumber}",
            customer.Name,
            defaultIsLandscape: false)
        {
            Owner = Application.Current.MainWindow
        };

        preview.ShowDialog();
    }

    [RelayCommand]
    private async Task PrintAllBalancesAsync()
    {
        var all = await _customerRepo.GetAllAsync();
        var options = await BuildReportOptionsAsync();

        var preview = new Views.PrintPreviewWindow(
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateAllCustomersBalancePreviewImages(all, options);
            },
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateAllCustomersBalancePdf(all, options);
            },
            Loc,
            _pdfLauncher,
            _toast,
            "All_Customers_Balance",
            Loc.GetString("BtnPrintAllBalances"),
            defaultIsLandscape: false)
        {
            Owner = Application.Current.MainWindow
        };

        preview.ShowDialog();
    }

    private async Task<ReportOptions> BuildReportOptionsAsync()
    {
        var s = await _settingsService.GetSettingsAsync();
        return new ReportOptions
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
    }

    private void SetUndo(Func<Task> action)
    {
        _undoAction = action;
        CanUndo = true;
    }
}
