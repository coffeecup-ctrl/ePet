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
    private CalendarWindow _calendar;
    private Forms.NotifyIcon _tray;
    private Forms.ToolStripMenuItem _panelItem;
    private Forms.ToolStripMenuItem _pauseItem;
    private Forms.ToolStripMenuItem _visibleItem;
    private Forms.ToolStripMenuItem _clickItem;
    private Forms.ToolStripMenuItem _settingsItem;
    private Forms.ToolStripMenuItem _exitItem;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            MessageBox.Show(args.Exception.Message, "ePet", MessageBoxButton.OK, MessageBoxImage.Error);
        };

        Localization.LanguageChanged += OnLanguageChanged;

        Manager = new PetManager();
        Manager.LoadFromDisk();
        Manager.EnsureBasePet();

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
            Text = Loc.T("tray.text"),
            Visible = true,
        };

        var menu = new Forms.ContextMenuStrip();

        _panelItem = new Forms.ToolStripMenuItem(Loc.T("tray.panel"), null, (_, _) => Dispatcher.Invoke(ShowPanel));
        menu.Items.Add(_panelItem);

        _pauseItem = new Forms.ToolStripMenuItem(Loc.T("common.pause"), null, (_, _) => Dispatcher.Invoke(TogglePause));
        menu.Items.Add(_pauseItem);

        _visibleItem = new Forms.ToolStripMenuItem(Loc.T("common.hidePets"), null, (_, _) => Dispatcher.Invoke(ToggleVisible));
        menu.Items.Add(_visibleItem);

        _clickItem = new Forms.ToolStripMenuItem(Loc.T("tray.clickOff"), null,
            (_, _) => Dispatcher.Invoke(() => Manager.SetClickThrough(!Manager.ClickThrough)));
        menu.Items.Add(_clickItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        _settingsItem = new Forms.ToolStripMenuItem(Loc.T("common.settingsShort"), null, (_, _) => Dispatcher.Invoke(() => ShowSettings()));
        menu.Items.Add(_settingsItem);
        _exitItem = new Forms.ToolStripMenuItem(Loc.T("tray.exit"), null, (_, _) => Dispatcher.Invoke(ExitApp));
        menu.Items.Add(_exitItem);

        menu.Opening += (_, _) => UpdateTrayText();
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => Dispatcher.Invoke(ShowPanel);
        _tray.BalloonTipTitle = Loc.T("app.title");
    }

    private void UpdateTrayText()
    {
        if (_tray != null) _tray.Text = Loc.T("tray.text");
        if (_panelItem != null) _panelItem.Text = Loc.T("tray.panel");
        if (_pauseItem != null) _pauseItem.Text = Manager.AllPaused ? Loc.T("common.resume") : Loc.T("common.pause");
        if (_visibleItem != null) _visibleItem.Text = Manager.AllVisible ? Loc.T("common.hidePets") : Loc.T("common.showPets");
        if (_clickItem != null) _clickItem.Text = Manager.ClickThrough ? Loc.T("tray.clickOn") : Loc.T("tray.clickOff");
        if (_settingsItem != null) _settingsItem.Text = Loc.T("common.settingsShort");
        if (_exitItem != null) _exitItem.Text = Loc.T("tray.exit");
    }

    private void OnLanguageChanged(AppLanguage language)
    {
        PetStore.Settings.Language = Localization.Code;
        UpdateTrayText();
        WeatherService.Invalidate();
        _ = Dispatcher.BeginInvoke(new Action(() =>
        {
            _main?.RefreshLanguage();
            foreach (var pet in Manager.Pets) pet.RefreshLocalized();
            Manager.RenameBasePets();
            _ = RefreshWeatherAsync();
            Manager.Save();
        }));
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
        _tray.BalloonTipTitle = Loc.T("app.title");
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

    /// <summary>Opens ePet's built-in calendar window (single instance).</summary>
    public void ShowCalendar()
    {
        if (_calendar == null || !_calendar.IsLoaded)
        {
            _calendar = new CalendarWindow();
            _calendar.Closed += (_, _) => _calendar = null;
        }
        if (!_calendar.IsVisible) _calendar.Show();
        if (_calendar.WindowState == WindowState.Minimized) _calendar.WindowState = WindowState.Normal;
        Native.BringToFront(_calendar);
    }

    /// <summary>Opens the fine-tuning dialog for one pet (or the selected one).</summary>
    public void ShowSettings(PetModel pet = null)
    {
        if (_main == null) return;

        var target = pet ?? _main.CurrentPet ?? Manager.Pets.FirstOrDefault();
        var window = new SettingsWindow(Manager, target) { Owner = _main };
        window.ShowDialog();
    }

    private async Task RefreshWeatherAsync()
    {
        var weather = await WeatherService.GetAsync(PetStore.Settings);
        _main?.UpdateWeatherFromService(weather);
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
