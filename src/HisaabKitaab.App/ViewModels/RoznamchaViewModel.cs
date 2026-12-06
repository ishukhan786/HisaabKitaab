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

public partial class RoznamchaViewModel : ViewModelBase
{
    private readonly IRoznamchaRepository _roznamchaRepo;
    private readonly ISettingsService _settingsService;
    private readonly IRoznamchaReportService _reportService;
    private readonly IPdfLauncherService _pdfLauncher;
    private readonly IToastService _toast;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public LocalizationService Loc { get; }

    private Func<Task>? _undoAction;

    [ObservableProperty]
    private DateTime _currentDate = DateTime.Today;

    [ObservableProperty]
    private DateTime _rangeFrom = DateTime.Today.AddDays(-6);

    [ObservableProperty]
    private DateTime _rangeTo = DateTime.Today;

    [ObservableProperty]
    private float _printFontSize = 9.0f;

    private bool _fontSizeLoaded;

    [RelayCommand]
    private async Task DecreasePrintFontAsync()
    {
        if (PrintFontSize > 6.5f)
        {
            PrintFontSize = (float)Math.Round(PrintFontSize - 0.5f, 1);
            await SavePrintFontSizeAsync();
        }
    }

    [RelayCommand]
    private async Task IncreasePrintFontAsync()
    {
        if (PrintFontSize < 18.0f)
        {
            PrintFontSize = (float)Math.Round(PrintFontSize + 0.5f, 1);
            await SavePrintFontSizeAsync();
        }
    }

    private async Task SavePrintFontSizeAsync()
    {
        var settings = await _settingsService.GetSettingsAsync();
        settings.RoznamchaPrintFontSize = PrintFontSize;
        await _settingsService.SaveSettingsAsync(settings);
    }

    [ObservableProperty]
    private decimal _openingBalance;

    [ObservableProperty]
    private decimal _totalBanam;

    [ObservableProperty]
    private decimal _totalJama;

    [ObservableProperty]
    private decimal _closingBalance;

    [ObservableProperty]
    private decimal _naqdCash;

    [ObservableProperty]
    private decimal _farq;

    [ObservableProperty]
    private int _farqSign;

    private bool _isLoadingDay;

    partial void OnNaqdCashChanged(decimal value)
    {
        UpdateFarq();
        if (!_isLoadingDay)
        {
            _ = SaveNaqdCashSafeAsync(CurrentDate.Date, value);
        }
    }

    private async Task SaveNaqdCashSafeAsync(DateTime date, decimal value)
    {
        await _dbLock.WaitAsync();
        try
        {
            await _roznamchaRepo.SaveNaqdCashAsync(date, value);
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private void UpdateFarq()
    {
        Farq = NaqdCash - ClosingBalance;
        FarqSign = Farq > 0 ? 1 : (Farq < 0 ? -1 : 0);
    }

    [ObservableProperty]
    private ObservableCollection<RoznamchaRowViewModel> _rows = new();

    [ObservableProperty]
    private RoznamchaRowViewModel? _selectedRow;

    [ObservableProperty]
    private bool _canUndo;

    // Inline Quick-Entry Fields
    [ObservableProperty] private string _draftDetails = string.Empty;
    [ObservableProperty] private decimal _draftBanam;
    [ObservableProperty] private decimal _draftJama;

    [RelayCommand]
    private async Task AddQuickEntryAsync()
    {
        if (string.IsNullOrWhiteSpace(DraftDetails) && DraftBanam == 0m && DraftJama == 0m)
            return;

        var day = CurrentDate.Date;
        var nextSort = Rows.Count(r => !r.IsNewDraft) + 1;

        var entity = new RoznamchaEntry
        {
            Date = day,
            SerialNo = nextSort,
            Details = string.IsNullOrWhiteSpace(DraftDetails) ? "-" : DraftDetails.Trim(),
            Banam = DraftBanam,
            Jama = DraftJama,
            SortOrder = nextSort
        };

        await _roznamchaRepo.AddAsync(entity);
        await _roznamchaRepo.RecalculateFromDateAsync(day);

        DraftDetails = string.Empty;
        DraftBanam = 0m;
        DraftJama = 0m;

        SetUndo(async () =>
        {
            await _roznamchaRepo.SoftDeleteAsync(entity.Id, "Undo Roznamcha add");
            await _roznamchaRepo.RecalculateFromDateAsync(day);
            await LoadDayAsync();
        });

        await LoadDayAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntrySaved"));
    }

    public RoznamchaViewModel(
        IRoznamchaRepository roznamchaRepo,
        ISettingsService settingsService,
        IRoznamchaReportService reportService,
        IPdfLauncherService pdfLauncher,
        ILocalizationService localizationService,
        IToastService toast)
    {
        _roznamchaRepo = roznamchaRepo;
        _settingsService = settingsService;
        _reportService = reportService;
        _pdfLauncher = pdfLauncher;
        Loc = (LocalizationService)localizationService;
        _toast = toast;
    }

    partial void OnCurrentDateChanged(DateTime value)
    {
        _ = LoadDayAsync();
    }

    public async Task LoadDayAsync()
    {
        await _dbLock.WaitAsync();
        _isLoadingDay = true;
        try
        {
            if (!_fontSizeLoaded)
            {
                var settings = await _settingsService.GetSettingsAsync();
                PrintFontSize = settings.RoznamchaPrintFontSize is >= 6.5 and <= 18.0
                    ? (float)settings.RoznamchaPrintFontSize
                    : 9.0f;
                _fontSizeLoaded = true;
            }

            var d = CurrentDate.Date;
            OpeningBalance = await _roznamchaRepo.GetOpeningBalanceAsync(d);
            var entries = await _roznamchaRepo.GetByDateAsync(d);

            var list = entries.Select(e => new RoznamchaRowViewModel
            {
                Id = e.Id,
                SerialNo = e.SerialNo,
                Details = e.Details,
                Banam = e.Banam,
                Jama = e.Jama,
                Baqaya = e.Baqaya,
                SortOrder = e.SortOrder,
                IsNewDraft = false
            }).ToList();

            TotalBanam = list.Sum(r => r.Banam);
            TotalJama = list.Sum(r => r.Jama);
            ClosingBalance = list.Count > 0 ? list[^1].Baqaya : OpeningBalance;

            var savedNaqd = await _roznamchaRepo.GetNaqdCashAsync(d);
            NaqdCash = savedNaqd ?? 0m;
            UpdateFarq();

            Rows = new ObservableCollection<RoznamchaRowViewModel>(list);
        }
        finally
        {
            _isLoadingDay = false;
            _dbLock.Release();
        }
    }

    [RelayCommand]
    private void PreviousDay() => CurrentDate = CurrentDate.AddDays(-1);

    [RelayCommand]
    private void NextDay() => CurrentDate = CurrentDate.AddDays(1);

    [RelayCommand]
    private void GoToToday() => CurrentDate = DateTime.Today;

    public async Task CommitRowAsync(RoznamchaRowViewModel row)
    {
        var day = CurrentDate.Date;

        if (row.IsNewDraft)
        {
            if (string.IsNullOrWhiteSpace(row.Details) && row.Banam == 0m && row.Jama == 0m)
                return;

            var entity = new RoznamchaEntry
            {
                Date = day,
                SerialNo = row.SerialNo,
                Details = string.IsNullOrWhiteSpace(row.Details) ? "-" : row.Details.Trim(),
                Banam = row.Banam,
                Jama = row.Jama,
                SortOrder = row.SortOrder
            };

            await _roznamchaRepo.AddAsync(entity);
            await _roznamchaRepo.RecalculateFromDateAsync(day);

            SetUndo(async () =>
            {
                await _roznamchaRepo.SoftDeleteAsync(entity.Id, "Undo Roznamcha add");
                await _roznamchaRepo.RecalculateFromDateAsync(day);
                await LoadDayAsync();
            });
        }
        else
        {
            var existing = new RoznamchaEntry
            {
                Id = row.Id,
                Date = day,
                SerialNo = row.SerialNo,
                Details = string.IsNullOrWhiteSpace(row.Details) ? "-" : row.Details.Trim(),
                Banam = row.Banam,
                Jama = row.Jama,
                SortOrder = row.SortOrder
            };

            await _roznamchaRepo.UpdateAsync(existing);
            await _roznamchaRepo.RecalculateFromDateAsync(day);
        }

        await LoadDayAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntrySaved"));
    }

    [RelayCommand]
    private async Task DeleteRowAsync(RoznamchaRowViewModel? row)
    {
        row ??= SelectedRow;
        if (row is null || row.IsNewDraft) return;

        var confirm = MessageBox.Show(
            Loc.GetString("MsgConfirmDeleteRoznamcha"),
            Loc.GetString("ConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        var id = row.Id;
        var day = CurrentDate.Date;
        await _roznamchaRepo.SoftDeleteAsync(id, $"Deleted Roznamcha entry #{row.SerialNo} on {day:dd/MM/yyyy}");
        await _roznamchaRepo.RecalculateFromDateAsync(day);

        SetUndo(async () =>
        {
            await _roznamchaRepo.RestoreAsync(id);
            await _roznamchaRepo.RecalculateFromDateAsync(day);
            await LoadDayAsync();
        });

        await LoadDayAsync();
        _toast.ShowSuccess(Loc.GetString("MsgEntryDeleted"));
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
    private async Task PrintDailyAsync()
    {
        var d = CurrentDate.Date;
        var opening = await _roznamchaRepo.GetOpeningBalanceAsync(d);
        var entries = await _roznamchaRepo.GetByDateAsync(d);
        var options = await BuildReportOptionsAsync();

        var preview = new Views.PrintPreviewWindow(
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateDailyPreviewImages(d, opening, entries, options, NaqdCash);
            },
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateDailyReportPdf(d, opening, entries, options, NaqdCash);
            },
            Loc,
            _pdfLauncher,
            _toast,
            $"Roznamcha_{d:dd-MM-yyyy}",
            Loc.GetString("NavRoznamcha"),
            defaultIsLandscape: false,
            initialFontSize: PrintFontSize,
            onFontSizeChanged: size =>
            {
                PrintFontSize = size;
                options.TableFontSize = size;
                _ = SavePrintFontSizeAsync();
            })
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        preview.ShowDialog();
    }

    [RelayCommand]
    private void SetRangeToday()
    {
        var today = DateTime.Today;
        RangeFrom = today;
        RangeTo = today;
    }

    [RelayCommand]
    private void SetRange7Days()
    {
        var today = DateTime.Today;
        RangeFrom = today.AddDays(-6);
        RangeTo = today;
    }

    [RelayCommand]
    private void SetRangeMonth()
    {
        var today = DateTime.Today;
        RangeFrom = new DateTime(today.Year, today.Month, 1);
        RangeTo = today;
    }

    [RelayCommand]
    private async Task PrintRangeAsync()
    {
        var from = RangeFrom.Date <= RangeTo.Date ? RangeFrom.Date : RangeTo.Date;
        var to = RangeFrom.Date <= RangeTo.Date ? RangeTo.Date : RangeFrom.Date;

        var opening = await _roznamchaRepo.GetOpeningBalanceAsync(from);
        var entries = await _roznamchaRepo.GetByDateRangeAsync(from, to);
        var options = await BuildReportOptionsAsync();

        var preview = new Views.PrintPreviewWindow(
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateDateRangePreviewImages(from, to, opening, entries, options);
            },
            isLandscape =>
            {
                options.IsLandscape = isLandscape;
                return _reportService.GenerateDateRangeReportPdf(from, to, opening, entries, options);
            },
            Loc,
            _pdfLauncher,
            _toast,
            $"Roznamcha_{from:dd-MM-yyyy}_{to:dd-MM-yyyy}",
            Loc.GetString("NavRoznamcha"),
            defaultIsLandscape: false,
            initialFontSize: PrintFontSize,
            onFontSizeChanged: size =>
            {
                PrintFontSize = size;
                options.TableFontSize = size;
                _ = SavePrintFontSizeAsync();
            })
        {
            Owner = System.Windows.Application.Current.MainWindow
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
            TableFontSize = PrintFontSize,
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
