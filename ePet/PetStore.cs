using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace EPet;

public static class AppPaths
{
    public static string RootDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ePet");

    public static string PetsDir => Path.Combine(RootDir, "pets");
    public static string TasksDir => Path.Combine(RootDir, "tasks");
    public static string ConfigFile => Path.Combine(RootDir, "config.json");

    public static void Ensure()
    {
        Directory.CreateDirectory(RootDir);
        Directory.CreateDirectory(PetsDir);
        Directory.CreateDirectory(TasksDir);
    }
}

public sealed class PetConfig
{
    public List<PetModel> Pets { get; set; } = new();
    public AppSettings Settings { get; set; } = new();
}

/// <summary>JSON-file backed storage in %APPDATA%\ePet.</summary>
public static class PetStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>App-wide preferences, loaded together with the pets.</summary>
    public static AppSettings Settings { get; private set; } = new();

    public static string ImagePath(PetModel pet) => Path.Combine(AppPaths.PetsDir, pet.File);

    public static List<PetModel> Load()
    {
        try
        {
            if (!File.Exists(AppPaths.ConfigFile)) return new List<PetModel>();
            var text = File.ReadAllText(AppPaths.ConfigFile);
            var data = JsonSerializer.Deserialize<PetConfig>(text, Json);
            Settings = data?.Settings ?? new AppSettings();
            Settings.DefaultBehavior = Behaviors.Normalize(Settings.DefaultBehavior);
            Localization.Apply(Settings.Language);
            var pets = data?.Pets ?? new List<PetModel>();
            foreach (var pet in pets) pet.Behavior = Behaviors.Normalize(pet.Behavior);
            return pets;
        }
        catch
        {
            Settings = new AppSettings();
            return new List<PetModel>();
        }
    }

    public static void Save(IEnumerable<PetModel> pets)
    {
        try
        {
            AppPaths.Ensure();
            var data = new PetConfig { Pets = pets.ToList(), Settings = Settings };
            var text = JsonSerializer.Serialize(data, Json);
            var tmp = AppPaths.ConfigFile + ".tmp";
            File.WriteAllText(tmp, text);
            File.Copy(tmp, AppPaths.ConfigFile, true);
            File.Delete(tmp);
        }
        catch
        {
            // Never let saving break the running pets.
        }
    }
}
