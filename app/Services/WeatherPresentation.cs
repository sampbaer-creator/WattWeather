namespace WattWeather.App.Services;

public static class WeatherPresentation
{
    public static string Label(int code) => code switch
    {
        0 => "Clear skies", 1 => "Mostly clear", 2 => "Partly cloudy", 3 => "Overcast",
        45 or 48 => "Foggy", >= 51 and <= 57 => "Drizzle", >= 61 and <= 67 => "Rain",
        >= 71 and <= 77 => "Snow", >= 80 and <= 82 => "Rain showers",
        >= 85 and <= 86 => "Snow showers", >= 95 => "Thunderstorms", _ => "Mixed weather"
    };

    public static string Emoji(int code, bool isDay = true) => code switch
    {
        0 => isDay ? "☀️" : "🌙", 1 => isDay ? "🌤️" : "🌙", 2 => isDay ? "⛅" : "☁️", 3 => "☁️",
        45 or 48 => "🌫️", >= 51 and <= 67 => "🌧️", >= 71 and <= 77 => "❄️",
        >= 80 and <= 82 => "🌦️", >= 85 and <= 86 => "🌨️", >= 95 => "⛈️", _ => "🌡️"
    };

    /// <summary>The visual mood that drives the animated sky: background gradient and particles.</summary>
    public static string Mood(int code, bool isDay) => code switch
    {
        0 or 1 => isDay ? "clear-day" : "clear-night",
        2 or 3 => isDay ? "cloudy-day" : "cloudy-night",
        45 or 48 => "fog",
        >= 71 and <= 77 or >= 85 and <= 86 => "snow",
        >= 95 => "storm",
        >= 51 and <= 82 => "rain",
        _ => isDay ? "cloudy-day" : "cloudy-night"
    };

    /// <summary>A short, playful one-liner for the current conditions.</summary>
    public static string Quip(int code, bool isDay, double temperatureF) => Mood(code, isDay) switch
    {
        "storm" => "Thunder's rolling in. Stay cozy inside.",
        "snow" => "Snow day energy. Bundle up!",
        "rain" => "Grab an umbrella on the way out.",
        "fog" => "Low visibility. Take it slow out there.",
        "clear-night" => "Clear night. Great for stargazing.",
        _ when temperatureF >= 90 => "It's a scorcher. Hydrate!",
        _ when temperatureF <= 32 => "Freezing out there. Layers, layers, layers.",
        "clear-day" => "Bright and beautiful. Get outside!",
        _ => "Soft skies today."
    };

    public static string WindDirection(double degrees)
    {
        string[] directions = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
        var normalized = ((degrees % 360) + 360) % 360;
        return directions[(int)Math.Round(normalized / 45) % 8];
    }

    public static string UvLabel(double uv) => uv switch
    {
        < 3 => "Low", < 6 => "Moderate", < 8 => "High", < 11 => "Very high", _ => "Extreme"
    };

    /// <summary>
    /// Positions a day's low/high bar inside the overall range of the forecast.
    /// Returns left offset and width as percentages (0-100).
    /// </summary>
    public static (double Left, double Width) RangeBar(double rangeMin, double rangeMax, double low, double high)
    {
        var span = rangeMax - rangeMin;
        if (span <= 0) return (0, 100);
        var left = Math.Clamp((low - rangeMin) / span * 100, 0, 100);
        var right = Math.Clamp((high - rangeMin) / span * 100, 0, 100);
        return (Math.Round(left, 1), Math.Round(Math.Max(right - left, 4), 1));
    }

    /// <summary>Fraction (0-1) of the way from sunrise to sunset; values outside mean night.</summary>
    public static double DaylightProgress(string? now, string? sunrise, string? sunset)
    {
        if (!DateTime.TryParse(now, out var n) || !DateTime.TryParse(sunrise, out var rise) || !DateTime.TryParse(sunset, out var set) || set <= rise)
            return -1;
        return (n - rise).TotalMinutes / (set - rise).TotalMinutes;
    }
}
