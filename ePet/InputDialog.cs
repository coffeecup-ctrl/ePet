using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EPet;

/// <summary>A tiny dark-themed text prompt used for renaming pets.</summary>
public static class InputDialog
{
    private static readonly Brush Surface = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
    private static readonly Brush Field = new SolidColorBrush(Color.FromRgb(0x3C, 0x3C, 0x3C));
    private static readonly Brush Stroke = new SolidColorBrush(Color.FromRgb(0x3C, 0x3C, 0x3C));
    private static readonly Brush Text = new SolidColorBrush(Color.FromRgb(0xE7, 0xE7, 0xE7));
    private static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(0x85, 0x85, 0x85));
    private static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(0x00, 0x7A, 0xCC));

    public static string Show(Window owner, string title, string initial)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 420,
            Height = 200,
            Owner = owner,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.ToolWindow,
            Background = Surface,
        };

        var grid = new Grid { Margin = new Thickness(20) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var label = new TextBlock
        {
            Text = title,
            Foreground = Text,
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 8),
        };
        Grid.SetRow(label, 0);

        var box = new TextBox
        {
            Text = initial ?? "",
            Padding = new Thickness(10, 8, 10, 8),
            FontSize = 14,
            Background = Field,
            Foreground = Text,
            BorderBrush = Stroke,
            BorderThickness = new Thickness(1),
            CaretBrush = Brushes.White,
        };
        Grid.SetRow(box, 1);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
        };
        Grid.SetRow(buttons, 2);

        var ok = new Button
        {
            Content = Loc.T("dialog.save"),
            Width = 120,
            Padding = new Thickness(0, 8, 0, 8),
            Background = Accent,
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 8, 0),
        };

        var cancel = new Button
        {
            Content = Loc.T("dialog.cancel"),
            Width = 100,
            Padding = new Thickness(0, 8, 0, 8),
            Background = Field,
            Foreground = Muted,
            BorderThickness = new Thickness(0),
            FontWeight = FontWeights.SemiBold,
        };

        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        grid.Children.Add(label);
        grid.Children.Add(box);
        grid.Children.Add(buttons);
        dialog.Content = grid;

        var accepted = false;

        ok.Click += (_, _) =>
        {
            accepted = true;
            dialog.Close();
        };
        cancel.Click += (_, _) => dialog.Close();
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                accepted = true;
                dialog.Close();
            }
            else if (e.Key == Key.Escape)
            {
                dialog.Close();
            }
        };

        dialog.ContentRendered += (_, _) =>
        {
            box.Focus();
            box.SelectAll();
        };

        dialog.ShowDialog();
        return accepted ? box.Text : null;
    }
}
