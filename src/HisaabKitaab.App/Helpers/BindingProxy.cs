using System.Windows;

namespace HisaabKitaab.App.Helpers;

/// <summary>
/// Freezable proxy to bind DataGridColumn.Header (which is outside the visual tree) to the ViewModel.
/// </summary>
public class BindingProxy : Freezable
{
    protected override Freezable CreateInstanceCore() => new BindingProxy();

    public object Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(nameof(Data), typeof(object), typeof(BindingProxy), new UIPropertyMetadata(null));
}
