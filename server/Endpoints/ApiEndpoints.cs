using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using WattWeather.Server.Services;

namespace WattWeather.Server.Endpoints;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapWattWeatherApi(this IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapGroup("/api")
            .RequireRateLimiting("api");

        api.MapGet("/locations", async (
            [FromQuery] string query,
            OpenMeteoClient weather,
            CancellationToken cancellationToken) =>
        {
            query = query.Trim();
            return query.Length is < 2 or > 80
                ? Results.BadRequest(new { error = "Query must contain between 2 and 80 characters." })
                : Results.Ok(await weather.SearchCitiesAsync(query, cancellationToken));
        }).CacheOutput("locations");

        api.MapGet("/weather", async (
            [FromQuery] double latitude,
            [FromQuery] double longitude,
            [FromQuery] bool? celsius,
            [FromQuery] bool? kmh,
            OpenMeteoClient weather,
            CancellationToken cancellationToken) =>
        {
            if (!ValidCoordinates(latitude, longitude))
            {
                return Results.BadRequest(new { error = "Coordinates are outside valid ranges." });
            }

            return Results.Ok(await weather.GetForecastAsync(latitude, longitude, celsius ?? false, kmh ?? false, cancellationToken));
        }).CacheOutput("weather");

        return endpoints;
    }

    private static bool ValidCoordinates(double latitude, double longitude) =>
        double.IsFinite(latitude) && double.IsFinite(longitude) &&
        latitude is >= -90 and <= 90 &&
        longitude is >= -180 and <= 180;
}
