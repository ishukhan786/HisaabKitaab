using HisaabKitaab.Core.Enums;
using HisaabKitaab.Core.Interfaces;

namespace HisaabKitaab.App.Services;

public class NavigationService : INavigationService
{
    public NavigationPage CurrentPage { get; private set; } = NavigationPage.Dashboard;
    public event EventHandler<NavigationPage>? PageChanged;

    public void NavigateTo(NavigationPage page)
    {
        CurrentPage = page;
        PageChanged?.Invoke(this, page);
    }
}

public enum ToastSeverity
{
    Info,
    Success,
    Warning,
    Error
}

public record ToastMessage(string Message, ToastSeverity Severity);

public class ToastService : IToastService
{
    public event EventHandler<ToastMessage>? ToastRequested;

    public void ShowSuccess(string message) => ToastRequested?.Invoke(this, new ToastMessage(message, ToastSeverity.Success));
    public void ShowError(string message) => ToastRequested?.Invoke(this, new ToastMessage(message, ToastSeverity.Error));
    public void ShowInfo(string message) => ToastRequested?.Invoke(this, new ToastMessage(message, ToastSeverity.Info));
    public void ShowWarning(string message) => ToastRequested?.Invoke(this, new ToastMessage(message, ToastSeverity.Warning));
}
