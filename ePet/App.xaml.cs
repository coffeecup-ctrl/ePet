using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Forms = System.Windows.Forms;

namespace EPet;

public partial class App : Application
{
    public PetManager Manager { get; private set; }

    private MainWindow _main;
    private Forms.NotifyIcon _tray;
    private Forms.ToolStripMenuItem _pauseItem;
    private Forms.ToolStripMenuItem _visibleItem;
    private Forms.ToolStripMenuItem _clickItem;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            MessageBox.Show(args.Exception.Message, "ePet", MessageBoxButton.OK, MessageBoxImage.Error);
        };

        Manager = new PetManager();
        Manager.LoadFromDisk();

        _main = new MainWindow(Manager);
        MainWindow = _main;
        _main.Show();
        Native.BringToFront(_main);

        CreateTray();

        // Warm the weather cache and support a couple of handy launch switches.
        _ = WeatherService.GetAsync(PetStore.Settings);
        var args = e.Args ?? Array.Empty<string>();
        if (args.Contains("--settings"))
            Dispatcher.BeginInvoke(new Action(() => ShowSettings(_main.CurrentPet)));
        if (args.Contains("--say"))
            Dispatcher.BeginInvoke(new Action(async () =>
            {
                await Task.Delay(1200);
                if (Manager.Pets.Count == 0) return;
                var window = Manager.WindowOf(Manager.Pets[0]);
                if (window != null) await window.SpeakNowAsync();
            }));
    }

    private void CreateTray()
    {
        _tray = new Forms.NotifyIcon
        {
            Icon = IconFactory.AppIcon(),
            Text = "ePet — питомцы на рабочем столе",
            Visible = true,
        };

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Показать панель ePet", null, (_, _) => Dispatcher.Invoke(ShowPanel));

        _pauseItem = new Forms.ToolStripMenuItem("Пауза", null, (_, _) => Dispatcher.Invoke(TogglePause));
        menu.Items.Add(_pauseItem);

        _visibleItem = new Forms.ToolStripMenuItem("Скрыть питомцев", null, (_, _) => Dispatcher.Invoke(ToggleVisible));
        menu.Items.Add(_visibleItem);

        _clickItem = new Forms.ToolStripMenuItem("Пропуск кликов: выкл", null,
            (_, _) => Dispatcher.Invoke(() => Manager.SetClickThrough(!Manager.ClickThrough)));
        menu.Items.Add(_clickItem);

        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Настройки…", null, (_, _) => Dispatcher.Invoke(() => ShowSettings()));
        menu.Items.Add("Выход", null, (_, _) => Dispatcher.Invoke(ExitApp));

        menu.Opening += (_, _) => UpdateTrayText();
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => Dispatcher.Invoke(ShowPanel);
        _tray.BalloonTipTitle = "ePet";
        _tray.BalloonTipText = "Питомцы уже гуляют по рабочему столу. Нажмите здесь, чтобы открыть панель.";
        _tray.ShowBalloonTip(3000);
    }

    private void UpdateTrayText()
    {
        if (_pauseItem != null) _pauseItem.Text = Manager.AllPaused ? "Продолжить прогулку" : "Пауза";
        if (_visibleItem != null) _visibleItem.Text = Manager.AllVisible ? "Скрыть питомцев" : "Показать питомцев";
        if (_clickItem != null) _clickItem.Text = Manager.ClickThrough ? "Пропуск кликов: вкл" : "Пропуск кликов: выкл";
    }

    private void TogglePause()
    {
        if (Manager.AllPaused) Manager.ResumeAll();
        else Manager.PauseAll();
        UpdateTrayText();
    }

    private void ToggleVisible()
    {
        Manager.SetAllVisible(!Manager.AllVisible);
        UpdateTrayText();
    }

    public void Notify(string message)
    {
        if (_tray == null) return;
        _tray.BalloonTipTitle = "ePet";
        _tray.BalloonTipText = message;
        _tray.ShowBalloonTip(2500);
    }

    public void ShowPanel()
    {
        if (_main == null) return;
        if (!_main.IsVisible) _main.Show();
        if (_main.WindowState == WindowState.Minimized) _main.WindowState = WindowState.Normal;
        Native.BringToFront(_main);
    }

    /// <summary>Opens the fine-tuning dialog for one pet (or the selected one).</summary>
    public void ShowSettings(PetModel pet = null)
    {
        if (_main == null) return;

        var target = pet ?? _main.CurrentPet ?? Manager.Pets.FirstOrDefault();
        var window = new SettingsWindow(Manager, target) { Owner = _main };
        window.ShowDialog();
    }

    public void ExitApp()
    {
        Manager?.SaveAll();
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }
        _main?.ForceClose();
        Shutdown();
    }
}
