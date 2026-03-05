using System.Text.Json.Serialization;

namespace AcademicManager.Desktop.Models;

public sealed class SemesterGpaResponseDto
{
    [JsonPropertyName("semester_gpa")]
    public decimal SemesterGpa { get; set; }
}

public sealed class CgpaResponseDto
{
    [JsonPropertyName("cgpa")]
    public decimal Cgpa { get; set; }
}
