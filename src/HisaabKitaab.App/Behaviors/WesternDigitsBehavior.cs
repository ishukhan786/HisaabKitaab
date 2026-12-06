using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HisaabKitaab.App.Behaviors;

/// <summary>
/// Attached behavior that automatically converts Urdu/Arabic-Indic digits (۰-۹ / ٠-٩)
/// to Western digits (0-9) as the user types or pastes, even when the Windows keyboard is in Urdu.
/// </summary>
public static class WesternDigitsBehavior
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(WesternDigitsBehavior),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);

    public static void RegisterGlobalHandler()
    {
        EventManager.RegisterClassHandler(
            typeof(TextBox),
            UIElement.PreviewTextInputEvent,
            new TextCompositionEventHandler(OnPreviewTextInput),
            handledEventsToo: false);

        EventManager.RegisterClassHandler(
            typeof(TextBox),
            DataObject.PastingEvent,
            new DataObjectPastingEventHandler(OnPaste),
            handledEventsToo: false);
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox tb) return;

        if ((bool)e.NewValue)
        {
            tb.PreviewTextInput += OnPreviewTextInput;
            DataObject.AddPastingHandler(tb, OnPaste);
        }
        else
        {
            tb.PreviewTextInput -= OnPreviewTextInput;
            DataObject.RemovePastingHandler(tb, OnPaste);
        }
    }

    private static void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox tb || string.IsNullOrEmpty(e.Text)) return;

        var converted = ToWesternDigits(e.Text, out var changed);
        if (!changed) return;

        e.Handled = true;
        InsertText(tb, converted);
    }

    private static void OnPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox tb) return;
        if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText)) return;

        var text = e.DataObject.GetData(DataFormats.UnicodeText) as string;
        if (string.IsNullOrEmpty(text)) return;

        var converted = ToWesternDigits(text, out var changed);
        if (!changed) return;

        e.CancelCommand();
        InsertText(tb, converted);
    }

    private static void InsertText(TextBox tb, string text)
    {
        var start = tb.SelectionStart;
        var length = tb.SelectionLength;
        var current = tb.Text ?? string.Empty;

        tb.Text = current.Remove(start, length).Insert(start, text);
        tb.CaretIndex = start + text.Length;
    }

    private static string ToWesternDigits(string input, out bool changed)
    {
        changed = false;
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (ch is >= '\u06F0' and <= '\u06F9') // Urdu / Eastern Arabic
            {
                sb.Append((char)('0' + (ch - '\u06F0')));
                changed = true;
            }
            else if (ch is >= '\u0660' and <= '\u0669') // Arabic-Indic
            {
                sb.Append((char)('0' + (ch - '\u0660')));
                changed = true;
            }
            else if (ch == '\u066B' || ch == '٫') // Arabic decimal separator
            {
                sb.Append('.');
                changed = true;
            }
            else
            {
                sb.Append(ch);
            }
        }
        return sb.ToString();
    }
}
