using WattWeather.App.Services;

namespace WattWeather.Tests;

public sealed class WeatherPresentationTests
{
    [Theory]
    [InlineData(0, "Clear skies")]
    [InlineData(3, "Overcast")]
    [InlineData(63, "Rain")]
    [InlineData(75, "Snow")]
    [InlineData(95, "Thunderstorms")]
    public void Label_MapsWeatherCodes(int code, string expected) =>
        Assert.Equal(expected, WeatherPresentation.Label(code));

    [Fact]
    public void Emoji_UsesMoonForClearNight()
    {
        Assert.Equal("🌙", WeatherPresentation.Emoji(0, false));
        Assert.Equal("☀️", WeatherPresentation.Emoji(0, true));
    }

    [Theory]
    [InlineData(0, "N")]
    [InlineData(45, "NE")]
    [InlineData(180, "S")]
    [InlineData(270, "W")]
    [InlineData(359, "N")]
    [InlineData(-90, "W")]
    public void WindDirection_HandlesCompassAndNormalization(double degrees, string expected) =>
        Assert.Equal(expected, WeatherPresentation.WindDirection(degrees));

    [Fact]
    public void ForecastUrl_RequestsTenDayAndHourlyWeatherDetails()
    {
        var url = WeatherService.BuildOpenMeteoUrl(39.73915, -104.9847);

        Assert.Contains("forecast_days=10", url);
        Assert.Contains("hourly=", url);
        Assert.Contains("temperature_unit=fahrenheit", url);
        Assert.Contains("sunrise", url);
        Assert.Contains("uv_index_max", url);
        Assert.Contains("precipitation_probability_max", url);
        Assert.DoesNotContain("electric", url, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ForecastUrl_SwitchesToMetricUnits()
    {
        var url = WeatherService.BuildOpenMeteoUrl(40, -105, celsius: true, kmh: true);

        Assert.Contains("temperature_unit=celsius", url);
        Assert.Contains("wind_speed_unit=kmh", url);
        Assert.Contains("precipitation_unit=mm", url);
    }

    [Theory]
    [InlineData(0, true, "clear-day")]
    [InlineData(0, false, "clear-night")]
    [InlineData(3, true, "cloudy-day")]
    [InlineData(45, true, "fog")]
    [InlineData(63, false, "rain")]
    [InlineData(81, true, "rain")]
    [InlineData(75, true, "snow")]
    [InlineData(86, true, "snow")]
    [InlineData(96, true, "storm")]
    public void Mood_MapsWeatherToSky(int code, bool isDay, string expected) =>
        Assert.Equal(expected, WeatherPresentation.Mood(code, isDay));

    [Fact]
    public void RangeBar_PositionsDayInsideWeekRange()
    {
        var (left, width) = WeatherPresentation.RangeBar(40, 80, 50, 70);
        Assert.Equal(25, left);
        Assert.Equal(50, width);
    }

    [Fact]
    public void RangeBar_HandlesFlatRangeAndKeepsMinimumWidth()
    {
        Assert.Equal((0, 100), WeatherPresentation.RangeBar(50, 50, 50, 50));
        Assert.Equal(4, WeatherPresentation.RangeBar(0, 100, 60, 60).Width);
    }

    [Fact]
    public void DaylightProgress_IsHalfwayAtSolarNoon()
    {
        Assert.Equal(0.5, WeatherPresentation.DaylightProgress("2026-06-01T13:00", "2026-06-01T06:00", "2026-06-01T20:00"), 3);
        Assert.Equal(-1, WeatherPresentation.DaylightProgress(null, "x", "y"));
    }
}
