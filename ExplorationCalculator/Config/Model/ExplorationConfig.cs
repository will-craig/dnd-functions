namespace ExplorationCalculator.Config.Model;

public sealed class ExplorationConfig
{
    public required DistanceConfig Distance { get; init; }
    public required WeatherConfig Weather { get; init; }
    public required EventConfig Event { get; init; }
}
