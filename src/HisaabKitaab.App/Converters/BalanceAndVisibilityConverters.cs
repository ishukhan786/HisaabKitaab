using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace HisaabKitaab.App.Converters;

public class BalanceToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is decimal d)
        {
            if (d > 0) return Application.Current.TryFindResource("BanamBrush") ?? Brushes.IndianRed;
            if (d < 0) return Application.Current.TryFindResource("JamaBrush") ?? Brushes.SeaGreen;
        }
        return Application.Current.TryFindResource("TextSecondaryBrush") ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class NullToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        var isNull = value is null;
        if (Invert) isNull = !isNull;
        return isNull ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
