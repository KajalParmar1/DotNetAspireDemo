using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// "cache" matches the Redis resource name in the AppHost.
// Aspire injects ConnectionStrings__cache when the API is started.
builder.AddRedisDistributedCache("cache");

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

string[] summaries = ["Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"];
var forecastCache = app.Services.GetRequiredService<IDistributedCache>();

app.MapGet("/", () => "API service is running. Navigate to /weatherforecast to see sample data.");

app.MapGet("/weatherforecast", async () =>
{
    const string cacheKey = "weatherforecast";
    var cached = await forecastCache.GetStringAsync(cacheKey);
    if (cached is not null)
    {
        var hit = JsonSerializer.Deserialize<CachedForecast>(cached)!;
        Activity.Current?.SetTag("weather.cache_hit", true);
        return new WeatherReport(hit.GeneratedAt, FromCache: true, hit.Forecasts);
    }

    var forecasts = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();

    var generatedAt = DateTimeOffset.UtcNow;
    await forecastCache.SetStringAsync(
        cacheKey,
        JsonSerializer.Serialize(new CachedForecast(generatedAt, forecasts)),
        new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
        });

    Activity.Current?.SetTag("weather.cache_hit", false);
    return new WeatherReport(generatedAt, FromCache: false, forecasts);
})
.WithName("GetWeatherForecast");

app.MapDefaultEndpoints();

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

record CachedForecast(DateTimeOffset GeneratedAt, WeatherForecast[] Forecasts);

record WeatherReport(DateTimeOffset GeneratedAt, bool FromCache, WeatherForecast[] Forecasts);
