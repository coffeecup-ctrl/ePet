using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace EPet;

public partial class SettingsWindow : Window
{
    private readonly PetManager _manager;
    private readonly PetModel _pet;
    private string _behavior = Behaviors.Roam;

    public SettingsWindow(PetManager manager, PetModel pet)
    {
        InitializeComponent();
        _manager = manager;
        _pet = pet;

        var settings = PetStore.Settings;
        var menu = settings.Menu ?? new MenuSettings();

        TalkCheck.IsChecked = settings.TalkEnabled;
        WeatherCheck.IsChecked = settings.WeatherEnabled;
        CityBox.Text = settings.WeatherCity ?? "";
        IntervalSlider.Value = Math.Clamp(settings.TalkIntervalMinutes, 1, 120);
        WeatherChanceSlider.Value = Math.Clamp(settings.WeatherChance, 0, 100);
        CustomChanceSlider.Value = Math.Clamp(settings.CustomPhraseChance, 0, 100);
        PhrasesBox.Text = string.Join(Environment.NewLine,
            settings.CustomPhrases ?? new List<string>());

        MenuPetCheck.IsChecked = menu.ShowPet;
        MenuTalkCheck.IsChecked = menu.ShowTalk;
        MenuBehaviorCheck.IsChecked = menu.ShowBehavior;
        MenuSizeCheck.IsChecked = menu.ShowSize;
        MenuSpeedCheck.IsChecked = menu.ShowSpeed;
        MenuPositionCheck.IsChecked = menu.ShowPosition;
        MenuTogglesCheck.IsChecked = menu.ShowToggles;
        MenuPauseCheck.IsChecked = menu.ShowPauseHide;
        MenuManageCheck.IsChecked = menu.ShowManage;
        MenuSettingsCheck.IsChecked = menu.ShowSettings;

        _behavior = Behaviors.All.Contains(settings.DefaultBehavior)
            ? settings.DefaultBehavior
            : Behaviors.Roam;
        UpdateBehaviorButtons();

        FollowSlider.Value = Math.Clamp(settings.FollowOffset, 0, 200);
        StopTalkCheck.IsChecked = settings.StopWhileTalking;

        if (pet != null)
        {
            PetName.Text = pet.Name;
            SizeSlider.Value = Math.Clamp(pet.Scale, 10, 400);
            SpeedSlider.Value = Math.Clamp(pet.Speed, 10, 400);
        }
        else
        {
            PetSection.Visibility = Visibility.Collapsed;
        }

        SizeSlider.ValueChanged += (_, _) => UpdateLabels();
        SpeedSlider.ValueChanged += (_, _) => UpdateLabels();
        IntervalSlider.ValueChanged += (_, _) => UpdateLabels();
        WeatherChanceSlider.ValueChanged += (_, _) => UpdateLabels();
        CustomChanceSlider.ValueChanged += (_, _) => UpdateLabels();
        FollowSlider.ValueChanged += (_, _) => UpdateLabels();
        UpdateLabels();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Native.ApplyDarkTitleBar(this);
    }

    private void UpdateLabels()
    {
        SizeValue.Text = $"{SizeSlider.Value:0}%";
        SpeedValue.Text = $"{SpeedSlider.Value:0} px/с";
        IntervalValue.Text = $"{IntervalSlider.Value:0} мин";
        WeatherChanceValue.Text = $"{WeatherChanceSlider.Value:0}%";
        CustomChanceValue.Text = $"{CustomChanceSlider.Value:0}%";
        FollowValue.Text = $"{FollowSlider.Value:0} px";
    }

    private void UpdateBehaviorButtons()
    {
        BehRoamBtn.IsChecked = _behavior == Behaviors.Roam;
        BehFollowBtn.IsChecked = _behavior == Behaviors.Follow;
        BehSitBtn.IsChecked = _behavior == Behaviors.Sit;
    }

    private void Beh_Click(object sender, RoutedEventArgs e)
    {
        _behavior = sender == BehRoamBtn ? Behaviors.Roam
            : sender == BehFollowBtn ? Behaviors.Follow
            : Behaviors.Sit;
        UpdateBehaviorButtons();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var settings = PetStore.Settings;
        settings.TalkEnabled = TalkCheck.IsChecked == true;
        settings.WeatherEnabled = WeatherCheck.IsChecked == true;
        settings.WeatherCity = (CityBox.Text ?? "").Trim();
        settings.TalkIntervalMinutes = (int)Math.Round(IntervalSlider.Value);
        settings.WeatherChance = (int)Math.Round(WeatherChanceSlider.Value);
        settings.CustomPhraseChance = (int)Math.Round(CustomChanceSlider.Value);
        settings.CustomPhrases = (PhrasesBox.Text ?? "")
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();

        var menu = settings.Menu ??= new MenuSettings();
        menu.ShowPet = MenuPetCheck.IsChecked == true;
        menu.ShowTalk = MenuTalkCheck.IsChecked == true;
        menu.ShowBehavior = MenuBehaviorCheck.IsChecked == true;
        menu.ShowSize = MenuSizeCheck.IsChecked == true;
        menu.ShowSpeed = MenuSpeedCheck.IsChecked == true;
        menu.ShowPosition = MenuPositionCheck.IsChecked == true;
        menu.ShowToggles = MenuTogglesCheck.IsChecked == true;
        menu.ShowPauseHide = MenuPauseCheck.IsChecked == true;
        menu.ShowManage = MenuManageCheck.IsChecked == true;
        menu.ShowSettings = MenuSettingsCheck.IsChecked == true;

        settings.DefaultBehavior = _behavior;
        settings.FollowOffset = (int)Math.Round(FollowSlider.Value);
        settings.StopWhileTalking = StopTalkCheck.IsChecked == true;

        if (_pet != null)
        {
            _pet.Scale = SizeSlider.Value;
            _pet.Speed = SpeedSlider.Value;
        }

        WeatherService.Invalidate();
        _manager.NotifySettingsChanged();
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        var defaults = new AppSettings();

        TalkCheck.IsChecked = defaults.TalkEnabled;
        WeatherCheck.IsChecked = defaults.WeatherEnabled;
        CityBox.Text = defaults.WeatherCity;
        IntervalSlider.Value = defaults.TalkIntervalMinutes;
        WeatherChanceSlider.Value = defaults.WeatherChance;
        CustomChanceSlider.Value = defaults.CustomPhraseChance;
        PhrasesBox.Text = "";

        MenuPetCheck.IsChecked = true;
        MenuTalkCheck.IsChecked = true;
        MenuBehaviorCheck.IsChecked = true;
        MenuSizeCheck.IsChecked = true;
        MenuSpeedCheck.IsChecked = true;
        MenuPositionCheck.IsChecked = true;
        MenuTogglesCheck.IsChecked = true;
        MenuPauseCheck.IsChecked = true;
        MenuManageCheck.IsChecked = true;
        MenuSettingsCheck.IsChecked = true;

        _behavior = defaults.DefaultBehavior;
        UpdateBehaviorButtons();
        FollowSlider.Value = defaults.FollowOffset;
        StopTalkCheck.IsChecked = defaults.StopWhileTalking;

        if (_pet != null)
        {
            SizeSlider.Value = 100;
            SpeedSlider.Value = 80;
        }
    }
}
