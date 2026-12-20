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

    public MainWindow(PetManager manager)
    {
        InitializeComponent();
        _manager = manager;

        TrySetIcon();

        PetsList.ItemsSource = manager.Pets;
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
        SidebarRun.Content = _manager.AllPaused ? "Продолжить" : "Пауза";
        SidebarHide.Content = _manager.AllVisible ? "Скрыть питомцев" : "Показать питомцев";

        WelcomePause.Content = _manager.AllPaused ? "Продолжить" : "Пауза";
        WelcomeHide.Content = _manager.AllVisible ? "Скрыть питомцев" : "Показать питомцев";
        WelcomeClick.Content = _manager.ClickThrough ? "Клики сквозь: вкл" : "Клики сквозь: выкл";

        StatusRun.Text = _manager.AllPaused ? "Пауза" : "Гуляют";
        StatusClick.Text = _manager.ClickThrough ? "Клики сквозь: вкл" : "Клики сквозь: выкл";

        RefreshEmpty();
        UpdateEditor();
    }

    private void RefreshEmpty()
    {
        var count = _manager.Pets.Count;
        CountText.Text = count.ToString();
        StatusPets.Text = count switch
        {
            0 => "0 питомцев",
            1 => "1 питомец",
            _ => $"{count} питомцев",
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
            TabTitle.Text = "Питомцы";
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
            Title = "Добавить питомца",
            Filter = "Изображения (*.png;*.gif;*.jpg;*.jpeg;*.bmp)|*.png;*.gif;*.jpg;*.jpeg;*.bmp|Все файлы (*.*)|*.*",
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
        MessageBox.Show(this,
            "ePet 1.0\n\n" +
            "Питомцы гуляют по рабочему столу поверх других окон.\n\n" +
            "• Правый клик по питомцу — меню с действиями\n" +
            "• Перетащите питомца мышью\n" +
            "• Двойной клик — погладить\n" +
            "• Питомец говорит с учётом времени и погоды\n\n" +
            "Настройки и картинки: " + AppPaths.RootDir,
            "О программе ePet", MessageBoxButton.OK, MessageBoxImage.Information);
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
        if (weather is { Ok: true })
        {
            var temperature = weather.Temperature.HasValue
                ? $"{Math.Round(weather.Temperature.Value):0}°"
                : "—";
            StatusWeather.Text = $"Погода: {temperature}, {weather.Condition}";
        }
        else
        {
            StatusWeather.Text = "Погода: нет данных";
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
        var name = InputDialog.Show(this, "Переименовать питомца", pet.Name);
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
        var result = MessageBox.Show(this, $"Удалить «{pet.Name}»?", "ePet",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        var index = PetsList.SelectedIndex;
        _manager.RemovePet(pet);
        if (_manager.Pets.Count > 0)
            PetsList.SelectedIndex = Math.Min(index, _manager.Pets.Count - 1);
    }
}
