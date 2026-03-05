using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using AcademicManager.Desktop.Models;
using AcademicManager.Desktop.Services;
using Avalonia.Threading;

namespace AcademicManager.Desktop.ViewModels;

public sealed class AssignmentsViewModel : PageViewModelBase
{
    private readonly ApiClient _apiClient;
    private readonly IDialogService _dialogService;

    public ObservableCollection<AssignmentDto> Assignments { get; } = [];
    public ObservableCollection<SubjectDto> Subjects { get; } = [];
    public ObservableCollection<string> AssignmentTypes { get; } = ["QUIZ", "ASSIGNMENT", "LAB", "PROJECT", "OTHER"];
    public ObservableCollection<string> AssignmentStatuses { get; } = ["PENDING", "COMPLETED"];

    private AssignmentDto? _selectedAssignment;
    public AssignmentDto? SelectedAssignment
    {
        get => _selectedAssignment;
        set
        {
            if (SetProperty(ref _selectedAssignment, value) && value is not null)
            {
                LoadEditFrom(value);
                IsNew = false;
            }
        }
    }

    private bool _isNew = true;
    public bool IsNew
    {
        get => _isNew;
        private set => SetProperty(ref _isNew, value);
    }

    private SubjectDto? _editSubject;
    public SubjectDto? EditSubject
    {
        get => _editSubject;
        set => SetProperty(ref _editSubject, value);
    }

    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    private string _type = "ASSIGNMENT";
    public string Type
    {
        get => _type;
        set => SetProperty(ref _type, value);
    }

    private string _status = "PENDING";
    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private string _dueDate = DateTime.Now.AddDays(7).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
    public string DueDate
    {
        get => _dueDate;
        set => SetProperty(ref _dueDate, value);
    }

    private string _weight = "10";
    public string Weight
    {
        get => _weight;
        set => SetProperty(ref _weight, value);
    }

    private string _notes = string.Empty;
    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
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

    public ICommand RefreshCommand { get; }
    public ICommand AddNewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand DeleteCommand { get; }

    public AssignmentsViewModel(ApiClient apiClient, IDialogService dialogService)
        : base("Assignments")
    {
        _apiClient = apiClient;
        _dialogService = dialogService;

        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
        AddNewCommand = new RelayCommand(BeginAddNew);
        SaveCommand = new RelayCommand(() => _ = SaveAsync());
        CancelCommand = new RelayCommand(CancelEdit);
        DeleteCommand = new RelayCommandWithParameter<AssignmentDto>(item => _ = DeleteAsync(item));

        BeginAddNew();
    }

    public async Task LoadAsync()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            IsLoading = true;
            StatusMessage = "Loading assignments...";
        });

        var subjectsResult = await TryLoadSubjectsAsync();

        var assignmentsLoaded = false;
        string? assignmentsError = null;
        IReadOnlyList<AssignmentDto> assignments = [];

        try
        {
            assignments = await _apiClient.GetAssignmentsAsync();
            assignmentsLoaded = true;
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(AssignmentsViewModel), "LoadAsync assignments fetch failed", ex);
            assignmentsError = ex.Message;
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (assignmentsLoaded)
            {
                var selectedId = SelectedAssignment?.Id;

                Assignments.Clear();
                foreach (var item in assignments)
                {
                    Assignments.Add(item);
                }

                if (selectedId is not null)
                {
                    SelectedAssignment = Assignments.FirstOrDefault(x => x.Id == selectedId.Value);
                }
            }
            else
            {
                Assignments.Clear();
                SelectedAssignment = null;
                IsNew = true;
            }

            StatusMessage = BuildLoadStatusMessage(
                subjectsResult.Loaded,
                subjectsResult.Error,
                assignmentsLoaded,
                assignmentsError);

            IsLoading = false;
        });
    }

    private async Task<(bool Loaded, string? Error)> TryLoadSubjectsAsync()
    {
        try
        {
            var subjects = await _apiClient.GetSubjectsAsync();

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                var selectedId = EditSubject?.Id;

                Subjects.Clear();
                foreach (var subject in subjects)
                {
                    Subjects.Add(subject);
                }

                if (selectedId is not null)
                {
                    EditSubject = Subjects.FirstOrDefault(x => x.Id == selectedId.Value) ?? Subjects.FirstOrDefault();
                }
                else if (EditSubject is null && Subjects.Count > 0)
                {
                    EditSubject = Subjects[0];
                }
            });

            return (true, null);
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(AssignmentsViewModel), "TryLoadSubjectsAsync failed", ex);
            return (false, ex.Message);
        }
    }

    private static string BuildLoadStatusMessage(
        bool subjectsLoaded,
        string? subjectsError,
        bool assignmentsLoaded,
        string? assignmentsError)
    {
        if (subjectsLoaded && assignmentsLoaded)
        {
            return "Assignments and subjects loaded.";
        }

        if (subjectsLoaded && !assignmentsLoaded)
        {
            return $"Subjects loaded, but assignments failed: {assignmentsError}";
        }

        if (!subjectsLoaded && assignmentsLoaded)
        {
            return $"Assignments loaded, but subjects failed: {subjectsError}";
        }

        return $"Failed to load subjects ({subjectsError}) and assignments ({assignmentsError}).";
    }

    private void BeginAddNew()
    {
        IsNew = true;
        SelectedAssignment = null;
        EditSubject = Subjects.FirstOrDefault();
        Title = string.Empty;
        Type = "ASSIGNMENT";
        Status = "PENDING";
        DueDate = DateTime.Now.AddDays(7).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        Weight = "10";
        Notes = string.Empty;
        StatusMessage = "Adding new assignment.";
    }

    private void CancelEdit()
    {
        if (IsNew)
        {
            BeginAddNew();
            return;
        }

        if (SelectedAssignment is not null)
        {
            LoadEditFrom(SelectedAssignment);
            StatusMessage = "Changes reverted.";
        }
    }

    private async Task SaveAsync()
    {
        if (!TryParseValues(out var subjectId, out var dueDate, out var weight, out var message))
        {
            StatusMessage = message;
            return;
        }

        IsLoading = true;
        var wasNew = IsNew;
        StatusMessage = wasNew ? "Creating assignment..." : "Saving assignment...";

        try
        {
            AssignmentDto saved;
            if (wasNew)
            {
                saved = await _apiClient.CreateAssignmentAsync(new AssignmentCreateRequest
                {
                    SubjectId = subjectId,
                    Title = Title.Trim(),
                    Type = Type,
                    DueDate = dueDate,
                    Weight = weight,
                    Notes = NormalizeOptional(Notes)
                });
            }
            else
            {
                if (SelectedAssignment is null)
                {
                    StatusMessage = "Select an assignment or click + Add New first.";
                    return;
                }

                saved = await _apiClient.UpdateAssignmentAsync(SelectedAssignment.Id, new AssignmentUpdateRequest
                {
                    SubjectId = subjectId,
                    Title = Title.Trim(),
                    Type = Type,
                    Status = Status,
                    DueDate = dueDate,
                    Weight = weight,
                    Notes = NormalizeOptional(Notes)
                });
            }

            await LoadAsync();
            SelectedAssignment = Assignments.FirstOrDefault(x => x.Id == saved.Id);
            IsNew = false;
            StatusMessage = wasNew ? "Assignment created." : "Assignment saved.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(AssignmentsViewModel), "SaveAsync failed", ex);
            StatusMessage = $"Save failed: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task DeleteAsync(AssignmentDto? row)
    {
        if (row is null)
        {
            StatusMessage = "No assignment selected for delete.";
            return;
        }

        var confirmed = await _dialogService.ConfirmAsync(
            "Delete Assignment",
            $"Delete assignment '{row.Title}'?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            await _apiClient.DeleteAssignmentAsync(row.Id);
            await LoadAsync();
            BeginAddNew();
            StatusMessage = "Assignment deleted.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(AssignmentsViewModel), "DeleteAsync failed", ex);
            StatusMessage = $"Delete failed: {ex.Message}";
        }
    }

    private void LoadEditFrom(AssignmentDto item)
    {
        EditSubject = Subjects.FirstOrDefault(x => x.Id == item.SubjectId) ?? Subjects.FirstOrDefault();
        Title = item.Title;
        Type = AssignmentTypes.Contains(item.Type) ? item.Type : "ASSIGNMENT";
        Status = AssignmentStatuses.Contains(item.Status) ? item.Status : "PENDING";
        DueDate = item.DueDate.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        Weight = item.Weight.ToString(CultureInfo.InvariantCulture);
        Notes = item.Notes ?? string.Empty;
    }

    private bool TryParseValues(out long subjectId, out DateTime dueDate, out decimal weight, out string message)
    {
        subjectId = 0;
        dueDate = default;
        weight = 0;
        message = string.Empty;

        if (EditSubject is null)
        {
            message = "Select a subject.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            message = "Title is required.";
            return false;
        }

        if (!AssignmentTypes.Contains(Type))
        {
            message = "Select a valid assignment type.";
            return false;
        }

        if (!AssignmentStatuses.Contains(Status))
        {
            message = "Select a valid assignment status.";
            return false;
        }

        if (!DateTime.TryParse(DueDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dueDate))
        {
            message = "Due date must be valid (yyyy-MM-ddTHH:mm:ss).";
            return false;
        }

        if (!decimal.TryParse(Weight, NumberStyles.Number, CultureInfo.InvariantCulture, out weight) || weight is < 0 or > 100)
        {
            message = "Weight must be between 0 and 100.";
            return false;
        }

        subjectId = EditSubject.Id;
        return true;
    }

    private static string? NormalizeOptional(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
