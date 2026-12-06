using CommunityToolkit.Mvvm.ComponentModel;

namespace HisaabKitaab.App.ViewModels;

public partial class PlaceholderPageViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private string _description;

    [ObservableProperty]
    private string _phaseBadge;

    public PlaceholderPageViewModel(string title, string description, string phaseBadge)
    {
        _title = title;
        _description = description;
        _phaseBadge = phaseBadge;
    }
}
