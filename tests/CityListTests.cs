using WattWeather.App.Models;
using WattWeather.App.Services;

namespace WattWeather.Tests;

public sealed class CityListTests
{
    private static CityLocation City(string name, double lat, double lon) => new(name, lat, lon, "United States", "US", "State");

    [Fact]
    public void AddOrFind_DedupesByRoundedCoordinates()
    {
        var cities = new List<CityLocation>();
        Assert.Equal(0, CityList.AddOrFind(cities, City("Denver", 39.73915, -104.9847)));
        Assert.Equal(1, CityList.AddOrFind(cities, City("Boston", 42.36, -71.06)));
        Assert.Equal(0, CityList.AddOrFind(cities, City("Denver", 39.7392, -104.9848)));
        Assert.Equal(2, cities.Count);
    }

    [Fact]
    public void AddOrFind_KeepsSingleCurrentLocationAtFront()
    {
        var cities = new List<CityLocation> { City("Boston", 42.36, -71.06) };
        CityList.AddOrFind(cities, City(CityLocation.CurrentLocationName, 10, 10));
        CityList.AddOrFind(cities, City(CityLocation.CurrentLocationName, 20, 20));

        Assert.Equal(2, cities.Count);
        Assert.True(cities[0].IsCurrentLocation);
        Assert.Equal(20, cities[0].Latitude);
    }

    [Fact]
    public void Remove_ShiftsSelectionWhenEarlierCityIsRemoved()
    {
        var cities = new List<CityLocation> { City("A", 1, 1), City("B", 2, 2), City("C", 3, 3) };
        Assert.Equal(1, CityList.Remove(cities, cities[0].Key, selected: 2));
        Assert.Equal(1, CityList.Remove(cities, cities[1].Key, selected: 1) + 1);
        Assert.Single(cities);
    }

    [Fact]
    public void Remove_LastCityReturnsZero()
    {
        var cities = new List<CityLocation> { City("A", 1, 1) };
        Assert.Equal(0, CityList.Remove(cities, cities[0].Key, 0));
        Assert.Empty(cities);
    }

    [Fact]
    public void Move_ReordersCities()
    {
        var cities = new List<CityLocation> { City("A", 1, 1), City("B", 2, 2), City("C", 3, 3) };
        CityList.Move(cities, 2, 0);
        Assert.Equal(["C", "A", "B"], cities.Select(c => c.Name));
    }
}
