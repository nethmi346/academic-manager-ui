namespace AcademicManager.Desktop.Models;

public sealed class AppLocalSettings
{
    public string BaseUrl { get; set; } = "http://localhost:8000/api/v1/";
    public string Theme { get; set; } = "Light";
}
