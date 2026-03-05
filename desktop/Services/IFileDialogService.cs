namespace AcademicManager.Desktop.Services;

public interface IFileDialogService
{
    Task<string?> SaveCsvFileAsync(string defaultFileName);
}
