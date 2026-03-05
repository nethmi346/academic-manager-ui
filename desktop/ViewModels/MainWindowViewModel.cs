using System.Windows.Input;
using AcademicManager.Desktop.Services;

namespace AcademicManager.Desktop.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly DashboardViewModel _dashboardViewModel;
    private readonly SubjectsViewModel _subjectsViewModel;
    private readonly AssignmentsViewModel _assignmentsViewModel;
    private readonly MarksViewModel _marksViewModel;
    private readonly TimetableViewModel _timetableViewModel;
    private readonly ReportsViewModel _reportsViewModel;
    private readonly SettingsViewModel _settingsViewModel;

    private PageViewModelBase? _currentPageViewModel;
    public PageViewModelBase? CurrentPageViewModel
    {
        get => _currentPageViewModel;
        private set => SetProperty(ref _currentPageViewModel, value);
    }

    public ICommand ShowDashboardCommand { get; }
    public ICommand ShowSubjectsCommand { get; }
    public ICommand ShowAssignmentsCommand { get; }
    public ICommand ShowMarksCommand { get; }
    public ICommand ShowTimetableCommand { get; }
    public ICommand ShowReportsCommand { get; }
    public ICommand ShowSettingsCommand { get; }

    public MainWindowViewModel(
        ApiClient apiClient,
        IDialogService dialogService,
        IFileDialogService fileDialogService,
        ILocalSettingsService localSettingsService)
    {
        _dashboardViewModel = new DashboardViewModel(apiClient);
        _subjectsViewModel = new SubjectsViewModel(apiClient, dialogService);
        _assignmentsViewModel = new AssignmentsViewModel(apiClient, dialogService);
        _marksViewModel = new MarksViewModel(apiClient, dialogService);
        _timetableViewModel = new TimetableViewModel(apiClient, dialogService);
        _reportsViewModel = new ReportsViewModel(apiClient, fileDialogService);
        _settingsViewModel = new SettingsViewModel(apiClient, dialogService, localSettingsService);

        ShowDashboardCommand = new RelayCommand(() => _ = NavigateToDashboardAsync());
        ShowSubjectsCommand = new RelayCommand(() => _ = NavigateToSubjectsAsync());
        ShowAssignmentsCommand = new RelayCommand(() => _ = NavigateToAssignmentsAsync());
        ShowMarksCommand = new RelayCommand(() => _ = NavigateToMarksAsync());
        ShowTimetableCommand = new RelayCommand(() => _ = NavigateToTimetableAsync());
        ShowReportsCommand = new RelayCommand(() => _ = NavigateToReportsAsync());
        ShowSettingsCommand = new RelayCommand(() => _ = NavigateToSettingsAsync());

        _ = NavigateToDashboardAsync();
    }

    private async Task NavigateToDashboardAsync()
    {
        CurrentPageViewModel = _dashboardViewModel;
        await _dashboardViewModel.RefreshStatusAsync();
    }

    private async Task NavigateToSubjectsAsync()
    {
        CurrentPageViewModel = _subjectsViewModel;
        await _subjectsViewModel.LoadAsync();
    }

    private async Task NavigateToAssignmentsAsync()
    {
        CurrentPageViewModel = _assignmentsViewModel;
        await _assignmentsViewModel.LoadAsync();
    }

    private async Task NavigateToMarksAsync()
    {
        CurrentPageViewModel = _marksViewModel;
        await _marksViewModel.LoadAsync();
    }

    private async Task NavigateToTimetableAsync()
    {
        CurrentPageViewModel = _timetableViewModel;
        await _timetableViewModel.LoadAsync();
    }

    private async Task NavigateToReportsAsync()
    {
        CurrentPageViewModel = _reportsViewModel;
        await _reportsViewModel.LoadSemestersAsync();
    }

    private async Task NavigateToSettingsAsync()
    {
        CurrentPageViewModel = _settingsViewModel;
        await _settingsViewModel.InitializeAsync();
    }
}
