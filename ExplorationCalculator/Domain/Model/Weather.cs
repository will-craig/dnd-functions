namespace ExplorationCalculator.Domain.Model;

public class Weather
{
    public required string Description { get; init; }
    public required string Effect { get; init; }
    public int TravelModifier { get; init; }
}
