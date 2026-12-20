using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace EPet;

/// <summary>A small dark speech bubble that pops up above a pet and fades away.</summary>
public sealed class SpeechBubble : Window
{
    private static readonly Brush Surface = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x26));
    private static readonly Brush Outline = new SolidColorBrush(Color.FromRgb(0x45, 0x45, 0x45));
    private static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(0xE7, 0xE7, 0xE7));

    private readonly TextBlock _text;
    private readonly DispatcherTimer _hideTimer;

    public SpeechBubble()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        IsHitTestVisible = false;

        _text = new TextBlock
        {
            Foreground = Ink,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 260,
        };

        var body = new Border
        {
            Background = Surface,
            BorderBrush = Outline,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(11, 6, 11, 7),
            Child = _text,
        };

        var tail = new Path
        {
            Data = Geometry.Parse("M0,0 L7,7 L14,0 Z"),
            Fill = Surface,
            Width = 14,
            Height = 7,
            Stretch = Stretch.None,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, -1, 0, 0),
            IsHitTestVisible = false,
        };

        var stack = new StackPanel();
        stack.Children.Add(body);
        stack.Children.Add(tail);
        Content = stack;

        _hideTimer = new DispatcherTimer();
        _hideTimer.Tick += (_, _) => FadeOut();

        SourceInitialized += (_, _) => Native.MakeOverlay(this);
        Closed += (_, _) => _hideTimer.Stop();
    }

    public TimeSpan ShowText(string text, Rect anchor, bool topmost)
    {
        if (string.IsNullOrWhiteSpace(text)) return TimeSpan.Zero;

        _text.Text = text;
        Topmost = topmost;

        // Park it at the pet before showing so it does not flash in the corner.
        Left = anchor.Left;
        Top = anchor.Top;
        Show();
        UpdateLayout();

        var width = ActualWidth > 1 ? ActualWidth : 220;
        var height = ActualHeight > 1 ? ActualHeight : 40;
        var area = SystemParameters.WorkArea;

        var left = anchor.Left + (anchor.Width - width) / 2;
        var top = anchor.Top - height - 6;
        if (top < area.Top) top = anchor.Bottom + 6;

        Left = Math.Max(area.Left + 2, Math.Min(left, area.Right - width - 2));
        Top = Math.Max(area.Top + 2, Math.Min(top, area.Bottom - height - 2));

        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));

        _hideTimer.Stop();
        var duration = TimeSpan.FromMilliseconds(4200 + Math.Min(3800, text.Length * 55));
        _hideTimer.Interval = duration;
        _hideTimer.Start();

        return duration + TimeSpan.FromMilliseconds(200);
    }

    private void FadeOut()
    {
        _hideTimer.Stop();
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180));
        fade.Completed += (_, _) => Hide();
        BeginAnimation(OpacityProperty, fade);
    }
}
