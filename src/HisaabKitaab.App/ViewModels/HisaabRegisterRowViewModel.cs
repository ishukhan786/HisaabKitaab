using CommunityToolkit.Mvvm.ComponentModel;

namespace HisaabKitaab.App.ViewModels;

public partial class HisaabRegisterRowViewModel : ObservableObject
{
    public int Id { get; set; }
    public bool IsNewDraft { get; set; }

    [ObservableProperty]
    private int _serialNo;

    [ObservableProperty]
    private DateTime _date = DateTime.Today;

    [ObservableProperty]
    private string _sender = string.Empty;

    [ObservableProperty]
    private string _receiver = string.Empty;

    [ObservableProperty]
    private string _address = string.Empty;

    [ObservableProperty]
    private decimal _baqaya;

    [ObservableProperty]
    private string? _baqayaNote;

    [ObservableProperty]
    private decimal _dirham;

    [ObservableProperty]
    private decimal _pkr;
}
