using ClosedXML.Excel;
using HisaabKitaab.Core.Interfaces;

namespace HisaabKitaab.App.Services;

public interface IExcelExportService
{
    Task ExportAllToExcelAsync(string filePath, CancellationToken cancellationToken = default);
}

public class ExcelExportService : IExcelExportService
{
    private readonly IHisaabRegisterRepository _registerRepo;
    private readonly IRoznamchaRepository _roznamchaRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly ILocalizationService _loc;

    public ExcelExportService(
        IHisaabRegisterRepository registerRepo,
        IRoznamchaRepository roznamchaRepo,
        ICustomerRepository customerRepo,
        ILocalizationService loc)
    {
        _registerRepo = registerRepo;
        _roznamchaRepo = roznamchaRepo;
        _customerRepo = customerRepo;
        _loc = loc;
    }

    public async Task ExportAllToExcelAsync(string filePath, CancellationToken cancellationToken = default)
    {
        using var wb = new XLWorkbook();

        // 1. حساب رجسٹر (RTL)
        var registerEntries = await _registerRepo.SearchAsync(null, null, null, null, cancellationToken);
        var wsReg = wb.Worksheets.Add(_loc.GetString("NavHisaabRegister"));
        wsReg.RightToLeft = true;
        wsReg.Cell(1, 1).Value = _loc.GetString("ColSerialNo");
        wsReg.Cell(1, 2).Value = _loc.GetString("ColDate");
        wsReg.Cell(1, 3).Value = _loc.GetString("ColSender");
        wsReg.Cell(1, 4).Value = _loc.GetString("ColReceiver");
        wsReg.Cell(1, 5).Value = _loc.GetString("ColAddress");
        wsReg.Cell(1, 6).Value = _loc.GetString("ColBaqaya");
        wsReg.Cell(1, 7).Value = _loc.GetString("ColDirham");
        wsReg.Cell(1, 8).Value = _loc.GetString("ColPkr");
        wsReg.Row(1).Style.Font.Bold = true;

        var r = 2;
        foreach (var e in registerEntries)
        {
            wsReg.Cell(r, 1).Value = _loc.FormatInt(e.SerialNo);
            wsReg.Cell(r, 2).Value = _loc.FormatDate(e.Date);
            wsReg.Cell(r, 3).Value = e.Sender;
            wsReg.Cell(r, 4).Value = e.Receiver;
            wsReg.Cell(r, 5).Value = e.Address;
            wsReg.Cell(r, 6).Value = _loc.FormatNumber(e.Baqaya);
            wsReg.Cell(r, 7).Value = _loc.FormatNumber(e.Dirham);
            wsReg.Cell(r, 8).Value = _loc.FormatNumber(e.Pkr);
            r++;
        }
        wsReg.Columns().AdjustToContents();

        // 2. روزنامچہ (RTL)
        var rozEntries = await _roznamchaRepo.GetByDateRangeAsync(DateTime.MinValue, DateTime.MaxValue, cancellationToken);
        var wsRoz = wb.Worksheets.Add(_loc.GetString("NavRoznamcha"));
        wsRoz.RightToLeft = true;
        wsRoz.Cell(1, 1).Value = _loc.GetString("ColDate");
        wsRoz.Cell(1, 2).Value = _loc.GetString("ColSerialNo");
        wsRoz.Cell(1, 3).Value = _loc.GetString("ColDetails");
        wsRoz.Cell(1, 4).Value = _loc.GetString("ColBanam");
        wsRoz.Cell(1, 5).Value = _loc.GetString("ColJama");
        wsRoz.Cell(1, 6).Value = _loc.GetString("ColBaqaya");
        wsRoz.Row(1).Style.Font.Bold = true;

        r = 2;
        foreach (var e in rozEntries)
        {
            wsRoz.Cell(r, 1).Value = _loc.FormatDate(e.Date);
            wsRoz.Cell(r, 2).Value = _loc.FormatInt(e.SerialNo);
            wsRoz.Cell(r, 3).Value = e.Details;
            wsRoz.Cell(r, 4).Value = _loc.FormatNumber(e.Banam);
            wsRoz.Cell(r, 5).Value = _loc.FormatNumber(e.Jama);
            wsRoz.Cell(r, 6).Value = _loc.FormatNumber(e.Baqaya);
            r++;
        }
        wsRoz.Columns().AdjustToContents();

        // 3. کسٹمرز کھاتہ (RTL)
        var customers = await _customerRepo.GetAllAsync(cancellationToken);
        var wsCust = wb.Worksheets.Add(_loc.GetString("NavCustomersKhata"));
        wsCust.RightToLeft = true;
        wsCust.Cell(1, 1).Value = _loc.GetString("LabelAccountNo");
        wsCust.Cell(1, 2).Value = _loc.GetString("LabelCustomerName").TrimEnd(' ', '*');
        wsCust.Cell(1, 3).Value = _loc.GetString("LabelPhone");
        wsCust.Cell(1, 4).Value = _loc.GetString("LabelAddress");
        wsCust.Cell(1, 5).Value = _loc.GetString("ColBaqaya");
        wsCust.Row(1).Style.Font.Bold = true;

        r = 2;
        foreach (var c in customers)
        {
            wsCust.Cell(r, 1).Value = c.AccountNumber;
            wsCust.Cell(r, 2).Value = c.Name;
            wsCust.Cell(r, 3).Value = c.Phone ?? "";
            wsCust.Cell(r, 4).Value = c.Address ?? "";
            wsCust.Cell(r, 5).Value = _loc.FormatNumber(c.CurrentBalance);
            r++;
        }
        wsCust.Columns().AdjustToContents();

        wb.SaveAs(filePath);
    }
}
