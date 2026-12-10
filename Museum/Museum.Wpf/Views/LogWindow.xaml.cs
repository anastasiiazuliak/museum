using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Museum.Views;

internal partial class LogWindow : Window
{
    private readonly string _path;
    private readonly CancellationTokenSource _lifetime = new();
    private bool _isReading;

    public LogWindow(string path)
    {
        _path = path;
        InitializeComponent();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) => await ReloadAsync();

    private void Close_Executed(object sender, ExecutedRoutedEventArgs e) => Close();

    private void Refresh_CanExecute(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = !_isReading;

    private async void Refresh_Executed(object sender, ExecutedRoutedEventArgs e) => await ReloadAsync();

    private async Task ReloadAsync()
    {
        if (_isReading)
            return;

        _isReading = true;
        CommandManager.InvalidateRequerySuggested();
        CancellationToken cancellationToken = _lifetime.Token;
        SetStatus("Читаю журнал…");
        try
        {
            await using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete,
                bufferSize: 4096, useAsync: true);
            using var reader = new StreamReader(stream);
            string text = await reader.ReadToEndAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            LogText.Text = text;
            LogText.ScrollToEnd();
            SetStatus(text.Length == 0 ? "Журнал поки порожній." : "Журнал оновлено.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            SetStatus("Файл журналу ще не створено.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus($"Не вдалося прочитати журнал. {ex.Message}", isError: true);
        }
        finally
        {
            _isReading = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void SetStatus(string message, bool isError = false)
    {
        LogStatus.Text = message;
        LogStatus.Foreground = (Brush)FindResource(isError ? "ErrorBrush" : "Muted");
    }

    protected override void OnClosed(EventArgs e)
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        base.OnClosed(e);
    }
}
