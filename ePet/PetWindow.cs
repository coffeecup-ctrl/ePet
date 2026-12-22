using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace EPet;

/// <summary>
/// A single transparent, always-on-top pet window. It walks around the desktop,
/// can be dragged, petted, resized, and has a right-click menu full of actions.
/// </summary>
public sealed class PetWindow : Window
{
    private readonly PetModel _pet;
    private readonly PetManager _manager;

    private readonly Image _image = new() { Stretch = Stretch.Uniform, IsHitTestVisible = false };
    private readonly ScaleTransform _flip = new(1, 1);
    private readonly TranslateTransform _bob = new(0, 0);
    private readonly TranslateTransform _hop = new(0, 0);
    private readonly ContextMenu _menu = new();
    private readonly SpeechBubble _bubble = new();

    private GifAnimator _gif;
    private DispatcherTimer _timer;
    private DispatcherTimer _talkTimer;
    private DispatcherTimer _greetingTimer;
    private bool _speaking;

    private double _baseWidth = 120;
    private double _baseHeight = 120;

    private double _targetX;
    private double _targetY;
    private DateTime _pauseUntil = DateTime.MinValue;
    private DateTime _last = DateTime.UtcNow;

    private bool _paused;
    private bool _dragging;
    private double _grabX;
    private double _grabY;
    private Point _downPoint;
    private bool _moved;

    public PetModel Pet => _pet;

    public PetWindow(PetModel pet, PetManager manager)
    {
        _pet = pet;
        _manager = manager;

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        Topmost = pet.AlwaysOnTop;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        var group = new TransformGroup();
        group.Children.Add(_flip);
        group.Children.Add(_bob);
        group.Children.Add(_hop);
        _image.RenderTransformOrigin = new Point(0.5, 0.5);
        _image.RenderTransform = group;
        Content = _image;

        LoadMedia();
        ApplyScale();
        PlaceInitial();

        ContextMenu = _menu;
        ContextMenuOpening += (_, _) => BuildMenu();

        SourceInitialized += (_, _) => Native.HideFromAltTab(this);
        Loaded += (_, _) =>
        {
            _last = DateTime.UtcNow;
            StartTimer();
            StartTalking();
        };
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) _bubble.Hide();
        };

        MouseLeftButtonDown += OnLeftDown;
        MouseMove += OnMove;
        MouseLeftButtonUp += OnLeftUp;
        MouseDoubleClick += (_, _) => Bounce();

        _pet.PropertyChanged += OnPetChanged;
        _manager.SettingsChanged += OnSettingsChanged;
        Closed += (_, _) => Cleanup();
    }

    // --------------------------------------------------------------- loading

    private void LoadMedia()
    {
        var path = PetStore.ImagePath(_pet);

        if (_pet.IsGif && File.Exists(path))
        {
            try
            {
                _gif = new GifAnimator(path, _image);
                var frame = _gif.FirstFrame;
                if (frame != null)
                {
                    _baseWidth = frame.PixelWidth * 96.0 / Math.Max(1.0, frame.DpiX);
                    _baseHeight = frame.PixelHeight * 96.0 / Math.Max(1.0, frame.DpiY);
                }
                _gif.Start();
            }
            catch
            {
                _gif = null;
            }
        }

        if (_gif == null)
        {
            var bitmap = File.Exists(path) ? ImageLoader.Load(path) : null;
            _image.Source = bitmap;
            if (bitmap != null)
            {
                _baseWidth = bitmap.PixelWidth * 96.0 / Math.Max(1.0, bitmap.DpiX);
                _baseHeight = bitmap.PixelHeight * 96.0 / Math.Max(1.0, bitmap.DpiY);
            }
        }

        // Keep 100% at a friendly on-screen size regardless of the source resolution.
        var longest = Math.Max(_baseWidth, _baseHeight);
        if (longest > 190)
        {
            var factor = 190 / longest;
            _baseWidth *= factor;
            _baseHeight *= factor;
        }

        _baseWidth = Math.Max(24, _baseWidth);
        _baseHeight = Math.Max(24, _baseHeight);
    }

    public void ApplyScale()
    {
        Width = Math.Max(16, _baseWidth * _pet.Scale / 100.0);
        Height = Math.Max(16, _baseHeight * _pet.Scale / 100.0);
        KeepOnScreen();
    }

    private void PlaceInitial()
    {
        var area = SystemParameters.WorkArea;
        var x = _pet.X ?? (area.Left + Random.Shared.NextDouble() * Math.Max(1, area.Width - Width));
        var y = _pet.Y ?? (area.Bottom - Height - 10);

        Left = Clamp(x, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - Height));
    }

    private void KeepOnScreen()
    {
        if (double.IsNaN(Left) || double.IsNaN(Top)) return;

        var area = SystemParameters.WorkArea;
        Left = Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
        _pet.X = Left;
        _pet.Y = Top;
    }

    // ---------------------------------------------------------------- walking

    private void StartTimer()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        PickTarget();
    }

    private void Tick()
    {
        var now = DateTime.UtcNow;
        var dt = Math.Min(0.1, (now - _last).TotalSeconds);
        _last = now;

        if (_paused || _pet.Behavior == Behaviors.Sit)
        {
            _bob.Y = 0;
            return;
        }

        var area = SystemParameters.WorkArea;

        if (now < _pauseUntil)
        {
            _bob.Y = Math.Sin(now.TimeOfDay.TotalMilliseconds / 300.0) * 1.5;
            return;
        }

        if (_pet.Behavior == Behaviors.Follow)
        {
            var cursor = CursorToDip();
            var offset = Math.Clamp(PetStore.Settings.FollowOffset, 0, 400);
            _targetX = cursor.X - Width / 2;
            _targetY = cursor.Y - Height / 2 + offset;
        }

        var dx = _targetX - Left;
        var dy = _targetY - Top;
        var distance = Math.Sqrt(dx * dx + dy * dy);

        if (distance < 6)
        {
            _pauseUntil = now.AddSeconds(1.2 + Random.Shared.NextDouble() * 2.8);
            PickTarget();
            return;
        }

        var speed = Math.Max(10, _pet.Speed);
        var step = Math.Min(distance, speed * dt);

        Left = Clamp(Left + dx / distance * step, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Clamp(Top + dy / distance * step, area.Top, Math.Max(area.Top, area.Bottom - Height));

        if (Math.Abs(dx) > 1) _flip.ScaleX = dx < 0 ? -1 : 1;
        _bob.Y = Math.Sin(now.TimeOfDay.TotalMilliseconds / 160.0) * 2.0;

        _pet.X = Left;
        _pet.Y = Top;
    }

    private void PickTarget()
    {
        var area = SystemParameters.WorkArea;
        _targetX = area.Left + Random.Shared.NextDouble() * Math.Max(1, area.Width - Width);
        _targetY = area.Top + Random.Shared.NextDouble() * Math.Max(1, area.Height - Height);
    }

    private Point CursorToDip()
    {
        var point = Native.CursorPosition();
        try
        {
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
                return source.CompositionTarget.TransformFromDevice.Transform(point);
        }
        catch
        {
            // Fall back to raw coordinates.
        }
        return point;
    }

    // ---------------------------------------------------------------- talking

    private void StartTalking()
    {
        _talkTimer = new DispatcherTimer();
        _talkTimer.Tick += async (_, _) => await SpeakAsync(false);
        UpdateTalkInterval();

        // Say hello shortly after launch, then follow the configured interval.
        _greetingTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(9 + Random.Shared.Next(7)),
        };
        _greetingTimer.Tick += async (_, _) =>
        {
            _greetingTimer.Stop();
            await SpeakAsync(false);
        };
        _greetingTimer.Start();
    }

    private void UpdateTalkInterval()
    {
        if (_talkTimer == null) return;
        var minutes = Math.Clamp(PetStore.Settings.TalkIntervalMinutes, 1, 240);
        _talkTimer.Interval = TimeSpan.FromMinutes(minutes);
    }

    public async Task SpeakNowAsync() => await SpeakAsync(true);

    private async Task SpeakAsync(bool force)
    {
        if (_speaking) return;
        if (!force && !PetStore.Settings.TalkEnabled) return;
        if (!IsVisible) return;

        _speaking = true;
        try
        {
            WeatherSnapshot weather = null;
            if (PetStore.Settings.WeatherEnabled)
                weather = await WeatherService.GetAsync(PetStore.Settings);

            if (!IsVisible) return;

            var settings = PetStore.Settings;
            var text = Dialogue.For(_pet, weather, settings);
            ShowBubble(text);
        }
        catch
        {
            // Speech is decorative; never crash the pet.
        }
        finally
        {
            _speaking = false;
        }
    }

    /// <summary>Shows a line above the pet and pauses walking while it stays on screen.</summary>
    private void ShowBubble(string text)
    {
        if (!IsVisible || string.IsNullOrWhiteSpace(text)) return;
        var duration = _bubble.ShowText(text, new Rect(Left, Top, Width, Height), Topmost);
        if (PetStore.Settings.StopWhileTalking)
            _pauseUntil = DateTime.UtcNow + duration;
    }

    // ------------------------------------------------------- chat submenu tasks

    public async Task SpeakWeatherAsync()
    {
        if (!IsVisible) return;
        try
        {
            var weather = await WeatherService.GetAsync(PetStore.Settings, force: true);
            if (!IsVisible) return;

            if (weather is not { Ok: true })
            {
                ShowBubble(Loc.T("say.weatherOff"));
                return;
            }

            var temp = weather.Temperature.HasValue
                ? $"{Math.Round(weather.Temperature.Value):0}°"
                : "—";
            var text = string.IsNullOrWhiteSpace(weather.City)
                ? Loc.T("say.weatherNoCity", temp, weather.Condition)
                : Loc.T("say.weatherAt", weather.City, temp, weather.Condition);
            ShowBubble(text);
        }
        catch
        {
            ShowBubble(Loc.T("say.weatherOff"));
        }
    }

    private void AddCalendarTask()
    {
        var title = InputDialog.Show(this, Loc.T("prompt.calendarTask"), "");
        if (string.IsNullOrWhiteSpace(title)) return;

        var nextHour = DateTime.Now.AddHours(1);
        var suggested = new DateTime(nextHour.Year, nextHour.Month, nextHour.Day, nextHour.Hour, 0, 0);
        var whenText = InputDialog.Show(this, Loc.T("prompt.calendarWhen"),
            suggested.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture));
        if (whenText == null) return;

        var when = CalendarService.ParseWhen(whenText);
        if (when == null)
        {
            ShowBubble(Loc.T("say.badTime"));
            return;
        }

        title = title.Trim();
        var formatted = when.Value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

        string file;
        try
        {
            file = CalendarService.CreateEventFile(title, when.Value, TimeSpan.FromHours(1));
        }
        catch
        {
            ShowBubble(Loc.T("say.calendarFail", AppPaths.TasksDir));
            return;
        }

        if (!CalendarService.Open(file))
        {
            ShowBubble(Loc.T("say.calendarFail", file));
            return;
        }

        var message = Loc.T("say.calendarAdded", title, formatted);
        ShowBubble(message);
        (Application.Current as App)?.Notify(message);
    }

    private void OpenCalendar()
    {
        if (!CalendarService.OpenCalendar())
            ShowBubble(Loc.T("say.calendarOpenFail"));
    }

    private void CreateAlarm()
    {
        var nextHour = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day,
            DateTime.Now.Hour, 0, 0).AddHours(1);
        var text = InputDialog.Show(this, Loc.T("prompt.alarmTime"),
            nextHour.ToString("HH:mm", CultureInfo.InvariantCulture));
        if (text == null) return;

        var when = CalendarService.ParseAlarm(text);
        if (when == null)
        {
            ShowBubble(Loc.T("say.badTimeShort"));
            return;
        }

        var label = Loc.T("alarm.default");
        AlarmService.Schedule(when.Value, () =>
        {
            try { System.Media.SystemSounds.Exclamation.Play(); } catch { /* no sound device */ }
            var ringing = Loc.T("say.alarmRinging", label);
            ShowBubble(ringing);
            (Application.Current as App)?.Notify(ringing);
        });

        ShowBubble(Loc.T("say.alarmSet", when.Value.ToString("HH:mm", CultureInfo.InvariantCulture)));
    }

    private async Task RunCustomTaskAsync(CustomTask task)
    {
        var name = string.IsNullOrWhiteSpace(task.Name) ? task.Command : task.Name;
        ShowBubble(Loc.T("say.taskRunning", name));
        try
        {
            var code = await CustomTaskRunner.RunAsync(task);
            ShowBubble(code == 0
                ? Loc.T("say.taskDone", name)
                : Loc.T("say.taskFailed", name, code));
        }
        catch
        {
            ShowBubble(Loc.T("say.taskFailed", name, "?"));
        }
    }

    private void OpenSettings() => ((App)Application.Current).ShowSettings(_pet);

    private void OnSettingsChanged()
    {
        UpdateTalkInterval();
        if (!PetStore.Settings.TalkEnabled) _bubble.Hide();
    }

    // -------------------------------------------------------------- interaction

    private void OnLeftDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;

        var position = e.GetPosition(this);
        _grabX = position.X;
        _grabY = position.Y;
        _downPoint = CursorToDip();
        _moved = false;
        _dragging = true;
        CaptureMouse();
        e.Handled = true;
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;

        var cursor = CursorToDip();
        if ((cursor - _downPoint).Length > 3) _moved = true;

        Left = cursor.X - _grabX;
        Top = cursor.Y - _grabY;
        _pet.X = Left;
        _pet.Y = Top;
    }

    private void OnLeftUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging) return;

        _dragging = false;
        ReleaseMouseCapture();

        if (!_moved) Bounce();

        _pauseUntil = DateTime.UtcNow.AddSeconds(1.5);
        PickTarget();
    }

    private void Bounce()
    {
        var animation = new DoubleAnimation(0, -16, TimeSpan.FromMilliseconds(120))
        {
            AutoReverse = true,
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        };
        _hop.BeginAnimation(TranslateTransform.YProperty, animation);
    }

    // ------------------------------------------------------------------- menu

    private void BuildMenu()
    {
        _menu.Items.Clear();
        var menu = PetStore.Settings.Menu ??= new MenuSettings();

        _menu.Items.Add(new MenuItem { Header = _pet.Name, IsEnabled = false, FontWeight = FontWeights.Bold });

        void Flush(List<UIElement> items)
        {
            if (items.Count == 0) return;
            _menu.Items.Add(new Separator());
            foreach (var item in items) _menu.Items.Add(item);
        }

        var basics = new List<UIElement>();
        if (menu.ShowPet) basics.Add(Item(Loc.T("menu.pet"), Bounce));
        if (menu.ShowTalk)
        {
            var talk = new MenuItem { Header = Loc.T("menu.talk") };
            talk.Items.Add(Item(Loc.T("menu.askWeather"), () => _ = SpeakWeatherAsync()));
            talk.Items.Add(Item(Loc.T("menu.addCalendarTask"), AddCalendarTask));
            talk.Items.Add(Item(Loc.T("menu.openCalendar"), OpenCalendar));
            talk.Items.Add(Item(Loc.T("menu.createAlarm"), CreateAlarm));
            talk.Items.Add(new Separator());
            talk.Items.Add(Item(Loc.T("menu.justChat"), () => _ = SpeakNowAsync()));

            var custom = PetStore.Settings.CustomTasks;
            var entries = custom?.Where(t => t != null && !string.IsNullOrWhiteSpace(t.Command)).ToList();
            if (entries is { Count: > 0 })
            {
                talk.Items.Add(new Separator());
                foreach (var entry in entries)
                {
                    var task = entry;
                    var label = string.IsNullOrWhiteSpace(task.Name) ? task.Command : task.Name;
                    talk.Items.Add(Item(label, () => _ = RunCustomTaskAsync(task)));
                }
            }

            basics.Add(talk);
        }
        Flush(basics);

        var behavior = new List<UIElement>();
        if (menu.ShowBehavior)
        {
            behavior.Add(Check(Loc.T("menu.follow"), _pet.Behavior == Behaviors.Follow,
                () => SetBehavior(Behaviors.Follow)));
            behavior.Add(Check(Loc.T("menu.roam"), _pet.Behavior == Behaviors.Roam,
                () => SetBehavior(Behaviors.Roam)));
            behavior.Add(Check(Loc.T("menu.sit"), _pet.Behavior == Behaviors.Sit,
                () => SetBehavior(Behaviors.Sit)));
        }
        Flush(behavior);

        if (menu.ShowSize)
        {
            var size = new MenuItem { Header = Loc.T("menu.size") };
            foreach (var value in new double[] { 25, 50, 75, 100, 150, 200, 300 })
            {
                var scale = value;
                size.Items.Add(Check($"{scale:0}%", Math.Abs(_pet.Scale - scale) < 0.5, () => SetScale(scale)));
            }
            Flush(new List<UIElement> { size });
        }

        if (menu.ShowSpeed)
        {
            var speed = new MenuItem { Header = Loc.T("menu.speed") };
            foreach (var option in new (string Label, double Value)[]
                     {
                         (Loc.T("speed.slow"), 40),
                         (Loc.T("speed.normal"), 80),
                         (Loc.T("speed.fast"), 150),
                         (Loc.T("speed.veryFast"), 260),
                     })
            {
                var value = option.Value;
                speed.Items.Add(Check(option.Label, Math.Abs(_pet.Speed - value) < 1, () => SetSpeed(value)));
            }
            Flush(new List<UIElement> { speed });
        }

        var position = new List<UIElement>();
        if (menu.ShowPosition)
        {
            position.Add(Item(Loc.T("menu.center"), CenterOnScreen));
            position.Add(Item(Loc.T("menu.random"), MoveRandom));
        }
        Flush(position);

        var toggles = new List<UIElement>();
        if (menu.ShowToggles)
        {
            toggles.Add(Check(Loc.T("common.topmost"), Topmost, ToggleAlwaysOnTop));
            toggles.Add(Check(Loc.T("menu.clickThrough"), _manager.ClickThrough, ToggleClickThrough));
        }
        Flush(toggles);

        var pauseHide = new List<UIElement>();
        if (menu.ShowPauseHide)
        {
            pauseHide.Add(Check(Loc.T(_paused ? "common.resume" : "common.pause"), _paused, () => SetPaused(!_paused)));
            pauseHide.Add(Item(Loc.T("common.hidePet"), HidePet));
        }
        Flush(pauseHide);

        var manage = new List<UIElement>();
        if (menu.ShowManage)
        {
            manage.Add(Item(Loc.T("common.renameEllipsis"), Rename));
            manage.Add(Item(Loc.T("common.duplicate"), () => _manager.DuplicatePet(_pet)));
            manage.Add(Item(Loc.T("common.deletePet"), Delete));
        }
        Flush(manage);

        var app = new List<UIElement>();
        if (menu.ShowSettings)
        {
            app.Add(Item(Loc.T("common.settingsShort"), OpenSettings));
            app.Add(Item(Loc.T("menu.panel"), () => _manager.ShowPanel()));
        }
        Flush(app);
    }

    private static MenuItem Item(string header, Action action)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => action();
        return item;
    }

    private static MenuItem Check(string header, bool isChecked, Action action)
    {
        var item = new MenuItem { Header = header, IsCheckable = true, IsChecked = isChecked };
        item.Click += (_, _) => action();
        return item;
    }

    private void SetBehavior(string behavior)
    {
        _pet.Behavior = behavior;
        if (behavior == Behaviors.Roam)
        {
            _last = DateTime.UtcNow;
            PickTarget();
        }
        _manager.Save();
    }

    private void SetScale(double scale)
    {
        _pet.Scale = scale;
        _manager.Save();
    }

    private void SetSpeed(double speed)
    {
        _pet.Speed = speed;
        _manager.Save();
    }

    private void ToggleAlwaysOnTop()
    {
        _pet.AlwaysOnTop = !_pet.AlwaysOnTop;
        Topmost = _pet.AlwaysOnTop;
        _manager.Save();
    }

    private void ToggleClickThrough()
    {
        var enabled = !_manager.ClickThrough;
        _manager.SetClickThrough(enabled);
        ((App)Application.Current).Notify(Loc.T(enabled ? "notify.clickOn" : "notify.clickOff"));
    }

    private void CenterOnScreen()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
        _pet.X = Left;
        _pet.Y = Top;
    }

    private void MoveRandom()
    {
        PickTarget();
        Left = _targetX;
        Top = _targetY;
        _pet.X = Left;
        _pet.Y = Top;
    }

    private void HidePet()
    {
        _manager.SetPetVisible(_pet, false);
        ((App)Application.Current).Notify(Loc.T("notify.hidden"));
    }

    private void Rename()
    {
        var name = InputDialog.Show(this, Loc.T("common.renameTitle"), _pet.Name);
        if (name != null) _manager.RenamePet(_pet, name);
    }

    private void Delete()
    {
        var result = MessageBox.Show(this, Loc.T("common.deleteAsk", _pet.Name), "ePet",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes) _manager.RemovePet(_pet);
    }

    // ------------------------------------------------------------------ state

    public void SetPaused(bool paused)
    {
        _paused = paused;
        if (!paused)
        {
            _last = DateTime.UtcNow;
            _pauseUntil = DateTime.MinValue;
            PickTarget();
        }
    }

    public void SetClickThrough(bool enabled) => Native.SetClickThrough(this, enabled);

    public void StorePosition()
    {
        _pet.X = Left;
        _pet.Y = Top;
        _pet.Visible = IsVisible;
    }

    private void OnPetChanged(object sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PetModel.Scale):
                ApplyScale();
                break;
            case nameof(PetModel.AlwaysOnTop):
                Topmost = _pet.AlwaysOnTop;
                break;
            case nameof(PetModel.Behavior):
                if (_pet.Behavior == Behaviors.Roam)
                {
                    _last = DateTime.UtcNow;
                    PickTarget();
                }
                break;
        }
    }

    private void Cleanup()
    {
        _timer?.Stop();
        _talkTimer?.Stop();
        _greetingTimer?.Stop();
        _gif?.Dispose();
        _bubble.Close();
        _pet.PropertyChanged -= OnPetChanged;
        _manager.SettingsChanged -= OnSettingsChanged;
    }

    private static double Clamp(double value, double min, double max) =>
        value < min ? min : value > max ? max : value;
}
