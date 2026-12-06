using System.Globalization;
using System.Reflection;
using System.Text;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace HisaabKitaab.Reports.Helpers;

public static class ReportFormatting
{
    private static readonly char[] UrduDigits = ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];
    private static bool _initialized;

    public static void EnsureLicense()
    {
        if (_initialized) return;
        QuestPDF.Settings.License = LicenseType.Community;

        var asm = Assembly.GetExecutingAssembly();
        foreach (var resName in asm.GetManifestResourceNames())
        {
            if (resName.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase))
            {
                using var stream = asm.GetManifestResourceStream(resName);
                if (stream is not null)
                    FontManager.RegisterFont(stream);
            }
        }

        _initialized = true;
    }

    public static string GetFontFamily(string? fontPreference)
        => string.Equals(fontPreference, "Naskh", StringComparison.OrdinalIgnoreCase)
            ? "Noto Naskh Arabic"
            : "Noto Nastaliq Urdu";

    public static string FormatMoney(decimal value, bool useUrduNumerals)
    {
        var text = Math.Round(value, 0, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture);
        return useUrduNumerals ? ToUrduNumerals(text) : text;
    }

    public static string FormatDate(DateTime date, bool useUrduNumerals)
    {
        var day = date.ToString("dd", CultureInfo.InvariantCulture);
        var month = date.ToString("MM", CultureInfo.InvariantCulture);
        var year = date.ToString("yyyy", CultureInfo.InvariantCulture);
        var text = $"\u200E{day}\u200E-\u200E{month}\u200E-\u200E{year}\u200E";
        return useUrduNumerals ? ToUrduNumerals(text) : text;
    }

    public static string FormatInt(int value, bool useUrduNumerals)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);
        return useUrduNumerals ? ToUrduNumerals(text) : text;
    }

    public static string ToUrduNumerals(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            sb.Append(ch is >= '0' and <= '9' ? UrduDigits[ch - '0'] : ch);
        }
        return sb.ToString();
    }
}
