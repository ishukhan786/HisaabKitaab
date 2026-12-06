using System.Globalization;
using System.Windows;
using System.Windows.Data;
using HisaabKitaab.App.Services;
using HisaabKitaab.Core.Interfaces;

namespace HisaabKitaab.App.Converters;

public static class DigitFormatHelper
{
    public static bool UseUrduNumerals =>
        (Application.Current as App)?.Services?.GetService(typeof(ILocalizationService)) is ILocalizationService loc
        && loc.UseUrduNumerals;
}

public class MoneyFormatConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = value switch
        {
            decimal d => Math.Round(d, 0, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture),
            int i => i.ToString("N0", CultureInfo.InvariantCulture),
            _ => value?.ToString() ?? string.Empty
        };

        return DigitFormatHelper.UseUrduNumerals ? LocalizationService.ToUrduNumerals(text) : text;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string s)
        {
            var normalized = NormalizeDigits(s);
            if (decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                return d;
        }
        return 0m;
    }

    public static string NormalizeDigits(string input)
    {
        var chars = input.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '۰' and <= '۹')
                chars[i] = (char)('0' + (chars[i] - '۰'));
        }
        return new string(chars);
    }
}

public class DateFormatConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DateTime dt)
        {
            var text = dt.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
            return DigitFormatHelper.UseUrduNumerals ? LocalizationService.ToUrduNumerals(text) : text;
        }
        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string s)
        {
            var normalized = MoneyFormatConverter.NormalizeDigits(s.Trim());
            if (DateTime.TryParseExact(normalized, ["dd-MM-yyyy", "dd/MM/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt;
            if (DateTime.TryParse(normalized, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                return dt;
        }
        return DateTime.Today;
    }
}

/// <summary>
/// Parses both Western (0-9) and Urdu (۰-۹) digits in input TextBoxes without fighting typing.
/// </summary>
public class FlexibleDecimalConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is decimal d)
        {
            if (d == 0m) return string.Empty;
            return Math.Round(d, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
        }
        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string s)
        {
            var trimmed = s.Trim();
            if (string.IsNullOrEmpty(trimmed)) return 0m;
            var normalized = MoneyFormatConverter.NormalizeDigits(trimmed);
            if (decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                return Math.Round(d, 0, MidpointRounding.AwayFromZero);
        }
        return 0m;
    }
}

/// <summary>
/// Parses decimal values (such as exchange rates and charges) while preserving decimal points and trailing zeros during typing.
/// </summary>
public class FlexibleRateConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is decimal d)
        {
            if (d == 0m) return string.Empty;
            return d.ToString("0.####", CultureInfo.InvariantCulture);
        }
        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string s)
        {
            var trimmed = s.Trim();
            if (string.IsNullOrEmpty(trimmed)) return 0m;
            var normalized = MoneyFormatConverter.NormalizeDigits(trimmed);
            if (normalized.EndsWith(".", StringComparison.Ordinal) ||
                (normalized.Contains('.') && normalized.EndsWith("0", StringComparison.Ordinal)))
            {
                return System.Windows.Data.Binding.DoNothing;
            }
            if (decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                return d;
            return System.Windows.Data.Binding.DoNothing;
        }
        return 0m;
    }
}
