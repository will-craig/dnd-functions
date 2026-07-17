using System.Text.Json;
using System.Text.Json.Serialization;
using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Domain.Model;

namespace ExplorationCalculator.Services;

public interface IConfigLoader
{
    ExplorationConfig Load();
}

public class ConfigLoader(string? configDirectory = null) : IConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string _configDirectory = string.IsNullOrWhiteSpace(configDirectory)
        ? ResolveConfigDirectory()
        : configDirectory;

    static ConfigLoader()
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    public ExplorationConfig Load()
    {
        return new ExplorationConfig
        {
            Distance = LoadDistanceConfig(Path.Combine(_configDirectory, "distance.json")),
            Weather = LoadWeather(Path.Combine(_configDirectory, "weather.json"))
        };
    }

    private static DistanceConfig LoadDistanceConfig(string path)
    {
        var distanceConfig = LoadJson<DistanceConfig>(path);

        ValidateDistanceConfig(distanceConfig);
        return distanceConfig;
    }

    private static WeatherConfig LoadWeather(string path)
    {
        return LoadJson<Dictionary<WeatherType, Weather>>(path) as WeatherConfig 
               ?? throw new NullReferenceException();
    }

    private static TConfig LoadJson<TConfig>(string path)
    {
        var config = JsonSerializer.Deserialize<TConfig>(File.ReadAllText(path), JsonOptions);

        return config
            ?? throw new InvalidOperationException($"Invalid config in '{path}'.");
    }

    private static void ValidateDistanceConfig(DistanceConfig distanceConfig)
    {
        if (distanceConfig.Map.Square <= 0)
        {
            throw new InvalidOperationException("Distance map square value must be greater than zero.");
        }

        if (distanceConfig.Map.Miles <= 0)
        {
            throw new InvalidOperationException("Distance map miles value must be greater than zero.");
        }

        foreach (var pace in Enum.GetValues<TravelPace>())
        {
            if (!distanceConfig.Pace.TryGetValue(pace, out var periods))
            {
                throw new InvalidOperationException($"Missing distance config for {pace}.");
            }

            foreach (var period in Enum.GetValues<TravelPeriod>())
            {
                if (!periods.ContainsKey(period))
                {
                    throw new InvalidOperationException($"Missing distance config for {pace}.{period}.");
                }
            }
        }
    }

    private static string ResolveConfigDirectory()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Config"),
            Path.Combine(Directory.GetCurrentDirectory(), "Config"),
            Path.Combine(Directory.GetCurrentDirectory(), "ExplorationCalculator", "Config")
        };

        return candidates.FirstOrDefault(Directory.Exists)
            ?? throw new DirectoryNotFoundException("Could not find the Config directory.");
    }

}
