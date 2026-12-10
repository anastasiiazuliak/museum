using System.Windows;
using Museum.Views;

namespace Museum.Infrastructure;

internal sealed class CatalogDialogs(FileLoggerProvider logger)
{
    private LogWindow? _logWindow;

    public bool ConfirmExhibitRemoval(string name)
        => ConfirmRemoval("Видалення експоната", $"Видалити експонат «{name}» з каталогу?");

    public bool ConfirmHallRemoval(string name)
        => ConfirmRemoval("Видалення зали", $"Видалити залу «{name}» з каталогу?");

    private static bool ConfirmRemoval(string title, string question)
    {
        var dialog = new ConfirmRemovalWindow(title, question) { Owner = Application.Current.MainWindow };
        return dialog.ShowDialog() == true;
    }

    public void OpenLog()
    {
        if (_logWindow is not null)
        {
            if (_logWindow.WindowState == WindowState.Minimized)
                _logWindow.WindowState = WindowState.Normal;

            _logWindow.Activate();
            return;
        }

        var window = new LogWindow(logger.Path) { Owner = Application.Current.MainWindow };
        window.Closed += (_, _) => _logWindow = null;
        window.Show();
        _logWindow = window;
    }
}
