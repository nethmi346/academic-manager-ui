namespace AcademicManager.Desktop.ViewModels;

public sealed class SimplePageViewModel : PageViewModelBase
{
    public string Description { get; }

    public SimplePageViewModel(string title, string description)
        : base(title)
    {
        Description = description;
    }
}
