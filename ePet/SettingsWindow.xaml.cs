using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

namespace EPet;

public partial class SettingsWindow : Window
{
    private readonly PetManager _manager;
    private readonly PetModel _pet;
    private readonly List<CustomTask> _tasks = new();
    private string _behavior = Behaviors.Roam;
    private bool _loading = true;

    public SettingsWindow(PetManager manager, PetModel pet)
    {
        InitializeComponent();
        _manager = manager;
        _pet = pet;

        var settings = PetStore.Settings;
        var menu = settings.Menu ?? new MenuSettings();

        LanguageBox.SelectedIndex = (int)Localization.Parse(settings.Language);

        TalkCheck.IsChecked = settings.TalkEnabled;
        WeatherCheck.IsChecked = settings.WeatherEnabled;
        CityBox.Text = settings.WeatherCity ?? "";
        IntervalSlider.Value = Math.Clamp(settings.TalkIntervalMinutes, 1, 120);
        WeatherChanceSlider.Value = Math.Clamp(settings.WeatherChance, 0, 100);
        CustomChanceSlider.Value = Math.Clamp(settings.CustomPhraseChance, 0, 100);
        PhrasesBox.Text = string.Join(Environment.NewLine,
            settings.CustomPhrases ?? new List<string>());

        foreach (var task in settings.CustomTasks ?? new List<CustomTask>())
        {
            if (task == null) continue;
            _tasks.Add(new CustomTask { Name = task.Name ?? "", Command = task.Command ?? "" });
        }
        RefreshTasks();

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
        _loading = false;
    }

    private void LanguageBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_loading || LanguageBox.SelectedItem is not System.Windows.Controls.ComboBoxItem item) return;
        var code = item.Tag as string ?? "ru";
        Localization.Apply(code);
        PetStore.Settings.Language = code;
        UpdateLabels();
        _manager.NotifySettingsChanged();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Native.ApplyDarkTitleBar(this);
    }

    private void UpdateLabels()
    {
        SizeValue.Text = $"{SizeSlider.Value:0}%";
        SpeedValue.Text = $"{SpeedSlider.Value:0} {Loc.T("unit.pxs")}";
        IntervalValue.Text = $"{IntervalSlider.Value:0} {Loc.T("unit.min")}";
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

    // ------------------------------------------------------------ custom tasks

    private void RefreshTasks(int select = -1)
    {
        TasksList.ItemsSource = null;
        TasksList.ItemsSource = _tasks;
        if (select >= 0 && select < _tasks.Count) TasksList.SelectedIndex = select;
        TasksEmpty.Visibility = _tasks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void TasksList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (TasksList.SelectedItem is not CustomTask task) return;
        TaskNameBox.Text = task.Name ?? "";
        TaskCommandBox.Text = task.Command ?? "";
    }

    private void TaskAdd_Click(object sender, RoutedEventArgs e)
    {
        var command = (TaskCommandBox.Text ?? "").Trim();
        if (command.Length == 0) return;
        var name = (TaskNameBox.Text ?? "").Trim();
        if (name.Length == 0) name = command;

        _tasks.Add(new CustomTask { Name = name, Command = command });
        TaskNameBox.Text = "";
        TaskCommandBox.Text = "";
        RefreshTasks(_tasks.Count - 1);
    }

    private void TaskUpdate_Click(object sender, RoutedEventArgs e)
    {
        var index = TasksList.SelectedIndex;
        if (index < 0 || index >= _tasks.Count) return;
        var command = (TaskCommandBox.Text ?? "").Trim();
        if (command.Length == 0) return;
        var name = (TaskNameBox.Text ?? "").Trim();
        if (name.Length == 0) name = command;

        _tasks[index] = new CustomTask { Name = name, Command = command };
        RefreshTasks(index);
    }

    private void TaskRemove_Click(object sender, RoutedEventArgs e)
    {
        var index = TasksList.SelectedIndex;
        if (index < 0 || index >= _tasks.Count) return;
        _tasks.RemoveAt(index);
        TaskNameBox.Text = "";
        TaskCommandBox.Text = "";
        RefreshTasks(Math.Min(index, _tasks.Count - 1));
    }

    private void TaskBrowse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = Loc.T("settings.taskCommand"),
            Filter = "CMD/BAT|*.cmd;*.bat|" + Loc.T("common.allFiles"),
        };
        if (dialog.ShowDialog(this) != true) return;

        TaskCommandBox.Text = "\"" + dialog.FileName + "\"";
        if (string.IsNullOrWhiteSpace(TaskNameBox.Text))
            TaskNameBox.Text = Path.GetFileNameWithoutExtension(dialog.FileName);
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

        settings.CustomTasks = _tasks
            .Where(task => !string.IsNullOrWhiteSpace(task.Command))
            .Select(task => new CustomTask
            {
                Name = string.IsNullOrWhiteSpace(task.Name) ? task.Command.Trim() : task.Name.Trim(),
                Command = task.Command.Trim(),
            })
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

        LanguageBox.SelectedIndex = (int)AppLanguage.Russian;
        Localization.Apply(defaults.Language);
        TalkCheck.IsChecked = defaults.TalkEnabled;
        WeatherCheck.IsChecked = defaults.WeatherEnabled;
        CityBox.Text = defaults.WeatherCity;
        IntervalSlider.Value = defaults.TalkIntervalMinutes;
        WeatherChanceSlider.Value = defaults.WeatherChance;
        CustomChanceSlider.Value = defaults.CustomPhraseChance;
        PhrasesBox.Text = "";

        _tasks.Clear();
        TaskNameBox.Text = "";
        TaskCommandBox.Text = "";
        RefreshTasks();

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
