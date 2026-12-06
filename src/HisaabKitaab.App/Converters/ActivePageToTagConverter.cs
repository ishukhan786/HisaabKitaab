using System.Globalization;
using System.Windows.Data;
using HisaabKitaab.Core.Enums;

namespace HisaabKitaab.App.Converters;

public class ActivePageToTagConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is NavigationPage active && parameter is NavigationPage target && active == target)
            return "Active";
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
