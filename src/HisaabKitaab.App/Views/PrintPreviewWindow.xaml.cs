using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using HisaabKitaab.App.Services;
using HisaabKitaab.Core.Interfaces;
using Wpf.Ui.Controls;

namespace HisaabKitaab.App.Views;

public partial class PrintPreviewWindow : Window
{
    private readonly Func<bool, IReadOnlyList<byte[]>> _renderImages;
    private readonly Func<bool, byte[]> _generatePdf;
    private readonly ILocalizationService _loc;
    private readonly IPdfLauncherService _pdfLauncher;
    private readonly IToastService _toast;
    private readonly string _baseFileName;
    private readonly Action<float>? _onFontSizeChanged;

    private bool _isLandscape = true;
    private float _fontSize = 9.0f;
    private int _renderVersion;

    public static readonly DependencyProperty PageMaxWidthProperty =
        DependencyProperty.Register(nameof(PageMaxWidth), typeof(double), typeof(PrintPreviewWindow), new PropertyMetadata(980d));

    public double PageMaxWidth
    {
        get => (double)GetValue(PageMaxWidthProperty);
        private set => SetValue(PageMaxWidthProperty, value);
    }

    public PrintPreviewWindow(
        Func<bool, IReadOnlyList<byte[]>> renderImages,
        Func<bool, byte[]> generatePdf,
        ILocalizationService loc,
        IPdfLauncherService pdfLauncher,
        IToastService toast,
        string baseFileName,
        string? reportTitle = null,
        bool defaultIsLandscape = true,
        float? initialFontSize = null,
        Action<float>? onFontSizeChanged = null)
    {
        InitializeComponent();
        DataContext = this;

        _renderImages = renderImages;
        _generatePdf = generatePdf;
        _loc = loc;
        _pdfLauncher = pdfLauncher;
        _toast = toast;
        _baseFileName = baseFileName;
        _isLandscape = defaultIsLandscape;
        _onFontSizeChanged = onFontSizeChanged;

        if (onFontSizeChanged is not null)
        {
            _fontSize = Math.Clamp(initialFontSize ?? 9.0f, 6.5f, 18.0f);
            FontSizePanel.Visibility = Visibility.Visible;
            FontSizeValueText.Text = _fontSize.ToString("0.#");
        }

        Title = $"{_loc.GetString("BtnPrintPreview")} — {reportTitle ?? _loc.GetString("NavHisaabRegister")}";
        TitleText.Text = Title;
        OrientationLabel.Text = _loc.GetString("LabelPageOrientation");
        BtnLandscape.Content = _loc.GetString("LabelLandscape");
        BtnPortrait.Content = _loc.GetString("LabelPortrait");
        BtnSavePdf.Content = _loc.GetString("BtnExportPdf");
        BtnPrintExternal.Content = _loc.GetString("BtnOpenExternalPrint");
        BtnClose.Content = _loc.GetString("BtnClose");

        LoadPreview();
    }

    private async void LoadPreview()
    {
        var version = System.Threading.Interlocked.Increment(ref _renderVersion);
        var isLandscape = _isLandscape;

        PageMaxWidth = isLandscape ? 980 : 680;
        BtnLandscape.Appearance = isLandscape ? ControlAppearance.Primary : ControlAppearance.Secondary;
        BtnPortrait.Appearance = isLandscape ? ControlAppearance.Secondary : ControlAppearance.Primary;
        PageCountText.Text = "...";

        var bitmaps = await Task.Run(() =>
        {
            var imageBytesList = _renderImages(isLandscape);
            var list = new List<BitmapImage>(imageBytesList.Count);

            foreach (var bytes in imageBytesList)
            {
                using var ms = new MemoryStream(bytes);
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();
                list.Add(bmp);
            }

            return list;
        });

        if (version != _renderVersion)
            return;

        PagesItemsControl.ItemsSource = bitmaps;
        PageCountText.Text = $"{_loc.GetString("LabelTotalPages")} {bitmaps.Count}";
    }

    private void OnLandscapeClick(object sender, RoutedEventArgs e)
    {
        if (_isLandscape) return;
        _isLandscape = true;
        LoadPreview();
    }

    private void OnPortraitClick(object sender, RoutedEventArgs e)
    {
        if (!_isLandscape) return;
        _isLandscape = false;
        LoadPreview();
    }

    private void OnDecreaseFontClick(object sender, RoutedEventArgs e)
    {
        var next = Math.Max(6.5f, _fontSize - 0.5f);
        if (Math.Abs(next - _fontSize) < 0.01f) return;
        _fontSize = next;
        FontSizeValueText.Text = _fontSize.ToString("0.#");
        _onFontSizeChanged?.Invoke(_fontSize);
        LoadPreview();
    }

    private void OnIncreaseFontClick(object sender, RoutedEventArgs e)
    {
        var next = Math.Min(18.0f, _fontSize + 0.5f);
        if (Math.Abs(next - _fontSize) < 0.01f) return;
        _fontSize = next;
        FontSizeValueText.Text = _fontSize.ToString("0.#");
        _onFontSizeChanged?.Invoke(_fontSize);
        LoadPreview();
    }

    private void OnSavePdfClick(object sender, RoutedEventArgs e)
    {
        var pdf = _generatePdf(_isLandscape);
        var saved = _pdfLauncher.SavePdf(pdf, $"{_baseFileName}_{DateTime.Today:dd-MM-yyyy}.pdf");
        if (!string.IsNullOrEmpty(saved))
        {
            _toast.ShowSuccess(_loc.GetString("MsgPdfSaved"));
        }
    }

    private void OnPrintExternalClick(object sender, RoutedEventArgs e)
    {
        var pdf = _generatePdf(true);
        _pdfLauncher.PreviewPdf(pdf, $"{_baseFileName}_Landscape");
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
