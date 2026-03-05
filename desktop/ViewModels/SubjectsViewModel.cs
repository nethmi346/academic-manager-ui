using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using AcademicManager.Desktop.Models;
using AcademicManager.Desktop.Services;
using Avalonia.Threading;

namespace AcademicManager.Desktop.ViewModels;

public sealed class SubjectsViewModel : PageViewModelBase
{
    private readonly ApiClient _apiClient;
    private readonly IDialogService _dialogService;

    public ObservableCollection<SubjectDto> Subjects { get; } = [];

    private SubjectDto? _selectedSubject;
    public SubjectDto? SelectedSubject
    {
        get => _selectedSubject;
        set
        {
            if (SetProperty(ref _selectedSubject, value) && value is not null)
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

    private string _filterSemesterId = string.Empty;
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

    private string _code = string.Empty;
    public string Code
    {
        get => _code;
        set => SetProperty(ref _code, value);
    }

    private string _name = string.Empty;
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    private string _credits = "3";
    public string Credits
    {
        get => _credits;
        set => SetProperty(ref _credits, value);
    }

    private string _lecturer = string.Empty;
    public string Lecturer
    {
        get => _lecturer;
        set => SetProperty(ref _lecturer, value);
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

    public SubjectsViewModel(ApiClient apiClient, IDialogService dialogService)
        : base("Subjects")
    {
        _apiClient = apiClient;
        _dialogService = dialogService;

        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
        AddNewCommand = new RelayCommand(BeginAddNew);
        SaveCommand = new RelayCommand(() => _ = SaveAsync());
        CancelCommand = new RelayCommand(CancelEdit);
        DeleteCommand = new RelayCommandWithParameter<SubjectDto>(item => _ = DeleteAsync(item));

        BeginAddNew();
    }

    public async Task LoadAsync()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            IsLoading = true;
            StatusMessage = "Loading subjects...";
        });

        try
        {
            int? semesterId = null;
            if (!string.IsNullOrWhiteSpace(FilterSemesterId))
            {
                if (!int.TryParse(FilterSemesterId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed <= 0)
                {
                    StatusMessage = "Semester filter must be empty or a positive integer.";
                    return;
                }

                semesterId = parsed;
            }

            var list = await _apiClient.GetSubjectsAsync(semesterId);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                var selectedId = SelectedSubject?.Id;

                Subjects.Clear();
                foreach (var item in list)
                {
                    Subjects.Add(item);
                }

                if (selectedId is not null)
                {
                    SelectedSubject = Subjects.FirstOrDefault(x => x.Id == selectedId.Value);
                }

                StatusMessage = $"Loaded {Subjects.Count} subject(s).";
            });
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SubjectsViewModel), "LoadAsync failed", ex);
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                StatusMessage = $"Failed to load subjects: {ex.Message}";
            });
        }
        finally
        {
            await Dispatcher.UIThread.InvokeAsync(() => IsLoading = false);
        }
    }

    private void BeginAddNew()
    {
        IsNew = true;
        SelectedSubject = null;
        SemesterId = string.IsNullOrWhiteSpace(FilterSemesterId) ? "1" : FilterSemesterId;
        Code = string.Empty;
        Name = string.Empty;
        Credits = "3";
        Lecturer = string.Empty;
        StatusMessage = "Adding new subject.";
    }

    private void CancelEdit()
    {
        if (IsNew)
        {
            BeginAddNew();
            return;
        }

        if (SelectedSubject is not null)
        {
            LoadEditFrom(SelectedSubject);
            StatusMessage = "Changes reverted.";
        }
    }

    private async Task SaveAsync()
    {
        if (!TryParseValues(out var semesterId, out var credits, out var message))
        {
            StatusMessage = message;
            return;
        }

        IsLoading = true;
        var wasNew = IsNew;
        StatusMessage = wasNew ? "Creating subject..." : "Saving subject...";

        try
        {
            SubjectDto saved;
            if (wasNew)
            {
                saved = await _apiClient.CreateSubjectAsync(new SubjectCreateRequest
                {
                    SemesterId = semesterId,
                    Code = Code.Trim(),
                    Name = Name.Trim(),
                    Credits = credits,
                    Lecturer = NormalizeOptional(Lecturer)
                });
            }
            else
            {
                if (SelectedSubject is null)
                {
                    StatusMessage = "Select a subject or click + Add New first.";
                    return;
                }

                saved = await _apiClient.UpdateSubjectAsync(SelectedSubject.Id, new SubjectUpdateRequest
                {
                    SemesterId = semesterId,
                    Code = Code.Trim(),
                    Name = Name.Trim(),
                    Credits = credits,
                    Lecturer = NormalizeOptional(Lecturer)
                });
            }

            await LoadAsync();
            SelectedSubject = Subjects.FirstOrDefault(x => x.Id == saved.Id);
            IsNew = false;
            StatusMessage = wasNew ? "Subject created." : "Subject saved.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SubjectsViewModel), "SaveAsync failed", ex);
            StatusMessage = $"Save failed: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task DeleteAsync(SubjectDto? row)
    {
        if (row is null)
        {
            StatusMessage = "No subject selected for delete.";
            return;
        }

        var confirmed = await _dialogService.ConfirmAsync(
            "Delete Subject",
            $"Delete subject '{row.Code} - {row.Name}'?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            await _apiClient.DeleteSubjectAsync(row.Id);
            await LoadAsync();
            BeginAddNew();
            StatusMessage = "Subject deleted.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SubjectsViewModel), "DeleteAsync failed", ex);
            StatusMessage = $"Delete failed: {ex.Message}";
        }
    }

    private void LoadEditFrom(SubjectDto subject)
    {
        SemesterId = subject.SemesterId.ToString(CultureInfo.InvariantCulture);
        Code = subject.Code;
        Name = subject.Name;
        Credits = subject.Credits.ToString(CultureInfo.InvariantCulture);
        Lecturer = subject.Lecturer ?? string.Empty;
    }

    private bool TryParseValues(out int semesterId, out int credits, out string message)
    {
        semesterId = 0;
        credits = 0;
        message = string.Empty;

        if (!int.TryParse(SemesterId, NumberStyles.Integer, CultureInfo.InvariantCulture, out semesterId) || semesterId <= 0)
        {
            message = "Semester ID must be a positive integer.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Code))
        {
            message = "Code is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            message = "Name is required.";
            return false;
        }

        if (!int.TryParse(Credits, NumberStyles.Integer, CultureInfo.InvariantCulture, out credits) || credits < 0)
        {
            message = "Credits must be a non-negative integer.";
            return false;
        }

        return true;
    }

    private static string? NormalizeOptional(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
