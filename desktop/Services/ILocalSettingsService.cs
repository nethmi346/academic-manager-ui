using AcademicManager.Desktop.Models;

namespace AcademicManager.Desktop.Services;

public interface ILocalSettingsService
{
    AppLocalSettings Load();
    void Save(AppLocalSettings settings);
    string SettingsPath { get; }
}
