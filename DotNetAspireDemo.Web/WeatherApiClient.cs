namespace DotNetAspireDemo.Web;

public class WeatherApiClient(HttpClient httpClient)
{
    public async Task<WeatherReport> GetWeatherAsync(CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<WeatherReport>("/weatherforecast", cancellationToken)
            ?? new WeatherReport(DateTimeOffset.UtcNow, false, []);
    }
}

public record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

public record WeatherReport(DateTimeOffset GeneratedAt, bool FromCache, WeatherForecast[] Forecasts);
