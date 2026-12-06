using System.Globalization;
using System.Text.RegularExpressions;

namespace HisaabKitaab.Core.Helpers;

public static partial class BaqayaTextHelper
{
    [GeneratedRegex(@"-?\d+(?:\.\d+)?")]
    private static partial Regex NumberRegex();

    public static (decimal Amount, string? Note) Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return (0m, null);

        var trimmed = input.Trim();
        var western = ToWesternDigits(trimmed).Replace(",", string.Empty);

        var match = NumberRegex().Match(western);
        decimal amount = 0m;
        if (match.Success)
        {
            decimal.TryParse(match.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
        }

        // If the entire trimmed input was just a pure number, no note is needed.
        var isPureNumber = decimal.TryParse(western, NumberStyles.Number, CultureInfo.InvariantCulture, out _);
        return (amount, isPureNumber ? null : trimmed);
    }

    public static string ToWesternDigits(string input)
    {
        var chars = input.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = chars[i] switch
            {
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (chars[i] - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (chars[i] - '\u0660')),
                _ => chars[i]
            };
        }

        return new string(chars);
    }
}
