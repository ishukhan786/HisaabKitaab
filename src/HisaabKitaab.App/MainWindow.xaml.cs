using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Animation;
using HisaabKitaab.App.Services;
using HisaabKitaab.App.ViewModels;
using HisaabKitaab.Core.Interfaces;
using Wpf.Ui.Controls;

namespace HisaabKitaab.App;

public partial class MainWindow : Window
{
    private readonly Snackbar _snackbar;
    private readonly ILocalizationService _loc;

    public MainWindow(MainWindowViewModel viewModel, IToastService toastService, ILocalizationService loc)
    {
        InitializeComponent();
        DataContext = viewModel;
        _loc = loc;

        _snackbar = new Snackbar(RootSnackbarPresenter);

        if (toastService is ToastService ts)
        {
            ts.ToastRequested += (_, msg) => Dispatcher.Invoke(() => ShowToast(msg));
        }

        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainWindowViewModel.CurrentViewModel)) return;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(0.35, 1.0, TimeSpan.FromMilliseconds(130)) { EasingFunction = ease };
        var slide = new DoubleAnimation(-10, 0, TimeSpan.FromMilliseconds(130)) { EasingFunction = ease };

        PageHost.BeginAnimation(OpacityProperty, fade);
        PageSlideTransform.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, slide);
    }

    private void ShowToast(ToastMessage msg)
    {
        _snackbar.Appearance = msg.Severity switch
        {
            ToastSeverity.Success => ControlAppearance.Success,
            ToastSeverity.Error => ControlAppearance.Danger,
            ToastSeverity.Warning => ControlAppearance.Caution,
            _ => ControlAppearance.Info
        };
        _snackbar.Title = msg.Severity switch
        {
            ToastSeverity.Success => _loc.GetString("ToastSuccess"),
            ToastSeverity.Error => _loc.GetString("ToastError"),
            ToastSeverity.Warning => _loc.GetString("ToastWarning"),
            _ => _loc.GetString("ToastInfo")
        };
        _snackbar.Content = msg.Message;
        _snackbar.Timeout = TimeSpan.FromSeconds(3);
        _snackbar.Show();
    }
}
