using System.Text.Json;
using Microsoft.JSInterop;
using WattWeather.App.Models;

namespace WattWeather.App.Services;

/// <summary>Saved cities, selection, unit preferences and a persisted forecast cache.</summary>
public sealed class AppState(IJSRuntime js, WeatherService weather)
{
    private const string CitiesKey = "wattweather.cities.v1";
    private const string SettingsKey = "wattweather.settings.v1";
    private const string CacheKey = "wattweather.forecasts.v1";
    private const string LegacyLocationKey = "wattweather.location.v3";
    private static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(10);

    private readonly Dictionary<string, CachedForecast> _forecasts = [];
    private readonly HashSet<string> _inFlight = [];
    private Task? _initTask;

    public List<CityLocation> Cities { get; } = [];
    public int SelectedIndex { get; private set; }
    public UnitSettings Units { get; private set; } = new();
    public CityLocation? Selected => Cities.ElementAtOrDefault(SelectedIndex);
    public event Action? Changed;

    public Task InitializeAsync() => _initTask ??= LoadAsync();

    private async Task LoadAsync()
    {
        var stored = await Read<StoredCities>(CitiesKey);
        if (stored is not null)
        {
            Cities.AddRange(stored.Cities);
            SelectedIndex = Math.Clamp(stored.Selected, 0, Math.Max(0, Cities.Count - 1));
        }
        else if (await Read<CityLocation>(LegacyLocationKey) is { } legacy)
        {
            Cities.Add(legacy);
            await SaveCitiesAsync();
        }

        Units = await Read<UnitSettings>(SettingsKey) ?? new UnitSettings();
        if (await Read<Dictionary<string, CachedForecast>>(CacheKey) is { } cache)
        {
            foreach (var (key, value) in cache) _forecasts[key] = value;
        }
    }

    public CachedForecast? GetCached(CityLocation city) =>
        _forecasts.GetValueOrDefault(ForecastKey(city));

    public bool IsLoading(CityLocation city) => _inFlight.Contains(ForecastKey(city));

    /// <summary>Returns cached weather immediately when fresh; otherwise fetches. Errors keep the stale cache.</summary>
    public async Task<string?> EnsureForecastAsync(CityLocation city, bool force = false)
    {
        var key = ForecastKey(city);
        if (!force && _forecasts.TryGetValue(key, out var cached) && DateTimeOffset.UtcNow - cached.FetchedAt < FreshFor) return null;
        if (!_inFlight.Add(key)) return null;
        Changed?.Invoke();
        try
        {
            var forecast = await weather.GetForecastAsync(city, Units);
            _forecasts[key] = new CachedForecast(forecast, DateTimeOffset.UtcNow);
            await PersistCacheAsync();
            return null;
        }
        catch
        {
            return _forecasts.ContainsKey(key)
                ? "You're offline. Showing the last forecast we saved."
                : "Weather is taking a rain check. Pull down to try again.";
        }
        finally
        {
            _inFlight.Remove(key);
            Changed?.Invoke();
        }
    }

    public async Task<int> AddCityAsync(CityLocation city, bool select = true)
    {
        var index = CityList.AddOrFind(Cities, city);
        if (select) SelectedIndex = index;
        await SaveCitiesAsync();
        Changed?.Invoke();
        return index;
    }

    public async Task RemoveCityAsync(CityLocation city)
    {
        SelectedIndex = CityList.Remove(Cities, city.Key, SelectedIndex);
        await SaveCitiesAsync();
        Changed?.Invoke();
    }

    public async Task SelectAsync(int index)
    {
        if (index < 0 || index >= Cities.Count || index == SelectedIndex) return;
        SelectedIndex = index;
        await SaveCitiesAsync();
        Changed?.Invoke();
    }

    public async Task SetUnitsAsync(UnitSettings units)
    {
        if (units == Units) return;
        Units = units;
        await js.InvokeVoidAsync("localStorage.setItem", SettingsKey, JsonSerializer.Serialize(Units));
        Changed?.Invoke();
    }

    public async Task ClearAllAsync()
    {
        Cities.Clear();
        _forecasts.Clear();
        SelectedIndex = 0;
        foreach (var key in new[] { CitiesKey, CacheKey, LegacyLocationKey })
            await js.InvokeVoidAsync("localStorage.removeItem", key);
        Changed?.Invoke();
    }

    private string ForecastKey(CityLocation city) => $"{city.Key}|{Units.CacheKey}";

    private Task SaveCitiesAsync() =>
        js.InvokeVoidAsync("localStorage.setItem", CitiesKey, JsonSerializer.Serialize(new StoredCities(Cities, SelectedIndex))).AsTask();

    private async Task PersistCacheAsync()
    {
        // Keep only forecasts for cities that are still saved, in the current units.
        var keep = Cities.Select(ForecastKey).ToHashSet();
        var trimmed = _forecasts.Where(pair => keep.Contains(pair.Key)).ToDictionary();
        try { await js.InvokeVoidAsync("localStorage.setItem", CacheKey, JsonSerializer.Serialize(trimmed)); }
        catch (JSException) { /* storage full: cache stays in memory */ }
    }

    private async Task<T?> Read<T>(string key)
    {
        var raw = await js.InvokeAsync<string?>("localStorage.getItem", key);
        if (string.IsNullOrWhiteSpace(raw)) return default;
        try { return JsonSerializer.Deserialize<T>(raw); }
        catch (JsonException)
        {
            await js.InvokeVoidAsync("localStorage.removeItem", key);
            return default;
        }
    }

    private sealed record StoredCities(List<CityLocation> Cities, int Selected);
}
