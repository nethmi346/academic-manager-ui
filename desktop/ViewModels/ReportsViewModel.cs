using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows.Input;
using AcademicManager.Desktop.Models;
using AcademicManager.Desktop.Services;

namespace AcademicManager.Desktop.ViewModels;

public sealed class ReportsViewModel : PageViewModelBase
{
    private const string SemesterGpaReport = "Semester GPA";
    private const string SubjectPerformanceReport = "Subject Performance";
    private const string AssignmentStatusReport = "Assignment Status";

    private readonly ApiClient _apiClient;
    private readonly IFileDialogService _fileDialogService;

    public ObservableCollection<SemesterDto> Semesters { get; } = [];
    public ObservableCollection<string> ReportTypes { get; } =
    [
        SemesterGpaReport,
        SubjectPerformanceReport,
        AssignmentStatusReport,
    ];

    public ObservableCollection<SemesterGpaSubjectDto> SemesterGpaRows { get; } = [];
    public ObservableCollection<SubjectPerformanceItemDto> SubjectPerformanceRows { get; } = [];
    public ObservableCollection<AssignmentStatusReportDto> AssignmentStatusRows { get; } = [];

    private SemesterDto? _selectedSemester;
    public SemesterDto? SelectedSemester
    {
        get => _selectedSemester;
        set => SetProperty(ref _selectedSemester, value);
    }

    private string _selectedReportType = SemesterGpaReport;
    public string SelectedReportType
    {
        get => _selectedReportType;
        set
        {
            if (SetProperty(ref _selectedReportType, value))
            {
                UpdateReportVisibility();
            }
        }
    }

    private bool _isSemesterGpaVisible = true;
    public bool IsSemesterGpaVisible
    {
        get => _isSemesterGpaVisible;
        private set => SetProperty(ref _isSemesterGpaVisible, value);
    }

    private bool _isSubjectPerformanceVisible;
    public bool IsSubjectPerformanceVisible
    {
        get => _isSubjectPerformanceVisible;
        private set => SetProperty(ref _isSubjectPerformanceVisible, value);
    }

    private bool _isAssignmentStatusVisible;
    public bool IsAssignmentStatusVisible
    {
        get => _isAssignmentStatusVisible;
        private set => SetProperty(ref _isAssignmentStatusVisible, value);
    }

    private string _summaryText = "Select a report and click Generate.";
    public string SummaryText
    {
        get => _summaryText;
        private set => SetProperty(ref _summaryText, value);
    }

    private string _statusMessage = "Ready.";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public ICommand RefreshSemestersCommand { get; }
    public ICommand GenerateCommand { get; }
    public ICommand ExportCsvCommand { get; }

    public ReportsViewModel(ApiClient apiClient, IFileDialogService fileDialogService)
        : base("Reports")
    {
        _apiClient = apiClient;
        _fileDialogService = fileDialogService;

        RefreshSemestersCommand = new RelayCommand(() => _ = LoadSemestersAsync());
        GenerateCommand = new RelayCommand(() => _ = GenerateAsync());
        ExportCsvCommand = new RelayCommand(() => _ = ExportCsvAsync());

        UpdateReportVisibility();
    }

    public async Task LoadSemestersAsync()
    {
        IsLoading = true;
        StatusMessage = "Loading semesters...";

        try
        {
            var list = await _apiClient.GetSemestersAsync();

            Semesters.Clear();
            foreach (var semester in list.OrderByDescending(x => x.IsCurrent).ThenBy(x => x.Id))
            {
                Semesters.Add(semester);
            }

            SemesterDto? current = null;
            try
            {
                current = await _apiClient.GetCurrentSemesterAsync();
            }
            catch (Exception ex)
            {
                UiLog.Error(nameof(ReportsViewModel), "Failed to resolve current semester from API", ex);
            }

            SelectedSemester = current is not null
                ? Semesters.FirstOrDefault(x => x.Id == current.Id)
                : Semesters.FirstOrDefault(x => x.IsCurrent);

            SelectedSemester ??= Semesters.FirstOrDefault();

            if (SelectedSemester is null)
            {
                Semesters.Add(new SemesterDto { Id = 1, Name = "Semester 1 (Fallback)", IsCurrent = true });
                SelectedSemester = Semesters[0];
                StatusMessage = "No semesters returned by API. Using fallback semester ID 1.";
            }
            else
            {
                StatusMessage = "Semesters loaded.";
            }
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(ReportsViewModel), "Failed to load semesters. Falling back to semester ID 1.", ex);

            Semesters.Clear();
            Semesters.Add(new SemesterDto { Id = 1, Name = "Semester 1 (Fallback)", IsCurrent = true });
            SelectedSemester = Semesters[0];
            StatusMessage = "Semesters endpoint unavailable. Using fallback semester ID 1.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task GenerateAsync()
    {
        if (SelectedSemester is null)
        {
            StatusMessage = "Select a semester first.";
            return;
        }

        if (SelectedSemester.Id is < int.MinValue or > int.MaxValue)
        {
            StatusMessage = "Selected semester ID is out of supported range.";
            return;
        }

        IsLoading = true;
        StatusMessage = "Generating report...";

        try
        {
            var semesterId = (int)SelectedSemester.Id;

            switch (SelectedReportType)
            {
                case SemesterGpaReport:
                {
                    var response = await _apiClient.GetSemesterGpaReportAsync(semesterId);

                    SemesterGpaRows.Clear();
                    foreach (var row in response.Subjects.OrderBy(x => x.SubjectId))
                    {
                        SemesterGpaRows.Add(row);
                    }

                    SubjectPerformanceRows.Clear();
                    AssignmentStatusRows.Clear();

                    SummaryText = $"Semester GPA: {response.SemesterGpa:0.00}\nSubjects Count: {response.Subjects.Count}";
                    break;
                }
                case SubjectPerformanceReport:
                {
                    var rows = await _apiClient.GetSubjectPerformanceReportAsync(semesterId);

                    SubjectPerformanceRows.Clear();
                    foreach (var row in rows.OrderBy(x => x.Code))
                    {
                        SubjectPerformanceRows.Add(row);
                    }

                    SemesterGpaRows.Clear();
                    AssignmentStatusRows.Clear();

                    SummaryText = $"Subject Performance Rows: {rows.Count}";
                    break;
                }
                case AssignmentStatusReport:
                {
                    var row = await _apiClient.GetAssignmentStatusReportAsync(semesterId);

                    AssignmentStatusRows.Clear();
                    AssignmentStatusRows.Add(row);

                    SemesterGpaRows.Clear();
                    SubjectPerformanceRows.Clear();

                    SummaryText =
                        $"Total: {row.Total}\nPending: {row.Pending}\nCompleted: {row.Completed}\nOverdue: {row.Overdue}";
                    break;
                }
                default:
                    throw new InvalidOperationException($"Unknown report type: {SelectedReportType}");
            }

            StatusMessage = "Report generated.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(ReportsViewModel), "Generate report failed", ex);
            StatusMessage = $"Report generation failed: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ExportCsvAsync()
    {
        var csv = BuildCurrentCsv();
        if (csv is null)
        {
            StatusMessage = "No report rows available to export.";
            return;
        }

        try
        {
            var fileName = $"{SelectedReportType.Replace(" ", "_", StringComparison.OrdinalIgnoreCase)}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            var path = await _fileDialogService.SaveCsvFileAsync(fileName);
            if (string.IsNullOrWhiteSpace(path))
            {
                StatusMessage = "Export canceled.";
                return;
            }

            await File.WriteAllTextAsync(path, csv, Encoding.UTF8);
            StatusMessage = $"CSV exported: {path}";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(ReportsViewModel), "CSV export failed", ex);
            StatusMessage = $"CSV export failed: {ex.Message}";
        }
    }

    private string? BuildCurrentCsv()
    {
        var sb = new StringBuilder();

        switch (SelectedReportType)
        {
            case SemesterGpaReport when SemesterGpaRows.Count > 0:
                sb.AppendLine("subject_id,final_mark,grade,grade_point");
                foreach (var row in SemesterGpaRows)
                {
                    sb.AppendLine(string.Join(",",
                        row.SubjectId.ToString(CultureInfo.InvariantCulture),
                        row.FinalMark.ToString(CultureInfo.InvariantCulture),
                        Escape(row.Grade),
                        row.GradePoint.ToString(CultureInfo.InvariantCulture)));
                }
                return sb.ToString();

            case SubjectPerformanceReport when SubjectPerformanceRows.Count > 0:
                sb.AppendLine("subject_id,code,name,final_mark,grade,grade_point");
                foreach (var row in SubjectPerformanceRows)
                {
                    sb.AppendLine(string.Join(",",
                        row.SubjectId.ToString(CultureInfo.InvariantCulture),
                        Escape(row.Code),
                        Escape(row.Name),
                        row.FinalMark.ToString(CultureInfo.InvariantCulture),
                        Escape(row.Grade),
                        row.GradePoint.ToString(CultureInfo.InvariantCulture)));
                }
                return sb.ToString();

            case AssignmentStatusReport when AssignmentStatusRows.Count > 0:
                sb.AppendLine("semester_id,total,pending,completed,overdue");
                foreach (var row in AssignmentStatusRows)
                {
                    sb.AppendLine(string.Join(",",
                        row.SemesterId.ToString(CultureInfo.InvariantCulture),
                        row.Total.ToString(CultureInfo.InvariantCulture),
                        row.Pending.ToString(CultureInfo.InvariantCulture),
                        row.Completed.ToString(CultureInfo.InvariantCulture),
                        row.Overdue.ToString(CultureInfo.InvariantCulture)));
                }
                return sb.ToString();

            default:
                return null;
        }
    }

    private void UpdateReportVisibility()
    {
        IsSemesterGpaVisible = string.Equals(SelectedReportType, SemesterGpaReport, StringComparison.Ordinal);
        IsSubjectPerformanceVisible = string.Equals(SelectedReportType, SubjectPerformanceReport, StringComparison.Ordinal);
        IsAssignmentStatusVisible = string.Equals(SelectedReportType, AssignmentStatusReport, StringComparison.Ordinal);
    }

    private static string Escape(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Contains(',') || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
        {
            return $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return text;
    }
}
