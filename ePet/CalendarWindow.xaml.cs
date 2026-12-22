using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace EPet;

public partial class CalendarWindow : Window
{
    private DateTime _month;
    private DateTime _selectedDate;

    public CalendarWindow()
    {
        InitializeComponent();

        var today = DateTime.Today;
        _selectedDate = today;
        _month = new DateTime(today.Year, today.Month, 1);

        CalendarService.Changed += OnCalendarChanged;
        Localization.LanguageChanged += OnLanguageChanged;
        Closed += (_, _) =>
        {
            CalendarService.Changed -= OnCalendarChanged;
            Localization.LanguageChanged -= OnLanguageChanged;
        };

        RenderAll();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Native.ApplyDarkTitleBar(this);
    }

    private void OnCalendarChanged() => Dispatcher.Invoke(RenderAll);

    private void OnLanguageChanged(AppLanguage language) => Dispatcher.Invoke(RenderAll);

    private void Prev_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.AddMonths(-1);
        RenderCalendar();
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.AddMonths(1);
        RenderCalendar();
    }

    private void Today_Click(object sender, RoutedEventArgs e)
    {
        var today = DateTime.Today;
        _selectedDate = today;
        _month = new DateTime(today.Year, today.Month, 1);
        RenderAll();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var result = CalendarService.AddFromPrompt(this, _selectedDate, out var added);
        if (result == AddEventResult.BadTime)
        {
            MessageBox.Show(this, Loc.T("say.badTime"), Loc.T("calendar.title"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (result != AddEventResult.Added || added == null) return;

        (Application.Current as App)?.Manager?.Save();
        _selectedDate = added.Start.Date;
        _month = new DateTime(added.Start.Year, added.Start.Month, 1);
        RenderAll();
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string id }) return;
        if (!CalendarService.RemoveEvent(id)) return;
        (Application.Current as App)?.Manager?.Save();
    }

    private void Day_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: DateTime date }) return;
        _selectedDate = date.Date;
        if (date.Month != _month.Month || date.Year != _month.Year)
            _month = new DateTime(date.Year, date.Month, 1);
        RenderAll();
    }

    private void RenderAll()
    {
        RenderCalendar();
        RenderDay();
    }

    private void RenderCalendar()
    {
        MonthLabel.Text = MonthTitle();

        WeekdayGrid.Children.Clear();
        var culture = Localization.Culture;
        var firstDay = (int)culture.DateTimeFormat.FirstDayOfWeek;
        var japanese = Localization.Instance.Language == AppLanguage.Japanese;

        for (var i = 0; i < 7; i++)
        {
            var dow = (DayOfWeek)((firstDay + i) % 7);
            var label = culture.DateTimeFormat.AbbreviatedDayNames[(int)dow];
            if (!japanese) label = Capitalize(label);
            WeekdayGrid.Children.Add(new TextBlock
            {
                Text = label,
                Foreground = Res("Muted"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 4),
            });
        }

        DaysGrid.Children.Clear();
        var offset = (((int)_month.DayOfWeek - firstDay) + 7) % 7;
        var start = _month.AddDays(-offset);
        var today = DateTime.Today;
        var events = CalendarService.Events;
        var dayStyle = (Style)FindResource("CsDay");

        for (var i = 0; i < 42; i++)
        {
            var date = start.AddDays(i);
            var inMonth = date.Month == _month.Month && date.Year == _month.Year;
            var selected = date.Date == _selectedDate.Date;
            var isToday = date.Date == today;
            var count = events.Count(ev => ev.Start.Date == date.Date);

            var button = new Button
            {
                Tag = date,
                Style = dayStyle,
                Background = selected ? Res("ListActive") : Brushes.Transparent,
                BorderBrush = selected ? Res("Accent") : Brushes.Transparent,
            };
            button.Click += Day_Click;

            var content = new Grid();
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var number = new TextBlock
            {
                Text = date.Day.ToString(CultureInfo.InvariantCulture),
                FontSize = 12.5,
                Foreground = isToday ? Res("AccentHover") : Res(inMonth ? "TextBright" : "Muted"),
                FontWeight = isToday || selected ? FontWeights.SemiBold : FontWeights.Normal,
            };
            content.Children.Add(number);

            if (count > 0)
            {
                var marker = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    HorizontalAlignment = HorizontalAlignment.Left,
                };
                marker.Children.Add(new Ellipse
                {
                    Width = 6,
                    Height = 6,
                    Fill = Res("Accent"),
                    Margin = new Thickness(0, 0, 4, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                });
                marker.Children.Add(new TextBlock
                {
                    Text = count.ToString(CultureInfo.InvariantCulture),
                    FontSize = 10,
                    Foreground = Res("Muted"),
                });
                Grid.SetRow(marker, 1);
                content.Children.Add(marker);
            }

            button.Content = content;
            DaysGrid.Children.Add(button);
        }
    }

    private void RenderDay()
    {
        SelectedDateLabel.Text = FormatDay(_selectedDate);
        EventsPanel.Children.Clear();

        var events = CalendarService.Events
            .Where(ev => ev.Start.Date == _selectedDate.Date)
            .OrderBy(ev => ev.Start)
            .ToList();

        if (events.Count == 0)
        {
            EventsPanel.Children.Add(new TextBlock
            {
                Text = Loc.T("calendar.empty"),
                Foreground = Res("Muted"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0),
            });
            return;
        }

        foreach (var ev in events)
        {
            var card = new Border
            {
                Background = Res("EditorBg"),
                BorderBrush = Res("PanelBorder"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(10, 8, 6, 8),
                Margin = new Thickness(0, 0, 0, 8),
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var text = new StackPanel();
            text.Children.Add(new TextBlock
            {
                Text = ev.Start.ToString("HH:mm", CultureInfo.InvariantCulture),
                Foreground = Res("AccentHover"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
            });
            text.Children.Add(new TextBlock
            {
                Text = ev.Title,
                Foreground = Res("TextBright"),
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0),
            });
            grid.Children.Add(text);

            var remove = new Button
            {
                Content = "×",
                Style = (Style)FindResource("CsGhost"),
                Padding = new Thickness(7, 1, 7, 1),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Top,
                Tag = ev.Id,
                ToolTip = Loc.T("calendar.deleteTip"),
            };
            remove.Click += Remove_Click;
            Grid.SetColumn(remove, 1);
            grid.Children.Add(remove);

            card.Child = grid;
            EventsPanel.Children.Add(card);
        }
    }

    private string MonthTitle()
    {
        if (Localization.Instance.Language == AppLanguage.Japanese)
            return $"{_month:yyyy}年{_month.Month}月";
        return Capitalize(_month.ToString("MMMM yyyy", Localization.Culture));
    }

    private static string FormatDay(DateTime date)
    {
        var culture = Localization.Culture;
        if (Localization.Instance.Language == AppLanguage.Japanese)
            return date.ToString("yyyy年M月d日 (ddd)", culture);
        return Capitalize(date.ToString("dddd, d MMMM yyyy", culture));
    }

    private static string Capitalize(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return char.ToUpper(text[0], Localization.Culture) + text.Substring(1);
    }

    private Brush Res(string key) => (Brush)FindResource(key);
}
