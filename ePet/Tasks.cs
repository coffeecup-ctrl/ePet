using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace EPet;

/// <summary>Runs a user-defined task through cmd.exe (command line or a .cmd/.bat script).</summary>
public static class CustomTaskRunner
{
    public static async Task<int> RunAsync(CustomTask task)
    {
        var info = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/d /c " + (task?.Command ?? ""),
            WorkingDirectory = AppPaths.RootDir,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = Process.Start(info);
        if (process == null) return -1;
        await process.WaitForExitAsync();
        return process.ExitCode;
    }
}

public enum AddEventResult
{
    Cancelled,
    BadTime,
    Added,
}

/// <summary>Stores ePet calendar events in config.json and exports .ics copies under %APPDATA%\\ePet\\tasks.</summary>
public static class CalendarService
{
    private static readonly string[] DateTimeFormats =
    {
        "dd.MM.yyyy HH:mm", "d.M.yyyy H:mm", "dd.MM.yyyy H:mm", "d.M.yyyy HH:mm",
        "dd.MM.yyyy HH.mm", "d.M.yyyy H.mm",
        "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm",
        "yyyy-MM-dd HH:mm", "yyyy-M-d H:mm", "yyyy-MM-dd HH.mm",
        "yyyy/MM/dd HH:mm",
    };

    private static readonly string[] DateFormats =
    {
        "dd.MM.yyyy", "d.M.yyyy", "dd/MM/yyyy", "d/M/yyyy",
        "yyyy-MM-dd", "yyyy-M-d", "yyyy/MM/dd",
    };

    private static readonly string[] TimeFormats = { @"hh\:mm", @"h\:mm", @"hh\.mm", @"h\.mm" };

    public static event Action Changed;

    /// <summary>The event list from config.json, repaired in place if it was missing or null.</summary>
    public static List<CalendarEvent> Events
    {
        get
        {
            var list = PetStore.Settings.CalendarEvents;
            if (list == null)
            {
                list = new List<CalendarEvent>();
                PetStore.Settings.CalendarEvents = list;
            }
            list.RemoveAll(e => e == null);
            return list;
        }
    }

    /// <summary>Parses a date/time from the user; a bare time means today or tomorrow.</summary>
    public static DateTime? ParseWhen(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();

        if (DateTime.TryParseExact(text, DateTimeFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var exact))
            return exact;

        if (TryParseTimeOfDay(text, out var time))
        {
            var now = DateTime.Now;
            var result = now.Date + time;
            if (result <= now) result = result.AddDays(1);
            return result;
        }

        if (DateTime.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var dateOnly))
            return dateOnly.Date.AddHours(9);

        if (DateTime.TryParse(text, Localization.Culture, DateTimeStyles.AllowWhiteSpaces, out var local))
            return local;

        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var inv))
            return inv;

        return null;
    }

    /// <summary>Parses an alarm time (HH:mm, or a full date/time); a past time means tomorrow.</summary>
    public static DateTime? ParseAlarm(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();

        if (TryParseTimeOfDay(text, out var time))
        {
            var now = DateTime.Now;
            var when = now.Date + time;
            if (when <= now) when = when.AddDays(1);
            return when;
        }

        return ParseWhen(text);
    }

    private static bool TryParseTimeOfDay(string text, out TimeSpan time) =>
        TimeSpan.TryParseExact(text, TimeFormats, CultureInfo.InvariantCulture, out time) &&
        time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);

    /// <summary>Writes a single-event .ics file under %APPDATA%\ePet\tasks and returns its path.</summary>
    public static string CreateEventFile(string title, DateTime start, TimeSpan duration)
    {
        AppPaths.Ensure();
        Directory.CreateDirectory(AppPaths.TasksDir);

        var end = start.Add(duration <= TimeSpan.Zero ? TimeSpan.FromHours(1) : duration);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        sb.Append("BEGIN:VCALENDAR\r\n");
        sb.Append("VERSION:2.0\r\n");
        sb.Append("PRODID:-//ePet//ePet 1.3//EN\r\n");
        sb.Append("CALSCALE:GREGORIAN\r\n");
        sb.Append("BEGIN:VEVENT\r\n");
        sb.Append("UID:").Append(Guid.NewGuid().ToString("N")).Append("@epet\r\n");
        sb.Append("DTSTAMP:").Append(stamp).Append("\r\n");
        sb.Append("DTSTART:")
            .Append(start.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture))
            .Append("\r\n");
        sb.Append("DTEND:")
            .Append(end.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture))
            .Append("\r\n");
        sb.Append("SUMMARY:").Append(Escape(title)).Append("\r\n");
        sb.Append("DESCRIPTION:").Append(Escape(Loc.T("calendar.description"))).Append("\r\n");
        sb.Append("END:VEVENT\r\n");
        sb.Append("END:VCALENDAR\r\n");

        var file = Path.Combine(AppPaths.TasksDir,
            $"task-{start:yyyyMMdd-HHmm}-{Guid.NewGuid().ToString("N").Substring(0, 6)}.ics");
        File.WriteAllText(file, sb.ToString(), new UTF8Encoding(false));
        return file;
    }

    /// <summary>Default time offered when adding a task: next full hour today, 09:00 on another day.</summary>
    public static DateTime SuggestStart(DateTime day)
    {
        var now = DateTime.Now;
        if (day.Date == now.Date)
        {
            var next = now.AddHours(1);
            return new DateTime(next.Year, next.Month, next.Day, next.Hour, 0, 0);
        }
        return day.Date.AddHours(9);
    }

    /// <summary>Adds an event to the built-in calendar and raises <see cref="Changed"/>.</summary>
    public static CalendarEvent AddEvent(string title, DateTime start, int durationMinutes = 60)
    {
        var ev = new CalendarEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            Title = string.IsNullOrWhiteSpace(title) ? Loc.T("alarm.default") : title.Trim(),
            Start = start,
            DurationMinutes = durationMinutes > 0 ? durationMinutes : 60,
        };
        Events.Add(ev);

        try
        {
            CreateEventFile(ev.Title, ev.Start, TimeSpan.FromMinutes(ev.DurationMinutes));
        }
        catch
        {
            // The .ics copy is a bonus for other calendar apps; the built-in calendar still works.
        }

        Changed?.Invoke();
        return ev;
    }

    /// <summary>Prompts for title and time, then adds the event to the built-in calendar.</summary>
    public static AddEventResult AddFromPrompt(Window owner, DateTime? day, out CalendarEvent added)
    {
        added = null;

        var title = InputDialog.Show(owner, Loc.T("prompt.calendarTask"), "");
        if (string.IsNullOrWhiteSpace(title)) return AddEventResult.Cancelled;

        var suggested = SuggestStart(day ?? DateTime.Today);
        var whenText = InputDialog.Show(owner, Loc.T("prompt.calendarWhen"),
            suggested.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture));
        if (whenText == null) return AddEventResult.Cancelled;

        var when = ParseWhen(whenText);
        if (when == null) return AddEventResult.BadTime;

        added = AddEvent(title, when.Value);
        return AddEventResult.Added;
    }

    /// <summary>Removes an event by id; returns true when something was removed.</summary>
    public static bool RemoveEvent(string id)
    {
        var removed = Events.RemoveAll(e => e.Id == id) > 0;
        if (removed) Changed?.Invoke();
        return removed;
    }

    private static string Escape(string text) =>
        (text ?? "")
            .Replace("\\", "\\\\")
            .Replace(";", "\\;")
            .Replace(",", "\\,")
            .Replace("\r", "")
            .Replace("\n", "\\n");
}

/// <summary>In-process alarms; each one rings once on the UI thread.</summary>
public static class AlarmService
{
    private static readonly List<DispatcherTimer> Timers = new();

    public static void Schedule(DateTime when, Action onRing)
    {
        var delay = when - DateTime.Now;
        if (delay <= TimeSpan.Zero) return;

        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Timers.Remove(timer);
            onRing?.Invoke();
        };
        Timers.Add(timer);
        timer.Start();
    }
}
