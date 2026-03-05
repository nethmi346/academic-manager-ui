using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;

namespace AcademicManager.Desktop.Services;

public sealed class DialogService : IDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message)
    {
        var lifetime = Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        var owner = lifetime?.MainWindow;

        var dialog = new Window
        {
            Width = 420,
            Height = 190,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Title = title
        };

        var tcs = new TaskCompletionSource<bool>();

        var messageText = new TextBlock
        {
            Text = message,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        };

        var yesButton = new Button
        {
            Content = "Yes",
            Width = 90,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        yesButton.Click += (_, _) =>
        {
            if (!tcs.Task.IsCompleted)
            {
                tcs.SetResult(true);
            }

            dialog.Close();
        };

        var noButton = new Button
        {
            Content = "No",
            Width = 90,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        noButton.Click += (_, _) =>
        {
            if (!tcs.Task.IsCompleted)
            {
                tcs.SetResult(false);
            }

            dialog.Close();
        };

        dialog.Closed += (_, _) =>
        {
            if (!tcs.Task.IsCompleted)
            {
                tcs.SetResult(false);
            }
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { noButton, yesButton }
        };
        Grid.SetRow(buttons, 1);

        dialog.Content = new Grid
        {
            Margin = new Thickness(16),
            RowDefinitions = new RowDefinitions("*,Auto"),
            Children =
            {
                messageText,
                buttons
            }
        };

        if (owner is not null)
        {
            await dialog.ShowDialog(owner);
        }
        else
        {
            dialog.Show();
        }

        return await tcs.Task;
    }
}
