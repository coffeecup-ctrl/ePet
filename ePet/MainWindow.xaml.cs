using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace EPet;

public partial class MainWindow : Window
{
    private const double MinScale = 10;
    private const double MaxScale = 400;
    private const double ScaleStep = 25;
    private static readonly double[] SpeedSteps = { 40, 80, 150, 260 };

    private readonly PetManager _manager;
    private readonly DispatcherTimer _weatherTimer;
    private bool _forceClose;
    private bool _loadingLanguage = true;

    public MainWindow(PetManager manager)
    {
        InitializeComponent();
        _manager = manager;

        TrySetIcon();

        PetsList.ItemsSource = manager.Pets;
        LanguageBox.SelectedIndex = (int)Localization.Parse(PetStore.Settings.Language);
        _loadingLanguage = false;
        manager.Pets.CollectionChanged += (_, _) => OnPetsChanged();
        manager.Changed += RefreshState;
        manager.SettingsChanged += OnSettingsChanged;

        SizeSlider.ValueChanged += (_, _) => _manager.SaveSoon();
        SpeedSlider.ValueChanged += (_, _) => _manager.SaveSoon();

        WeatherService.Updated += OnWeatherUpdated;
        _weatherTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(20) };
        _weatherTimer.Tick += async (_, _) => await RefreshWeatherAsync();
        _weatherTimer.Start();
        _ = RefreshWeatherAsync();

        RefreshEmpty();
        RefreshState();

        // Pre-select the first pet so the details panel and settings have a target.
        if (PetsList.SelectedItem == null && manager.Pets.Count > 0)
            PetsList.SelectedIndex = 0;

        UpdateEditor();
    }

    public PetModel CurrentPet => SelectedPet;

    private PetModel SelectedPet => PetsList.SelectedItem as PetModel;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Native.ApplyDarkTitleBar(this);
    }

    private void TrySetIcon()
    {
        try
        {
            using var icon = IconFactory.AppIcon();
            Icon = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            Icon.Freeze();
        }
        catch
        {
            // The window simply keeps the default icon.
        }
    }

    public void ForceClose()
    {
        _forceClose = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_forceClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnClosing(e);
    }

    // --------------------------------------------------------------- state

    private void OnPetsChanged()
    {
        RefreshEmpty();
        RefreshState();
        UpdateEditor();
    }

    private void RefreshState()
    {
        SidebarRun.Content = Loc.T(_manager.AllPaused ? "common.resume" : "common.pause");
        SidebarHide.Content = Loc.T(_manager.AllVisible ? "common.hidePets" : "common.showPets");

        WelcomePause.Content = Loc.T(_manager.AllPaused ? "common.resume" : "common.pause");
        WelcomeHide.Content = Loc.T(_manager.AllVisible ? "common.hidePets" : "common.showPets");
        WelcomeClick.Content = Loc.T(_manager.ClickThrough ? "common.clickOn" : "common.clickOff");

        StatusRun.Text = Loc.T(_manager.AllPaused ? "common.pause" : "common.walking");
        StatusClick.Text = Loc.T(_manager.ClickThrough ? "common.clickOn" : "common.clickOff");

        RefreshEmpty();
        UpdateEditor();
    }

    private void RefreshEmpty()
    {
        var count = _manager.Pets.Count;
        CountText.Text = count.ToString();
        StatusPets.Text = count switch
        {
            0 => Loc.T("common.petsZero"),
            1 => Loc.T("common.petsOne"),
            _ => Loc.T("common.petsMany", count),
        };
    }

    private void UpdateEditor()
    {
        var pet = SelectedPet;
        if (pet == null)
        {
            DetailsPanel.DataContext = null;
            DetailsPanel.Visibility = Visibility.Collapsed;
            WelcomePanel.Visibility = Visibility.Visible;
            TabTitle.Text = Loc.T("common.pets");
            return;
        }

        DetailsPanel.DataContext = pet;
        DetailsPanel.Visibility = Visibility.Visible;
        WelcomePanel.Visibility = Visibility.Collapsed;
        TabTitle.Text = pet.Name;
    }

    private void PetsList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateEditor();

    // ------------------------------------------------------------- handlers

    private void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = Loc.T("common.addPet"),
            Filter = "PNG/GIF/JPG/BMP|*.png;*.gif;*.jpg;*.jpeg;*.bmp|" + Loc.T("common.allFiles"),
            Multiselect = true,
        };

        if (dialog.ShowDialog(this) != true) return;

        var before = _manager.Pets.Count;
        foreach (var file in dialog.FileNames) _manager.AddPet(file);
        if (_manager.Pets.Count > before) PetsList.SelectedItem = _manager.Pets[^1];
    }

    private void LaunchBtn_Click(object sender, RoutedEventArgs e) => _manager.ResumeAll();

    private void PauseBtn_Click(object sender, RoutedEventArgs e) => _manager.PauseAll();

    private void SidebarRun_Click(object sender, RoutedEventArgs e)
    {
        if (_manager.AllPaused) _manager.ResumeAll();
        else _manager.PauseAll();
    }

    private void HideBtn_Click(object sender, RoutedEventArgs e) => _manager.SetAllVisible(!_manager.AllVisible);

    private void ClickBtn_Click(object sender, RoutedEventArgs e) => _manager.SetClickThrough(!_manager.ClickThrough);

    private void CalendarBtn_Click(object sender, RoutedEventArgs e) =>
        ((App)Application.Current).ShowCalendar();

    private void FolderBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            AppPaths.Ensure();
            Process.Start(new ProcessStartInfo { FileName = AppPaths.RootDir, UseShellExecute = true });
        }
        catch
        {
            // Explorer is not essential.
        }
    }

    private void AboutBtn_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this, Loc.T("about.text") + AppPaths.RootDir,
            Loc.T("common.about"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SettingsBtn_Click(object sender, RoutedEventArgs e) =>
        ((App)Application.Current).ShowSettings(SelectedPet);

    private void SettingsSelected_Click(object sender, RoutedEventArgs e) =>
        ((App)Application.Current).ShowSettings(SelectedPet);

    private void OnSettingsChanged()
    {
        WeatherService.Invalidate();
        _ = RefreshWeatherAsync();
    }

    private void OnWeatherUpdated(WeatherSnapshot weather) =>
        Dispatcher.Invoke(() => UpdateWeather(weather));

    private async Task RefreshWeatherAsync()
    {
        var weather = await WeatherService.GetAsync(PetStore.Settings);
        UpdateWeather(weather);
    }

    private void UpdateWeather(WeatherSnapshot weather)
    {
        _lastWeather = weather;
        if (weather is { Ok: true })
        {
            var temperature = weather.Temperature.HasValue
                ? $"{Math.Round(weather.Temperature.Value):0}°"
                : "—";
            StatusWeather.Text = Loc.T("common.weatherFormat", temperature, weather.Condition);
        }
        else
        {
            StatusWeather.Text = Loc.T("common.weatherNone");
        }
    }

    // ------------------------------------------------------- detail actions

    private void CycleBehaviorDetail_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        pet.Behavior = Behaviors.Next(pet.Behavior);
        _manager.Save();
        UpdateEditor();
    }

    private void SizeMinus_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        pet.Scale = Math.Max(MinScale, pet.Scale - ScaleStep);
        _manager.Save();
    }

    private void SizePlus_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        pet.Scale = Math.Min(MaxScale, pet.Scale + ScaleStep);
        _manager.Save();
    }

    private void SpeedMinus_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        pet.Speed = SpeedSteps[Math.Max(0, NearestSpeedIndex(pet.Speed) - 1)];
        _manager.Save();
    }

    private void SpeedPlus_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        pet.Speed = SpeedSteps[Math.Min(SpeedSteps.Length - 1, NearestSpeedIndex(pet.Speed) + 1)];
        _manager.Save();
    }

    private static int NearestSpeedIndex(double speed)
    {
        var best = 0;
        var bestDiff = double.MaxValue;
        for (var i = 0; i < SpeedSteps.Length; i++)
        {
            var diff = Math.Abs(SpeedSteps[i] - speed);
            if (diff >= bestDiff) continue;
            bestDiff = diff;
            best = i;
        }
        return best;
    }

    private void TopmostCheck_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        pet.AlwaysOnTop = TopmostCheck.IsChecked == true;
        _manager.Save();
    }

    private void VisibleCheck_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        _manager.SetPetVisible(pet, VisibleCheck.IsChecked == true);
    }

    private void RenameSelected_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        var name = InputDialog.Show(this, Loc.T("common.renameTitle"), pet.Name);
        if (name == null) return;
        _manager.RenamePet(pet, name);
        UpdateEditor();
    }

    private void DuplicateSelected_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        var before = _manager.Pets.Count;
        _manager.DuplicatePet(pet);
        if (_manager.Pets.Count > before) PetsList.SelectedItem = _manager.Pets[^1];
    }

    private void DeleteSelected_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPet is not PetModel pet) return;
        var result = MessageBox.Show(this, Loc.T("common.deleteAsk", pet.Name), "ePet",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        var index = PetsList.SelectedIndex;
        _manager.RemovePet(pet);
        if (_manager.Pets.Count > 0)
            PetsList.SelectedIndex = Math.Min(index, _manager.Pets.Count - 1);
    }

    // --------------------------------------------------------------- language

    private WeatherSnapshot _lastWeather;

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingLanguage) return;
        if (LanguageBox.SelectedItem is not ComboBoxItem item) return;
        Localization.Apply(item.Tag as string ?? "ru");
    }

    public void RefreshLanguage()
    {
        var index = (int)Localization.Instance.Language;
        if (LanguageBox.SelectedIndex != index)
        {
            _loadingLanguage = true;
            LanguageBox.SelectedIndex = index;
            _loadingLanguage = false;
        }
        RefreshState();
        RefreshEmpty();
        UpdateEditor();
        if (_lastWeather != null) UpdateWeather(_lastWeather);
    }

    public void UpdateWeatherFromService(WeatherSnapshot weather)
    {
        UpdateWeather(weather);
    }
}
