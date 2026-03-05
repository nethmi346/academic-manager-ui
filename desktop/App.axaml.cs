using AcademicManager.Desktop.Services;
using AcademicManager.Desktop.ViewModels;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace AcademicManager.Desktop;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        RegisterGlobalExceptionLogging();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var localSettingsService = new LocalSettingsService();
            var localSettings = localSettingsService.Load();
            ApplyTheme(localSettings.Theme);

            var apiClient = new ApiClient(localSettings.BaseUrl);
            var dialogService = new DialogService();
            var fileDialogService = new FileDialogService();

            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(
                    apiClient,
                    dialogService,
                    fileDialogService,
                    localSettingsService)
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ApplyTheme(string theme)
    {
        if (Current is null)
        {
            return;
        }

        Current.RequestedThemeVariant = string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase)
            ? ThemeVariant.Dark
            : ThemeVariant.Light;
    }

    private static void RegisterGlobalExceptionLogging()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                UiLog.Error(nameof(AppDomain), "Unhandled exception", ex);
                return;
            }

            UiLog.Error(nameof(AppDomain), "Unhandled non-exception object thrown.");
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            UiLog.Error(nameof(TaskScheduler), "Unobserved task exception", args.Exception);
            args.SetObserved();
        };
    }
}
