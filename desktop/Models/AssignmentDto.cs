using System.Text.Json.Serialization;

namespace AcademicManager.Desktop.Models;

public sealed class AssignmentDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("subject_id")]
    public long SubjectId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = "ASSIGNMENT";

    [JsonPropertyName("due_date")]
    public DateTime DueDate { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "PENDING";

    [JsonPropertyName("weight")]
    public decimal Weight { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    public string DueDateDisplay => DueDate.ToString("yyyy-MM-dd HH:mm");
}

public sealed class AssignmentCreateRequest
{
    [JsonPropertyName("subject_id")]
    public long SubjectId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = "ASSIGNMENT";

    [JsonPropertyName("due_date")]
    public DateTime DueDate { get; set; }

    [JsonPropertyName("weight")]
    public decimal Weight { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }
}

public sealed class AssignmentUpdateRequest
{
    [JsonPropertyName("subject_id")]
    public long? SubjectId { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("due_date")]
    public DateTime? DueDate { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("weight")]
    public decimal? Weight { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }
}
