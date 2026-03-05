namespace AcademicManager.Desktop.ViewModels;

public abstract class PageViewModelBase : ViewModelBase
{
    public string PageTitle { get; }

    protected PageViewModelBase(string pageTitle)
    {
        PageTitle = pageTitle;
    }
}
