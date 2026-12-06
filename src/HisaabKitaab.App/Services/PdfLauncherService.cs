using System.Diagnostics;
using System.IO;
using HisaabKitaab.Core.Interfaces;
using HisaabKitaab.Data;
using Microsoft.Win32;

namespace HisaabKitaab.App.Services;

public interface IPdfLauncherService
{
    void PreviewPdf(byte[] pdfBytes, string baseFileName);
    string? SavePdf(byte[] pdfBytes, string defaultFileName);
}

public class PdfLauncherService : IPdfLauncherService
{
    private readonly ILocalizationService _loc;

    public PdfLauncherService(ILocalizationService loc)
    {
        _loc = loc;
    }

    public void PreviewPdf(byte[] pdfBytes, string baseFileName)
    {
        var previewDir = Path.Combine(DatabaseInitializer.GetDatabaseDirectory(), "Previews");
        Directory.CreateDirectory(previewDir);
        var safeName = string.Join("_", baseFileName.Split(Path.GetInvalidFileNameChars()));
        var path = Path.Combine(previewDir, $"{safeName}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
        File.WriteAllBytes(path, pdfBytes);

        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    public string? SavePdf(byte[] pdfBytes, string defaultFileName)
    {
        var safeFileName = string.Join("_", defaultFileName.Split(Path.GetInvalidFileNameChars()));
        var dlg = new SaveFileDialog
        {
            Filter = _loc.GetString("FilterPdfFiles"),
            FileName = safeFileName
        };

        if (dlg.ShowDialog() != true) return null;
        File.WriteAllBytes(dlg.FileName, pdfBytes);
        return dlg.FileName;
    }
}
