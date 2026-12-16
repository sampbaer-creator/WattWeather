# WattWeather

### The sky, dramatically. Live weather for any U.S. city, built to feel like a native iPhone app.

WattWeather is a C# / Blazor WebAssembly Progressive Web App. Add it to your Home Screen and it launches full screen, works offline from its last forecast, and paints a living, animated sky that matches the weather outside.

[Open WattWeather](https://sampbaer-creator.github.io/WattWeather/)

## What it does

- **Living sky.** A canvas particle engine draws rain, snow, drifting clouds, fog, twinkling stars, sun glow and lightning flashes from the live weather code
- **Swipe between cities.** Save up to 12 cities (or use your current location) and swipe between them, with page dots like the native Weather app
- **Pull to refresh**, a large title that collapses as you scroll, a bottom tab bar, bottom-sheet search and swipe-to-delete city cards
- **Hourly strip** for the next 24 hours, with sunrise and sunset markers
- **10-day forecast** with temperature range bars colored from cold to hot
- **Detail tiles:** UV gauge, animated wind compass, sunrise/sunset arc, feels-like, humidity, precipitation, cloud cover and pressure
- **°F/°C and mph/km/h** settings
- **Installable PWA:** web manifest, app icons, iOS standalone metadata and an offline service worker. Forecasts are cached on the device
- **Shareable links** (`?city=Denver&state=Colorado`) that contain no personal information
- Respects `prefers-reduced-motion` and safe-area insets

## Install on iPhone

Open the site in Safari → **Share** → **Add to Home Screen**.

## Technology

| Area | Technology | Purpose |
| --- | --- | --- |
| Front end | C# and Blazor WebAssembly | Components, application state, routing, and the interactive weather experience |
| Weather data | Open-Meteo APIs | U.S. geocoding, live weather conditions, and seven-day forecasts |
| Optional backend | ASP.NET Core | Same-origin API proxying, validation, caching, rate limiting, and security headers |
| Styling & motion | CSS + Canvas | iOS-style glass UI, spring animations, animated weather particles |
| PWA | Manifest + service worker | Home Screen install, offline launch |
| Testing | xUnit | Weather-code presentation, forecast requests, and backend security behavior |
| Hosting | GitHub Pages | Public static deployment of the Blazor WebAssembly application |

## How it works

```mermaid
flowchart LR
    A[Enter a U.S. city or ZIP] --> B[Open-Meteo geocoding]
    B --> C[Choose a matching location]
    C --> D[Open-Meteo weather forecast]
    D --> E[Current conditions]
    D --> F[Detailed weather specs]
    D --> G[Seven-day forecast]
```

The GitHub Pages edition calls Open-Meteo’s public HTTPS endpoints directly. The optional ASP.NET Core edition exposes validated, same-origin endpoints and adds server-side caching and rate limiting.

## Project structure

```text
app/
  Models/       Strongly typed weather and location data
  Pages/        Weather overview and architecture pages
  Services/     Open-Meteo requests and weather presentation logic
  Shared/       Navigation and reusable layout components
  wwwroot/      Styles, metadata, and static assets

server/         Optional ASP.NET Core weather API proxy
tests/          Deterministic xUnit tests
```

## Run locally

Requirements: a current .NET SDK compatible with the solution.

```powershell
git clone https://github.com/sampbaer-creator/WattWeather.git
cd WattWeather
dotnet restore WattWeather.slnx
dotnet run --project server/WattWeather.Server.csproj
```

Open the local address printed by ASP.NET Core.

## Build and test

```powershell
dotnet build WattWeather.slnx -c Release
dotnet test WattWeather.slnx -c Release
```

The test suite covers weather-code labels, day and night icons, compass directions, forecast request fields, routing, and backend security behavior.

## Data and privacy

- Weather and location results come from Open-Meteo.
- No Open-Meteo API key is required.
- WattWeather does not require an account.
- Shared links contain only the selected city and state.
- The app does not collect utility bills or household energy records.
- Weather information is informational and should not replace official emergency alerts.

## Deployment

Every push to `main` runs the project checks and publishes the Blazor WebAssembly application to GitHub Pages:

https://sampbaer-creator.github.io/WattWeather/

## Project status

Active portfolio project. The current version is intentionally focused on one experience: helping someone quickly understand the weather in any U.S. city or ZIP code.
