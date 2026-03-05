using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using AcademicManager.Desktop.Models;
using AcademicManager.Desktop.Services;
using Avalonia.Threading;

namespace AcademicManager.Desktop.ViewModels;

public sealed class DashboardViewModel : PageViewModelBase
{
    private readonly ApiClient _apiClient;

    public ObservableCollection<DashboardClassRow> TodayClasses { get; } = [];
    public ObservableCollection<DashboardDeadlineRow> UpcomingDeadlines { get; } = [];

    private string _semesterId = "1";
    public string SemesterId
    {
        get => _semesterId;
        set => SetProperty(ref _semesterId, value);
    }

    private string _semesterGpa = "--";
    public string SemesterGpa
    {
        get => _semesterGpa;
        private set => SetProperty(ref _semesterGpa, value);
    }

    private string _cgpa = "--";
    public string Cgpa
    {
        get => _cgpa;
        private set => SetProperty(ref _cgpa, value);
    }

    private string _pendingAssignments = "--";
    public string PendingAssignments
    {
        get => _pendingAssignments;
        private set => SetProperty(ref _pendingAssignments, value);
    }

    private string _overdueAssignments = "--";
    public string OverdueAssignments
    {
        get => _overdueAssignments;
        private set => SetProperty(ref _overdueAssignments, value);
    }

    private string _statusMessage = "Ready.";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private bool _isApiOffline;
    public bool IsApiOffline
    {
        get => _isApiOffline;
        private set => SetProperty(ref _isApiOffline, value);
    }

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public ICommand RefreshCommand { get; }

    public DashboardViewModel(ApiClient apiClient)
        : base("Dashboard")
    {
        _apiClient = apiClient;
        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
    }

    public async Task RefreshStatusAsync()
    {
        await LoadAsync();
    }

    public async Task LoadAsync()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            IsLoading = true;
            StatusMessage = "Loading dashboard...";
        });

        if (!int.TryParse(SemesterId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var semesterId) || semesterId <= 0)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                IsLoading = false;
                StatusMessage = "Semester ID must be a positive integer.";
            });
            return;
        }

        var isOnline = await _apiClient.HealthCheckAsync();
        await Dispatcher.UIThread.InvokeAsync(() => IsApiOffline = !isOnline);

        if (!isOnline)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                SetDefaultKpis();
                TodayClasses.Clear();
                UpcomingDeadlines.Clear();
                StatusMessage = "API Offline.";
                IsLoading = false;
            });
            return;
        }

        var errors = new List<string>();

        var subjectLookup = new Dictionary<long, string>();
        try
        {
            var subjects = await _apiClient.GetSubjectsAsync(semesterId);
            subjectLookup = subjects.ToDictionary(x => x.Id, x => x.Code);
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(DashboardViewModel), "Failed to load subjects for dashboard mapping", ex);
            errors.Add("subjects");
        }

        decimal? semesterGpa = null;
        decimal? cgpa = null;
        int? pendingCount = null;
        int? overdueCount = null;

        IReadOnlyList<TimetableEntryDto> todayRows = [];
        IReadOnlyList<AssignmentDto> upcomingRows = [];

        try
        {
            semesterGpa = await _apiClient.GetSemesterGpaAsync(semesterId);
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(DashboardViewModel), "Failed to load semester GPA", ex);
            errors.Add("semester GPA");
        }

        try
        {
            cgpa = await _apiClient.GetCgpaAsync();
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(DashboardViewModel), "Failed to load CGPA", ex);
            errors.Add("CGPA");
        }

        try
        {
            var pendingAssignments = await _apiClient.GetAssignmentsAsync(status: "PENDING");
            pendingCount = pendingAssignments.Count;
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(DashboardViewModel), "Failed to load pending assignments", ex);
            errors.Add("pending assignments");
        }

        try
        {
            var overdueAssignments = await _apiClient.GetOverdueDeadlinesAsync();
            overdueCount = overdueAssignments.Count;
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(DashboardViewModel), "Failed to load overdue assignments", ex);
            errors.Add("overdue assignments");
        }

        try
        {
            upcomingRows = await _apiClient.GetUpcomingDeadlinesAsync(14);
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(DashboardViewModel), "Failed to load upcoming deadlines", ex);
            errors.Add("upcoming deadlines");
        }

        try
        {
            todayRows = await _apiClient.GetTodayTimetableAsync(semesterId);
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(DashboardViewModel), "Failed to load today's classes", ex);
            errors.Add("today's classes");
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            SemesterGpa = semesterGpa.HasValue ? semesterGpa.Value.ToString("0.00", CultureInfo.InvariantCulture) : "--";
            Cgpa = cgpa.HasValue ? cgpa.Value.ToString("0.00", CultureInfo.InvariantCulture) : "--";
            PendingAssignments = pendingCount?.ToString(CultureInfo.InvariantCulture) ?? "--";
            OverdueAssignments = overdueCount?.ToString(CultureInfo.InvariantCulture) ?? "--";

            TodayClasses.Clear();
            foreach (var row in todayRows)
            {
                TodayClasses.Add(new DashboardClassRow
                {
                    Time = $"{NormalizeTime(row.StartTime)} - {NormalizeTime(row.EndTime)}",
                    Subject = ResolveSubject(subjectLookup, row.SubjectId),
                    Location = string.IsNullOrWhiteSpace(row.Location) ? "-" : row.Location,
                });
            }

            UpcomingDeadlines.Clear();
            foreach (var row in upcomingRows.OrderBy(x => x.DueDate))
            {
                UpcomingDeadlines.Add(new DashboardDeadlineRow
                {
                    DueDate = row.DueDate.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    Title = row.Title,
                    Subject = ResolveSubject(subjectLookup, row.SubjectId),
                    Status = row.Status,
                });
            }

            StatusMessage = errors.Count == 0
                ? "Dashboard loaded."
                : $"Dashboard loaded with partial data. Missing: {string.Join(", ", errors)}";

            IsLoading = false;
        });
    }

    private void SetDefaultKpis()
    {
        SemesterGpa = "--";
        Cgpa = "--";
        PendingAssignments = "--";
        OverdueAssignments = "--";
    }

    private static string ResolveSubject(IReadOnlyDictionary<long, string> subjectLookup, long? subjectId)
    {
        if (subjectId is null)
        {
            return "-";
        }

        return subjectLookup.TryGetValue(subjectId.Value, out var code)
            ? code
            : $"Subject #{subjectId.Value}";
    }

    private static string NormalizeTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "--:--";
        }

        return TimeOnly.TryParse(value, out var parsed)
            ? parsed.ToString("HH:mm", CultureInfo.InvariantCulture)
            : value;
    }
}

public sealed class DashboardClassRow
{
    public string Time { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
}

public sealed class DashboardDeadlineRow
{
    public string DueDate { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
