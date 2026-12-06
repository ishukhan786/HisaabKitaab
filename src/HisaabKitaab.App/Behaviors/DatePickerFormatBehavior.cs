using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using HisaabKitaab.App.Converters;

namespace HisaabKitaab.App.Behaviors;

/// <summary>
/// Ensures WPF DatePicker controls always display and parse dates in dd-MM-yyyy (Day-Month-Year) format.
/// </summary>
public static class DatePickerFormatBehavior
{
    private const string DateFormat = "dd-MM-yyyy";
    private static readonly string[] ParseFormats =
    [
        "dd-MM-yyyy", "d-M-yyyy", "dd/MM/yyyy", "d/M/yyyy", "dd.MM.yyyy", "d.M.yyyy"
    ];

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
            dp.CalendarClosed += OnCalendarClosed;
            dp.LostKeyboardFocus += OnLostKeyboardFocus;
            dp.DateValidationError += OnDateValidationError;
        }
        else
        {
            dp.Loaded -= OnDatePickerLoaded;
            dp.SelectedDateChanged -= OnSelectedDateChanged;
            dp.CalendarClosed -= OnCalendarClosed;
            dp.LostKeyboardFocus -= OnLostKeyboardFocus;
            dp.DateValidationError -= OnDateValidationError;
        }
    }

    private static void OnDatePickerLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is DatePicker dp)
        {
            dp.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
            {
                AttachTextBoxHandlers(dp);
                ApplyFormattedText(dp);
            });
        }
    }

    private static void OnSelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is DatePicker dp)
            dp.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ApplyFormattedText(dp));
    }

    private static void OnCalendarClosed(object sender, RoutedEventArgs e)
    {
        if (sender is DatePicker dp)
            dp.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ApplyFormattedText(dp));
    }

    private static void OnLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is DatePicker dp && !dp.IsKeyboardFocusWithin)
            dp.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ApplyFormattedText(dp));
    }

    private static void OnDateValidationError(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        if (TryParseDayFirst(e.Text, out var parsed) && sender is DatePicker dp)
        {
            dp.SelectedDate = parsed;
            e.ThrowException = false;
            dp.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ApplyFormattedText(dp));
        }
    }

    private static void AttachTextBoxHandlers(DatePicker dp)
    {
        if (dp.Template?.FindName("PART_TextBox", dp) is not DatePickerTextBox tb)
            return;

        tb.Tag = dp;
        tb.PreviewLostKeyboardFocus -= OnTextBoxPreviewLostKeyboardFocus;
        tb.PreviewLostKeyboardFocus += OnTextBoxPreviewLostKeyboardFocus;
        tb.PreviewKeyDown -= OnTextBoxPreviewKeyDown;
        tb.PreviewKeyDown += OnTextBoxPreviewKeyDown;
    }

    private static void OnTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (sender is DatePickerTextBox tb && tb.Tag is DatePicker dp)
            CommitTypedDate(dp, tb);
    }

    private static void OnTextBoxPreviewLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is DatePickerTextBox tb && tb.Tag is DatePicker dp)
            CommitTypedDate(dp, tb);
    }

    private static void CommitTypedDate(DatePicker dp, DatePickerTextBox tb)
    {
        if (TryParseDayFirst(tb.Text, out var parsed))
        {
            if (dp.SelectedDate?.Date != parsed.Date)
                dp.SelectedDate = parsed;

            var formatted = parsed.ToString(DateFormat, CultureInfo.InvariantCulture);
            if (!string.Equals(tb.Text, formatted, StringComparison.Ordinal))
                tb.Text = formatted;
        }
        else
        {
            ApplyFormattedText(dp);
        }
    }

    private static bool TryParseDayFirst(string? text, out DateTime parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var normalized = MoneyFormatConverter.NormalizeDigits(text.Trim());
        return DateTime.TryParseExact(
            normalized,
            ParseFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out parsed);
    }

    private static void ApplyFormattedText(DatePicker dp)
    {
        if (dp.Template?.FindName("PART_TextBox", dp) is not DatePickerTextBox tb)
            return;

        if (dp.SelectedDate.HasValue)
        {
            var date = dp.SelectedDate.Value.Date;
            if (dp.DisplayDate.Date != date)
                dp.DisplayDate = date;

            var formatted = date.ToString(DateFormat, CultureInfo.InvariantCulture);
            if (!string.Equals(tb.Text, formatted, StringComparison.Ordinal))
                tb.Text = formatted;
        }
    }
}
