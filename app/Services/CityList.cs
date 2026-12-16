using WattWeather.App.Models;

namespace WattWeather.App.Services;

/// <summary>Pure list logic for saved cities, kept separate so it is easy to test.</summary>
public static class CityList
{
    public const int MaxCities = 12;

    /// <summary>Adds a city (or finds the existing one) and returns its index.
    /// "My Location" always lives at the front and is replaced, not duplicated.</summary>
    public static int AddOrFind(List<CityLocation> cities, CityLocation city)
    {
        if (city.IsCurrentLocation)
        {
            cities.RemoveAll(item => item.IsCurrentLocation);
            cities.Insert(0, city);
            Trim(cities);
            return 0;
        }

        var existing = cities.FindIndex(item => item.Key == city.Key && !item.IsCurrentLocation);
        if (existing >= 0) return existing;
        cities.Add(city);
        Trim(cities);
        return cities.Count - 1;
    }

    public static int Remove(List<CityLocation> cities, string key, int selected)
    {
        var index = cities.FindIndex(item => item.Key == key);
        if (index < 0) return selected;
        cities.RemoveAt(index);
        if (cities.Count == 0) return 0;
        if (index < selected) selected--;
        return Math.Clamp(selected, 0, cities.Count - 1);
    }

    public static void Move(List<CityLocation> cities, int from, int to)
    {
        if (from < 0 || from >= cities.Count || to < 0 || to >= cities.Count || from == to) return;
        var city = cities[from];
        cities.RemoveAt(from);
        cities.Insert(to, city);
    }

    private static void Trim(List<CityLocation> cities)
    {
        while (cities.Count > MaxCities) cities.RemoveAt(cities.Count - 1);
    }
}
