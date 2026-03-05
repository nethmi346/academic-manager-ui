using System.Windows.Input;

namespace AcademicManager.Desktop.ViewModels;

public sealed class RelayCommandWithParameter<T> : ICommand
{
    private readonly Action<T?> _execute;
    private readonly Func<T?, bool>? _canExecute;

    public RelayCommandWithParameter(Action<T?> execute, Func<T?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        if (_canExecute is null)
        {
            return true;
        }

        return _canExecute(Cast(parameter));
    }

    public void Execute(object? parameter)
    {
        _execute(Cast(parameter));
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    private static T? Cast(object? parameter)
    {
        if (parameter is null)
        {
            return default;
        }

        if (parameter is T typed)
        {
            return typed;
        }

        return default;
    }
}
