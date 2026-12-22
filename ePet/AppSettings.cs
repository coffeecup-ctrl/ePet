using System;
using System.Collections.Generic;

namespace EPet;

/// <summary>Which groups are visible in the pet's right-click menu.</summary>
public sealed class MenuSettings
{
    public bool ShowPet { get; set; } = true;
    public bool ShowTalk { get; set; } = true;
    public bool ShowBehavior { get; set; } = true;
    public bool ShowSize { get; set; } = true;
    public bool ShowSpeed { get; set; } = true;
    public bool ShowPosition { get; set; } = true;
    public bool ShowToggles { get; set; } = true;
    public bool ShowPauseHide { get; set; } = true;
    public bool ShowManage { get; set; } = true;
    public bool ShowSettings { get; set; } = true;
}

/// <summary>A user-defined task: a cmd.exe command line or a path to a .cmd/.bat script.</summary>
public sealed class CustomTask
{
    public string Name { get; set; } = "";
    public string Command { get; set; } = "";
}

/// <summary>An event in ePet's built-in calendar, stored in config.json.</summary>
public sealed class CalendarEvent
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public DateTime Start { get; set; }
    public int DurationMinutes { get; set; } = 60;
}

/// <summary>App-wide preferences stored next to the pets in config.json.</summary>
public sealed class AppSettings
{
    /// <summary>Interface and dialogue language: "ru", "en" or "ja".</summary>
    public string Language { get; set; } = "ru";

    public bool TalkEnabled { get; set; } = true;

    /// <summary>How often a pet says something, in minutes.</summary>
    public int TalkIntervalMinutes { get; set; } = 12;

    public bool WeatherEnabled { get; set; } = true;

    /// <summary>Manual city for the weather; empty means "detect by IP".</summary>
    public string WeatherCity { get; set; } = "";

    /// <summary>Chance that a line comes from the user's own phrase list, in percent.</summary>
    public int CustomPhraseChance { get; set; } = 50;

    /// <summary>Chance that a weather sentence is added to the line, in percent.</summary>
    public int WeatherChance { get; set; } = 78;

    /// <summary>User-written phrases, one per line. They are used as-is, without a weather suffix.</summary>
    public List<string> CustomPhrases { get; set; } = new();

    public MenuSettings Menu { get; set; } = new();

    /// <summary>Tasks shown in the pet's "Chat" submenu and run through cmd.exe.</summary>
    public List<CustomTask> CustomTasks { get; set; } = new();

    /// <summary>Events shown in ePet's built-in calendar window.</summary>
    public List<CalendarEvent> CalendarEvents { get; set; } = new();

    /// <summary>Behavior assigned to newly added pets.</summary>
    public string DefaultBehavior { get; set; } = Behaviors.Roam;

    /// <summary>Vertical offset in pixels between the cursor and the pet's center while following.</summary>
    public int FollowOffset { get; set; } = 24;

    public bool StopWhileTalking { get; set; } = true;
}
