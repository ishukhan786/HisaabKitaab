using CommunityToolkit.Mvvm.ComponentModel;

namespace HisaabKitaab.App.ViewModels;

public partial class CustomerLedgerRowViewModel : ObservableObject
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int SortOrder { get; set; }
    public bool IsNewDraft { get; set; }

    [ObservableProperty]
    private DateTime _date = DateTime.Today;

    [ObservableProperty]
    private string _details = string.Empty;

    [ObservableProperty]
    private decimal _banam;

    [ObservableProperty]
    private decimal _jama;

    [ObservableProperty]
    private decimal _baqaya;
}
