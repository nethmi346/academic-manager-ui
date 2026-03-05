using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace AcademicManager.Desktop.Services;

public sealed class FileDialogService : IFileDialogService
{
    public async Task<string?> SaveCsvFileAsync(string defaultFileName)
    {
        var lifetime = Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        var owner = lifetime?.MainWindow;
        if (owner is null)
        {
            UiLog.Error(nameof(FileDialogService), "Main window is not available for SaveFileDialog.");
            return null;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export CSV",
            InitialFileName = defaultFileName,
            Filters =
            {
                new FileDialogFilter
                {
                    Name = "CSV files",
                    Extensions = { "csv" }
                },
                new FileDialogFilter
                {
                    Name = "All files",
                    Extensions = { "*" }
                }
            }
        };

        return await dialog.ShowAsync(owner);
    }
}
