using ExplorationCalculator.Domain.Enums;

namespace ExplorationCalculator.Domain.Model;

public class Travel
{
    public TravelPace TravelPace { get; init; }
    public List<Distance> Distances { get; set; } = new();
    public Dictionary<string, string> CharterToMap = new();
    public WeatherType WeatherType { get; init; }
}