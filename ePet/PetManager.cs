using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace EPet;

/// <summary>Owns the pet list, their windows and the shared toggles.</summary>
public sealed class PetManager
{
    private readonly Dictionary<string, PetWindow> _windows = new();

    private DispatcherTimer _saveTimer;

    public ObservableCollection<PetModel> Pets { get; } = new();

    public bool ClickThrough { get; private set; }
    public bool AllVisible { get; private set; } = true;
    public bool AllPaused { get; private set; }

    public AppSettings Settings => PetStore.Settings;

    public event Action Changed;
    public event Action SettingsChanged;

    // ------------------------------------------------------------------ load

    public void LoadFromDisk()
    {
        AppPaths.Ensure();
        foreach (var pet in PetStore.Load())
        {
            if (string.IsNullOrEmpty(pet.File)) continue;
            if (!File.Exists(PetStore.ImagePath(pet))) continue;

            pet.Preview = ImageLoader.Preview(pet);
            Pets.Add(pet);
            CreateWindow(pet);
        }
    }

    /// <summary>
    /// Creates the shared base companion on first launch so every installation has
    /// Sofia (ru), Jane (en) or Yuki (ja). The sprite is bundled as a resource.
    /// </summary>
    public void EnsureBasePet()
    {
        if (Pets.Any(p => p.IsBase)) return;

        AppPaths.Ensure();
        var id = NewId();
        var file = id + ".gif";
        var destination = Path.Combine(AppPaths.PetsDir, file);

        try
        {
            var info = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/yuki.gif"));
            if (info == null) return;
            using (info.Stream)
            using (var output = File.Create(destination))
                info.Stream.CopyTo(output);
        }
        catch
        {
            return;
        }

        var pet = new PetModel
        {
            Id = id,
            Name = Loc.T("base.name"),
            File = file,
            IsGif = true,
            IsBase = true,
            Scale = 100,
            Speed = 80,
            Behavior = PetStore.Settings.DefaultBehavior,
            AlwaysOnTop = true,
            Visible = true,
        };
        pet.Preview = ImageLoader.Preview(pet);

        Pets.Add(pet);
        CreateWindow(pet);
        Save();
        Changed?.Invoke();
    }

    /// <summary>Keeps the shared companion's name in sync with the current language.</summary>
    public void RenameBasePets()
    {
        var name = Loc.T("base.name");
        foreach (var pet in Pets.Where(p => p.IsBase)) pet.Name = name;
    }

    private void CreateWindow(PetModel pet)
    {
        var window = new PetWindow(pet, this);
        _windows[pet.Id] = window;
        window.Show();

        if (ClickThrough) window.SetClickThrough(true);
        if (!pet.Visible) window.Hide();
    }

    public PetWindow WindowOf(PetModel pet) =>
        _windows.TryGetValue(pet.Id, out var window) ? window : null;

    // ------------------------------------------------------------------- CRUD

    public void AddPet(string sourcePath)
    {
        if (!ImageLoader.IsSupported(sourcePath) || !File.Exists(sourcePath)) return;

        AppPaths.Ensure();
        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        var id = NewId();
        var destination = Path.Combine(AppPaths.PetsDir, id + extension);
        File.Copy(sourcePath, destination, true);

        var behavior = PetStore.Settings.DefaultBehavior;
        if (!Behaviors.All.Contains(behavior)) behavior = Behaviors.Roam;

        var pet = new PetModel
        {
            Id = id,
            Name = Path.GetFileNameWithoutExtension(sourcePath),
            File = id + extension,
            IsGif = extension == ".gif",
            Scale = 100,
            Speed = 80,
            Behavior = behavior,
            AlwaysOnTop = true,
            Visible = true,
        };
        pet.Preview = ImageLoader.Preview(pet);

        Pets.Add(pet);
        CreateWindow(pet);
        Save();
        Changed?.Invoke();
    }

    public void DuplicatePet(PetModel source)
    {
        var sourcePath = PetStore.ImagePath(source);
        if (!File.Exists(sourcePath)) return;

        var extension = Path.GetExtension(source.File);
        var id = NewId();
        var destination = Path.Combine(AppPaths.PetsDir, id + extension);
        File.Copy(sourcePath, destination, true);

        var copy = new PetModel
        {
            Id = id,
            Name = source.Name + Loc.T("copy.suffix"),
            File = id + extension,
            IsGif = source.IsGif,
            Scale = source.Scale,
            Speed = source.Speed,
            Behavior = source.Behavior,
            AlwaysOnTop = source.AlwaysOnTop,
            Visible = true,
            X = (source.X ?? 200) + 32,
            Y = (source.Y ?? 200) + 32,
        };
        copy.Preview = ImageLoader.Preview(copy);

        Pets.Add(copy);
        CreateWindow(copy);
        Save();
        Changed?.Invoke();
    }

    public void RemovePet(PetModel pet)
    {
        if (_windows.Remove(pet.Id, out var window)) window.Close();
        Pets.Remove(pet);

        try
        {
            File.Delete(PetStore.ImagePath(pet));
        }
        catch
        {
            // The image may be shown by another program; ignore.
        }

        Save();
        Changed?.Invoke();
    }

    public void RenamePet(PetModel pet, string name)
    {
        if (!string.IsNullOrWhiteSpace(name)) pet.Name = name.Trim();
        Save();
        Changed?.Invoke();
    }

    // ----------------------------------------------------------------- state

    public void Save() => PetStore.Save(Pets);

    /// <summary>Debounced save for things that change continuously, like sliders.</summary>
    public void SaveSoon()
    {
        if (_saveTimer == null)
        {
            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
            _saveTimer.Tick += (_, _) =>
            {
                _saveTimer.Stop();
                Save();
            };
        }

        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>Call after the settings window changed something app-wide.</summary>
    public void NotifySettingsChanged()
    {
        SettingsChanged?.Invoke();
        Save();
    }

    public void SaveAll()
    {
        foreach (var window in _windows.Values) window.StorePosition();
        Save();
    }

    public void ResumeAll()
    {
        AllPaused = false;
        foreach (var window in _windows.Values) window.SetPaused(false);
        Changed?.Invoke();
    }

    public void PauseAll()
    {
        AllPaused = true;
        foreach (var window in _windows.Values) window.SetPaused(true);
        Changed?.Invoke();
    }

    public void SetAllVisible(bool visible)
    {
        AllVisible = visible;
        foreach (var pet in Pets)
        {
            pet.Visible = visible;
            if (_windows.TryGetValue(pet.Id, out var window))
            {
                if (visible) window.Show();
                else window.Hide();
            }
        }
        Changed?.Invoke();
    }

    public void SetPetVisible(PetModel pet, bool visible)
    {
        pet.Visible = visible;
        if (_windows.TryGetValue(pet.Id, out var window))
        {
            if (visible) window.Show();
            else window.Hide();
        }
        AllVisible = Pets.All(p => p.Visible);
        Changed?.Invoke();
    }

    public void SetClickThrough(bool enabled)
    {
        ClickThrough = enabled;
        foreach (var window in _windows.Values) window.SetClickThrough(enabled);
        Changed?.Invoke();
    }

    public void ShowPanel() => ((App)Application.Current).ShowPanel();

    private static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 12);
}
