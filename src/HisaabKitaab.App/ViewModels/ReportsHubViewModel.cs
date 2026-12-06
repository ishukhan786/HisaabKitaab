using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HisaabKitaab.App.Services;
using HisaabKitaab.Core.Enums;
using HisaabKitaab.Core.Interfaces;
using HisaabKitaab.Reports.Interfaces;
using HisaabKitaab.Reports.Models;
using Microsoft.Win32;

namespace HisaabKitaab.App.ViewModels;

public partial class ReportsHubViewModel : ViewModelBase
{
    private readonly IHisaabRegisterRepository _registerRepo;
    private readonly IRoznamchaRepository _roznamchaRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly ISettingsService _settingsService;
    private readonly IHisaabRegisterReportService _registerReport;
    private readonly IRoznamchaReportService _roznamchaReport;
    private readonly ICustomerReportService _customerReport;
    private readonly IPdfLauncherService _pdfLauncher;
    private readonly IExcelExportService _excelExport;
    private readonly IToastService _toast;

    public LocalizationService Loc { get; }

    [ObservableProperty]
    private DateTime _fromDate = DateTime.Today.AddDays(-30);

    [ObservableProperty]
    private DateTime _toDate = DateTime.Today;

    public ReportsHubViewModel(
        IHisaabRegisterRepository registerRepo,
        IRoznamchaRepository roznamchaRepo,
        ICustomerRepository customerRepo,
        ISettingsService settingsService,
        IHisaabRegisterReportService registerReport,
        IRoznamchaReportService roznamchaReport,
        ICustomerReportService customerReport,
        IPdfLauncherService pdfLauncher,
        IExcelExportService excelExport,
        ILocalizationService localizationService,
        IToastService toast)
    {
        _registerRepo = registerRepo;
        _roznamchaRepo = roznamchaRepo;
        _customerRepo = customerRepo;
        _settingsService = settingsService;
        _registerReport = registerReport;
        _roznamchaReport = roznamchaReport;
        _customerReport = customerReport;
        _pdfLauncher = pdfLauncher;
        _excelExport = excelExport;
        Loc = (LocalizationService)localizationService;
        _toast = toast;
    }

    [RelayCommand]
    private async Task PrintHisaabRegisterAsync()
    {
        var entries = await _registerRepo.SearchAsync(null, FromDate.Date, ToDate.Date);
        var options = await BuildOptionsAsync();
        var pdf = _registerReport.GenerateRegisterLandscapePdf(entries, FromDate.Date, ToDate.Date, options);
        _pdfLauncher.PreviewPdf(pdf, "HisaabRegister");
        _toast.ShowSuccess(Loc.GetString("MsgPdfGenerated"));
    }

    [RelayCommand]
    private async Task PrintRoznamchaRangeAsync()
    {
        var opening = await _roznamchaRepo.GetOpeningBalanceAsync(FromDate.Date);
        var entries = await _roznamchaRepo.GetByDateRangeAsync(FromDate.Date, ToDate.Date);
        var options = await BuildOptionsAsync();
        var pdf = _roznamchaReport.GenerateDateRangeReportPdf(FromDate.Date, ToDate.Date, opening, entries, options);
        _pdfLauncher.PreviewPdf(pdf, "Roznamcha_Report");
        _toast.ShowSuccess(Loc.GetString("MsgPdfGenerated"));
    }

    [RelayCommand]
    private async Task PrintAllCustomerBalancesAsync()
    {
        var customers = await _customerRepo.GetAllAsync();
        var options = await BuildOptionsAsync();
        var pdf = _customerReport.GenerateAllCustomersBalancePdf(customers, options);
        _pdfLauncher.PreviewPdf(pdf, "All_Customers_Balance");
        _toast.ShowSuccess(Loc.GetString("MsgPdfGenerated"));
    }

    [RelayCommand]
    private async Task ExportExcelAsync()
    {
        var dlg = new SaveFileDialog
        {
            Filter = Loc.GetString("FilterExcelFiles"),
            FileName = $"HisaabKitaab_{DateTime.Today:yyyyMMdd}.xlsx"
        };
        if (dlg.ShowDialog() != true) return;

        await _excelExport.ExportAllToExcelAsync(dlg.FileName);
        _toast.ShowSuccess(Loc.GetString("MsgExcelSuccess"));
    }

    private async Task<ReportOptions> BuildOptionsAsync()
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
}
