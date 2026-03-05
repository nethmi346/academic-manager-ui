using System.Text.Json.Serialization;

namespace AcademicManager.Desktop.Models;

public sealed class MarkDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("subject_id")]
    public long SubjectId { get; set; }

    [JsonPropertyName("component")]
    public string Component { get; set; } = "QUIZ";

    [JsonPropertyName("score")]
    public decimal Score { get; set; }

    [JsonPropertyName("weight")]
    public decimal Weight { get; set; }
}

public sealed class MarkUpsertRequest
{
    [JsonPropertyName("subject_id")]
    public long SubjectId { get; set; }

    [JsonPropertyName("component")]
    public string Component { get; set; } = "QUIZ";

    [JsonPropertyName("score")]
    public decimal Score { get; set; }

    [JsonPropertyName("weight")]
    public decimal Weight { get; set; }
}
