using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Text;
using System.Windows;
using System.Windows.Media;
using HisaabKitaab.Core.Enums;
using HisaabKitaab.Core.Interfaces;

namespace HisaabKitaab.App.Services;

public class LocalizationService : ILocalizationService, INotifyPropertyChanged
{
    private static readonly char[] UrduDigits = ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];

    private readonly ResourceManager _resourceManager =
        new("HisaabKitaab.App.Resources.Strings", typeof(LocalizationService).Assembly);

    private readonly CultureInfo _culture;
    private bool _useUrduNumerals;

    public bool UseUrduNumerals
    {
        get => _useUrduNumerals;
        set
        {
            _useUrduNumerals = value;
            Converters.DigitFormatHelper.UseUrduNumerals = value;
        }
    }
    public AppFont CurrentFont { get; private set; } = AppFont.Nastaliq;

    public event EventHandler? FormattingChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public LocalizationService()
    {
        _culture = (CultureInfo)CultureInfo.GetCultureInfo("ur-PK").Clone();
        _culture.DateTimeFormat.ShortDatePattern = "dd-MM-yyyy";
        _culture.DateTimeFormat.DateSeparator = "-";

        CultureInfo.DefaultThreadCurrentCulture = _culture;
        CultureInfo.DefaultThreadCurrentUICulture = _culture;
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _culture;
    }

    public string this[string key] => GetString(key);

    public void SetFont(AppFont font)
    {
        CurrentFont = font;
        if (Application.Current is not null)
        {
            Application.Current.Resources["AppFontFamily"] = new FontFamily("Calibri");
        }

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentFont)));
        FormattingChanged?.Invoke(this, EventArgs.Empty);
    }

    public void NotifyFormattingChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        FormattingChanged?.Invoke(this, EventArgs.Empty);
    }

    public string GetString(string key)
    {
        return _resourceManager.GetString(key, _culture) ?? key;
    }

    public string FormatNumber(decimal value, string format = "N0")
    {
        var rounded = Math.Round(value, 0, MidpointRounding.AwayFromZero);
        var text = rounded.ToString(format, CultureInfo.InvariantCulture);
        return UseUrduNumerals ? ToUrduNumerals(text) : text;
    }

    public string FormatInt(int value)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);
        return UseUrduNumerals ? ToUrduNumerals(text) : text;
    }

    public string FormatDate(DateTime date)
    {
        var day = date.ToString("dd", CultureInfo.InvariantCulture);
        var month = date.ToString("MM", CultureInfo.InvariantCulture);
        var year = date.ToString("yyyy", CultureInfo.InvariantCulture);
        var text = $"\u200E{day}\u200E-\u200E{month}\u200E-\u200E{year}\u200E";
        return UseUrduNumerals ? ToUrduNumerals(text) : text;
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
