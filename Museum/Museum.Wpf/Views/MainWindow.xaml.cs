using System.Windows;
using Microsoft.Extensions.Logging;
using Museum.ViewModels;
using Forms = System.Windows.Forms;

namespace Museum.Views;

internal partial class MainWindow : Window
{
    private readonly Forms.NotifyIcon _trayIcon;
    private readonly Forms.ContextMenuStrip _trayMenu;
    private readonly ILogger<MainWindow> _logger;
    private bool _trayHintShown;
    private WindowState _previousState;

    public MainWindow(CatalogViewModel viewModel, ILogger<MainWindow> logger)
    {
        InitializeComponent();
        DataContext = viewModel;
        _logger = logger;
        _trayMenu = new Forms.ContextMenuStrip();
        _trayMenu.Items.Add("Віxj дкрити каталог", null, (_, _) => RestoreFromTray());
        _trayMenu.Items.Add("Вийти", null, (_, _) => Close());
        _trayIcon = new Forms.NotifyIcon
        {
            Text = "Музей · Каталог експонатів",
            Icon = System.Drawing.SystemIcons.Application,
            ContextMenuStrip = _trayMenu
        };
        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();
    }

    private void SendToTray_Click(object sender, RoutedEventArgs e) => SendToTray();

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized)
            SendToTray();
        else
            _previousState = WindowState;
    }

    private void SendToTray()
    {
        _trayIcon.Visible = true;
        Hide();
        _logger.LogInformation("Каталог згорнуто в трей.");
        if (_trayHintShown)
            return;

        _trayHintShown = true;
        _trayIcon.ShowBalloonTip(2500, "Музей", "Двічі клацніть значок, щоб повернути каталог.", Forms.ToolTipIcon.Info);
    }

    private void RestoreFromTray()
    {
        WindowState = _previousState;
        Show();
        Activate();
        _trayIcon.Visible = false;
        _logger.LogInformation("Каталог відкрито з трея.");
    }

    protected override void OnClosed(EventArgs e)
    {
        _trayIcon.Dispose();
        _trayMenu.Dispose();
        base.OnClosed(e);
    }
}
