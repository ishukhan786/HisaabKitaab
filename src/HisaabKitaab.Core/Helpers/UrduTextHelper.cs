using System.Globalization;
using System.Text;

namespace HisaabKitaab.Core.Helpers;

/// <summary>
/// Normalizes Urdu/Arabic script variants and diacritics for reliable search and ur-PK sorting.
/// </summary>
public static class UrduTextHelper
{
    public static readonly CultureInfo UrduCulture = CultureInfo.GetCultureInfo("ur-PK");
    public static readonly StringComparer UrduComparer = StringComparer.Create(UrduCulture, CompareOptions.IgnoreCase);

    public static string NormalizeForSearch(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var sb = new StringBuilder(input.Length);
        foreach (var ch in input.Trim())
        {
            // Strip zer, zabar, pesh, tashdeed, and other Arabic/Urdu diacritics
            if ((ch >= '\u064B' && ch <= '\u065F') || ch == '\u0670' || (ch >= '\u06D6' && ch <= '\u06ED'))
                continue;

            var mapped = ch switch
            {
                '\u0643' => '\u06A9', // ك -> ک
                '\u064A' or '\u06D0' or '\u0649' => '\u06CC', // ي / ې / ى -> ی
                '\u0647' or '\u06BE' or '\u06C2' or '\u06C3' => '\u06C1', // ه / ھ / ۂ / ۃ -> ہ
                _ => ch
            };

            sb.Append(char.ToLowerInvariant(mapped));
        }

        return sb.ToString();
    }

    public static bool ContainsNormalized(string? source, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        if (string.IsNullOrWhiteSpace(source)) return false;

        var normSource = NormalizeForSearch(source);
        var normQuery = NormalizeForSearch(query);
        return normSource.Contains(normQuery, StringComparison.Ordinal);
    }
}
