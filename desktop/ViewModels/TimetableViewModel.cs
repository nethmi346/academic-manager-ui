using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using AcademicManager.Desktop.Models;
using AcademicManager.Desktop.Services;

namespace AcademicManager.Desktop.ViewModels;

public sealed class TimetableViewModel : PageViewModelBase
{
    private readonly ApiClient _apiClient;
    private readonly IDialogService _dialogService;

    public ObservableCollection<TimetableEntryDto> Entries { get; } = [];
    public ObservableCollection<SubjectDto> Subjects { get; } = [];

    private TimetableEntryDto? _selectedEntry;
    public TimetableEntryDto? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (SetProperty(ref _selectedEntry, value) && value is not null)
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

    private string _filterSemesterId = "1";
    public string FilterSemesterId
    {
        get => _filterSemesterId;
        set => SetProperty(ref _filterSemesterId, value);
    }

    private string _semesterId = "1";
    public string SemesterId
    {
        get => _semesterId;
        set => SetProperty(ref _semesterId, value);
    }

    private string _dayOfWeek = "1";
    public string DayOfWeek
    {
        get => _dayOfWeek;
        set => SetProperty(ref _dayOfWeek, value);
    }

    private string _startTime = "09:00";
    public string StartTime
    {
        get => _startTime;
        set => SetProperty(ref _startTime, value);
    }

    private string _endTime = "10:30";
    public string EndTime
    {
        get => _endTime;
        set => SetProperty(ref _endTime, value);
    }

    private SubjectDto? _editSubject;
    public SubjectDto? EditSubject
    {
        get => _editSubject;
        set => SetProperty(ref _editSubject, value);
    }

    private string _location = string.Empty;
    public string Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }

    private string _note = string.Empty;
    public string Note
    {
        get => _note;
        set => SetProperty(ref _note, value);
    }

    private string _statusMessage = "Ready.";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand AddNewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand DeleteCommand { get; }

    public TimetableViewModel(ApiClient apiClient, IDialogService dialogService)
        : base("Timetable")
    {
        _apiClient = apiClient;
        _dialogService = dialogService;

        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
        AddNewCommand = new RelayCommand(BeginAddNew);
        SaveCommand = new RelayCommand(() => _ = SaveAsync());
        CancelCommand = new RelayCommand(CancelEdit);
        DeleteCommand = new RelayCommandWithParameter<TimetableEntryDto>(item => _ = DeleteAsync(item));

        BeginAddNew();
    }

    public async Task LoadAsync()
    {
        try
        {
            StatusMessage = "Loading timetable...";

            if (!int.TryParse(FilterSemesterId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var filterSemester) || filterSemester <= 0)
            {
                StatusMessage = "Semester filter must be a positive integer.";
                return;
            }

            var subjects = await _apiClient.GetSubjectsAsync();
            var rows = await _apiClient.GetTimetableAsync(filterSemester);

            var selectedId = SelectedEntry?.Id;

            Subjects.Clear();
            foreach (var s in subjects)
            {
                Subjects.Add(s);
            }

            Entries.Clear();
            foreach (var row in rows)
            {
                Entries.Add(row);
            }

            if (selectedId is not null)
            {
                SelectedEntry = Entries.FirstOrDefault(x => x.Id == selectedId.Value);
            }

            if (EditSubject is null)
            {
                EditSubject = Subjects.FirstOrDefault();
            }

            StatusMessage = $"Loaded {Entries.Count} timetable entry(s).";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(TimetableViewModel), "LoadAsync failed", ex);
            StatusMessage = $"Failed to load timetable: {ex.Message}";
        }
    }

    private void BeginAddNew()
    {
        IsNew = true;
        SelectedEntry = null;
        SemesterId = string.IsNullOrWhiteSpace(FilterSemesterId) ? "1" : FilterSemesterId;
        DayOfWeek = "1";
        StartTime = "09:00";
        EndTime = "10:30";
        EditSubject = Subjects.FirstOrDefault();
        Location = string.Empty;
        Note = string.Empty;
        StatusMessage = "Adding new timetable entry.";
    }

    private void CancelEdit()
    {
        if (IsNew)
        {
            BeginAddNew();
            return;
        }

        if (SelectedEntry is not null)
        {
            LoadEditFrom(SelectedEntry);
            StatusMessage = "Changes reverted.";
        }
    }

    private async Task SaveAsync()
    {
        if (!TryParseValues(out var semesterId, out var dayOfWeek, out var startTime, out var endTime, out var message))
        {
            StatusMessage = message;
            return;
        }

        try
        {
            var wasNew = IsNew;
            TimetableEntryDto saved;
            if (wasNew)
            {
                saved = await _apiClient.CreateTimetableEntryAsync(new TimetableCreateRequest
                {
                    SemesterId = semesterId,
                    DayOfWeek = dayOfWeek,
                    StartTime = startTime,
                    EndTime = endTime,
                    SubjectId = EditSubject?.Id,
                    Location = NormalizeOptional(Location),
                    Note = NormalizeOptional(Note)
                });
            }
            else
            {
                if (SelectedEntry is null)
                {
                    StatusMessage = "Select an entry or click + Add New first.";
                    return;
                }

                saved = await _apiClient.UpdateTimetableEntryAsync(SelectedEntry.Id, new TimetableUpdateRequest
                {
                    SemesterId = semesterId,
                    DayOfWeek = dayOfWeek,
                    StartTime = startTime,
                    EndTime = endTime,
                    SubjectId = EditSubject?.Id,
                    Location = NormalizeOptional(Location),
                    Note = NormalizeOptional(Note)
                });
            }

            await LoadAsync();
            SelectedEntry = Entries.FirstOrDefault(x => x.Id == saved.Id);
            IsNew = false;
            StatusMessage = wasNew ? "Timetable entry created." : "Timetable entry saved.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(TimetableViewModel), "SaveAsync failed", ex);
            StatusMessage = $"Save failed: {ex.Message}";
        }
    }

    private async Task DeleteAsync(TimetableEntryDto? row)
    {
        if (row is null)
        {
            StatusMessage = "No timetable entry selected for delete.";
            return;
        }

        var confirmed = await _dialogService.ConfirmAsync(
            "Delete Timetable Entry",
            "Delete this timetable entry?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            await _apiClient.DeleteTimetableEntryAsync(row.Id);
            await LoadAsync();
            BeginAddNew();
            StatusMessage = "Timetable entry deleted.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(TimetableViewModel), "DeleteAsync failed", ex);
            StatusMessage = $"Delete failed: {ex.Message}";
        }
    }

    private void LoadEditFrom(TimetableEntryDto row)
    {
        SemesterId = row.SemesterId.ToString(CultureInfo.InvariantCulture);
        DayOfWeek = row.DayOfWeek.ToString(CultureInfo.InvariantCulture);
        StartTime = NormalizeTimeInput(row.StartTime);
        EndTime = NormalizeTimeInput(row.EndTime);
        EditSubject = Subjects.FirstOrDefault(x => x.Id == row.SubjectId);
        Location = row.Location ?? string.Empty;
        Note = row.Note ?? string.Empty;
    }

    private bool TryParseValues(
        out int semesterId,
        out int dayOfWeek,
        out string startTime,
        out string endTime,
        out string message)
    {
        semesterId = 0;
        dayOfWeek = 0;
        startTime = string.Empty;
        endTime = string.Empty;
        message = string.Empty;

        if (!int.TryParse(SemesterId, NumberStyles.Integer, CultureInfo.InvariantCulture, out semesterId) || semesterId <= 0)
        {
            message = "Semester ID must be a positive integer.";
            return false;
        }

        if (!int.TryParse(DayOfWeek, NumberStyles.Integer, CultureInfo.InvariantCulture, out dayOfWeek) || dayOfWeek is < 0 or > 6)
        {
            message = "Day of week must be between 0 and 6.";
            return false;
        }

        if (!TryNormalizeTime(StartTime, out startTime))
        {
            message = "Start time must be in HH:mm or HH:mm:ss format.";
            return false;
        }

        if (!TryNormalizeTime(EndTime, out endTime))
        {
            message = "End time must be in HH:mm or HH:mm:ss format.";
            return false;
        }

        return true;
    }

    private static bool TryNormalizeTime(string input, out string normalized)
    {
        normalized = string.Empty;
        var value = input.Trim();

        if (TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            || TimeOnly.TryParseExact(value, "HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
        {
            normalized = t.ToString("HH:mm");
            return true;
        }

        return false;
    }

    private static string NormalizeTimeInput(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "09:00";
        }

        return TryNormalizeTime(value, out var normalized) ? normalized : value;
    }

    private static string? NormalizeOptional(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
