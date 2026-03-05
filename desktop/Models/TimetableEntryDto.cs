using System.Text.Json.Serialization;

namespace AcademicManager.Desktop.Models;

public sealed class TimetableEntryDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("semester_id")]
    public int SemesterId { get; set; }

    [JsonPropertyName("day_of_week")]
    public int DayOfWeek { get; set; }

    [JsonPropertyName("start_time")]
    public string StartTime { get; set; } = "09:00";

    [JsonPropertyName("end_time")]
    public string EndTime { get; set; } = "10:00";

    [JsonPropertyName("subject_id")]
    public long? SubjectId { get; set; }

    [JsonPropertyName("location")]
    public string? Location { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}

public sealed class TimetableCreateRequest
{
    [JsonPropertyName("semester_id")]
    public int SemesterId { get; set; }

    [JsonPropertyName("day_of_week")]
    public int DayOfWeek { get; set; }

    [JsonPropertyName("start_time")]
    public string StartTime { get; set; } = "09:00";

    [JsonPropertyName("end_time")]
    public string EndTime { get; set; } = "10:00";

    [JsonPropertyName("subject_id")]
    public long? SubjectId { get; set; }

    [JsonPropertyName("location")]
    public string? Location { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}

public sealed class TimetableUpdateRequest
{
    [JsonPropertyName("semester_id")]
    public int? SemesterId { get; set; }

    [JsonPropertyName("day_of_week")]
    public int? DayOfWeek { get; set; }

    [JsonPropertyName("start_time")]
    public string? StartTime { get; set; }

    [JsonPropertyName("end_time")]
    public string? EndTime { get; set; }

    [JsonPropertyName("subject_id")]
    public long? SubjectId { get; set; }

    [JsonPropertyName("location")]
    public string? Location { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}
