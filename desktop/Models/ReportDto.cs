using System.Text.Json.Serialization;

namespace AcademicManager.Desktop.Models;

public sealed class SemesterGpaReportResponseDto
{
    [JsonPropertyName("semester_gpa")]
    public decimal SemesterGpa { get; set; }

    [JsonPropertyName("subjects")]
    public List<SemesterGpaSubjectDto> Subjects { get; set; } = [];
}

public sealed class SemesterGpaSubjectDto
{
    [JsonPropertyName("subject_id")]
    public long SubjectId { get; set; }

    [JsonPropertyName("final_mark")]
    public decimal FinalMark { get; set; }

    [JsonPropertyName("grade")]
    public string Grade { get; set; } = string.Empty;

    [JsonPropertyName("grade_point")]
    public decimal GradePoint { get; set; }
}

public sealed class SubjectPerformanceItemDto
{
    [JsonPropertyName("subject_id")]
    public long SubjectId { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("final_mark")]
    public decimal FinalMark { get; set; }

    [JsonPropertyName("grade")]
    public string Grade { get; set; } = string.Empty;

    [JsonPropertyName("grade_point")]
    public decimal GradePoint { get; set; }
}

public sealed class AssignmentStatusReportDto
{
    [JsonPropertyName("semester_id")]
    public int SemesterId { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("pending")]
    public int Pending { get; set; }

    [JsonPropertyName("completed")]
    public int Completed { get; set; }

    [JsonPropertyName("overdue")]
    public int Overdue { get; set; }
}
