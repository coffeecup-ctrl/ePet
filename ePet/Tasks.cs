using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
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

/// <summary>Creates .ics calendar events and opens them in the default calendar app.</summary>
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
        sb.Append("PRODID:-//ePet//ePet 1.2//EN\r\n");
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

    /// <summary>Opens a file with its default Windows handler; false if none is registered.</summary>
    public static bool Open(string file)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = file, UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Opens the default Windows calendar app; false if no handler is available.</summary>
    public static bool OpenCalendar()
    {
        // "outlookcal:" opens the built-in Calendar app on Windows 10/11;
        // the new Outlook registers the ms-outlook protocol as a fallback.
        foreach (var target in new[] { "outlookcal:", "ms-outlook://calendar" })
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
                return true;
            }
            catch
            {
                // Try the next calendar handler.
            }
        }
        return false;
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
