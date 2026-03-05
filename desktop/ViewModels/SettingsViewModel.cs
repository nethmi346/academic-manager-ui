using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using AcademicManager.Desktop.Models;
using AcademicManager.Desktop.Services;
using Avalonia;
using Avalonia.Styling;

namespace AcademicManager.Desktop.ViewModels;

public sealed class SettingsViewModel : PageViewModelBase
{
    private readonly ApiClient _apiClient;
    private readonly IDialogService _dialogService;
    private readonly ILocalSettingsService _localSettingsService;

    private bool _suppressSettingWrites;

    public ObservableCollection<SemesterDto> Semesters { get; } = [];

    private string _baseUrl = ApiClient.DefaultBaseUrl;
    public string BaseUrl
    {
        get => _baseUrl;
        set => SetProperty(ref _baseUrl, value);
    }

    private string _connectionStatus = "Unknown";
    public string ConnectionStatus
    {
        get => _connectionStatus;
        private set => SetProperty(ref _connectionStatus, value);
    }

    private bool _isDarkTheme;
    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (SetProperty(ref _isDarkTheme, value))
            {
                ApplyTheme(value);
                if (!_suppressSettingWrites)
                {
                    PersistLocalSettings("Theme preference saved.");
                }
            }
        }
    }

    private SemesterDto? _selectedSemester;
    public SemesterDto? SelectedSemester
    {
        get => _selectedSemester;
        set
        {
            if (SetProperty(ref _selectedSemester, value) && value is not null)
            {
                LoadEditorFrom(value);
                IsNewSemester = false;
            }
        }
    }

    private bool _isNewSemester = true;
    public bool IsNewSemester
    {
        get => _isNewSemester;
        private set => SetProperty(ref _isNewSemester, value);
    }

    private string _editSemesterId = "New";
    public string EditSemesterId
    {
        get => _editSemesterId;
        private set => SetProperty(ref _editSemesterId, value);
    }

    private string _editSemesterName = string.Empty;
    public string EditSemesterName
    {
        get => _editSemesterName;
        set => SetProperty(ref _editSemesterName, value);
    }

    private string _editStartDate = string.Empty;
    public string EditStartDate
    {
        get => _editStartDate;
        set => SetProperty(ref _editStartDate, value);
    }

    private string _editEndDate = string.Empty;
    public string EditEndDate
    {
        get => _editEndDate;
        set => SetProperty(ref _editEndDate, value);
    }

    private bool _editIsCurrent;
    public bool EditIsCurrent
    {
        get => _editIsCurrent;
        set => SetProperty(ref _editIsCurrent, value);
    }

    private string _statusMessage = "Ready.";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private bool _isLoadingSemesters;
    public bool IsLoadingSemesters
    {
        get => _isLoadingSemesters;
        private set => SetProperty(ref _isLoadingSemesters, value);
    }

    public ICommand SaveApiSettingsCommand { get; }
    public ICommand TestConnectionCommand { get; }
    public ICommand RefreshSemestersCommand { get; }
    public ICommand AddNewSemesterCommand { get; }
    public ICommand SaveSemesterCommand { get; }
    public ICommand CancelSemesterCommand { get; }
    public ICommand DeleteSemesterCommand { get; }
    public ICommand SetCurrentSemesterCommand { get; }

    public SettingsViewModel(
        ApiClient apiClient,
        IDialogService dialogService,
        ILocalSettingsService localSettingsService)
        : base("Settings")
    {
        _apiClient = apiClient;
        _dialogService = dialogService;
        _localSettingsService = localSettingsService;

        SaveApiSettingsCommand = new RelayCommand(() => SaveApiSettings());
        TestConnectionCommand = new RelayCommand(() => _ = TestConnectionAsync());
        RefreshSemestersCommand = new RelayCommand(() => _ = LoadSemestersAsync());
        AddNewSemesterCommand = new RelayCommand(BeginAddSemester);
        SaveSemesterCommand = new RelayCommand(() => _ = SaveSemesterAsync());
        CancelSemesterCommand = new RelayCommand(CancelSemesterEdit);
        DeleteSemesterCommand = new RelayCommandWithParameter<SemesterDto>(item => _ = DeleteSemesterAsync(item));
        SetCurrentSemesterCommand = new RelayCommandWithParameter<SemesterDto>(item => _ = SetCurrentSemesterAsync(item));

        LoadPersistedSettings();
        BeginAddSemester();
    }

    public async Task InitializeAsync()
    {
        await LoadSemestersAsync();
    }

    private void LoadPersistedSettings()
    {
        var settings = _localSettingsService.Load();

        _suppressSettingWrites = true;
        BaseUrl = settings.BaseUrl;
        _isDarkTheme = string.Equals(settings.Theme, "Dark", StringComparison.OrdinalIgnoreCase);
        ApplyTheme(_isDarkTheme);
        _suppressSettingWrites = false;
    }

    private void SaveApiSettings()
    {
        if (!TryNormalizeBaseUrl(BaseUrl, out var normalized, out var message))
        {
            StatusMessage = message;
            return;
        }

        try
        {
            _apiClient.SetBaseUrl(normalized);
            BaseUrl = normalized;
            PersistLocalSettings("API settings saved.");
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SettingsViewModel), "Saving API settings failed", ex);
            StatusMessage = $"Failed to save API settings: {ex.Message}";
        }
    }

    private async Task TestConnectionAsync()
    {
        if (!TryNormalizeBaseUrl(BaseUrl, out var normalized, out var message))
        {
            StatusMessage = message;
            ConnectionStatus = "Invalid URL";
            return;
        }

        try
        {
            var online = await _apiClient.HealthCheckAtAsync(normalized);
            ConnectionStatus = online ? "Online" : "Offline";
            StatusMessage = online ? "Connection test successful." : "Connection test failed.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SettingsViewModel), "Connection test failed", ex);
            ConnectionStatus = "Offline";
            StatusMessage = $"Connection test failed: {ex.Message}";
        }
    }

    private async Task LoadSemestersAsync()
    {
        IsLoadingSemesters = true;
        StatusMessage = "Loading semesters...";

        try
        {
            var rows = await _apiClient.GetSemestersAsync();

            var selectedId = SelectedSemester?.Id;

            Semesters.Clear();
            foreach (var row in rows)
            {
                Semesters.Add(row);
            }

            if (selectedId is not null)
            {
                SelectedSemester = Semesters.FirstOrDefault(x => x.Id == selectedId.Value);
            }

            StatusMessage = $"Loaded {Semesters.Count} semester(s).";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SettingsViewModel), "Load semesters failed", ex);
            Semesters.Clear();
            SelectedSemester = null;
            BeginAddSemester();
            StatusMessage =
                "Semester endpoints are unavailable in the current backend. " +
                $"Details: {ex.Message}";
        }
        finally
        {
            IsLoadingSemesters = false;
        }
    }

    private void BeginAddSemester()
    {
        IsNewSemester = true;
        SelectedSemester = null;
        EditSemesterId = "New";
        EditSemesterName = string.Empty;
        EditStartDate = string.Empty;
        EditEndDate = string.Empty;
        EditIsCurrent = false;
        StatusMessage = "Adding new semester.";
    }

    private void CancelSemesterEdit()
    {
        if (IsNewSemester)
        {
            BeginAddSemester();
            return;
        }

        if (SelectedSemester is not null)
        {
            LoadEditorFrom(SelectedSemester);
            StatusMessage = "Semester changes reverted.";
        }
    }

    private async Task SaveSemesterAsync()
    {
        if (!TryBuildSemesterPayload(out var name, out var startDate, out var endDate, out var message))
        {
            StatusMessage = message;
            return;
        }

        try
        {
            SemesterDto saved;
            if (IsNewSemester)
            {
                saved = await _apiClient.CreateSemesterAsync(new SemesterCreateRequest
                {
                    Name = name,
                    StartDate = startDate,
                    EndDate = endDate,
                    IsCurrent = EditIsCurrent,
                });
            }
            else
            {
                if (SelectedSemester is null)
                {
                    StatusMessage = "Select a semester or click Add New first.";
                    return;
                }

                saved = await _apiClient.UpdateSemesterAsync(SelectedSemester.Id, new SemesterUpdateRequest
                {
                    Name = name,
                    StartDate = startDate,
                    EndDate = endDate,
                    IsCurrent = EditIsCurrent,
                });
            }

            await LoadSemestersAsync();
            SelectedSemester = Semesters.FirstOrDefault(x => x.Id == saved.Id);
            IsNewSemester = false;
            StatusMessage = "Semester saved.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SettingsViewModel), "Save semester failed", ex);
            StatusMessage = $"Save semester failed: {ex.Message}";
        }
    }

    private async Task DeleteSemesterAsync(SemesterDto? row)
    {
        if (row is null)
        {
            StatusMessage = "No semester selected for deletion.";
            return;
        }

        var confirmed = await _dialogService.ConfirmAsync(
            "Delete Semester",
            $"Delete semester '{row.Name}'?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            await _apiClient.DeleteSemesterAsync(row.Id);
            await LoadSemestersAsync();
            BeginAddSemester();
            StatusMessage = "Semester deleted.";
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SettingsViewModel), "Delete semester failed", ex);
            StatusMessage = $"Delete semester failed: {ex.Message}";
        }
    }

    private async Task SetCurrentSemesterAsync(SemesterDto? row)
    {
        if (row is null)
        {
            StatusMessage = "No semester selected to set current.";
            return;
        }

        try
        {
            await _apiClient.SetCurrentSemesterAsync(row.Id);
            await LoadSemestersAsync();
            SelectedSemester = Semesters.FirstOrDefault(x => x.Id == row.Id);
            StatusMessage =
                "Current semester updated. If multiple semesters are marked current, backend cleanup logic is still TODO.";
        }
        catch (NotSupportedException ex)
        {
            UiLog.Error(nameof(SettingsViewModel), "Set current semester is not supported by backend", ex);
            StatusMessage = ex.Message;
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SettingsViewModel), "Set current semester failed", ex);
            StatusMessage = $"Set current failed: {ex.Message}";
        }
    }

    private void LoadEditorFrom(SemesterDto row)
    {
        EditSemesterId = row.Id.ToString(CultureInfo.InvariantCulture);
        EditSemesterName = row.Name;
        EditStartDate = row.StartDateDisplay;
        EditEndDate = row.EndDateDisplay;
        EditIsCurrent = row.IsCurrent;
    }

    private bool TryBuildSemesterPayload(
        out string name,
        out string? startDate,
        out string? endDate,
        out string message)
    {
        name = EditSemesterName.Trim();
        startDate = null;
        endDate = null;
        message = string.Empty;

        if (name.Length == 0)
        {
            message = "Semester name is required.";
            return false;
        }

        if (!TryNormalizeDate(EditStartDate, out startDate))
        {
            message = "Start date must be empty or yyyy-MM-dd.";
            return false;
        }

        if (!TryNormalizeDate(EditEndDate, out endDate))
        {
            message = "End date must be empty or yyyy-MM-dd.";
            return false;
        }

        return true;
    }

    private static bool TryNormalizeDate(string input, out string? normalized)
    {
        var trimmed = input.Trim();
        if (trimmed.Length == 0)
        {
            normalized = null;
            return true;
        }

        if (!DateTime.TryParseExact(
                trimmed,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            normalized = null;
            return false;
        }

        normalized = parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return true;
    }

    private bool TryNormalizeBaseUrl(string candidate, out string normalized, out string message)
    {
        normalized = string.Empty;
        message = string.Empty;

        try
        {
            normalized = ApiClient.NormalizeBaseUrl(candidate);
            return true;
        }
        catch (Exception ex)
        {
            message = $"Invalid base URL: {ex.Message}";
            return false;
        }
    }

    private void PersistLocalSettings(string successMessage)
    {
        try
        {
            var settings = new AppLocalSettings
            {
                BaseUrl = ApiClient.NormalizeBaseUrl(BaseUrl),
                Theme = IsDarkTheme ? "Dark" : "Light",
            };

            _localSettingsService.Save(settings);
            StatusMessage = successMessage;
        }
        catch (Exception ex)
        {
            UiLog.Error(nameof(SettingsViewModel), "Persisting local settings failed", ex);
            StatusMessage = $"Failed to persist settings: {ex.Message}";
        }
    }

    private static void ApplyTheme(bool isDark)
    {
        if (Application.Current is null)
        {
            return;
        }

        Application.Current.RequestedThemeVariant = isDark
            ? ThemeVariant.Dark
            : ThemeVariant.Light;
    }
}
