using System.Text.Json.Serialization;

namespace AcademicManager.Desktop.Models;

public sealed class SubjectDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("semester_id")]
    public int SemesterId { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("credits")]
    public int Credits { get; set; }

    [JsonPropertyName("lecturer")]
    public string? Lecturer { get; set; }

    public string DisplayName => $"{Code} - {Name} (ID {Id})";
}

public sealed class SubjectCreateRequest
{
    [JsonPropertyName("semester_id")]
    public int SemesterId { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("credits")]
    public int Credits { get; set; }

    [JsonPropertyName("lecturer")]
    public string? Lecturer { get; set; }
}

public sealed class SubjectUpdateRequest
{
    [JsonPropertyName("semester_id")]
    public int? SemesterId { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("credits")]
    public int? Credits { get; set; }

    [JsonPropertyName("lecturer")]
    public string? Lecturer { get; set; }
}
