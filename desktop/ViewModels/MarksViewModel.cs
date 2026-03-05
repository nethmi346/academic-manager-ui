using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using AcademicManager.Desktop.Models;
using AcademicManager.Desktop.Services;

namespace AcademicManager.Desktop.ViewModels;

public sealed class MarksViewModel : PageViewModelBase
{
    private readonly ApiClient _apiClient;
    private readonly IDialogService _dialogService;

    public ObservableCollection<MarkDto> Marks { get; } = [];
    public ObservableCollection<SubjectDto> Subjects { get; } = [];
    public ObservableCollection<string> Components { get; } = ["QUIZ", "ASSIGNMENT", "MID", "FINAL"];

    private MarkDto? _selectedMark;
    public MarkDto? SelectedMark
    {
        get => _selectedMark;
        set
        {
            if (SetProperty(ref _selectedMark, value) && value is not null)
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

    private string _component = "QUIZ";
    public string Component
    {
        get => _component;
        set => SetProperty(ref _component, value);
    }

    private string _score = "0";
    public string Score
    {
        get => _score;
        set => SetProperty(ref _score, value);
    }

    private string _weight = "0";
    public string Weight
    {
        get => _weight;
        set => SetProperty(ref _weight, value);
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

    public MarksViewModel(ApiClient apiClient, IDialogService dialogService)
        : base("Marks")
    {
        _apiClient = apiClient;
        _dialogService = dialogService;

        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
        AddNewCommand = new RelayCommand(BeginAddNew);
        SaveCommand = new RelayCommand(() => _ = SaveAsync());
        CancelCommand = new RelayCommand(CancelEdit);
        DeleteCommand = new RelayCommandWithParameter<MarkDto>(item => _ = DeleteAsync(item));

        BeginAddNew();
    }

    public async Task LoadAsync()
    {
        try
        {
            StatusMessage = "Loading marks...";
            var subjects = await _apiClient.GetSubjectsAsync();
            var marks = await _apiClient.GetMarksAsync();

            var selectedId = SelectedMark?.Id;

            Subjects.Clear();
            foreach (var s in subjects)
            {
                Subjects.Add(s);
            }

            Marks.Clear();
            foreach (var item in marks)
            {
                Marks.Add(item);
            }

            if (selectedId is not null)
            {
                SelectedMark = Marks.FirstOrDefault(x => x.Id == selectedId.Value);
            }

            if (EditSubject is null)
            {
                EditSubject = Subjects.FirstOrDefault();
            }

            StatusMessage = $"Loaded {Marks.Count} mark(s).";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(MarksViewModel), "LoadAsync failed", ex);
            StatusMessage = $"Failed to load marks: {ex.Message}";
        }
    }

    private void BeginAddNew()
    {
        IsNew = true;
        SelectedMark = null;
        EditSubject = Subjects.FirstOrDefault();
        Component = "QUIZ";
        Score = "0";
        Weight = "0";
        StatusMessage = "Adding new mark.";
    }

    private void CancelEdit()
    {
        if (IsNew)
        {
            BeginAddNew();
            return;
        }

        if (SelectedMark is not null)
        {
            LoadEditFrom(SelectedMark);
            StatusMessage = "Changes reverted.";
        }
    }

    private async Task SaveAsync()
    {
        if (!TryParse(out var subjectId, out var score, out var weight, out var message))
        {
            StatusMessage = message;
            return;
        }

        try
        {
            var wasNew = IsNew;
            var payload = new[]
            {
                new MarkUpsertRequest
                {
                    SubjectId = subjectId,
                    Component = Component,
                    Score = score,
                    Weight = weight,
                }
            };

            await _apiClient.UpsertMarksAsync(payload);
            await LoadAsync();

            SelectedMark = Marks.FirstOrDefault(x =>
                x.SubjectId == subjectId
                && string.Equals(x.Component, Component, StringComparison.OrdinalIgnoreCase));

            IsNew = false;
            StatusMessage = wasNew ? "Mark created/updated." : "Mark saved.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(MarksViewModel), "SaveAsync failed", ex);
            StatusMessage = $"Save failed: {ex.Message}";
        }
    }

    private async Task DeleteAsync(MarkDto? row)
    {
        if (row is null)
        {
            StatusMessage = "No mark selected for delete.";
            return;
        }

        var confirmed = await _dialogService.ConfirmAsync(
            "Delete Mark",
            "Delete this mark?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            await _apiClient.DeleteMarkAsync(row.Id);
            await LoadAsync();
            BeginAddNew();
            StatusMessage = "Mark deleted.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(MarksViewModel), "DeleteAsync failed", ex);
            StatusMessage = $"Delete not available: {ex.Message}";
        }
    }

    private void LoadEditFrom(MarkDto item)
    {
        EditSubject = Subjects.FirstOrDefault(x => x.Id == item.SubjectId) ?? Subjects.FirstOrDefault();
        Component = Components.Contains(item.Component) ? item.Component : "QUIZ";
        Score = item.Score.ToString(CultureInfo.InvariantCulture);
        Weight = item.Weight.ToString(CultureInfo.InvariantCulture);
    }

    private bool TryParse(out long subjectId, out decimal score, out decimal weight, out string message)
    {
        subjectId = 0;
        score = 0;
        weight = 0;
        message = string.Empty;

        if (EditSubject is null)
        {
            message = "Select a subject.";
            return false;
        }

        if (!Components.Contains(Component))
        {
            message = "Select a valid component.";
            return false;
        }

        if (!decimal.TryParse(Score, NumberStyles.Number, CultureInfo.InvariantCulture, out score) || score is < 0 or > 100)
        {
            message = "Score must be between 0 and 100.";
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
}
