using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AcademicManager.Desktop.Models;

namespace AcademicManager.Desktop.Services;

public sealed class ApiClient
{
    public const string DefaultBaseUrl = "http://localhost:8000/api/v1/";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private readonly HttpClient _httpClient;
    private readonly bool _debugEnabled;

    public string BaseUrl => _httpClient.BaseAddress?.ToString() ?? DefaultBaseUrl;

    public ApiClient(string? baseUrl = null)
    {
        _httpClient = new HttpClient();
        SetBaseUrl(baseUrl ?? DefaultBaseUrl);

        _debugEnabled = ParseDebugFlag();
        if (_debugEnabled)
        {
            Console.WriteLine("[ApiClient] Debug logging enabled (ACADEMIC_UI_API_DEBUG).\n");
        }
    }

    public void SetBaseUrl(string baseUrl)
    {
        var normalized = NormalizeBaseUrl(baseUrl);
        _httpClient.BaseAddress = new Uri(normalized);
    }

    public static string NormalizeBaseUrl(string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return DefaultBaseUrl;
        }

        var trimmed = baseUrl.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            throw new ArgumentException($"Invalid base URL: {baseUrl}");
        }

        var normalized = uri.ToString();
        return normalized.EndsWith("/", StringComparison.Ordinal) ? normalized : normalized + "/";
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "health");
            var body = await SendAndReadAsync(request, cancellationToken, throwOnNonSuccess: false);
            return ParseHealthStatus(body);
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> HealthCheckAtAsync(string baseUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            var normalized = NormalizeBaseUrl(baseUrl);
            using var client = new HttpClient
            {
                BaseAddress = new Uri(normalized)
            };

            using var request = new HttpRequestMessage(HttpMethod.Get, "health");
            using var response = await client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            return ParseHealthStatus(body);
        }
        catch
        {
            return false;
        }
    }

    public async Task<decimal> GetSemesterGpaAsync(
        int semesterId,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"gpa/semester/{semesterId}");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<SemesterGpaResponseDto>(body, JsonOptions);
        if (result is null)
        {
            throw new InvalidOperationException("API returned empty semester GPA response.");
        }

        return result.SemesterGpa;
    }

    public async Task<decimal> GetCgpaAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "cgpa");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<CgpaResponseDto>(body, JsonOptions);
        if (result is null)
        {
            throw new InvalidOperationException("API returned empty CGPA response.");
        }

        return result.Cgpa;
    }

    public async Task<IReadOnlyList<SemesterDto>> GetSemestersAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "semesters");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<List<SemesterDto>>(body, JsonOptions);
        return result ?? [];
    }

    public async Task<SemesterDto?> GetCurrentSemesterAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "semesters/current");
            var body = await SendAndReadAsync(request, cancellationToken);
            return JsonSerializer.Deserialize<SemesterDto>(body, JsonOptions);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed)
        {
            UiLog.Error(nameof(ApiClient), "GET /semesters/current is unavailable. Falling back to /semesters and selecting is_current=true.");
            var semesters = await GetSemestersAsync(cancellationToken);
            return semesters.FirstOrDefault(x => x.IsCurrent);
        }
    }

    public Task<SemesterDto> CreateSemesterAsync(
        SemesterCreateRequest payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<SemesterCreateRequest, SemesterDto>(
            HttpMethod.Post,
            "semesters",
            payload,
            cancellationToken);
    }

    public Task<SemesterDto> UpdateSemesterAsync(
        long semesterId,
        SemesterUpdateRequest payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<SemesterUpdateRequest, SemesterDto>(
            HttpMethod.Put,
            $"semesters/{semesterId}",
            payload,
            cancellationToken);
    }

    public async Task DeleteSemesterAsync(long semesterId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"semesters/{semesterId}");
        await SendAndReadAsync(request, cancellationToken);
    }

    public async Task SetCurrentSemesterAsync(long semesterId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"semesters/{semesterId}/set-current");
            await SendAndReadAsync(request, cancellationToken);
            return;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed)
        {
            UiLog.Error(nameof(ApiClient), "POST /semesters/{id}/set-current is unavailable. Falling back to PUT /semesters/{id} is_current=true.");
            try
            {
                await UpdateSemesterAsync(
                    semesterId,
                    new SemesterUpdateRequest
                    {
                        IsCurrent = true
                    },
                    cancellationToken);
                return;
            }
            catch (Exception inner)
            {
                throw new NotSupportedException(
                    "TODO: Backend does not currently support setting current semester via API. " +
                    "Implement /semesters/{id}/set-current or semester update endpoints.",
                    inner);
            }
        }
    }

    public async Task<SemesterGpaReportResponseDto> GetSemesterGpaReportAsync(
        int semesterId,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"reports/semester-gpa?semester_id={semesterId}");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<SemesterGpaReportResponseDto>(body, JsonOptions);
        if (result is null)
        {
            throw new InvalidOperationException("API returned empty semester GPA report response.");
        }

        return result;
    }

    public async Task<IReadOnlyList<SubjectPerformanceItemDto>> GetSubjectPerformanceReportAsync(
        int semesterId,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"reports/subject-performance?semester_id={semesterId}");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<List<SubjectPerformanceItemDto>>(body, JsonOptions);
        return result ?? [];
    }

    public async Task<AssignmentStatusReportDto> GetAssignmentStatusReportAsync(
        int semesterId,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"reports/assignment-status?semester_id={semesterId}");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<AssignmentStatusReportDto>(body, JsonOptions);
        if (result is null)
        {
            throw new InvalidOperationException("API returned empty assignment status report response.");
        }

        return result;
    }

    public async Task<IReadOnlyList<AssignmentDto>> GetOverdueDeadlinesAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "deadlines/overdue");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<List<AssignmentDto>>(body, JsonOptions);
        return result ?? [];
    }

    public async Task<IReadOnlyList<AssignmentDto>> GetUpcomingDeadlinesAsync(
        int days = 14,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"deadlines/upcoming?days={days}");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<List<AssignmentDto>>(body, JsonOptions);
        return result ?? [];
    }

    public async Task<IReadOnlyList<TimetableEntryDto>> GetTodayTimetableAsync(
        int semesterId = 1,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "timetable/today");
            var body = await SendAndReadAsync(request, cancellationToken);

            var result = JsonSerializer.Deserialize<List<TimetableEntryDto>>(body, JsonOptions);
            return result ?? [];
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed or HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
        {
            UiLog.Error(nameof(ApiClient), "GET /timetable/today is unavailable. Falling back to /timetable?semester_id=... filtering by today.");
            var full = await GetTimetableAsync(semesterId, cancellationToken);
            return FilterForToday(full);
        }
        catch (JsonException ex)
        {
            UiLog.Error(nameof(ApiClient), "GET /timetable/today returned unexpected JSON. Falling back to /timetable?semester_id=...", ex);
            var full = await GetTimetableAsync(semesterId, cancellationToken);
            return FilterForToday(full);
        }
    }

    public async Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(
        int? semesterId = null,
        CancellationToken cancellationToken = default)
    {
        var path = semesterId is null ? "subjects" : $"subjects?semester_id={semesterId.Value}";
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<List<SubjectDto>>(body, JsonOptions);
        return result ?? [];
    }

    public Task<SubjectDto> CreateSubjectAsync(
        SubjectCreateRequest payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<SubjectCreateRequest, SubjectDto>(
            HttpMethod.Post,
            "subjects",
            payload,
            cancellationToken);
    }

    public Task<SubjectDto> UpdateSubjectAsync(
        long subjectId,
        SubjectUpdateRequest payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<SubjectUpdateRequest, SubjectDto>(
            HttpMethod.Put,
            $"subjects/{subjectId}",
            payload,
            cancellationToken);
    }

    public async Task DeleteSubjectAsync(long subjectId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"subjects/{subjectId}");
        await SendAndReadAsync(request, cancellationToken);
    }

    public async Task<IReadOnlyList<AssignmentDto>> GetAssignmentsAsync(
        long? subjectId = null,
        string? status = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var parts = new List<string>();
        if (subjectId is not null)
        {
            parts.Add($"subject_id={subjectId.Value}");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            parts.Add($"status={Uri.EscapeDataString(status)}");
        }

        if (from is not null)
        {
            parts.Add($"from={Uri.EscapeDataString(from.Value.ToString("yyyy-MM-ddTHH:mm:ss"))}");
        }

        if (to is not null)
        {
            parts.Add($"to={Uri.EscapeDataString(to.Value.ToString("yyyy-MM-ddTHH:mm:ss"))}");
        }

        var path = parts.Count == 0 ? "assignments" : $"assignments?{string.Join("&", parts)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<List<AssignmentDto>>(body, JsonOptions);
        return result ?? [];
    }

    public Task<AssignmentDto> CreateAssignmentAsync(
        AssignmentCreateRequest payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<AssignmentCreateRequest, AssignmentDto>(
            HttpMethod.Post,
            "assignments",
            payload,
            cancellationToken);
    }

    public Task<AssignmentDto> UpdateAssignmentAsync(
        long assignmentId,
        AssignmentUpdateRequest payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<AssignmentUpdateRequest, AssignmentDto>(
            HttpMethod.Put,
            $"assignments/{assignmentId}",
            payload,
            cancellationToken);
    }

    public async Task DeleteAssignmentAsync(long assignmentId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"assignments/{assignmentId}");
        await SendAndReadAsync(request, cancellationToken);
    }

    public async Task<IReadOnlyList<MarkDto>> GetMarksAsync(
        long? subjectId = null,
        CancellationToken cancellationToken = default)
    {
        var path = subjectId is null ? "marks" : $"marks?subject_id={subjectId.Value}";
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<List<MarkDto>>(body, JsonOptions);
        return result ?? [];
    }

    public async Task<IReadOnlyList<MarkDto>> UpsertMarksAsync(
        IReadOnlyList<MarkUpsertRequest> payload,
        CancellationToken cancellationToken = default)
    {
        var body = await SendJsonCollectionAsync<MarkUpsertRequest>(
            HttpMethod.Put,
            "marks",
            payload,
            cancellationToken);

        var result = JsonSerializer.Deserialize<List<MarkDto>>(body, JsonOptions);
        return result ?? [];
    }

    public Task DeleteMarkAsync(long markId, CancellationToken cancellationToken = default)
    {
        _ = markId;
        _ = cancellationToken;
        throw new NotSupportedException("TODO: Backend does not currently provide DELETE /marks/{id}. Delete is not supported for marks yet.");
    }

    public async Task<IReadOnlyList<TimetableEntryDto>> GetTimetableAsync(
        int semesterId = 1,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"timetable?semester_id={semesterId}");
        var body = await SendAndReadAsync(request, cancellationToken);

        var result = JsonSerializer.Deserialize<List<TimetableEntryDto>>(body, JsonOptions);
        return result ?? [];
    }

    public Task<TimetableEntryDto> CreateTimetableEntryAsync(
        TimetableCreateRequest payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<TimetableCreateRequest, TimetableEntryDto>(
            HttpMethod.Post,
            "timetable",
            payload,
            cancellationToken);
    }

    public Task<TimetableEntryDto> UpdateTimetableEntryAsync(
        long entryId,
        TimetableUpdateRequest payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<TimetableUpdateRequest, TimetableEntryDto>(
            HttpMethod.Put,
            $"timetable/{entryId}",
            payload,
            cancellationToken);
    }

    public async Task DeleteTimetableEntryAsync(long entryId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"timetable/{entryId}");
        await SendAndReadAsync(request, cancellationToken);
    }

    private async Task<TResponse> SendJsonAsync<TRequest, TResponse>(
        HttpMethod method,
        string path,
        TRequest payload,
        CancellationToken cancellationToken)
    {
        if (_debugEnabled)
        {
            Console.WriteLine($"[ApiClient] payload {method.Method} {path}: {JsonSerializer.Serialize(payload, JsonOptions)}");
        }

        using var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };

        var body = await SendAndReadAsync(request, cancellationToken);
        var result = JsonSerializer.Deserialize<TResponse>(body, JsonOptions);
        if (result is null)
        {
            throw new InvalidOperationException("API returned empty response body.");
        }

        return result;
    }

    private async Task<string> SendJsonCollectionAsync<TRequest>(
        HttpMethod method,
        string path,
        IReadOnlyList<TRequest> payload,
        CancellationToken cancellationToken)
    {
        if (_debugEnabled)
        {
            Console.WriteLine($"[ApiClient] payload {method.Method} {path}: {JsonSerializer.Serialize(payload, JsonOptions)}");
        }

        using var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };

        return await SendAndReadAsync(request, cancellationToken);
    }

    private async Task<string> SendAndReadAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken,
        bool throwOnNonSuccess = true)
    {
        var method = request.Method.Method;
        var path = request.RequestUri?.ToString() ?? "(null)";

        if (_debugEnabled)
        {
            Console.WriteLine($"[ApiClient] --> {method} {path}");
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (_debugEnabled)
        {
            Console.WriteLine($"[ApiClient] <-- {(int)response.StatusCode} {response.StatusCode} {method} {path}");
            Console.WriteLine($"[ApiClient] body: {body}");
        }

        if (throwOnNonSuccess && !response.IsSuccessStatusCode)
        {
            UiLog.Error(nameof(ApiClient), $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} for {method} {path}. Body: {body}");
            throw new HttpRequestException(
                $"Request {method} {path} failed: {(int)response.StatusCode} {response.ReasonPhrase}. Body: {body}",
                null,
                response.StatusCode);
        }

        return body;
    }

    private static bool ParseHealthStatus(string body)
    {
        try
        {
            var document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("status", out var statusElement))
            {
                return false;
            }

            return string.Equals(statusElement.GetString(), "ok", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static IReadOnlyList<TimetableEntryDto> FilterForToday(IReadOnlyList<TimetableEntryDto> rows)
    {
        var mondayBasedDay = ((int)DateTime.Today.DayOfWeek + 6) % 7;
        var sundayBasedDay = (int)DateTime.Today.DayOfWeek;

        var result = rows
            .Where(x => x.DayOfWeek == mondayBasedDay)
            .OrderBy(x => ParseTime(x.StartTime))
            .ToList();

        if (result.Count == 0 && sundayBasedDay != mondayBasedDay)
        {
            result = rows
                .Where(x => x.DayOfWeek == sundayBasedDay)
                .OrderBy(x => ParseTime(x.StartTime))
                .ToList();
        }

        return result;
    }

    private static TimeOnly ParseTime(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && TimeOnly.TryParse(value, out var parsed))
        {
            return parsed;
        }

        return TimeOnly.MinValue;
    }

    private static bool ParseDebugFlag()
    {
        var value = Environment.GetEnvironmentVariable("ACADEMIC_UI_API_DEBUG");
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Equals("1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || value.Equals("on", StringComparison.OrdinalIgnoreCase);
    }
}
