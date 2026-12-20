using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;

namespace EPet;

/// <summary>One pet: image on disk plus the settings that drive its window.</summary>
public sealed class PetModel : INotifyPropertyChanged
{
    private string _name = "Питомец";
    private string _behavior = Behaviors.Roam;
    private double _scale = 100;
    private double _speed = 80;
    private bool _alwaysOnTop = true;
    private bool _visible = true;

    public string Id { get; set; } = "";

    public string Name
    {
        get => _name;
        set => Set(ref _name, value);
    }

    public string File { get; set; } = "";
    public bool IsGif { get; set; }

    public double Scale
    {
        get => _scale;
        set
        {
            if (Set(ref _scale, value)) OnPropertyChanged(nameof(ScaleLabel));
        }
    }

    /// <summary>Walking speed in device-independent pixels per second.</summary>
    public double Speed
    {
        get => _speed;
        set
        {
            if (Set(ref _speed, value)) OnPropertyChanged(nameof(SpeedLabel));
        }
    }

    public string Behavior
    {
        get => _behavior;
        set
        {
            if (Set(ref _behavior, value)) OnPropertyChanged(nameof(BehaviorLabel));
        }
    }

    public bool AlwaysOnTop
    {
        get => _alwaysOnTop;
        set => Set(ref _alwaysOnTop, value);
    }

    public bool Visible
    {
        get => _visible;
        set => Set(ref _visible, value);
    }

    /// <summary>Last known position, in DIPs. Null means "place me automatically".</summary>
    public double? X { get; set; }
    public double? Y { get; set; }

    [JsonIgnore] public BitmapSource Preview { get; set; }
    [JsonIgnore] public string ScaleLabel => $"{Scale:0}%";
    [JsonIgnore] public string KindLabel => IsGif ? "Гифка" : "Картинка";
    [JsonIgnore] public string BehaviorLabel => Behavior;
    [JsonIgnore] public string SpeedLabel => $"{Speed:0} px/с";

    public event PropertyChangedEventHandler PropertyChanged;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    public void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public static class Behaviors
{
    public const string Roam = "Гулять";
    public const string Follow = "Следовать за курсором";
    public const string Sit = "Стоять";

    public static readonly string[] All = { Roam, Follow, Sit };

    public static string Next(string current) =>
        current == Roam ? Follow : current == Follow ? Sit : Roam;
}
