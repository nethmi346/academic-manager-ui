using System.Text.Json;
using AcademicManager.Desktop.Models;

namespace AcademicManager.Desktop.Services;

public sealed class LocalSettingsService : ILocalSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    public string SettingsPath { get; }

    public LocalSettingsService(string? settingsPath = null)
    {
        SettingsPath = settingsPath ?? BuildDefaultPath();
    }

    public AppLocalSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return new AppLocalSettings();
            }

            var json = File.ReadAllText(SettingsPath);
            var loaded = JsonSerializer.Deserialize<AppLocalSettings>(json, JsonOptions);
            if (loaded is null)
            {
                return new AppLocalSettings();
            }

            loaded.BaseUrl = NormalizeBaseUrl(loaded.BaseUrl);
            loaded.Theme = NormalizeTheme(loaded.Theme);
            return loaded;
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(LocalSettingsService), $"Failed to load settings from {SettingsPath}", ex);
            return new AppLocalSettings();
        }
    }

    public void Save(AppLocalSettings settings)
    {
        try
        {
            settings.BaseUrl = NormalizeBaseUrl(settings.BaseUrl);
            settings.Theme = NormalizeTheme(settings.Theme);

            var dir = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(LocalSettingsService), $"Failed to save settings to {SettingsPath}", ex);
            throw;
        }
    }

    private static string BuildDefaultPath()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(userProfile, ".academic-manager-ui", "settings.json");
    }

    private static string NormalizeTheme(string? theme)
    {
        return string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
    }

    private static string NormalizeBaseUrl(string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return "http://localhost:8000/api/v1/";
        }

        var trimmed = baseUrl.Trim();
        return trimmed.EndsWith("/", StringComparison.Ordinal) ? trimmed : trimmed + "/";
    }
}
