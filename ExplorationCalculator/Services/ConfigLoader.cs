using System.Text.Json;
using System.Text.Json.Serialization;
using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Domain.Enums;

namespace ExplorationCalculator.Services;

public interface IConfigLoader
{
    ExplorationConfig Load();
}

public class ConfigLoader : IConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true
    };

    private readonly string _configDirectory;

    public ConfigLoader(string? configDirectory = null)
    {
        _configDirectory = string.IsNullOrWhiteSpace(configDirectory) ? ResolveConfigDirectory() : configDirectory;
    }

    static ConfigLoader()
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    public ExplorationConfig Load()
    {
        return new ExplorationConfig
        {
            Distance = LoadDistanceConfig(Path.Combine(_configDirectory, "distance.json")),
            Weather = LoadWeather(Path.Combine(_configDirectory, "weather.json")),
            Event = LoadEvent(Path.Combine(_configDirectory, "event.json"))
        };
    }

    private static DistanceConfig LoadDistanceConfig(string path)
    {
        var distanceConfig = LoadJson<DistanceConfig>(path);
        if (distanceConfig.Map.Square <= 0 || distanceConfig.Map.Miles < 0)
            throw new InvalidOperationException($"Invalid map scale in '{path}'.");
        foreach (var pace in Enum.GetValues<TravelPace>())
        {
            if (!distanceConfig.Pace.TryGetValue(pace, out var periods))
                throw new InvalidOperationException($"Distance config is missing pace {pace}.");
            foreach (var period in Enum.GetValues<TravelPeriod>())
            {
                if (!periods.TryGetValue(period, out var rate))
                    throw new InvalidOperationException($"Pace {pace} is missing the required {period} rate.");
                if (rate.Amount <= 0)
                    throw new InvalidOperationException($"Pace {pace} requires a positive {period} rate.");
            }
        }
        return distanceConfig;
    }

    private static WeatherConfig LoadWeather(string path)
    {
        using var document = JsonDocument.Parse(
            File.ReadAllText(path),
            new JsonDocumentOptions { AllowTrailingCommas = true });
        var weatherElement = document.RootElement.TryGetProperty("Weather", out var wrapped)
            ? wrapped
            : document.RootElement;

        return JsonSerializer.Deserialize<WeatherConfig>(weatherElement.GetRawText(), JsonOptions)
               ?? throw new InvalidOperationException($"Invalid config in '{path}'.");
    }

    private static EventConfig LoadEvent(string path)
    {
        var eventConfig = LoadJson<EventConfig>(path);
        if (eventConfig.Encounters is null)
            throw new InvalidOperationException($"Event config in '{path}' must contain encounters.");
        var rolls = new HashSet<int>();
        foreach (var encounter in eventConfig.Encounters)
        {
            if (encounter is null)
                throw new InvalidOperationException($"Event config in '{path}' contains a null encounter.");
            if (encounter.Roll is < 1 or > 20)
                throw new InvalidOperationException($"Encounter roll {encounter.Roll} in '{path}' must be between 1 and 20.");
            if (!rolls.Add(encounter.Roll))
                throw new InvalidOperationException($"Event config in '{path}' contains duplicate roll {encounter.Roll}.");
            if (string.IsNullOrWhiteSpace(encounter.Title) || string.IsNullOrWhiteSpace(encounter.Description))
                throw new InvalidOperationException($"Encounter roll {encounter.Roll} in '{path}' requires title and description.");
            if (encounter.PlayerInteractions is null || encounter.Outcomes is null ||
                encounter.PlayerInteractions.Any(string.IsNullOrWhiteSpace) || encounter.Outcomes.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException($"Encounter roll {encounter.Roll} in '{path}' requires non-empty player interactions and outcomes.");
        }
        return eventConfig;
    }

    private static TConfig LoadJson<TConfig>(string path)
    {
        var config = JsonSerializer.Deserialize<TConfig>(File.ReadAllText(path), JsonOptions);
        return config
            ?? throw new InvalidOperationException($"Invalid config in '{path}'.");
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
