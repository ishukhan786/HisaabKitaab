using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace HisaabKitaab.App.Behaviors;

/// <summary>
/// Ensures WPF DatePicker controls always display and parse dates in dd-MM-yyyy format.
/// </summary>
public static class DatePickerFormatBehavior
{
    private const string DateFormat = "dd-MM-yyyy";
    private static readonly string[] ParseFormats = ["dd-MM-yyyy", "d-M-yyyy", "dd/MM/yyyy", "d/M/yyyy"];

    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(DatePickerFormatBehavior),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DatePicker dp) return;

        if ((bool)e.NewValue)
        {
            dp.Loaded += OnDatePickerLoaded;
            dp.SelectedDateChanged += OnSelectedDateChanged;
            dp.DateValidationError += OnDateValidationError;
        }
        else
        {
            dp.Loaded -= OnDatePickerLoaded;
            dp.SelectedDateChanged -= OnSelectedDateChanged;
            dp.DateValidationError -= OnDateValidationError;
        }
    }

    private static void OnDatePickerLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is DatePicker dp)
            ApplyFormattedText(dp);
    }

    private static void OnSelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is DatePicker dp)
            dp.Dispatcher.BeginInvoke(() => ApplyFormattedText(dp));
    }

    private static void OnDateValidationError(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        if (DateTime.TryParseExact(e.Text?.Trim(), ParseFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            && sender is DatePicker dp)
        {
            dp.SelectedDate = parsed;
            e.ThrowException = false;
        }
    }

    private static void ApplyFormattedText(DatePicker dp)
    {
        if (dp.Template?.FindName("PART_TextBox", dp) is not DatePickerTextBox tb)
            return;

        if (dp.SelectedDate.HasValue)
        {
            var formatted = dp.SelectedDate.Value.ToString(DateFormat, CultureInfo.InvariantCulture);
            if (!string.Equals(tb.Text, formatted, StringComparison.Ordinal))
                tb.Text = formatted;
        }
    }
}
