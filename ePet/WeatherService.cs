using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace EPet;

/// <summary>Current weather in the user's city.</summary>
public sealed class WeatherSnapshot
{
    public bool Ok { get; init; }
    public string Condition { get; init; } = "";
    public string Kind { get; init; } = "";
    public double? Temperature { get; init; }
    public bool IsDay { get; init; } = true;
    public string City { get; init; } = "";
    public string Error { get; init; } = "";
}

/// <summary>
/// Free, key-less weather lookups: ipwho.is for the location and Open-Meteo for
/// the current conditions. Everything degrades silently when offline.
/// </summary>
public static class WeatherService
{
    public static event Action<WeatherSnapshot> Updated;

    private static readonly HttpClient Http = CreateClient();
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private static WeatherSnapshot _cache;
    private static DateTime _cacheAt = DateTime.MinValue;
    private static string _cacheKey = "";

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(9) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ePet/1.0 (Windows desktop pet)");
        return client;
    }

    public static void Invalidate()
    {
        _cache = null;
        _cacheAt = DateTime.MinValue;
    }

    public static async Task<WeatherSnapshot> GetAsync(AppSettings settings, bool force = false)
    {
        var city = (settings?.WeatherCity ?? "").Trim();

        if (!force && _cache != null && _cacheKey == city &&
            (DateTime.UtcNow - _cacheAt).TotalMinutes < 20)
            return _cache;

        await Gate.WaitAsync();
        try
        {
            if (!force && _cache != null && _cacheKey == city &&
                (DateTime.UtcNow - _cacheAt).TotalMinutes < 20)
                return _cache;

            var (lat, lon, resolvedCity) = await ResolveLocationAsync(city);
            var url = string.Format(CultureInfo.InvariantCulture,
                "https://api.open-meteo.com/v1/forecast?latitude={0:0.####}&longitude={1:0.####}" +
                "&current=temperature_2m,weather_code,is_day&timezone=auto",
                lat, lon);

            using var doc = await GetJsonAsync(url);
            var current = doc.RootElement.GetProperty("current");
            var code = current.GetProperty("weather_code").GetInt32();
            var temperature = current.GetProperty("temperature_2m").GetDouble();
            var isDay = !current.TryGetProperty("is_day", out var day) || day.GetInt32() != 0;

            var snapshot = new WeatherSnapshot
            {
                Ok = true,
                Condition = Describe(code),
                Kind = Kind(code),
                Temperature = temperature,
                IsDay = isDay,
                City = resolvedCity,
            };

            _cache = snapshot;
            _cacheAt = DateTime.UtcNow;
            _cacheKey = city;
            Updated?.Invoke(snapshot);
            return snapshot;
        }
        catch (Exception ex)
        {
            return new WeatherSnapshot { Ok = false, Error = ex.Message };
        }
        finally
        {
            Gate.Release();
        }
    }

    // ------------------------------------------------------------- location

    private static async Task<(double Lat, double Lon, string City)> ResolveLocationAsync(string city)
    {
        if (!string.IsNullOrWhiteSpace(city))
        {
            var url = "https://geocoding-api.open-meteo.com/v1/search?name=" +
                      Uri.EscapeDataString(city) + "&count=1&language=" + Localization.Code + "&format=json";
            using var doc = await GetJsonAsync(url);
            if (doc.RootElement.TryGetProperty("results", out var results) && results.GetArrayLength() > 0)
            {
                var first = results[0];
                var name = first.TryGetProperty("name", out var n) ? n.GetString() : city;
                return (first.GetProperty("latitude").GetDouble(),
                        first.GetProperty("longitude").GetDouble(),
                        string.IsNullOrWhiteSpace(name) ? city : name);
            }

            throw new InvalidOperationException(Loc.T("weather.notFound"));
        }

        // Primary: ipwho.is (free, no key). Fallback: ipapi.co.
        try
        {
            using var doc = await GetJsonAsync("https://ipwho.is/");
            var root = doc.RootElement;
            var success = !root.TryGetProperty("success", out var ok) || ok.GetBoolean();
            if (success &&
                root.TryGetProperty("latitude", out var lat) &&
                root.TryGetProperty("longitude", out var lon))
            {
                var name = root.TryGetProperty("city", out var c) ? c.GetString() : "";
                return (lat.GetDouble(), lon.GetDouble(), name ?? "");
            }
        }
        catch
        {
            // Try the fallback service.
        }

        using (var doc = await GetJsonAsync("https://ipapi.co/json/"))
        {
            var root = doc.RootElement;
            if (root.TryGetProperty("latitude", out var lat) &&
                root.TryGetProperty("longitude", out var lon))
            {
                var name = root.TryGetProperty("city", out var c) ? c.GetString() : "";
                return (lat.GetDouble(), lon.GetDouble(), name ?? "");
            }
        }

        throw new InvalidOperationException(Loc.T("weather.noLocation"));
    }

    private static async Task<JsonDocument> GetJsonAsync(string url)
    {
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        var text = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(text);
    }

    // --------------------------------------------------------------- codes

    public static string Kind(int code) => code switch
    {
        0 or 1 => "clear",
        2 or 3 => "cloudy",
        45 or 48 => "fog",
        51 or 53 or 55 or 56 or 57 => "drizzle",
        >= 61 and <= 67 => "rain",
        >= 71 and <= 77 => "snow",
        >= 80 and <= 82 => "rain",
        85 or 86 => "snow",
        >= 95 => "thunder",
        _ => "cloudy",
    };

    public static string Describe(int code) => code switch
    {
        0 => Loc.T("weather.clear"),
        1 => Loc.T("weather.mostlyClear"),
        2 => Loc.T("weather.partlyCloudy"),
        3 => Loc.T("weather.overcast"),
        45 or 48 => Loc.T("weather.fog"),
        51 or 53 or 55 => Loc.T("weather.drizzle"),
        56 or 57 => Loc.T("weather.freezingDrizzle"),
        61 or 63 or 65 => Loc.T("weather.rain"),
        66 or 67 => Loc.T("weather.freezingRain"),
        71 or 73 or 75 => Loc.T("weather.snow"),
        77 => Loc.T("weather.snowGrains"),
        80 or 81 or 82 => Loc.T("weather.shower"),
        85 or 86 => Loc.T("weather.snowfall"),
        95 => Loc.T("weather.thunder"),
        96 or 99 => Loc.T("weather.hail"),
        _ => Loc.T("weather.cloudy"),
    };
}
